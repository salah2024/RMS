using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMS.Controllers.Operation.Common;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.BarAvordUser;

[Authorize]
public class IncreaseDecreaseController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager) : Controller
{
    private readonly ApplicationDbContext _context = context;
    private readonly UserManager<ApplicationUser> _userManager = userManager;

    public IActionResult Index()
    {
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return PartialView("_viewIncreaseDecreaseForm");
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetData(Guid? barAvordUserId, bool onlyExecutedChapters = false, bool onlyCalculatedItems = false)
    {
        if (barAvordUserId == null || barAvordUserId == Guid.Empty)
            return BadRequest(new { success = false, message = "ابتدا یک صورت‌وضعیت انتخاب کنید." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var document = await _context.BaravordUsers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == barAvordUserId.Value &&
                (x.Type == NoeBarAvord.SooratVaziat || x.Type == NoeBarAvord.AfzayeshKahesh) &&
                x.IsDeleted != true);

        if (document == null || document.ParentId == null)
            return NotFound(new { success = false, message = "سند افزایش/کاهش یا صورت‌وضعیت و قرارداد منضم به آن یافت نشد." });

        var hasAccess = document.UserId == Guid.Parse(user.Id) ||
            await _context.BaravordUserAccesses.AnyAsync(x =>
                x.BaravordUserId == document.ID && x.UserId == user.Id && x.IsDeleted != true);
        if (!hasAccess) return Forbid();

        var contract = await _context.BaravordUsers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == document.ParentId.Value &&
                x.Type == NoeBarAvord.Gharardad && x.IsDeleted != true);
        if (contract == null)
            return NotFound(new { success = false, message = "قرارداد منضم به پیمان یافت نشد." });

        var soorat = document.Type == NoeBarAvord.SooratVaziat
            ? document
            : await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.ParentId == contract.ID && x.Type == NoeBarAvord.SooratVaziat &&
                            x.IsDeleted != true)
                .OrderByDescending(x => x.Num).ThenByDescending(x => x.VersionNo)
                .FirstOrDefaultAsync();

        if (soorat == null)
            return NotFound(new { success = false, message = "برای این قرارداد هنوز صورت‌وضعیتی ثبت نشده است." });

        var estimateItems = await _context.FBs.AsNoTracking()
            .Where(x => x.BarAvordId == contract.ID)
            .Select(x => new { x.ID, x.NoeFBId, x.Shomareh, x.BahayeVahedSharh, x.BahayeVahedNew, x.SumRizMetre })
            .ToListAsync();

        var executedItems = await _context.FBs.AsNoTracking()
            .Where(x => x.BarAvordId == soorat.ID)
            .Select(x => new { x.ID, x.NoeFBId, x.Shomareh, x.BahayeVahedSharh, x.BahayeVahedNew, x.SumRizMetre })
            .ToListAsync();

        // فقط ریزمتره‌های آیتم‌های صورت‌وضعیت برای نمایش سطح چهارم دریافت می‌شوند.
        var fbIds = executedItems.Select(x => x.ID).Distinct().ToList();

        var rizMetreLookup = await _context.RizMetreUserses.AsNoTracking()
            .Where(x => fbIds.Contains(x.FBId) &&
                        (x.IsDeleted == false || x.IsDeleted == null))
            .OrderBy(x => x.Shomareh)
            .Select(x => new
            {
                x.FBId,
                Id = x.ID,
                x.Shomareh,
                x.Sharh,
                x.TajmieItem,
                x.Tedad,
                x.Tool,
                x.Arz,
                x.Ertefa,
                x.Vazn,
                x.MeghdarJoz,
                x.Des
            })
            .ToListAsync();

        var rizMetreByFb = rizMetreLookup
            .GroupBy(x => x.FBId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var starItems = await _context.ItemFBStars.AsNoTracking()
            .Where(x => x.BaravordId == soorat.ID)
            .Select(x => new
            {
                x.ID, x.Shomareh, x.Sharh, x.BahayeVahed, x.VahedId,
                x.NoeFBId, x.ItemZaribStar, x.blnKharidTajhizat
            }).ToListAsync();

        // فقط رشته‌های فهرست‌بهایی که واقعاً در قرارداد یا صورت‌وضعیت این پیمان وجود دارند.
        // از بارگذاری دفترچه‌های نامرتبط سال جلوگیری می‌شود.
        var relevantNoeFBIds = estimateItems.Select(x => x.NoeFBId)
            .Concat(executedItems.Select(x => x.NoeFBId))
            .Concat(starItems.Select(x => x.NoeFBId))
            .Distinct()
            .ToHashSet();

        var starIds = starItems.Select(x => x.ID).ToList();
        var starVahedIds = starItems.Select(x => x.VahedId).Distinct().ToList();
        var starVaheds = await _context.Vaheds.AsNoTracking()
            .Where(x => starVahedIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);
        var starRizMetres = await _context.RizMetreStars.AsNoTracking()
            .Where(x => starIds.Contains(x.ItemFBStarId))
            .OrderBy(x => x.Shomareh)
            .Select(x => new
            {
                x.ID, x.ItemFBStarId, x.Shomareh, x.ShomarehNew, x.Sharh,
                x.TajmieItem, x.Tedad, x.Tool, x.Arz, x.Ertefa, x.Vazn,
                x.MeghdarJoz, x.Des
            }).ToListAsync();

        var starRizByItem = starRizMetres.GroupBy(x => x.ItemFBStarId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // مانند صفحه فهرست‌بها، فهرست کامل آیتم‌های هر رشته/سال از جدول فهرست‌بها خوانده می‌شود؛
        // داده‌های قرارداد و صورت‌وضعیت فقط مقادیر محاسبه‌شده و ریزمتره‌ها را تکمیل می‌کنند.
        var fehrestRows = await _context.FehrestBahas.AsNoTracking()
            .Where(x => x.Sal == soorat.Year && x.NoeFB.HasValue &&
                        relevantNoeFBIds.Contains((int)x.NoeFB.Value))
            .ToListAsync();

        var fehrestLookup = fehrestRows
            .GroupBy(x => ((int)x.NoeFB!.Value, x.Shomareh))
            .ToDictionary(g => g.Key, g => g.First());

        decimal GetUnitPrice(dynamic item)
        {
            if (item == null) return 0m;
            long custom = (long)item.BahayeVahedNew;
            if (custom > 0) return custom;
            var key = ((int)item.NoeFBId, (string)item.Shomareh);
            if (!fehrestLookup.TryGetValue(key, out var row)) return 0m;
            return decimal.TryParse(row.BahayeVahed, out var price) ? price : 0m;
        }

        var chapters = await _context.Fosouls.AsNoTracking()
            .Where(x => x.Year == soorat.Year &&
                        relevantNoeFBIds.Contains((int)x.NoeFB))
            .OrderBy(x => x.order)
            .Select(x => new { x.Code, x.Name, x.NoeFB, x.order })
            .ToListAsync();

        // پیمانکار منتخب قرارداد از نتیجه مرحله انتخاب پیمانکار در گردش پیشنهاد قیمت مشخص می‌شود.
        // در این مرحله، اولین پیمانکاری که پیشنهادش تأیید شده Result=Approved دارد؛ سایر انتخاب‌ها لغو شده‌اند.
        var selectedContractorUserId = await _context.WorkflowAssignments.AsNoTracking()
            .Where(x =>
                x.WorkflowInstance.EntityId == contract.ID &&
                x.WorkflowInstance.EntityType == nameof(clsBaravordUser) &&
                x.WorkflowInstance.Workflow.proccesType == ProccesType.PishnahadGhaimat &&
                x.WorkflowStep.NeedSelectReceiver &&
                x.Result == WorkflowAssignmentResult.Approved)
            .OrderByDescending(x => x.CompletedDate)
            .Select(x => x.UserId)
            .FirstOrDefaultAsync();

        // پیشنهاد قیمت با CompanyId ذخیره می‌شود، بنابراین شناسه کاربر منتخب
        // را به شناسه شرکت او تبدیل می‌کنیم.
        var contractorCompanyId = string.IsNullOrWhiteSpace(selectedContractorUserId)
            ? null
            : await _context.UserDetails.AsNoTracking()
                .Where(x => x.UserId == selectedContractorUserId)
                .Select(x => x.CompanyId)
                .FirstOrDefaultAsync();

        // فقط پیشنهاد همان پیمانکار تأییدشده برای همین قرارداد و سال خوانده می‌شود.
        var proposalHeader = contractorCompanyId.HasValue
            ? await _context.ZaribPishnahadiPaymanKars.AsNoTracking()
                .Where(x => x.BarAvordUserId == contract.ID &&
                            x.Year == soorat.Year &&
                            x.CompanyId == contractorCompanyId.Value)
                .OrderByDescending(x => x.InsertDateTime)
                .FirstOrDefaultAsync()
            : null;

        var proposalByChapter = proposalHeader == null
            ? new Dictionary<(int NoeFB, string Code), decimal>()
            : await _context.ZaribPishnahadiPaymanKarFosouls.AsNoTracking()
                .Where(x => x.ZaribPishnahadiPaymanKarId == proposalHeader.ID)
                .ToDictionaryAsync(
                    x => ((int)x.NoeFBId, x.Code),
                    x => x.Code == "99"
                        ? (proposalHeader.PishnahadPaymanKarTajhiz ?? x.PishnahadPaymanKar ?? 0m)
                        : (x.PishnahadPaymanKar ?? 0m));

        var fehrestNames = new Dictionary<int, string>
        {
            [22] = "فهرست بهای راهداری",
            [11] = "فهرست بهای ابنیه",
            [21] = "فهرست بهای راه و باند",
            [13] = "فهرست بهای برقی",
            [12] = "فهرست بهای مکانیکی",
            [16] = "فهرست بهای مرمت"
        };

        var resultFehrests = new List<object>();
        foreach (var group in chapters.GroupBy(x => (int)x.NoeFB).OrderBy(x => x.Key))
        {
            var resultChapters = new List<object>();
            decimal totalP = 0m, totalQ = 0m, totalR = 0m, totalL = 0m, totalY = 0m;
            foreach (var chapter in group.OrderBy(x => x.order))
            {
                var beforeItems = estimateItems.Where(x => x.NoeFBId == chapter.NoeFB &&
                    x.Shomareh.StartsWith(chapter.Code)).ToList();
                var afterItems = executedItems.Where(x => x.NoeFBId == chapter.NoeFB &&
                    x.Shomareh.StartsWith(chapter.Code)).ToList();

                var chapterStars = starItems.Where(x => x.NoeFBId == chapter.NoeFB &&
                    x.Shomareh.StartsWith(chapter.Code)).ToList();

                var codes = fehrestRows
                    .Where(x => x.NoeFB == chapter.NoeFB &&
                                x.Shomareh.StartsWith(chapter.Code))
                    .Select(x => x.Shomareh)
                    .Concat(beforeItems.Select(x => x.Shomareh))
                    .Concat(afterItems.Select(x => x.Shomareh))
                    .Concat(chapterStars.Select(x => x.Shomareh))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x).ToList();

                var rows = new List<object>();
                decimal estimateChapterTotal = 0m;
                decimal h = 0, i = 0, j = 0, l = 0, n = 0;

                foreach (var code in codes)
                {
                    var before = beforeItems.FirstOrDefault(x =>
                        string.Equals(x.Shomareh, code, StringComparison.OrdinalIgnoreCase));
                    var after = afterItems.FirstOrDefault(x =>
                        string.Equals(x.Shomareh, code, StringComparison.OrdinalIgnoreCase));
                    var starItem = chapterStars.FirstOrDefault(x =>
                        string.Equals(x.Shomareh, code, StringComparison.OrdinalIgnoreCase));

                    var starRiz = starItem != null && starRizByItem.TryGetValue(starItem.ID, out var starRows)
                        ? starRows : null;
                    var starQuantity = starRiz?.Sum(x => x.MeghdarJoz ?? 0m) ?? 0m;

                    var a = before?.SumRizMetre ?? 0m;
                    var b = after?.SumRizMetre ?? starQuantity;
                    var c = Math.Max(b - a, 0m);
                    var d = Math.Max(a - b, 0m);
                    var fehrestKey = ((int)chapter.NoeFB, code);
                    fehrestLookup.TryGetValue(fehrestKey, out var baseRow);
                    var baseUnitPrice = decimal.TryParse(baseRow?.BahayeVahed, out var parsedBasePrice)
                        ? parsedBasePrice : 0m;
                    var e = starItem != null
                        ? starItem.BahayeVahed * (starItem.ItemZaribStar ?? 1m)
                        : before != null ? GetUnitPrice((dynamic)before)
                        : after != null ? GetUnitPrice((dynamic)after) : baseUnitPrice;
                    var f = c * e;
                    var g = d * e;
                    var star = starItem != null ||
                        (before == null && after != null) ||
                        (before?.BahayeVahedNew ?? after?.BahayeVahedNew ?? 0) > 0;

                    var unit = baseRow?.Vahed ?? "";
                    var description = (after?.BahayeVahedSharh ?? before?.BahayeVahedSharh);
                    if (string.IsNullOrWhiteSpace(description)) description = baseRow?.Sharh ?? "";

                    estimateChapterTotal += a * e;
                    i += b * e;
                    if (star) j += b * e;
                    l += f;
                    n += g;

                    if (onlyCalculatedItems && b == 0m) continue;

                    var rizMetreRows = new List<object>();

                    if (starItem != null)
                    {
                        if (starRiz != null)
                            rizMetreRows.AddRange(starRiz.Select(rm => new
                            {
                                Id = rm.ID,
                                Shomareh = rm.ShomarehNew ?? rm.Shomareh.ToString(),
                                rm.Sharh, rm.Tedad, rm.Tool, rm.Arz, rm.Ertefa, rm.Vazn,
                                rm.MeghdarJoz, rm.Des, rm.TajmieItem
                            }));
                    }
                    else if (after != null && rizMetreByFb.TryGetValue(after.ID, out var executedRizMetres))
                    {
                        rizMetreRows.AddRange(executedRizMetres.Select(rm => new
                        {
                            Id = rm.Id,
                            rm.Shomareh,
                            rm.Sharh,
                            rm.TajmieItem,
                            rm.Tedad,
                            rm.Tool,
                            rm.Arz,
                            rm.Ertefa,
                            rm.Vazn,
                            rm.MeghdarJoz,
                            rm.Des
                        }));
                    }

                    rows.Add(new
                    {
                        Number = code,
                        Description = starItem?.Sharh ?? description,
                        Unit = starItem != null && starVaheds.TryGetValue(starItem.VahedId, out var starUnit) ? starUnit : unit,
                        A = a, B = b, C = c, D = d, E = e, F = f, G = g,
                        IsStar = star,
                        FbId = after?.ID,
                        IsUserStar = starItem != null,
                        StarId = starItem?.ID,
                        StarUnitPrice = starItem?.BahayeVahed ?? 0m,
                        StarCoefficient = starItem?.ItemZaribStar ?? 1m,
                        StarVahedId = starItem?.VahedId ?? 0,
                        StarRizMetre = starItem != null,
                        RizMetre = rizMetreRows
                    });
                }

                if (onlyExecutedChapters && i == 0m) continue;
                if (onlyCalculatedItems && rows.Count == 0) continue;
                h = proposalByChapter.TryGetValue(((int)chapter.NoeFB, chapter.Code), out var proposedAmount)
                    ? proposedAmount
                    : 0m;
                totalP += h;
                totalQ += i;
                totalR += j;
                totalL += l;
                totalY += n;
                decimal Percent(decimal amount) => h == 0m ? 0m : amount / h * 100m;

                resultChapters.Add(new
                {
                    chapter.Code,
                    chapter.Name,
                    H = h,
                    I = i,
                    J = j,
                    K = Percent(j),
                    L = l,
                    M = Percent(l),
                    N = n,
                    O = Percent(n),
                    Items = rows
                });
            }

            if (resultChapters.Count == 0) continue;
            resultFehrests.Add(new
            {
                NoeFB = group.Key,
                Name = fehrestNames.TryGetValue(group.Key, out var name) ? name : $"فهرست بها ({group.Key})",
                P = totalP,
                Q = totalQ,
                R = totalR,
                S = totalP == 0m ? 0m : totalR / totalP * 100m,
                W = totalL + totalR,
                X = totalP == 0m ? 0m : (totalL + totalR) / totalP * 100m,
                Y = totalY,
                Z = totalP == 0m ? 0m : totalY / totalP * 100m,
                Chapters = resultChapters
            });
        }

        // عملیات افزودن/ویرایش/حذف فقط هنگام انتخاب سند افزایش/کاهش مجاز است؛ صورت‌وضعیت صرفاً مبنای نمایش اطلاعات است.
        var canEdit = document.Type == NoeBarAvord.AfzayeshKahesh &&
            !await ContractorBarAvordEditGuard.IsReadOnlyAsync(_context, User, document.ID);

        return Json(new
        {
            success = true,
            canEdit,
            sooratName = document.Name,
            contractName = contract.Name,
            fehrests = resultFehrests
        });
    }
}
