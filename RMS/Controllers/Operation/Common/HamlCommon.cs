using Microsoft.EntityFrameworkCore;
using RMS.Controllers.Operation.Dto;
using RMS.Models.Common;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.Operation.Common;

public static class HamlCommon
{
    public static async Task<List<Guid>> SaveHaml(
        SaveHamlDto request,
        ApplicationDbContext _context,
        bool saveChanges = true)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(_context);

        DateTime now = DateTime.Now;
        Guid barAvordUserId = request.BarAvordUserId;
        NoeFehrestBaha noeFBId = request.NoeFBId;
        long year = request.Year;
        string itemFBShomareh = request.ItemFBShomareh?.Trim()
            ?? throw new ArgumentException("شماره آیتم فهرست بها الزامی است.", nameof(request));
        long shomareh = request.Shomareh;
        decimal? meghdarJoz = request.MeghdarJoz;
        int levelNumber = request.LevelNumber;
        long? conditionContextId = request.ConditionContextId;
        string? baseFBItem = request.BaseFBItem?.Trim();

        // اگر شناسه مبدأ حمل وجود ندارد، این ریزمتره حملی ندارد؛
        // بنابراین بدون درج ریزمتره حمل یا ارتباط آن، از متد خارج می‌شویم.
        if (request.SourceRizMetreId == Guid.Empty)
            return new List<Guid>();

