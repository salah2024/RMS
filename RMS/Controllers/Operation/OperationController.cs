using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using RMS.Controllers.Operation.Dto;
using RMS.Controllers.Operation.Common;
using RMS.Models.Common;
using RMS.Models.Dto.ItemsFieldsDto;
using RMS.Models.Entity;
using System.Numerics;
using System.Security.Claims;
using static RMS.Models.Common.EnumForEntity;
using static Stimulsoft.Report.StiRecentConnections;

namespace RMS.Controllers.Operation;


public class OperationController(ApplicationDbContext context) : Controller
{
    private readonly ApplicationDbContext _context = context;

    public IActionResult Index()
    {
        return View();
    }
    public ActionResult ShowTree()
    {
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return PartialView("_ViewShowTreeForm");

        return View();
    }

    [HttpGet]
    public async Task<JsonResult> GetContractorAssistantTabs(Guid contractId)
    {
        string? currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(currentUserId, out Guid userId))
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        bool isContractor = await (
            from userRole in _context.UserRoles
            join role in _context.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == currentUserId &&
                  (role.NormalizedName == "PEYMANKAR" ||
                   role.Name == "peymankar" ||
                   role.Name == "پیمانکار")
            select userRole.UserId
        ).AnyAsync();

        var currentEntity = await _context.BaravordUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == contractId && x.IsDeleted != true);

        if (currentEntity == null)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        // رکورد فعال ممکن است خود قرارداد، صورت‌وضعیت اصلی پیمانکار یا کپی متعلق به ناظر باشد.
        var chain = new List<clsBaravordUser> { currentEntity };
        clsBaravordUser cursor = currentEntity;
        while (cursor.ParentId.HasValue && chain.Count < 6)
        {
            var parent = await _context.BaravordUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ID == cursor.ParentId.Value && x.IsDeleted != true);
            if (parent == null) break;
            chain.Add(parent);
            cursor = parent;
            if (parent.Type == NoeBarAvord.BarAvord) break;
        }

        clsBaravordUser? estimate = chain.FirstOrDefault(x => x.Type == NoeBarAvord.BarAvord);
        clsBaravordUser? contract = chain.FirstOrDefault(x => x.Type == NoeBarAvord.Gharardad);

        if (contract == null && currentEntity.Type == NoeBarAvord.BarAvord)
        {
            var proposal = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.ParentId == currentEntity.ID &&
                            x.Type == NoeBarAvord.PishnahadGhaimat &&
                            x.IsDeleted != true)
                .OrderByDescending(x => x.InsertDateTime)
                .FirstOrDefaultAsync();

            if (proposal != null)
                contract = await _context.BaravordUsers.AsNoTracking()
                    .Where(x => x.ParentId == proposal.ID &&
                                x.Type == NoeBarAvord.Gharardad &&
                                x.IsDeleted != true)
                    .OrderByDescending(x => x.InsertDateTime)
                    .FirstOrDefaultAsync();
        }
        else if (contract == null && currentEntity.Type == NoeBarAvord.PishnahadGhaimat)
        {
            contract = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.ParentId == currentEntity.ID &&
                            x.Type == NoeBarAvord.Gharardad &&
                            x.IsDeleted != true)
                .OrderByDescending(x => x.InsertDateTime)
                .FirstOrDefaultAsync();
        }

        if (contract == null)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        // برآورد اولیه را از زنجیره والدِ خود قرارداد پیدا می‌کنیم؛
        // چون درخواست ممکن است از تب یک صورت‌وضعیت یا خود قرارداد آمده باشد.
        if (estimate == null)
        {
            Guid? parentId = contract.ParentId;
            int ancestorDepth = 0;
            while (parentId.HasValue && ancestorDepth++ < 6 && estimate == null)
            {
                var ancestor = await _context.BaravordUsers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.ID == parentId.Value && x.IsDeleted != true);
                if (ancestor == null) break;

                if (ancestor.Type == NoeBarAvord.BarAvord)
                {
                    estimate = ancestor;
                    break;
                }

                parentId = ancestor.ParentId;
            }
        }

        bool hasContractAccess =
            contract.UserId == userId ||
            await _context.BaravordUserAccesses.AnyAsync(x =>
                x.BaravordUserId == contract.ID &&
                x.UserId == currentUserId &&
                x.IsDeleted != true);

        // گیرنده فقط با داشتن نسخه اختصاصیِ متعلق به خودش و گردش فعالِ در انتظار اقدام
        // شناسایی می‌شود؛ صرف مالکیت یک کپی قدیمی برای ورود به حالت ارجاع کافی نیست.
        bool hasObserverCopyAccess = await _context.BaravordUsers.AnyAsync(copy =>
            copy.ParentId == contract.ID &&
            copy.Type == NoeBarAvord.SooratVaziat &&
            copy.UserId == userId &&
            copy.UserId != contract.UserId &&
            copy.IsDeleted != true &&
            _context.WorkflowAssignments.Any(a =>
                a.WorkflowInstance.EntityId == copy.ID &&
                a.WorkflowInstance.EntityType == nameof(clsBaravordUser) &&
                a.WorkflowInstance.Status == WorkflowInstanceStatus.Running &&
                a.WorkflowInstance.Workflow.proccesType == ProccesType.SooratVaziat &&
                a.UserId == currentUserId &&
                !a.IsCompleted));

        bool hasCurrentWorkflowAccess = currentEntity.Type == NoeBarAvord.SooratVaziat &&
            currentEntity.UserId == userId &&
            currentEntity.UserId != contract.UserId &&
            await _context.WorkflowAssignments.AnyAsync(a =>
                a.WorkflowInstance.EntityId == currentEntity.ID &&
                a.WorkflowInstance.EntityType == nameof(clsBaravordUser) &&
                a.WorkflowInstance.Status == WorkflowInstanceStatus.Running &&
                a.WorkflowInstance.Workflow.proccesType == ProccesType.SooratVaziat &&
                a.UserId == currentUserId &&
                !a.IsCompleted);

        bool isOwnerOfCurrentObserverCopy =
            currentEntity.Type == NoeBarAvord.SooratVaziat &&
            currentEntity.ParentId == contract.ID &&
            currentEntity.UserId == userId &&
            currentEntity.UserId != contract.UserId &&
            hasCurrentWorkflowAccess;

        // نقش پیمانکار همراه با مالکیت قرارداد، مسیر پیمانکار را تعیین می‌کند.
        // وجود کپی ارجاعی یا Assignment نباید مسیر مالک قرارداد را تغییر دهد.
        // تشخیص گیرنده ارجاع بر اساس نسخه اختصاصی اوست، نه نقش سیستمی؛
        // گیرنده ممکن است هر نقشی داشته باشد و نباید به‌اشتباه وارد مسیر پیمانکار شود.
        bool isContractorForCurrentContract =
            isContractor &&
            contract.UserId == userId &&
            !isOwnerOfCurrentObserverCopy &&
            !hasObserverCopyAccess;

        bool canAccess = hasContractAccess ||
                         hasObserverCopyAccess ||
                         hasCurrentWorkflowAccess ||
                         isOwnerOfCurrentObserverCopy ||
                         (estimate != null && estimate.UserId == userId);

        if (!canAccess)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        var tabs = new List<object>();
        Guid activeId = currentEntity.ID;

        if (isContractorForCurrentContract)
        {
            // تب برآورد اولیه فقط برای پیمانکار نمایش داده می‌شود؛
            // کاربری که برای این قرارداد نسخه ناظر دارد، باید تب‌های صورت‌وضعیت را ببیند.
            // نسخه پیمانکار همیشه شامل برآورد اولیه واقعی و تمام صورت‌وضعیت‌های
            // اصلی متعلق به پیمانکار قرارداد است؛ هرگز قرارداد را به‌جای برآورد نشان نده.
            if (estimate == null)
                return new JsonResult(new { success = false, items = Array.Empty<object>() });

            string contractorSubtitle = await _context.Users
                .AsNoTracking()
                .Where(x => x.Id == contract.UserId.ToString())
                .Select(x => x.FullName)
                .FirstOrDefaultAsync() ?? "";

            contractorSubtitle = string.IsNullOrWhiteSpace(contractorSubtitle)
                ? "پیمانکار"
                : $"{contractorSubtitle} (پیمانکار)";

            var initialEstimateTab = estimate;
            bool estimateReadOnly = await ContractorBarAvordEditGuard.IsReadOnlyAsync(
                _context, User, initialEstimateTab.ID);

            tabs.Add(new
            {
                id = initialEstimateTab.ID,
                title = initialEstimateTab.Name,
                subtitle = contractorSubtitle,
                year = initialEstimateTab.Year,
                type = initialEstimateTab.Type.ToString(),
                noeFBs = initialEstimateTab.NoeFBs,
                isEditable = !estimateReadOnly
            });

            var contractorStatements = await _context.BaravordUsers
                .AsNoTracking()
                .Where(x => x.ParentId == contract.ID &&
                            x.Type == NoeBarAvord.SooratVaziat &&
                            x.UserId == contract.UserId &&
                            x.IsDeleted != true)
                .OrderBy(x => x.Num)
                .ThenBy(x => x.InsertDateTime)
                .ToListAsync();

            foreach (var statement in contractorStatements)
            {
                bool readOnly = await ContractorBarAvordEditGuard.IsReadOnlyAsync(
                    _context, User, statement.ID);

                tabs.Add(new
                {
                    id = statement.ID,
                    title = statement.Name,
                    subtitle = contractorSubtitle,
                    year = statement.Year,
                    type = statement.Type.ToString(),
                    noeFBs = statement.NoeFBs,
                    isEditable = !readOnly
                });
            }

            // با باز شدن قرارداد، ابتدا برآورد اولیه انتخاب شود؛
            // با باز شدن یک صورت‌وضعیت، همان صورت‌وضعیت انتخاب‌شده باقی بماند.
            activeId = currentEntity.Type == NoeBarAvord.SooratVaziat &&
                       contractorStatements.Any(x => x.ID == currentEntity.ID)
                ? currentEntity.ID
                : initialEstimateTab.ID;
        }
        else
        {
            // مالکیت کپی اختصاصی، ارتباط کاربر با صورت‌وضعیت را مشخص می‌کند؛
            // نمایش تب نباید به وضعیت جاری Assignment وابسته باشد.
            var myCopies = await _context.BaravordUsers
                .AsNoTracking()
                .Where(x => x.ParentId == contract.ID &&
                            x.Type == NoeBarAvord.SooratVaziat &&
                            x.UserId == userId &&
                            x.UserId != contract.UserId &&
                            x.IsDeleted != true &&
                            (currentEntity.Type != NoeBarAvord.SooratVaziat ||
                             x.Num == currentEntity.Num))
                .OrderBy(x => x.Num)
                .ThenBy(x => x.InsertDateTime)
                .ToListAsync();

            if (myCopies.Count == 0)
                return new JsonResult(new { success = false, items = Array.Empty<object>() });

            // هر گروه شامل نسخه اصلی پیمانکار و نسخه‌های مستقل ناظران همان شماره است.
            // نام صاحب هر نسخه به‌صورت زیرعنوان نمایش داده می‌شود.
            foreach (var myCopy in myCopies.GroupBy(x => x.Num).Select(g => g.First()))
            {
                var statementVersions = await _context.BaravordUsers
                    .AsNoTracking()
                    .Where(x => x.ParentId == contract.ID &&
                                x.Type == NoeBarAvord.SooratVaziat &&
                                x.Num == myCopy.Num &&
                                x.IsDeleted != true &&
                                (x.UserId == contract.UserId || x.UserId == userId))
                    .OrderBy(x => x.UserId == contract.UserId ? 0 : 1)
                    .ThenBy(x => x.InsertDateTime)
                    .ThenBy(x => x.UserId)
                    .ToListAsync();

                var versionUserIds = statementVersions
                    .Select(x => x.UserId.ToString())
                    .Distinct()
                    .ToList();

                var versionUserNames = await _context.Users
                    .AsNoTracking()
                    .Where(x => versionUserIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, x => x.FullName);

                var versionUserRoles = await (
                    from userRole in _context.UserRoles
                    join role in _context.Roles on userRole.RoleId equals role.Id
                    where versionUserIds.Contains(userRole.UserId)
                    select new
                    {
                        userRole.UserId,
                        RoleName = role.Name,
                        NormalizedRoleName = role.NormalizedName
                    })
                    .AsNoTracking()
                    .ToListAsync();

                var versionUserRoleNames = versionUserRoles
                    .GroupBy(x => x.UserId)
                    .ToDictionary(
                        g => g.Key,
                        g =>
                        {
                            var role = g.First();
                            var normalizedRole = (role.NormalizedRoleName ?? role.RoleName ?? "")
                                .Trim()
                                .ToUpperInvariant();

                            return normalizedRole switch
                            {
                                "PEYMANKAR" or "پیمانکار" => "پیمانکار",
                                "NAZER" or "ناظر" => "ناظر",
                                "KARFARMA" or "کارفرما" => "کارفرما",
                                "MOSHAVER" or "مشاور" => "مشاور",
                                "KARSHENASM" or "کارشناس میراث" => "کارشناس میراث",
                                _ => role.RoleName ?? ""
                            };
                        });

                foreach (var version in statementVersions)
                {
                    string versionUserId = version.UserId.ToString();
                    string subtitle = versionUserNames.TryGetValue(
                        versionUserId, out var fullName)
                            ? fullName
                            : "";

                    if (versionUserRoleNames.TryGetValue(versionUserId, out var roleName) &&
                        !string.IsNullOrWhiteSpace(roleName))
                    {
                        subtitle = string.IsNullOrWhiteSpace(subtitle)
                            ? $"({roleName})"
                            : $"{subtitle} ({roleName})";
                    }

                    tabs.Add(new
                    {
                        id = version.ID,
                        title = version.Name,
                        subtitle,
                        year = version.Year,
                        type = version.Type.ToString(),
                        noeFBs = version.NoeFBs,
                        isEditable = version.ID == myCopy.ID
                    });
                }
            }

            // اگر ناظر یک صورت‌وضعیت مشخص را از داشبورد باز کرده باشد،
            // کپی اختصاصی خودش از همان شماره فعال شود؛ نه اولین صورت‌وضعیت قرارداد.
            // اگر خود کپی ناظر باز شده باشد، همان نسخه فعال می‌ماند.
            if (isOwnerOfCurrentObserverCopy)
            {
                activeId = currentEntity.ID;
            }
            else if (currentEntity.Type == NoeBarAvord.SooratVaziat)
            {
                activeId = myCopies.FirstOrDefault(x => x.Num == currentEntity.Num)?.ID
                    ?? myCopies[0].ID;
            }
            else
            {
                // با باز شدن خود قرارداد، اولین صورت‌وضعیت اختصاصی ناظر انتخاب شود.
                activeId = myCopies[0].ID;
            }
        }

        if (tabs.Count == 0)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        return new JsonResult(new
        {
            success = true,
            activeId,
            items = tabs
        });
    }

    public JsonResult GetTree([FromBody] GetTreeInputDto request)
    {
        clsBaravordUser? baravordUser = _context.BaravordUsers.FirstOrDefault(x => x.ID == request.BarAvordUserId);
        if (baravordUser == null)
        {
            return new JsonResult("NOK");
        }
        else
        {

            List<AllOperationDto> operation1 = new List<AllOperationDto>();

            ////////////////////////////////////////////////////////
            ////ابتدا ضرایب با نوع فهرست بها برابر با نال اد میشود
            ////////////////////////////////////////////////////////

            List<AllOperationDto> operationNull = _context.Operations
                    .Where(x => x.Year == request.Year && x.NoeFB == null &&
                        (request.ParentId == null || request.ParentId == 0
                            ? (x.ParentId == null || x.ParentId == 0)
                            : x.ParentId == request.ParentId))
                    .Select(x => new AllOperationDto
                    {
                        ID = x.Id,
                        order = x.Order,
                        ParentId = x.ParentId,
                        Year = x.Year,
                        OperationName = x.OperationName ?? "",
                        LatinName = x.LatinName ?? "",
                        FunctionCall = x.FunctionCall ?? "",
                        Sharh = "",
                        ItemsFBShomareh = "",
                        CheckData = null,
                        HasEnteringValue = null,
                        MaxValue = null,
                        MinValue = null,
                        Description = null,
                        NoeFB = null,
                        CheckNecessary = null
                    }).ToList();


            operation1.AddRange(operationNull);


            ///////////////
            /////////////
            /////////////


            string[] NoeFBs = baravordUser.NoeFBs.Split(',');

            //NoeFehrestBaha NoeFBId = request.NoeFBId;

            foreach (var item in NoeFBs)
            {
                int NoeItem = int.Parse(item);
                var ShomarehItems = (from op_Item in _context.Operation_ItemsFBs
                                     join FB in _context.FehrestBahas
                                     on op_Item.ItemsFBShomareh.Substring(0, 6) equals FB.Shomareh.Trim()
                                     select new
                                     {
                                         ItemsFBShomareh = op_Item.ItemsFBShomareh,
                                         ItemsFBShomarehMain = op_Item.ItemsFBShomareh,
                                         OperationId = op_Item.OperationId,
                                         Sharh = FB.Sharh,
                                         Year = FB.Sal,
                                         NoeFB = FB.NoeFB,
                                         Vahed = FB.Vahed,
                                         BahayeVahed = FB.BahayeVahed,
                                     }).Where(x => x.Year == request.Year && x.NoeFB == (NoeFehrestBaha)NoeItem);

                var baseRows = (
                    from op in _context.Operations
                    where op.Year == request.Year && op.NoeFB == (NoeFehrestBaha)NoeItem
                          && (request.ParentId == null || request.ParentId == 0
                              ? (op.ParentId == null || op.ParentId == 0)
                              : op.ParentId == request.ParentId)
                    join od in _context.OperationDetails
                        on op.Id equals od.OperationId into odGroup
                    from od in odGroup.DefaultIfEmpty()
                    select new { op, od }
                ).ToList();

                var siLookup = ShomarehItems.ToLookup(s => s.OperationId);

                List<AllOperationDto> operation = baseRows
                    .SelectMany(x => siLookup[x.op.Id].DefaultIfEmpty(),
                        (x, si) => new AllOperationDto
                        {
                            ID = x.op.Id,
                            order = x.op.Order,
                            ParentId = x.op.ParentId,
                            Year = x.op.Year,
                            OperationName = x.op.OperationName ?? "",
                            LatinName = x.op.LatinName ?? "",
                            FunctionCall = x.op.FunctionCall ?? "",
                            Sharh = si?.Sharh ?? "",
                            ItemsFBShomareh = si?.ItemsFBShomareh ?? "",
                            ItemsFBShomarehMain = si?.ItemsFBShomarehMain ?? "",
                            CheckData = x.od?.CheckData,
                            HasEnteringValue = x.od?.HasEnteringValue,
                            MaxValue = x.od?.MaxValue,
                            MinValue = x.od?.MinValue,
                            Description = x.od?.Description,
                            NoeFB = x.op.NoeFB,
                            CheckNecessary = null,
                            SumVazn = null,
                        })
                    .OrderBy(x => x.order)
                    .ThenBy(x => x.ID)
                    .ToList();

                operation1.AddRange(operation);
            }

            List<AllOperationDto> NewOperation = new List<AllOperationDto>();

            // کلیدهای موردنیاز را یک‌بار از ردیف‌های همین سطح استخراج می‌کنیم.
            var checkedItems = operation1
                .Where(x => x.CheckData == true && x.NoeFB.HasValue && !string.IsNullOrWhiteSpace(x.ItemsFBShomareh))
                .Select(x => new
                {
                    NoeFB = x.NoeFB.Value,
                    Shomareh = x.ItemsFBShomareh.Trim(),
                    Shomareh6 = x.ItemsFBShomareh.Trim().Length >= 6
                        ? x.ItemsFBShomareh.Trim().Substring(0, 6)
                        : x.ItemsFBShomareh.Trim()
                })
                .Distinct()
                .ToList();

            var noeFBIds = checkedItems.Select(x => x.NoeFB).Distinct().ToList();
            var hamlNumbers = checkedItems.Select(x => x.Shomareh).Distinct().ToList();
            var fieldNumbers = checkedItems.Select(x => x.Shomareh6).Distinct().ToList();

            // به‌جای اجرای یک کوئری برای هر ردیف، اطلاعات حمل را گروهی می‌خوانیم.
            var hamlLookup = _context.BarAvordHamls
                .AsNoTracking()
                .Where(x => x.BarAvordId == request.BarAvordUserId
                    && noeFBIds.Contains(x.NoeFBId)
                    && hamlNumbers.Contains(x.FBShomarehHaml))
                .ToList()
                .GroupBy(x => (x.NoeFBId, Shomareh: x.FBShomarehHaml))
                // اگر برای یک آیتم حمل چند رکورد وجود داشته باشد،
                // رکورد دارای Value/ValueBase بر رکورد خالی اولویت دارد.
                .ToDictionary(g => g.Key, g => g
                    .OrderByDescending(y => y.Value.HasValue || y.ValueBase.HasValue)
                    .ThenByDescending(y => y.InsertDateTime)
                    .First());

            // ریزمتره‌های تمام آیتم‌های این سطح در یک درخواست دریافت می‌شوند.
            //var rizMetreLookup = _context.RizMetreUserses
            //    .AsNoTracking()
            //    .Include(x => x.FB)
            //    .Where(x => x.FB.BarAvordId == request.BarAvordUserId
            //        && noeFBIds.Contains(x.FB.NoeFBId)
            //        && hamlNumbers.Contains(x.FB.Shomareh))
            //    .ToList()
            //    .GroupBy(x => (x.FB.NoeFBId, Shomareh: x.FB.Shomareh))
            //    .ToDictionary(g => g.Key, g =>
            //    {
            //        decimal? sum = 0;
            //        long count = 0;
            //        foreach (var rm in g)
            //        {
            //            sum += (rm.Tool ?? 1) * (rm.Arz ?? 1) * (rm.Ertefa ?? 1) * (rm.Vazn ?? 1);
            //            count++;
            //        }
            //        return (Count: count,
            //                Sum: Math.Round(sum, 3, MidpointRounding.AwayFromZero));
            //    });


            var rizMetreLookup = _context.RizMetreUserses
    .AsNoTracking()
    .Include(x => x.FB)
    .Where(x => x.FB.BarAvordId == request.BarAvordUserId
        && noeFBIds.Contains(x.FB.NoeFBId)
        && hamlNumbers.Contains(x.FB.Shomareh))
    .ToList()
    .GroupBy(x => (x.FB.NoeFBId, Shomareh: x.FB.Shomareh))
    .ToDictionary(g => g.Key, g =>
    {
        decimal sum = 0m;
        long count = 0;

        foreach (var rm in g)
        {
            sum += (rm.Tool ?? 1m)
                 * (rm.Arz ?? 1m)
                 * (rm.Ertefa ?? 1m)
                 * (rm.Vazn ?? 1m);

            count++;
        }

        return (
            Count: count,
            Sum: Math.Round(sum, 3, MidpointRounding.AwayFromZero)
        );
    });

            // محدودیت حمل نیز به‌صورت گروهی خوانده می‌شود.
            var necessaryLimitNoeFBs = _context.BarAvordHamlNecessaryLimits
                .AsNoTracking()
                .Where(x => x.BarAvordId == request.BarAvordUserId && noeFBIds.Contains(x.NoeFBId))
                .Select(x => x.NoeFBId)
                .Distinct()
                .ToHashSet();

            // فیلدهای وزن به دیکشنری تبدیل می‌شوند تا جستجوی تکراری در حلقه حذف شود.
            var itemsFieldsLookup = _context.ItemsFieldses
                .AsNoTracking()
                .Where(x => fieldNumbers.Contains(x.ItemShomareh))
                .ToList()
                .GroupBy(x => (x.ItemShomareh, x.NoeFB, x.FieldType))
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var item in operation1)
            {
                if (item.LatinName != null && item.LatinName.Trim().ToLower() == "sharh")
                {
                    item.CheckNecessary = item.NoeFB.HasValue
                        && necessaryLimitNoeFBs.Contains(item.NoeFB.Value);
                }

                if (item.CheckData == true)
                {
                    string fullShomareh = (item.ItemsFBShomareh ?? "").Trim();
                    string shomareh6 = fullShomareh.Length >= 6
                        ? fullShomareh.Substring(0, 6)
                        : fullShomareh;

                    if (item.NoeFB.HasValue
                        && hamlLookup.TryGetValue((item.NoeFB.Value, fullShomareh), out var barAvordHaml))
                    {
                        item.OperationDefaultValue = barAvordHaml.ValueBase ?? 0;
                        item.Value = barAvordHaml.Value ?? 0;
                    }

                    if (item.NoeFB.HasValue
                        && itemsFieldsLookup.TryGetValue((shomareh6, item.NoeFB.Value, ItemFieldType.Vazn), out var currentItemsField))
                    {
                        item.Vahed = currentItemsField.Vahed;
                    }

                    if (item.NoeFB.HasValue
                        && rizMetreLookup.TryGetValue((item.NoeFB.Value, fullShomareh), out var rizMetreInfo)
                        && rizMetreInfo.Count != 0)
                    {
                        item.SumVazn = rizMetreInfo.Sum;
                        NewOperation.Add(item);
                    }

                    item.ItemsFBShomareh = fullShomareh == "" ? "" : shomareh6;
                }
                else if (!item.CheckData.HasValue)
                {
                    NewOperation.Add(item);
                }
            }

            var currentNodeIds = NewOperation
                .Where(x => string.IsNullOrWhiteSpace(x.ItemsFBShomareh))
                .Select(x => x.ID)
                .Distinct()
                .ToList();

            var parentIdsWithChildren = currentNodeIds.Count == 0
                ? new HashSet<long>()
                : _context.Operations
                    .AsNoTracking()
                    .Where(x => x.Year == request.Year
                        && x.ParentId.HasValue
                        && currentNodeIds.Contains(x.ParentId.Value))
                    .Select(x => x.ParentId.Value)
                    .Distinct()
                    .ToHashSet();

            foreach (var node in NewOperation)
                node.HasChildren = parentIdsWithChildren.Contains(node.ID);

            var Result = new
            {
                NewOperation,
                BaravordType = baravordUser.Type
            };

            return new JsonResult(Result);
        }
    }


    public JsonResult GetTreeForOneOperation([FromBody] GetTreeInputForOneDto request)
    {
        NoeFehrestBaha NoeFBId = request.NoeFBId;

        clsOperation? Operation = _context.Operations.FirstOrDefault(x => x.LatinName == request.OpName);
        if (Operation != null)
        {

            var ShomarehItems = (from op_Item in _context.Operation_ItemsFBs
                                 join FB in _context.FehrestBahas
                                 on op_Item.ItemsFBShomareh equals FB.Shomareh
                                 select new
                                 {
                                     ItemsFBShomareh = op_Item.ItemsFBShomareh,
                                     OperationId = op_Item.OperationId,
                                     Sharh = FB.Sharh,
                                     Year = FB.Sal,
                                     NoeFB = FB.NoeFB,
                                     Vahed = FB.Vahed,
                                     BahayeVahed = FB.BahayeVahed,
                                 }).Where(x => x.Year == request.Year && x.NoeFB == NoeFBId);
            // پیدا کردن parentId
            var parentId = _context.Operations
                .Where(x => x.Year == request.Year && x.LatinName == "transport")
                .Select(x => (int?)x.Id)      // ← خروجی nullable تا اگر نبود، null بدهد
                .FirstOrDefault();

            var shItemsQ = ShomarehItems.AsQueryable();

            //var operation = (from op in _context.Operations
            //                 join OpeartionDetail in _context.OperationDetails
            //                 on op.Id equals OpeartionDetail.OperationId
            //                 join sh in shItemsQ
            //                     on op.Id equals sh.OperationId into joinTable
            //                 from jT in joinTable.DefaultIfEmpty()
            //                 where op.Year == request.Year
            //                       && op.ParentId == parentId   // ← فقط فرزندان، خود والد نمی‌آید
            //                 select new AllOperationDto
            //                 {
            //                     ID = op.Id,
            //                     order = op.Order,
            //                     ParentId = op.ParentId,                // اگر DTO nullable است
            //                     OperationName = op.OperationName,
            //                     FunctionCall = op.FunctionCall == null ? "" : op.FunctionCall,
            //                     Sharh = jT.Sharh,
            //                     ItemsFBShomareh = jT.ItemsFBShomareh == null ? "" : jT.ItemsFBShomareh,
            //                     Year = op.Year,
            //                     CheckData = OpeartionDetail.CheckData,
            //                     HasEnteringValue = OpeartionDetail.HasEnteringValue
            //                 })
            //                 .OrderBy(x => x.order)
            //                 .ThenBy(x => x.ID)
            //                 .ToList();


            var baseRows = (
           from op in _context.Operations
           where op.Year == request.Year
           join od in _context.OperationDetails
               on op.Id equals od.OperationId into odGroup
           from od in odGroup.DefaultIfEmpty()
           select new { op, od }
            ).ToList();

            // 2) لاکاپ کمکی از ShomarehItems در حافظه
            var siLookup = ShomarehItems.ToLookup(s => s.OperationId);

            // 3) جوین سمت کلاینت + نگاشت به DTO
            var operation = baseRows
                .SelectMany(x => siLookup[x.op.Id].DefaultIfEmpty(),
                    (x, si) => new AllOperationDto
                    {
                        ID = x.op.Id,
                        order = x.op.Order,                       // در DTO nullable باشد اگر در DB nullable است
                        ParentId = x.op.ParentId,                 // ترجیحاً nullable
                        Year = x.op.Year,
                        OperationName = x.op.OperationName ?? "",
                        LatinName = x.op.LatinName ?? "",
                        FunctionCall = x.op.FunctionCall ?? "",
                        Sharh = si?.Sharh ?? "",
                        ItemsFBShomareh = si?.ItemsFBShomareh ?? "",
                        CheckData = x.od?.CheckData,
                        HasEnteringValue = x.od?.HasEnteringValue,
                        MaxValue = x.od?.MaxValue,
                        MinValue = x.od?.MinValue,
                        Description = x.od?.Description,
                        CheckNecessary = null
                    })
                .OrderBy(x => x.order)
                .ThenBy(x => x.ID)
                .ToList();

            List<AllOperationDto> NewOperation = new List<AllOperationDto>();

            foreach (var item in operation)
            {
                if (item.CheckData != null)
                {
                    if (item.CheckData.Value)
                    {
                        clsBarAvordHaml? barAvordHaml = _context.BarAvordHamls
                            .Where(x => x.BarAvordId == request.BarAvordUserId
                                && x.NoeFBId == NoeFBId
                                && x.FBShomarehHaml == item.ItemsFBShomareh.Trim())
                            .OrderByDescending(x => x.Value.HasValue || x.ValueBase.HasValue)
                            .ThenByDescending(x => x.InsertDateTime)
                            .FirstOrDefault();

                        if (barAvordHaml != null)
                        {
                            item.OperationDefaultValue = barAvordHaml.Value;
                        }

                        long RMCount = _context.RizMetreUserses.Include(x => x.FB).Where(x => x.FB.BarAvordId == request.BarAvordUserId && x.FB.Shomareh == item.ItemsFBShomareh).Count();
                        if (RMCount != 0)
                        {
                            NewOperation.Add(item);
                        }

                        item.ItemsFBShomareh = item.ItemsFBShomareh.Trim() == "" ? "" : item.ItemsFBShomareh.Substring(0, 6);
                    }
                }
                else
                    NewOperation.Add(item);
            }

            var result = new
            {
                AllOperation = NewOperation,
                OperationId = Operation.Id
            };
            return new JsonResult(result);
        }
        else
            return null;

    }

    public ActionResult ChangeBarAvordHamlNecessaryLimit([FromBody] ChangeBarAvordHamlNecessaryLimitDto request)
    {
        //try
        //{
        //List<BHForChangeBarAvordHamlNL> 

        List<clsBarAvordHaml> lstBarAvordHaml = _context.BarAvordHamls.Where(x => x.BarAvordId == request.BarAvordId && x.NoeFBId == request.NoeFBId).ToList();

        //    .Select(x => new clsBarAvordHaml
        //{
        //    ID = x.ID,
        //    BarAvordId = x.BarAvordId,
        //    FBShomareh = x.FBShomareh,
        //    FBShomarehHaml = x.FBShomarehHaml,
        //    NoeFBId = x.NoeFBId,
        //    Value = x.Value,
        //    ValueBase = x.ValueBase,
        //}).ToList();

        List<string> lstBarAvordHamlShomarehHamls = lstBarAvordHaml.Select(x => x.FBShomarehHaml.Substring(0, 6)).ToList();
        List<Guid> lstBarAvordHamlIds = lstBarAvordHaml.Select(x => x.ID).ToList();
        List<clsOperation_ItemsFB> lstOperation_ItemsFB = _context.Operation_ItemsFBs.Where(x => lstBarAvordHamlShomarehHamls.Contains(x.ItemsFBShomareh.Substring(0, 6))).ToList();
        List<long> lstOperationDetailIds = lstOperation_ItemsFB.Select(x => x.OperationId).ToList();
        List<clsOperationDetail> lstOperationDetails = _context.OperationDetails.Where(x => lstOperationDetailIds.Contains(x.OperationId)).ToList();
        List<clsBarAvordHamlRizMetre> lstBarAvordHamlRizMetre = _context.BarAvordHamlRizMetres.Where(x => lstBarAvordHamlIds.Contains(x.BarAvordHamlId)).ToList();

        NoeFehrestBaha NoeFBId = request.NoeFBId;

        bool Checked = request.blnChecked;
        Guid BarAvordId = request.BarAvordId;
        if (Checked)
        {
            _context.BarAvordHamlNecessaryLimits.Add(new clsBarAvordHamlNecessaryLimit
            {
                BarAvordId = BarAvordId,
                NoeFBId = NoeFBId
            });

            //در این صورت بایستی کیلومتراژ ها بدون محدودیت باشند
            foreach (var item in lstBarAvordHaml)
            {
                clsOperation_ItemsFB? operation_ItemsFB = lstOperation_ItemsFB.FirstOrDefault(x => x.ItemsFBShomareh == item.FBShomarehHaml);
                if (operation_ItemsFB != null)
                {

                    clsOperationDetail? operationDetail = _context.OperationDetails.FirstOrDefault(x => x.OperationId == operation_ItemsFB.OperationId);
                    if (operationDetail != null)
                    {
                        decimal? dValue = item.ValueBase;
                        decimal? dFinaValue = 0;

                        if (dValue < operationDetail.MinValue)
                            dValue = operationDetail.MinValue;

                        dFinaValue = dValue - (operationDetail.MinValue == null ? 0 : operationDetail.MinValue.Value);

                        item.Value = dFinaValue;
                        item.ValueBase = item.ValueBase;

                        List<clsBarAvordHamlRizMetre> BarAvordHamlRizMetres = lstBarAvordHamlRizMetre.Where(x => x.BarAvordHamlId == item.ID).ToList();

                        foreach (var barAvordHamlRizMetre in BarAvordHamlRizMetres)
                        {
                            List<clsRizMetreUsers> lstRizMetreUsers = _context.RizMetreUserses.Where(x => x.ID == barAvordHamlRizMetre.RizMetreId).ToList();
                            foreach (var RizMetreUser in lstRizMetreUsers)
                            {
                                _context.Entry(RizMetreUser).CurrentValues.SetValues(new
                                {
                                    Tedad = dFinaValue,
                                    MeghdarJoz = dFinaValue * RizMetreUser.Vazn
                                });
                            }
                        }
                    }
                }
            }
        }
        else
        {
            clsBarAvordHamlNecessaryLimit? barAvordHamlNecessaryLimit = _context.BarAvordHamlNecessaryLimits.FirstOrDefault(x => x.BarAvordId == BarAvordId && x.NoeFBId == NoeFBId);
            if (barAvordHamlNecessaryLimit != null)
            {

                //در این حالت بایستی کیلومتراژ ها دارای محدودیت باشند
                _context.BarAvordHamlNecessaryLimits.Remove(barAvordHamlNecessaryLimit);

                foreach (var item in lstBarAvordHaml)
                {
                    clsOperation_ItemsFB? operation_ItemsFB = lstOperation_ItemsFB.FirstOrDefault(x => x.ItemsFBShomareh == item.FBShomarehHaml);
                    if (operation_ItemsFB != null)
                    {
                        clsOperationDetail? operationDetail = _context.OperationDetails.FirstOrDefault(x => x.OperationId == operation_ItemsFB.OperationId);
                        if (operationDetail != null)
                        {

                            decimal? dValue = item.ValueBase;
                            decimal? dFinaValue = 0;

                            if (dValue < operationDetail.MinValue)
                                dValue = operationDetail.MinValue;

                            if (dValue > operationDetail.MaxValue)
                                dValue = operationDetail.MaxValue;

                            dFinaValue = (operationDetail.MaxValue == null ? item.ValueBase : dValue) - (operationDetail.MinValue == null ? 0 : operationDetail.MinValue.Value);

                            item.Value = dFinaValue;
                            item.ValueBase = item.ValueBase;

                            List<clsBarAvordHamlRizMetre> BarAvordHamlRizMetres = lstBarAvordHamlRizMetre.Where(x => x.BarAvordHamlId == item.ID).ToList();

                            foreach (var barAvordHamlRizMetre in BarAvordHamlRizMetres)
                            {
                                List<clsRizMetreUsers> lstRizMetreUsers = _context.RizMetreUserses.Where(x => x.ID == barAvordHamlRizMetre.RizMetreId).ToList();

                                foreach (var RizMetreUser in lstRizMetreUsers)
                                {
                                    _context.Entry(RizMetreUser).CurrentValues.SetValues(new
                                    {
                                        Tedad = dFinaValue,
                                        MeghdarJoz = dFinaValue * RizMetreUser.Vazn
                                    });
                                }
                            }
                        }
                    }
                }
            }
        }
        _context.SaveChanges();
        return new JsonResult(lstBarAvordHaml);
        //}
        //catch (Exception)
        //{
        //    return new JsonResult("NOK");
        //}
    }
    public async Task<ActionResult> SaveHamlValue([FromBody] SaveHamlValueDto request)
    {
        Guid BarAvordId = request.BarAvordId;

        clsBaravordUser? baravordUser = await _context.BaravordUsers.FirstOrDefaultAsync(x => x.ID == BarAvordId);
        if (baravordUser != null)
        {
            if (baravordUser.Type != NoeBarAvord.BarAvord)
            {
                return new JsonResult("NOK");
            }
        }

        NoeFehrestBaha NoeFBId = request.NoeFBId;
        clsOperation_ItemsFB? operation_ItemsFB = await _context.Operation_ItemsFBs.FirstOrDefaultAsync(x => x.OperationId == request.OperationId);
        decimal dFinaValue = 0;
        if (operation_ItemsFB != null)
        {
            string ItemsFBShomareh = operation_ItemsFB.ItemsFBShomareh;
            List<clsBarAvordHaml> lstBarAvordHaml = await _context.BarAvordHamls.Where(x => x.BarAvordId == BarAvordId && x.NoeFBId == NoeFBId && x.FBShomarehHaml == ItemsFBShomareh).ToListAsync();
            if (lstBarAvordHaml.Count != 0)
            {
                foreach (var barAvordHaml in lstBarAvordHaml)
                {
                    decimal dValue = 0;
                    dFinaValue = 0;
                    clsOperationDetail? operationDetail = await _context.OperationDetails.FirstOrDefaultAsync(x => x.OperationId == request.OperationId);
                    if (operationDetail != null)
                    {
                        if (operationDetail.UseMinForInsert)
                        {
                            if (request.Value >= operationDetail.MinValue)
                            {
                                dFinaValue = request.Value;
                            }
                            else
                                dFinaValue = (operationDetail.MinValue == null ? 0 : operationDetail.MinValue.Value);
                        }
                        else
                        {
                            if (request.Value >= operationDetail.MinValue)
                            {
                                dValue = request.Value;
                            }
                            else
                                dValue = (operationDetail.MinValue == null ? 0 : operationDetail.MinValue.Value);

                            decimal? MaxValue = operationDetail.MaxValue;
                            if (MaxValue != null)
                            {
                                clsBarAvordHamlNecessaryLimit? barAvordHamlNecessaryLimit = await _context.BarAvordHamlNecessaryLimits.FirstOrDefaultAsync(x => x.BarAvordId == BarAvordId && x.NoeFBId == NoeFBId);
                                if (barAvordHamlNecessaryLimit == null)
                                {
                                    if (dValue > MaxValue.Value)
                                        dValue = MaxValue.Value;
                                }
                            }
                            dFinaValue = dValue - (operationDetail.MinValue == null ? 0 : operationDetail.MinValue.Value);
                        }
                    }

                    _context.Entry(barAvordHaml).CurrentValues
                        .SetValues(new
                        {
                            ValueBase = request.Value,
                            Value = dFinaValue
                        });


                    List<clsBarAvordHamlRizMetre> lstBaravordHaml = await _context.BarAvordHamlRizMetres.Where(x => x.BarAvordHamlId == barAvordHaml.ID).ToListAsync();
                    List<clsRizMetreUsers> lstRizMetre = await _context.RizMetreUserses.Where(x => lstBaravordHaml.Select(x => x.RizMetreId).Contains(x.ID)).ToListAsync();

                    foreach (var item in lstRizMetre)
                    {
                        decimal? dMeghdarJoz = (item.Tool != null ? item.Tool : 1) * (item.Arz != null ? item.Arz : 1) *
                                               (item.Ertefa != null ? item.Ertefa : 1) * (item.Vazn != null ? item.Vazn : 1) * dFinaValue;
                        _context.Entry(item).CurrentValues.SetValues(new
                        {
                            Tedad = dFinaValue,
                            MeghdarJoz = dMeghdarJoz
                        });
                    }
                }
               await _context.SaveChangesAsync();
            }
        }
        return new JsonResult("OK_" + dFinaValue);
    }


    [HttpPost]
    public ActionResult CheckOperationHasExistActiveCondition([FromBody] CheckOperationHasExistActiveConditionInputDto request)
    {
        int Year = int.Parse(request.Year);
        Guid BarAvordId = request.BarAvordId;
        long OperationId = long.Parse(request.OperationId);
        NoeFehrestBaha NoeFB = request.NoeFB;
        Guid FBId = request.FBId;

        clsOperation_ItemsFB operation_ItemsFB = _context.Operation_ItemsFBs.First(x => x.OperationId == OperationId);

        List<ItemsFieldsDto> ItemsField = (from ItemF in context.ItemsFieldses
                                           join OpItemFB in context.Operation_ItemsFBs
                                           on ItemF.ItemShomareh equals OpItemFB.ItemsFBShomareh
                                           select new ItemsFieldsDto
                                           {
                                               ItemShomareh = ItemF.ItemShomareh,
                                               NoeFB = ItemF.NoeFB,
                                               IsEnteringValue = ItemF.IsEnteringValue,
                                               Vahed = ItemF.Vahed,
                                               FieldType = ItemF.FieldType,
                                               OperationId = OpItemFB.OperationId
                                           }).Where(x => x.ItemShomareh == operation_ItemsFB.ItemsFBShomareh && x.NoeFB == NoeFB).OrderBy(x => x.FieldType).ToList();

        List<ItemsHasConditionConditionContextForCheckOperationDto> lstItemsHasCondition = _context.ItemsHasCondition_ConditionContexts
            .Where(cc => cc.Year == Year)
            .Join(_context.ItemsHasConditionAddedToFBs,
            cc => cc.Id,
            fb => fb.ItemsHasCondition_ConditionContextId,
    (cc, fb) => new { cc, fb })
        .Join(_context.ItemsHasConditions,
    temp => temp.cc.ItemsHasConditionId,
    ihc => ihc.Id,
    (temp, ihc) => new { temp.cc, temp.fb, ihc })
        .Join(_context.Operation_ItemsFBs,
    temp => temp.ihc.ItemFBShomareh,
    ofb => ofb.ItemsFBShomareh,
    (temp, ofb) => new ItemsHasConditionConditionContextForCheckOperationDto
    {
        Id = temp.cc.Id,
        ItemsHasConditionId = temp.cc.ItemsHasConditionId,
        ConditionContextId = temp.cc.ConditionContextId,
        HasEnteringValue = temp.cc.HasEnteringValue,
        Des = temp.cc.Des,
        DefaultValue = temp.cc.DefaultValue,
        IsShow = temp.cc.IsShow,
        ParentId = temp.cc.ParentId,
        MoveToRel = temp.cc.MoveToRel,
        ViewCheckAllRecords = temp.cc.ViewCheckAllRecords,
        StepChange = temp.cc.StepChange,
        Meghdar = temp.fb.Meghdar,
        FBShomareh = temp.fb.FBShomareh,
        ConditionGroupId = temp.fb.ConditionGroupId,
        BarAvordId = temp.fb.BarAvordId,
        OperationId = ofb.OperationId
    }).Where(x => x.OperationId == OperationId && x.BarAvordId == BarAvordId).ToList();


        var ItemsAddingToFBs = _context.ItemsAddingToFBs.Where(x => x.Year == Year).Select(x => new
        {
            x.ItemsHasCondition_ConditionContextId,
            x.AddedItems,
            x.Condition,
            x.FinalWorking,
            x.ConditionType,
            x.DesOfAddingItems,
            x.UseItemForAdd,
            x.FieldsAdding,
            x.CharacterPlus
        }).ToList();

        foreach (var ItemHasCon in lstItemsHasCondition)
        {
            ItemsAddingToFBForCheckOperationDto itemsAddingToFBForCheckOperation = ItemsAddingToFBs.Where(x => x.ItemsHasCondition_ConditionContextId == ItemHasCon.Id).Select(x => new
            ItemsAddingToFBForCheckOperationDto
            {
                ItemsHasCondition_ConditionContextId = x.ItemsHasCondition_ConditionContextId,
                AddedItems = x.AddedItems,
                Condition = x.Condition,
                FinalWorking = x.FinalWorking,
                ConditionType = x.ConditionType,
                DesOfAddingItems = x.DesOfAddingItems,
                UseItemForAdd = x.UseItemForAdd,
                FieldsAdding = x.FieldsAdding,
                CharacterPlus = x.CharacterPlus
            }).First();
            CheckOperationConditions checkOperationConditions = new CheckOperationConditions();

            //checkOperationConditions.fnCheckOperationCondition(_context, itemsAddingToFBForCheckOperation, ItemsField, ItemHasCon,FBId,1);
        }

        return new JsonResult("");
    }
}
