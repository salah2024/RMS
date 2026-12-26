using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.BarAvordUser;

[Authorize]
public class ItemsDefController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager) : Controller
{
    private readonly ApplicationDbContext _context = context;
    private readonly UserManager<ApplicationUser> _userManager = userManager;

    public IActionResult Index()
    {
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return PartialView("_viewItemsDefForm");

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetComparison(Guid? barAvordUserId)
    {
        if (barAvordUserId == null || barAvordUserId == Guid.Empty)
            return BadRequest(new { success = false, message = "ابتدا یک صورت وضعیت انتخاب کنید." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        var soorat = await _context.BaravordUsers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == barAvordUserId.Value &&
                x.Type == NoeBarAvord.SooratVaziat &&
                (x.IsDeleted == false || x.IsDeleted == null));

        if (soorat == null || soorat.ParentId == null)
            return NotFound(new { success = false, message = "صورت وضعیت یا قرارداد والد آن یافت نشد." });

        var userId = Guid.Parse(user.Id);
        var hasAccess = soorat.UserId == userId ||
            await _context.BaravordUserAccesses.AnyAsync(x =>
                x.BaravordUserId == soorat.ID && x.UserId == user.Id &&
                (x.IsDeleted == false || x.IsDeleted == null));

        if (!hasAccess)
            return Forbid();

        // قرارداد همان رکورد برآورد اولیه است که پس از تبدیل، نوع آن به قرارداد تغییر کرده است.
        var initialEstimate = await _context.BaravordUsers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == soorat.ParentId.Value &&
                x.Type == NoeBarAvord.Gharardad &&
                (x.IsDeleted == false || x.IsDeleted == null));

        if (initialEstimate == null)
            return NotFound(new { success = false, message = "برآورد اولیه متناظر با این صورت وضعیت یافت نشد." });

        var sooratFbs = await _context.FBs.AsNoTracking()
            .Where(x => x.BarAvordId == soorat.ID)
            .Select(x => new
            {
                x.ID, x.NoeFBId, x.Shomareh, x.BahayeVahedSharh,
                x.SumRizMetre, x.BahayeVahedNew, x.ItemZarib
            }).ToListAsync();

        var estimateFbs = await _context.FBs.AsNoTracking()
            .Where(x => x.BarAvordId == initialEstimate.ID)
            .Select(x => new
            {
                x.ID, x.NoeFBId, x.Shomareh, x.BahayeVahedSharh,
                x.SumRizMetre, x.BahayeVahedNew, x.ItemZarib
            }).ToListAsync();

        var allFbIds = sooratFbs.Select(x => x.ID).Concat(estimateFbs.Select(x => x.ID)).Distinct().ToList();

        var itemCodes = sooratFbs.Concat(estimateFbs).Select(x => x.Shomareh).Distinct().ToList();
        var noeFbs = sooratFbs.Concat(estimateFbs).Select(x => x.NoeFBId).Distinct().ToList();
        var fehrestRows = await _context.FehrestBahas.AsNoTracking()
            .Where(x => x.Sal == soorat.Year && x.NoeFB.HasValue &&
                        noeFbs.Contains(x.NoeFB.Value) && itemCodes.Contains(x.Shomareh))
            .ToListAsync();
        var fehrestLookup = fehrestRows
            .GroupBy(x => ((int)x.NoeFB!.Value, x.Shomareh))
            .ToDictionary(x => x.Key, x => x.First());

        decimal GetUnitPrice(dynamic fb)
        {
            if (fb == null) return 0m;
            long customPrice = (long)fb.BahayeVahedNew;
            if (customPrice > 0) return customPrice;
            var key = ((int)fb.NoeFBId, (string)fb.Shomareh);
            return fehrestLookup.TryGetValue(key, out var fehrest) &&
                   decimal.TryParse(fehrest.BahayeVahed, out var basePrice) ? basePrice : 0m;
        }
        var rizMetres = await _context.RizMetreUserses.AsNoTracking()
            .Where(x => allFbIds.Contains(x.FBId))
            .OrderBy(x => x.Shomareh)
            .Select(x => new
            {
                x.FBId, x.Shomareh, x.ShomarehNew, x.Sharh, x.Tedad,
                x.Tool, x.Arz, x.Ertefa, x.Vazn, x.MeghdarJoz, x.Des
            }).ToListAsync();

        var chapters = await _context.Fosouls.AsNoTracking()
            .Where(x => x.Year == soorat.Year)
            .OrderBy(x => x.order)
            .Select(x => new { x.Code, x.Name, x.NoeFB, x.order })
            .ToListAsync();

        var chapterResults = new List<(int NoeFB, object Data)>();
        foreach (var chapter in chapters)
        {
            var estimateChapterItems = estimateFbs
                .Where(x => x.NoeFBId == chapter.NoeFB && x.Shomareh.StartsWith(chapter.Code))
                .ToList();
            var sooratChapterItems = sooratFbs
                .Where(x => x.NoeFBId == chapter.NoeFB && x.Shomareh.StartsWith(chapter.Code))
                .ToList();

            if (estimateChapterItems.Count == 0 && sooratChapterItems.Count == 0)
                continue;

            var itemKeys = estimateChapterItems.Select(x => x.Shomareh)
                .Concat(sooratChapterItems.Select(x => x.Shomareh))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x)
                .ToList();

            var items = new List<object>();
            var chapterChanged = false;
            decimal chapterEstimateQuantity = 0m;
            decimal chapterSooratQuantity = 0m;
            decimal chapterEstimateTotal = 0m;
            decimal chapterSooratTotal = 0m;
            foreach (var key in itemKeys)
            {
                var estimateItem = estimateChapterItems.FirstOrDefault(x =>
                    string.Equals(x.Shomareh, key, StringComparison.OrdinalIgnoreCase));
                var sooratItem = sooratChapterItems.FirstOrDefault(x =>
                    string.Equals(x.Shomareh, key, StringComparison.OrdinalIgnoreCase));

                var estimateQty = estimateItem?.SumRizMetre ?? 0m;
                var sooratQty = sooratItem?.SumRizMetre ?? 0m;
                var itemChanged = estimateItem == null || sooratItem == null || estimateQty != sooratQty ||
                    estimateItem.BahayeVahedNew != sooratItem.BahayeVahedNew ||
                    estimateItem.ItemZarib != sooratItem.ItemZarib;

                var estimateRizRows = estimateItem == null ? new List<dynamic>() :
                    rizMetres.Where(x => x.FBId == estimateItem.ID).Select(x => (dynamic)x).ToList();
                var sooratRizRows = sooratItem == null ? new List<dynamic>() :
                    rizMetres.Where(x => x.FBId == sooratItem.ID).Select(x => (dynamic)x).ToList();

                var rizKeys = estimateRizRows.Select(x => Convert.ToString(x.Shomareh) + "|" + (Convert.ToString(x.ShomarehNew) ?? ""))
                    .Concat(sooratRizRows.Select(x => Convert.ToString(x.Shomareh) + "|" + (Convert.ToString(x.ShomarehNew) ?? "")))
                    .Distinct().ToList();

                var rizRows = rizKeys.Select(rizKey =>
                {
                    var before = estimateRizRows.FirstOrDefault(x =>
                        Convert.ToString(x.Shomareh) + "|" + (Convert.ToString(x.ShomarehNew) ?? "") == rizKey);
                    var after = sooratRizRows.FirstOrDefault(x =>
                        Convert.ToString(x.Shomareh) + "|" + (Convert.ToString(x.ShomarehNew) ?? "") == rizKey);
                    bool changed = before == null || after == null ||
                        (decimal?)before?.Tedad != (decimal?)after?.Tedad ||
                        (decimal?)before?.Tool != (decimal?)after?.Tool ||
                        (decimal?)before?.Arz != (decimal?)after?.Arz ||
                        (decimal?)before?.Ertefa != (decimal?)after?.Ertefa ||
                        (decimal?)before?.Vazn != (decimal?)after?.Vazn ||
                        (decimal?)before?.MeghdarJoz != (decimal?)after?.MeghdarJoz ||
                        (string?)before?.Sharh != (string?)after?.Sharh ||
                        (string?)before?.Des != (string?)after?.Des;
                    return new
                    {
                        Key = rizKey,
                        Number = after?.ShomarehNew ?? before?.ShomarehNew ?? Convert.ToString(after?.Shomareh ?? before?.Shomareh),
                        Description = after?.Sharh ?? before?.Sharh ?? "",
                        Estimate = before?.MeghdarJoz,
                        Soorat = after?.MeghdarJoz,
                        EstimateTool = before?.Tool,
                        EstimateArz = before?.Arz,
                        EstimateErtefa = before?.Ertefa,
                        EstimateVazn = before?.Vazn,
                        SooratTool = after?.Tool,
                        SooratArz = after?.Arz,
                        SooratErtefa = after?.Ertefa,
                        SooratVazn = after?.Vazn,
                        HasData = (before != null && ((decimal?)before.Tedad != 0m ||
                            (decimal?)before.Tool != 0m || (decimal?)before.Arz != 0m ||
                            (decimal?)before.Ertefa != 0m || (decimal?)before.Vazn != 0m ||
                            (decimal?)before.MeghdarJoz != 0m ||
                            !string.IsNullOrWhiteSpace((string?)before.Sharh) ||
                            !string.IsNullOrWhiteSpace((string?)before.Des))) ||
                            (after != null && ((decimal?)after.Tedad != 0m ||
                            (decimal?)after.Tool != 0m || (decimal?)after.Arz != 0m ||
                            (decimal?)after.Ertefa != 0m || (decimal?)after.Vazn != 0m ||
                            (decimal?)after.MeghdarJoz != 0m ||
                            !string.IsNullOrWhiteSpace((string?)after.Sharh) ||
                            !string.IsNullOrWhiteSpace((string?)after.Des))),
                        Changed = changed
                    };
                }).ToList();

                var estimateUnitPrice = estimateItem == null ? 0m : GetUnitPrice((dynamic)estimateItem);
                var sooratUnitPrice = sooratItem == null ? 0m : GetUnitPrice((dynamic)sooratItem);
                var estimateTotal = estimateQty * estimateUnitPrice;
                var sooratTotal = sooratQty * sooratUnitPrice;

                // ردیف‌های کاملاً صفر/خالی نمایش داده نمی‌شوند.
                rizRows = rizRows.Where(x => x.HasData).ToList();

                if (estimateQty == 0m && sooratQty == 0m && rizRows.Count == 0)
                    continue;

                var hasDifference = itemChanged || rizRows.Any(x => x.Changed);
                chapterChanged |= hasDifference;
                chapterEstimateQuantity += estimateQty;
                chapterSooratQuantity += sooratQty;
                chapterEstimateTotal += estimateTotal;
                chapterSooratTotal += sooratTotal;
                items.Add(new
                {
                    Number = key,
                    Description = sooratItem?.BahayeVahedSharh ?? estimateItem?.BahayeVahedSharh ?? "",
                    EstimateQuantity = estimateQty,
                    SooratQuantity = sooratQty,
                    SooratUnitPrice = sooratUnitPrice,
                    EstimateTotal = estimateTotal,
                    SooratTotal = sooratTotal,
                    Changed = hasDifference,
                    EstimateExists = estimateItem != null,
                    SooratExists = sooratItem != null,
                    RizMetres = rizRows
                });
            }

            if (items.Count == 0)
                continue;

            chapterResults.Add(((int)chapter.NoeFB, (object)new
            {
                chapter.Code,
                chapter.Name,
                chapter.NoeFB,
                Changed = chapterChanged ||
                    chapterEstimateQuantity != chapterSooratQuantity ||
                    chapterEstimateTotal != chapterSooratTotal,
                EstimateQuantity = chapterEstimateQuantity,
                SooratQuantity = chapterSooratQuantity,
                EstimateTotal = chapterEstimateTotal,
                SooratTotal = chapterSooratTotal,
                Items = items
            }));
        }

        // هر فهرست بها مستقل نمایش داده می‌شود؛ وجود آن در یکی از دو نسخه برای نمایش کافی است.
        var fehrestNames = new Dictionary<int, string>
        {
            [22] = "فهرست بهای راهداری",
            [11] = "فهرست بهای ابنیه",
            [21] = "فهرست بهای راه و باند",
            [13] = "فهرست بهای برقی",
            [12] = "فهرست بهای مکانیکی",
            [16] = "فهرست بهای مرمت"
        };

        var fehrestResults = chapterResults
            .GroupBy(x => x.NoeFB)
            .OrderBy(x => x.Key)
            .Select(group => new
            {
                NoeFB = group.Key,
                Name = fehrestNames.TryGetValue(group.Key, out var name)
                    ? name
                    : $"فهرست بها ({group.Key})",
                Chapters = group.Select(x => x.Data).ToList()
            })
            .ToList();

        return Json(new
        {
            success = true,
            sooratName = soorat.Name,
            estimateName = initialEstimate.Name,
            fehrests = fehrestResults
        });
    }
}