        // منبع ممکن است در همین واحد کاری تازه ایجاد شده و هنوز ذخیره نشده باشد.
        clsRizMetreUsers? sourceRizMetre = _context.RizMetreUserses.Local
            .FirstOrDefault(x => x.ID == request.SourceRizMetreId)
            ?? await _context.RizMetreUserses
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ID == request.SourceRizMetreId);

        if (sourceRizMetre == null || sourceRizMetre.Type == "3")
            throw new InvalidOperationException("ریزمتری مبدأ معتبر نیست یا خودش از نوع حمل است.");


        // فقط ارتباطات مربوط به آیتم جاری از دیتابیس دریافت می‌شوند.
        // Trim روی ItemFB برای حفظ سازگاری با داده‌های قدیمی دارای فاصله نگه داشته شده است.
        List<clsItemsRelatedToItemHaml> relatedItems = await _context.ItemsRelatedToItemHamls
            .AsNoTracking()
            .Where(x => x.Year == year
                && x.NoeFB == noeFBId
                && x.ItemFB.Trim() == itemFBShomareh)
            .ToListAsync();

        if (relatedItems.Count == 0)
            return new List<Guid>();

        // شماره جدید در کل برآورد محاسبه می‌شود، نه فقط برای یک FB.
        // شماره ریزمتره مبدأ نیز لحاظ می‌شود چون ممکن است هنوز ذخیره نشده باشد.
        long lastShomareh = await _context.RizMetreUserses
            .AsNoTracking()
            .Where(x => x.FB.BarAvordId == barAvordUserId)
            .MaxAsync(x => (long?)x.Shomareh) ?? 0L;
        long newShomareh = Math.Max(lastShomareh, shomareh) + 1;

        clsBaravordUser? baravordUser = await _context.BaravordUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == barAvordUserId);

        // برای صورت‌وضعیت، مقادیر حمل از برآورد پایه خوانده می‌شوند.
        Dictionary<string, clsBarAvordHaml> baseHamlByItem = new();
        if ((baravordUser?.Type == NoeBarAvord.SooratVaziat || baravordUser?.Type == NoeBarAvord.AfzayeshKahesh)
            && baravordUser.ParentId.HasValue)
        {
            List<clsBarAvordHaml> baseHamls = await _context.BarAvordHamls
                .AsNoTracking()
                .Where(x => x.BarAvordId == baravordUser.ParentId.Value
                    && x.NoeFBId == noeFBId
                    && x.FBShomareh == itemFBShomareh)
                .ToListAsync();

            baseHamlByItem = baseHamls
                .GroupBy(x => x.FBShomarehHaml.Trim())
                .ToDictionary(g => g.Key, g => g.First());
        }

        List<string> positiveHamlItems = relatedItems
            .Where(x => ((x.Zarib1 ?? 1m) * (x.Zarib2 ?? 1m) * (x.Zarib3 ?? 1m)) >= 0)
            .Select(x => x.ItemHamlFB.Trim())
            .Where(x => x.Length > 0)
            .Distinct()
            .ToList();

        List<string> negativeHamlItems = relatedItems
            .Where(x => ((x.Zarib1 ?? 1m) * (x.Zarib2 ?? 1m) * (x.Zarib3 ?? 1m)) < 0)
            .Select(x => x.ItemHamlFB.Trim())
            .Where(x => x.Length > 0)
            .Distinct()
            .ToList();

        // رکوردهای حمل موجودِ آیتم جاری یک‌بار خوانده می‌شوند.
        List<clsBarAvordHaml> currentHamls = await _context.BarAvordHamls
            .Where(x => x.BarAvordId == barAvordUserId
                && x.NoeFBId == noeFBId
                && x.FBShomareh == itemFBShomareh)
            .ToListAsync();

        Dictionary<string, clsBarAvordHaml> currentHamlByItem = currentHamls
            .GroupBy(x => x.FBShomarehHaml.Trim())
            .ToDictionary(g => g.Key, g => g
                .OrderByDescending(y => y.Value.HasValue || y.ValueBase.HasValue)
                .ThenByDescending(y => y.InsertDateTime)
                .First());

        // مقدارهای حمل در سطح آیتم حمل مشترک‌اند، حتی اگر چند ریزمتره مبدأ
        // باعث ایجاد چند رکورد tblBarAvordHaml شده باشند.
        Dictionary<string, clsBarAvordHaml> sharedHamlValuesByItem = new();
        if (positiveHamlItems.Count > 0)
        {
            List<clsBarAvordHaml> sharedHamls = await _context.BarAvordHamls
                .AsNoTracking()
                .Where(x => x.BarAvordId == barAvordUserId
                    && x.NoeFBId == noeFBId
                    && positiveHamlItems.Contains(x.FBShomarehHaml))
                .ToListAsync();

            sharedHamlValuesByItem = sharedHamls
                .GroupBy(x => x.FBShomarehHaml.Trim())
                .ToDictionary(g => g.Key, g => g
                    .OrderByDescending(y => y.Value.HasValue || y.ValueBase.HasValue)
                    .ThenByDescending(y => y.InsertDateTime)
                    .First());
        }

        // رکوردهای Added در همین DbContext نیز باید برای جلوگیری از ساخت والد تکراری دیده شوند.
        foreach (clsBarAvordHaml trackedHaml in _context.BarAvordHamls.Local.Where(x =>
            x.BarAvordId == barAvordUserId
            && x.NoeFBId == noeFBId
            && x.FBShomareh == itemFBShomareh))
        {
            currentHamlByItem.TryAdd(trackedHaml.FBShomarehHaml.Trim(), trackedHaml);
        }

        // مالکیت حمل فقط با شناسه مبدأ تعیین می‌شود؛ شماره و سطح به‌تنهایی یکتا نیستند.
        HashSet<string> existingHamlItemsForSource = new();
        List<Guid> currentHamlIds = currentHamls.Select(x => x.ID).ToList();
        if (currentHamlIds.Count > 0)
        {
            List<Guid> sourceLinkedRizMetreIds = await _context.BarAvordHamlRizMetres
                .Where(x => currentHamlIds.Contains(x.BarAvordHamlId)
                    && x.SourceRizMetreId == request.SourceRizMetreId)
                .Select(x => x.RizMetreId)
                .ToListAsync();

            if (sourceLinkedRizMetreIds.Count > 0)
            {
                List<string?> existingForItems = await _context.RizMetreUserses
                    .IgnoreQueryFilters()
                    .Where(x => sourceLinkedRizMetreIds.Contains(x.ID) && x.Type == "3")
                    .Select(x => x.ForItem)
                    .ToListAsync();

                existingHamlItemsForSource.UnionWith(existingForItems
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x!.Trim()));
            }
        }

        // درج‌های انجام‌شده ولی هنوز ذخیره‌نشده در همین DbContext نیز باید در جلوگیری از تکرار لحاظ شوند.
        var localSourceLinks = _context.BarAvordHamlRizMetres.Local
            .Where(x => x.SourceRizMetreId == request.SourceRizMetreId)
            .ToList();
        foreach (var localLink in localSourceLinks)
        {
            var localHaml = _context.RizMetreUserses.Local
                .FirstOrDefault(x => x.ID == localLink.RizMetreId && x.Type == "3");
            if (!string.IsNullOrWhiteSpace(localHaml?.ForItem))
                existingHamlItemsForSource.Add(localHaml.ForItem.Trim());
        }

        // برای ضرایب منفی، همه حمل‌های آیتم پایه به‌صورت یک‌جا دریافت می‌شوند.
        List<clsBarAvordHaml> removedBaseHamls = new();
        if (negativeHamlItems.Count > 0 && !string.IsNullOrWhiteSpace(baseFBItem))
        {
            removedBaseHamls = await _context.BarAvordHamls
                .Where(x => x.BarAvordId == barAvordUserId
                    && x.NoeFBId == noeFBId
                    && x.FBShomareh == baseFBItem
                    && negativeHamlItems.Contains(x.FBShomarehHaml))
                .ToListAsync();
        }

        // غیرفعال‌سازی حمل‌های آیتم پایه فقط در سناریوی آیتم شرطی انجام می‌شود.
        // در ویرایش عادی ریزمتره، ConditionContextId وجود ندارد و نباید
        // این مسیر باعث توقف ویرایش یا حذف آیتم‌های پایه شود.
        if (removedBaseHamls.Count > 0 && conditionContextId.HasValue)
        {
            List<Guid> removedHamlIds = removedBaseHamls
                .Select(x => x.ID)
                .Distinct()
                .ToList();

            // حذف/غیرفعال‌سازی حمل آیتم پایه در شرط منفی، عمداً در سطح آیتم پایه انجام می‌شود؛
            // چون این ارتباط به یک ریزمتره شرطی جدید تعلق ندارد، نباید با Source مبدأ شرطی محدود شود.
            List<Guid> removedRizMetreIds = await _context.BarAvordHamlRizMetres
                .Where(x => removedHamlIds.Contains(x.BarAvordHamlId))
                .Select(x => x.RizMetreId)
                .Distinct()
                .ToListAsync();

            if (removedRizMetreIds.Count > 0)
            {
                List<clsRizMetreUsers> rizMetresToRemove = await _context.RizMetreUserses
                    .Where(x => removedRizMetreIds.Contains(x.ID))
                    .ToListAsync();

                if (rizMetresToRemove.Count > 0)
                {
                    // برای هر ریزمتره یک Entity مستقل ساخته می‌شود.
                    _context.ItemHasConditionBaseItemRemoveds.AddRange(
                        rizMetresToRemove.Select(x => new clsItemHasConditionBaseItemRemoved
                        {
                            BarAvordId = barAvordUserId,
                            ConditionContextId = conditionContextId.Value,
                            RizMetreId = x.ID
                        }));

                    foreach (clsRizMetreUsers rizMetre in rizMetresToRemove)
                        rizMetre.IsDeleted = true;
                }
            }
        }

        // FBهای حمل نیز به‌صورت دسته‌ای دریافت می‌شوند تا در حلقه برای هر حمل
        // یک رفت‌وبرگشت جداگانه به دیتابیس نداشته باشیم.
        Dictionary<string, clsFB> fbByHamlItem = new();
        if (positiveHamlItems.Count > 0)
        {
            List<clsFB> existingFbs = await _context.FBs
                .Where(x => x.BarAvordId == barAvordUserId
                    && x.NoeFBId == noeFBId
                    && positiveHamlItems.Contains(x.Shomareh))
                .ToListAsync();

            fbByHamlItem = existingFbs
                .GroupBy(x => x.Shomareh)
                .ToDictionary(g => g.Key, g => g.First());

            // کوئری دیتابیس، Entityهای Added را برنمی‌گرداند؛
            // آن‌ها را هم وارد دیکشنری می‌کنیم تا FB تکراری ساخته نشود.
            foreach (clsFB trackedFb in _context.FBs.Local.Where(x =>
                x.BarAvordId == barAvordUserId
                && x.NoeFBId == noeFBId
                && positiveHamlItems.Contains(x.Shomareh)))
            {
                fbByHamlItem.TryAdd(trackedFb.Shomareh, trackedFb);
            }
        }

        List<Guid> rizMetreIds = new();

        foreach (clsItemsRelatedToItemHaml relatedItem in relatedItems)
        {
            string hamlItemFB = relatedItem.ItemHamlFB.Trim();
            decimal? zarib1 = relatedItem.Zarib1;
            decimal? zarib2 = relatedItem.Zarib2;
            decimal? zarib3 = relatedItem.Zarib3;

            decimal allZarib = (zarib1 ?? 1m) * (zarib2 ?? 1m) * (zarib3 ?? 1m);

            // ضرایب منفی در بخش بالا پردازش شده‌اند و ریزمتره حمل جدید ندارند.
            if (allZarib < 0)
                continue;

            // اگر این ریزمتره قبلاً برای همین آیتم حمل ثبت شده، از درج مجدد جلوگیری می‌شود.
            if (!existingHamlItemsForSource.Add(hamlItemFB))
                continue;

            if (!currentHamlByItem.TryGetValue(hamlItemFB, out clsBarAvordHaml? currentHaml))
            {
                decimal? initialValue = null;
                decimal? initialValueBase = null;

                // اولویت با مقدار ثبت‌شده در همین برآورد است؛
                // فقط اگر وجود نداشت، برای صورت‌وضعیت از برآورد پایه کپی می‌کنیم.
                if (sharedHamlValuesByItem.TryGetValue(hamlItemFB, out clsBarAvordHaml? sharedHaml))
                {
                    initialValue = sharedHaml.Value;
                    initialValueBase = sharedHaml.ValueBase;
                }
                else if (baravordUser?.Type == NoeBarAvord.SooratVaziat
                    && baseHamlByItem.TryGetValue(hamlItemFB, out clsBarAvordHaml? baseHaml))
                {
                    initialValue = baseHaml.Value;
                    initialValueBase = baseHaml.ValueBase;
                }

                currentHaml = new clsBarAvordHaml
                {
                    ID = Guid.NewGuid(),
                    BarAvordId = barAvordUserId,
                    FBShomareh = itemFBShomareh,
                    FBShomarehHaml = hamlItemFB,
                    NoeFBId = noeFBId,
                    Value = initialValue,
                    ValueBase = initialValueBase
                };

                _context.BarAvordHamls.Add(currentHaml);
                currentHamlByItem.Add(hamlItemFB, currentHaml);
            }
            else if (sharedHamlValuesByItem.TryGetValue(hamlItemFB, out clsBarAvordHaml? existingSharedHaml))
            {
                // اگر رکورد مربوط به مبدأ فعلی قدیمی و خالی است، مقدار مشترک
                // ثبت‌شده در رکورد دیگر را به آن منتقل می‌کنیم؛ مقدار موجود را بازنویسی نمی‌کنیم.
                if (!currentHaml.Value.HasValue && existingSharedHaml.Value.HasValue)
                    currentHaml.Value = existingSharedHaml.Value;

                if (!currentHaml.ValueBase.HasValue && existingSharedHaml.ValueBase.HasValue)
                    currentHaml.ValueBase = existingSharedHaml.ValueBase;
            }

            if (!fbByHamlItem.TryGetValue(hamlItemFB, out clsFB? fbHaml))
            {
                fbHaml = new clsFB
                {
                    ID = Guid.NewGuid(),
                    BarAvordId = barAvordUserId,
                    InsertDateTime = now,
                    Shomareh = hamlItemFB,
                    NoeFBId = noeFBId
                };

                _context.FBs.Add(fbHaml);
                fbByHamlItem.Add(hamlItemFB, fbHaml);
            }

            // مقدار Tedad از حمل متعلق به همین آیتم جاری خوانده می‌شود؛
            // جست‌وجوی قبلی بدون FBShomareh می‌توانست مقدار آیتم دیگری را برگرداند.
            clsRizMetreUsers rizMetre = new()
            {
                ID = Guid.NewGuid(),
                Shomareh = shomareh,
                ShomarehNew = newShomareh.ToString(),
                Sharh = " حمل ",
                Tedad = currentHaml.Value,
                Tool = zarib1,
                Arz = zarib2,
                Ertefa = zarib3,
                Des = " آیتم - " + itemFBShomareh,
                FBId = fbHaml.ID,
                OperationsOfHamlId = 1,
                Type = "3",
                ForItem = hamlItemFB,
                UseItem = "",
                LevelNumber = levelNumber,
                Vazn = meghdarJoz,
                MeghdarJoz = allZarib * meghdarJoz
            };

            _context.RizMetreUserses.Add(rizMetre);

            _context.BarAvordHamlRizMetres.Add(new clsBarAvordHamlRizMetre
            {
                ID = Guid.NewGuid(),
                BarAvordHamlId = currentHaml.ID,
                RizMetreId = rizMetre.ID,
                SourceRizMetreId = request.SourceRizMetreId
            });

            rizMetreIds.Add(rizMetre.ID);
            newShomareh++;
        }

        // حالت پیش‌فرض، رفتار قبلی فراخواننده‌ها را حفظ می‌کند.
        // فراخواننده‌ای که تراکنش و ذخیره نهایی را مدیریت می‌کند می‌تواند ذخیره را به تعویق بیندازد.
        if (saveChanges)
            await _context.SaveChangesAsync();

        return rizMetreIds;
    }

    public static async Task<bool> DeleteHaml(DeleteHamlDto request, ApplicationDbContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        if (request.RIzMetreId == Guid.Empty)
            throw new ArgumentException("شناسه ریزمتره مبدأ برای حذف حمل الزامی است.", nameof(request));

        clsRizMetreUsers? source = context.RizMetreUserses.Local
            .FirstOrDefault(x => x.ID == request.RIzMetreId)
            ?? await context.RizMetreUserses
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.ID == request.RIzMetreId);

        // اگر مبدأ قبلاً حذف شده باشد، هیچ حملی را با شماره/سطح حدس نمی‌زنیم.
        if (source == null || source.Type == "3")
            return true;

        // تمام لینک‌های متعلق به مبدأ خوانده می‌شوند؛ تغییر شماره/FB نباید مالکیت را قطع کند.
        // لینک‌ها نیز از فیلتر عمومی IsDeleted مستثنا می‌شوند تا هیچ ارتباط
        // باقی‌مانده‌ای (از جمله رکوردهای soft-deleted قدیمی) از پاک‌سازی جا نماند.
        List<clsBarAvordHamlRizMetre> linksToDelete = await context.BarAvordHamlRizMetres
            .IgnoreQueryFilters()
            .Where(x => x.SourceRizMetreId == request.RIzMetreId)
            .ToListAsync();

        if (linksToDelete.Count > 0)
        {
            List<Guid> parentIds = linksToDelete.Select(x => x.BarAvordHamlId).Distinct().ToList();
            List<clsBarAvordHaml> parentHamls = await context.BarAvordHamls
                .IgnoreQueryFilters()
                .Where(x => parentIds.Contains(x.ID))
                .ToListAsync();

            List<Guid> childIds = linksToDelete.Select(x => x.RizMetreId).Distinct().ToList();
            List<clsRizMetreUsers> transportRows = await context.RizMetreUserses
                .IgnoreQueryFilters()
                .Where(x => childIds.Contains(x.ID) && x.Type == "3")
                .ToListAsync();

            context.BarAvordHamlRizMetres.RemoveRange(linksToDelete);
            context.RizMetreUserses.RemoveRange(transportRows);

            // رکورد اصلی حمل فقط وقتی حذف می‌شود که هیچ مبدأ دیگری از آن استفاده نکند.
            HashSet<Guid> removedLinkIds = linksToDelete.Select(x => x.ID).ToHashSet();
            List<Guid> remainingParentIds = await context.BarAvordHamlRizMetres
                .Where(x => parentIds.Contains(x.BarAvordHamlId)
                    && !removedLinkIds.Contains(x.ID))
                .Select(x => x.BarAvordHamlId)
                .Distinct()
                .ToListAsync();

            List<clsBarAvordHaml> orphanHamls = parentHamls
                .Where(x => !remainingParentIds.Contains(x.ID))
                .ToList();

            if (orphanHamls.Count > 0)
                context.BarAvordHamls.RemoveRange(orphanHamls);
        }

        // احیای ریزمتره‌های پایه در DeleteHaml انجام نمی‌شود؛ این متد در ویرایش زنجیره‌ای
        // نیز فراخوانی می‌شود و نباید صرفاً به‌دلیل وجود ConditionContextId رکوردی را احیا کند.

        return true;
    }

    /// <summary>
    /// فقط پس از حذف واقعی آیتم‌های مرتبط، حمل‌های پایه‌ای که توسط شرط غیرفعال شده‌اند
    /// احیا می‌شوند. منبع هر حمل از SourceRizMetreId به دست می‌آید، نه از شماره ریزمتره.
    /// </summary>
    public static async Task RestoreBaseHamlAfterRelatedItemsDeleted(
        Guid barAvordId,
        IReadOnlyCollection<Guid> sourceRizMetreIds,
        ApplicationDbContext context)
    {
        if (sourceRizMetreIds == null || sourceRizMetreIds.Count == 0)
            return;

        // احیا باید فقط برای ریزمتره پایه‌ای انجام شود که ریزمتره مرتبطِ حذف‌شده
        // مستقیماً به آن متصل بوده است؛ شناسه شرط به‌تنهایی دامنه را بیش از حد گسترش می‌دهد.
        List<Guid> sourceIdsToRestore = sourceRizMetreIds.Distinct().ToList();

        // شناسه شرط در مسیرهای مختلف ثبت/حذف الزاماً یکسان نیست؛
        // دامنه را با برآورد و شناسه منبع دقیق محدود می‌کنیم.
        List<clsItemHasConditionBaseItemRemoved> removalRecords =
            await context.ItemHasConditionBaseItemRemoveds
                .IgnoreQueryFilters()
                .Where(x => x.BarAvordId == barAvordId)
                .ToListAsync();

        if (removalRecords.Count == 0)
            return;

        List<Guid> removedHamlIds = removalRecords
            .Select(x => x.RizMetreId)
            .Distinct()
            .ToList();

        // SourceRizMetreId مشخص می‌کند حمل حذف‌شده متعلق به کدام ریزمتره اصلی بوده است.
        List<clsBarAvordHamlRizMetre> sourceLinks = await context.BarAvordHamlRizMetres
            .IgnoreQueryFilters()
            .Where(x => removedHamlIds.Contains(x.RizMetreId)
                && x.SourceRizMetreId.HasValue
                && sourceIdsToRestore.Contains(x.SourceRizMetreId.Value))
            .ToListAsync();

        if (sourceLinks.Count == 0)
            return;

        Dictionary<Guid, Guid> sourceByHamlId = sourceLinks
            .GroupBy(x => x.RizMetreId)
            .ToDictionary(g => g.Key, g => g.First().SourceRizMetreId!.Value);

        List<clsRizMetreUsers> hamlRows = await context.RizMetreUserses
            .IgnoreQueryFilters()
            .Where(x => removedHamlIds.Contains(x.ID)
                && x.Type == "3"
                && x.IsDeleted == true)
            .ToListAsync();

        if (hamlRows.Count == 0)
            return;

        List<Guid> sourceIds = sourceByHamlId.Values.Distinct().ToList();
        List<clsRizMetreUsers> sourceRows = await context.RizMetreUserses
            .IgnoreQueryFilters()
            .Where(x => sourceIds.Contains(x.ID) && x.Type != "3")
            .ToListAsync();

        Dictionary<Guid, clsRizMetreUsers> sourceById = sourceRows.ToDictionary(x => x.ID);
        HashSet<Guid> restoredIds = new();

        foreach (clsRizMetreUsers hamlRow in hamlRows)
        {
            if (!sourceByHamlId.TryGetValue(hamlRow.ID, out Guid sourceId)
                || !sourceById.TryGetValue(sourceId, out clsRizMetreUsers? source))
                continue;

            // ضرایب هنگام ایجاد حمل در Tool/Arz/Ertefa خود ریزمتره حمل ذخیره شده‌اند.
            // برای احیا نباید دوباره با جست‌وجوی شماره آیتم/سال/نوع فهرست بها
            // رابطه را حدس بزنیم؛ این جست‌وجو در داده‌های قدیمی یا شماره‌های دارای پسوند
            // ممکن است رکورد درست را پیدا نکند و مانع احیا شود.
            decimal coefficient =
                (hamlRow.Tool ?? 1m) *
                (hamlRow.Arz ?? 1m) *
                (hamlRow.Ertefa ?? 1m);

            hamlRow.IsDeleted = false;
            hamlRow.Shomareh = source.Shomareh;
            hamlRow.LevelNumber = source.LevelNumber;
            hamlRow.Vazn = source.MeghdarJoz;
            hamlRow.MeghdarJoz = coefficient * source.MeghdarJoz;
            restoredIds.Add(hamlRow.ID);
        }

        if (restoredIds.Count == 0)
            return;

        List<clsItemHasConditionBaseItemRemoved> restoredRecords = removalRecords
            .Where(x => restoredIds.Contains(x.RizMetreId))
            .ToList();

        if (restoredRecords.Count > 0)
            context.ItemHasConditionBaseItemRemoveds.RemoveRange(restoredRecords);
    }


    /// <summary>
    /// هنگام برداشتن تیک کل اضافه‌بها، تمام حمل‌های پایه‌ای که به‌واسطه همان
    /// شرط غیرفعال شده‌اند احیا می‌شوند؛ برخلاف حذف یک ریزمتره مرتبط که فقط
    /// ریزمتره پایه متناظر را احیا می‌کند.
    /// </summary>
    public static async Task RestoreAllBaseHamlsForDisabledConditions(
        Guid barAvordId,
        IReadOnlyCollection<long> conditionContextIds,
        ApplicationDbContext context)
    {
        if (conditionContextIds == null || conditionContextIds.Count == 0)
            return;

        List<long> contextIds = conditionContextIds.Distinct().ToList();

        List<clsItemHasConditionBaseItemRemoved> removalRecords =
            await context.ItemHasConditionBaseItemRemoveds
                .IgnoreQueryFilters()
                .Where(x => x.BarAvordId == barAvordId
                    && contextIds.Contains(x.ConditionContextId))
                .ToListAsync();

        if (removalRecords.Count == 0)
            return;

        List<Guid> removedHamlIds = removalRecords
            .Select(x => x.RizMetreId)
            .Distinct()
            .ToList();

        List<clsBarAvordHamlRizMetre> sourceLinks =
            await context.BarAvordHamlRizMetres
                .IgnoreQueryFilters()
                .Where(x => removedHamlIds.Contains(x.RizMetreId)
                    && x.SourceRizMetreId.HasValue)
                .ToListAsync();

        Dictionary<Guid, Guid> sourceByHamlId = sourceLinks
            .GroupBy(x => x.RizMetreId)
            .ToDictionary(g => g.Key, g => g.First().SourceRizMetreId!.Value);

        List<clsRizMetreUsers> hamlRows = await context.RizMetreUserses
            .IgnoreQueryFilters()
            .Where(x => removedHamlIds.Contains(x.ID)
                && x.Type == "3"
                && x.IsDeleted == true)
            .ToListAsync();

        if (hamlRows.Count == 0)
            return;

        List<Guid> sourceIds = sourceByHamlId.Values.Distinct().ToList();
        List<clsRizMetreUsers> sourceRows = sourceIds.Count == 0
            ? new List<clsRizMetreUsers>()
            : await context.RizMetreUserses
                .IgnoreQueryFilters()
                .Where(x => sourceIds.Contains(x.ID) && x.Type != "3")
                .ToListAsync();

        Dictionary<Guid, clsRizMetreUsers> sourceById =
            sourceRows.ToDictionary(x => x.ID);

        HashSet<Guid> restoredIds = new();

        foreach (clsRizMetreUsers hamlRow in hamlRows)
        {
            if (!sourceByHamlId.TryGetValue(hamlRow.ID, out Guid sourceId)
                || !sourceById.TryGetValue(sourceId, out clsRizMetreUsers? source))
                continue;

            decimal coefficient =
                (hamlRow.Tool ?? 1m) *
                (hamlRow.Arz ?? 1m) *
                (hamlRow.Ertefa ?? 1m);

            hamlRow.IsDeleted = false;
            hamlRow.Shomareh = source.Shomareh;
            hamlRow.LevelNumber = source.LevelNumber;
            hamlRow.Vazn = source.MeghdarJoz;
            hamlRow.MeghdarJoz = coefficient * source.MeghdarJoz;
            restoredIds.Add(hamlRow.ID);
        }

        if (restoredIds.Count == 0)
            return;

        List<clsItemHasConditionBaseItemRemoved> restoredRecords =
            removalRecords.Where(x => restoredIds.Contains(x.RizMetreId)).ToList();

        if (restoredRecords.Count > 0)
            context.ItemHasConditionBaseItemRemoveds.RemoveRange(restoredRecords);
    }

    public static bool UpdateHaml(UpdateHamlDto request, ApplicationDbContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        if (request.RIzMetreId == Guid.Empty)
            throw new ArgumentException("شناسه ریزمتره مبدأ برای ویرایش حمل الزامی است.", nameof(request));

        clsRizMetreUsers? source = context.RizMetreUserses.Local
            .FirstOrDefault(x => x.ID == request.RIzMetreId)
            ?? context.RizMetreUserses.FirstOrDefault(x => x.ID == request.RIzMetreId);

        if (source == null || source.Type == "3")
            return true;

        // اگر این ریزمتره مبدأ، ریزمتره پایه‌ای باشد که اضافه‌بهای شرطی از آن ساخته شده،
        // حمل باید برای ریزمتره تولیدشده در آیتم اضافه‌بها به‌روزرسانی شود؛
        // نه برای آیتم اصلی. ارتباط BaseRizMetreId مرجع قطعی این تشخیص است.
        List<Guid> conditionRizMetreIds = context.ItemsHasConditionAddedToFBRizMetres
            .Where(x => x.BaseRizMetreId == request.RIzMetreId)
            .Select(x => x.RizMetreId)
            .Distinct()
            .ToList();

        if (conditionRizMetreIds.Count > 0)
        {
            List<clsRizMetreUsers> conditionRizMetres = context.RizMetreUserses
                .Where(x => conditionRizMetreIds.Contains(x.ID) && x.Type != "3")
                .ToList();

            foreach (clsRizMetreUsers conditionRizMetre in conditionRizMetres)
            {
                clsFB? conditionFb = context.FBs
                    .FirstOrDefault(x => x.ID == conditionRizMetre.FBId);

                if (conditionFb == null)
                    continue;

                // UpdateHaml برای ریزمتره اضافه‌بها اجرا می‌شود تا هم ارتباط مالکیت حمل
                // و هم ItemFB از خود آیتم اضافه‌بها (مثلاً 200519) خوانده شود.
                UpdateHaml(new UpdateHamlDto
                {
                    BarAvordId = request.BarAvordId,
                    RIzMetreId = conditionRizMetre.ID,
                    FBShomareh = conditionFb.Shomareh,
                    Year = request.Year,
                    RMShomareh = conditionRizMetre.Shomareh,
                    NoeFB = request.NoeFB,
                    MeghdarJoz = conditionRizMetre.MeghdarJoz
                }, context);
            }

            // وجود ارتباط اضافه‌بها یعنی نباید برای آیتم اصلی حمل مستقل ایجاد/ویرایش شود.
            return true;
        }

        string itemFBShomareh = request.FBShomareh?.Trim()
            ?? throw new ArgumentException("شماره آیتم فهرست بها الزامی است.", nameof(request));

        List<clsItemsRelatedToItemHaml> relatedItems = context.ItemsRelatedToItemHamls
            .AsNoTracking()
            .Where(x => x.Year == request.Year
                && x.NoeFB == request.NoeFB
                && x.ItemFB.Trim() == itemFBShomareh)
            .ToList();

        // لینک‌های مبدأ مستقل از شماره آیتم و شماره ریزمتره پیدا می‌شوند؛
        // بنابراین تغییر FB یا شماره نیز باعث گم‌شدن حمل‌های قبلی نمی‌شود.
        List<clsBarAvordHamlRizMetre> sourceLinks = context.BarAvordHamlRizMetres
            .Where(x => x.SourceRizMetreId == request.RIzMetreId)
            .ToList();

        List<Guid> itemHamlIds = sourceLinks.Select(x => x.BarAvordHamlId).Distinct().ToList();
        List<clsBarAvordHaml> itemHamls = itemHamlIds.Count == 0
            ? new List<clsBarAvordHaml>()
            : context.BarAvordHamls.Where(x => itemHamlIds.Contains(x.ID)).ToList();

        List<Guid> linkedChildIds = sourceLinks.Select(x => x.RizMetreId).Distinct().ToList();
        List<clsRizMetreUsers> sourceTransportRows = linkedChildIds.Count == 0
            ? new List<clsRizMetreUsers>()
            : context.RizMetreUserses
                .IgnoreQueryFilters()
                .Where(x => linkedChildIds.Contains(x.ID) && x.Type == "3")
                .ToList();

        Dictionary<string, clsItemsRelatedToItemHaml> positiveItems = relatedItems
            .Where(x => !string.IsNullOrWhiteSpace(x.ItemHamlFB)
                && (x.Zarib1 ?? 1m) * (x.Zarib2 ?? 1m) * (x.Zarib3 ?? 1m) >= 0)
            .GroupBy(x => x.ItemHamlFB.Trim())
            .ToDictionary(g => g.Key, g => g.First());

        HashSet<string> validItems = positiveItems.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<clsRizMetreUsers> obsoleteRows = sourceTransportRows
            .Where(x => x.IsDeleted != true
                && !validItems.Contains(x.ForItem?.Trim() ?? string.Empty))
            .ToList();

        if (obsoleteRows.Count > 0)
        {
            HashSet<Guid> obsoleteIds = obsoleteRows.Select(x => x.ID).ToHashSet();
            List<clsBarAvordHamlRizMetre> obsoleteLinks = sourceLinks
                .Where(x => obsoleteIds.Contains(x.RizMetreId))
                .ToList();

            context.BarAvordHamlRizMetres.RemoveRange(obsoleteLinks);
            context.RizMetreUserses.RemoveRange(obsoleteRows);

            HashSet<Guid> removedLinkIds = obsoleteLinks.Select(x => x.ID).ToHashSet();
            List<Guid> remainingHamlIds = context.BarAvordHamlRizMetres
                .Where(x => itemHamlIds.Contains(x.BarAvordHamlId)
                    && !removedLinkIds.Contains(x.ID))
                .Select(x => x.BarAvordHamlId)
                .Distinct()
                .ToList();

            List<clsBarAvordHaml> orphanHamls = itemHamls
                .Where(x => !remainingHamlIds.Contains(x.ID))
                .ToList();

            if (orphanHamls.Count > 0)
                context.BarAvordHamls.RemoveRange(orphanHamls);
        }

        foreach (clsRizMetreUsers transport in sourceTransportRows
            .Where(x => x.IsDeleted != true && !obsoleteRows.Contains(x)))
        {
            if (!positiveItems.TryGetValue(transport.ForItem?.Trim() ?? string.Empty, out clsItemsRelatedToItemHaml? relation))
                continue;

            decimal coefficient = relation.Zarib1.GetValueOrDefault(1m)
                * relation.Zarib2.GetValueOrDefault(1m)
                * relation.Zarib3.GetValueOrDefault(1m);

            transport.Shomareh = request.RMShomareh;
            transport.LevelNumber = source.LevelNumber;
            transport.Vazn = request.MeghdarJoz;
            transport.MeghdarJoz = coefficient * request.MeghdarJoz;
        }

        // اگر در تنظیمات، آیتم حمل تازه‌ای اضافه شده باشد، برای همین مبدأ ساخته می‌شود.
        HashSet<string> existingItems = sourceTransportRows
            .Where(x => !obsoleteRows.Contains(x))
            .Select(x => x.ForItem?.Trim() ?? string.Empty)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        long nextShomarehNew = (context.RizMetreUserses
            .Where(x => x.FB.BarAvordId == request.BarAvordId)
            .Select(x => (long?)x.Shomareh)
            .Max() ?? 0L) + 1L;

        foreach (var pair in positiveItems)
        {
            string hamlItem = pair.Key;
            if (!existingItems.Add(hamlItem))
                continue;

            decimal coefficient = pair.Value.Zarib1.GetValueOrDefault(1m)
                * pair.Value.Zarib2.GetValueOrDefault(1m)
                * pair.Value.Zarib3.GetValueOrDefault(1m);

            clsBarAvordHaml? parentHaml = context.BarAvordHamls.Local
                .FirstOrDefault(x => x.BarAvordId == request.BarAvordId
                    && x.NoeFBId == request.NoeFB
                    && x.FBShomareh == itemFBShomareh
                    && x.FBShomarehHaml.Trim() == hamlItem)
                ?? context.BarAvordHamls.FirstOrDefault(x => x.BarAvordId == request.BarAvordId
                    && x.NoeFBId == request.NoeFB
                    && x.FBShomareh == itemFBShomareh
                    && x.FBShomarehHaml.Trim() == hamlItem);

            if (parentHaml == null)
            {
                parentHaml = new clsBarAvordHaml
                {
                    ID = Guid.NewGuid(),
                    BarAvordId = request.BarAvordId,
                    FBShomareh = itemFBShomareh,
                    FBShomarehHaml = hamlItem,
                    NoeFBId = request.NoeFB
                };
                context.BarAvordHamls.Add(parentHaml);
            }

            clsFB? fb = context.FBs.Local.FirstOrDefault(x => x.BarAvordId == request.BarAvordId
                && x.NoeFBId == request.NoeFB && x.Shomareh == hamlItem)
                ?? context.FBs.FirstOrDefault(x => x.BarAvordId == request.BarAvordId
                    && x.NoeFBId == request.NoeFB && x.Shomareh == hamlItem);

            if (fb == null)
            {
                fb = new clsFB
                {
                    ID = Guid.NewGuid(),
                    BarAvordId = request.BarAvordId,
                    InsertDateTime = DateTime.Now,
                    Shomareh = hamlItem,
                    NoeFBId = request.NoeFB
                };
                context.FBs.Add(fb);
            }

            clsRizMetreUsers transport = new()
            {
                ID = Guid.NewGuid(),
                Shomareh = source.Shomareh,
                ShomarehNew = nextShomarehNew.ToString(),
                // شماره داخلی حمل برای هر ریزمتره جدید مستقل افزایش می‌یابد.
                Sharh = " حمل ",
                Tedad = parentHaml.Value,
                Tool = pair.Value.Zarib1,
                Arz = pair.Value.Zarib2,
                Ertefa = pair.Value.Zarib3,
                Des = " آیتم - " + itemFBShomareh,
                FBId = fb.ID,
                OperationsOfHamlId = 1,
                Type = "3",
                ForItem = hamlItem,
                UseItem = "",
                LevelNumber = source.LevelNumber,
                Vazn = request.MeghdarJoz,
                MeghdarJoz = coefficient * request.MeghdarJoz
            };
            context.RizMetreUserses.Add(transport);
            context.BarAvordHamlRizMetres.Add(new clsBarAvordHamlRizMetre
            {
                ID = Guid.NewGuid(),
                BarAvordHamlId = parentHaml.ID,
                RizMetreId = transport.ID,
                SourceRizMetreId = request.RIzMetreId
            });
            nextShomarehNew++;
        }

        return true;
    }
}
