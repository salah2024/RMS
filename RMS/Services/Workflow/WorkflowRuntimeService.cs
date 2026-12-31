using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RMS.Interfaces.Workflow;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Services.Workflow;

public class WorkflowRuntimeService
    : IWorkflowRuntimeService
{
    private readonly ApplicationDbContext _context;

    private readonly UserManager<ApplicationUser> _userManager;

    public WorkflowRuntimeService(
        ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task SubmitAsync(
    Guid workflowInstanceId,
    string currentUserId,
    string? comment = null,
    List<string>? receiversUserId = null)
    {
        var instance = await _context.WorkflowInstances
            .Include(x => x.Workflow)
            .FirstOrDefaultAsync(x => x.ID == workflowInstanceId);

        if (instance == null)
            throw new Exception("گردش کار یافت نشد.");

        var currentStep = await _context.WorkflowSteps
            .FirstAsync(x => x.ID == instance.CurrentStepId);

        // مرحله پایانی
        if (currentStep.NextStepId == null)
        {
            await ExecuteActionAsync(
                workflowInstanceId,
                currentUserId,
                WorkflowAction.Approve,
                comment);

            return;
        }

        // مرحله بعد
        var nextStep = await _context.WorkflowSteps
            .FirstAsync(x => x.ID == currentStep.NextStepId);

        List<string>? selectedUsers = null;

        if (nextStep.NeedSelectReceiver)
        {
            if (receiversUserId == null || receiversUserId.Count == 0)
                throw new Exception("حداقل یک گیرنده انتخاب کنید.");

            selectedUsers = receiversUserId;
        }


        // در گردش پیشنهاد قیمت، دکمه «تأیید و ارسال» باید نتیجه تأیید ثبت کند؛
        // Submit فقط برای گردش‌هایی است که ماهیت آن‌ها ارسال مرحله به مرحله است.
        var action = instance.Workflow.proccesType == ProccesType.PishnahadGhaimat
            ? WorkflowAction.Approve
            : WorkflowAction.Submit;

        await ExecuteActionAsync(
            workflowInstanceId,
            currentUserId,
            action,
            comment,
            selectedUsers);
    }

    public async Task ApproveAsync(
        Guid workflowInstanceId,
        string currentUserId,
        string? comment = null)
    {
        await ExecuteActionAsync(
            workflowInstanceId,
            currentUserId,
            WorkflowAction.Approve,
            comment);
    }

    public async Task RevisionAsync(
        Guid workflowInstanceId,
        string currentUserId,
        string? comment = null)
    {
        await ExecuteActionAsync(
            workflowInstanceId,
            currentUserId,
            WorkflowAction.Revision,
            comment);
    }

    public async Task RejectAsync(
        Guid workflowInstanceId,
        string currentUserId,
        string? comment = null)
    {
        await ExecuteActionAsync(
            workflowInstanceId,
            currentUserId,
            WorkflowAction.Reject,
            comment);
    }

    public async Task CancelAsync(
        Guid workflowInstanceId,
        string currentUserId,
        string? comment = null)
    {
        await ExecuteActionAsync(
            workflowInstanceId,
            currentUserId,
            WorkflowAction.Cancel,
            comment);
    }

    private async Task SetUserAccess(
    Guid entityId,
    string userId,
    ProjectAccessType accessType)
    {
        var access = await _context.BaravordUserAccesses
            .FirstOrDefaultAsync(x =>
                x.BaravordUserId == entityId &&
                x.UserId == userId &&
                (x.IsDeleted == false || x.IsDeleted == null));

        if (access == null)
        {
            _context.BaravordUserAccesses.Add(new clsBaravordUserAccess
            {
                ID = Guid.NewGuid(),
                BaravordUserId = entityId,
                UserId = userId,
                AccessType = accessType,
                InsertDateTime = DateTime.Now
            });
        }
        else if (access.AccessType != ProjectAccessType.Owner)
        {
            access.AccessType = accessType;
        }
    }


    public async Task<clsBaravordUser> CreateSooratVaziatReceiverCopyAsync(
        Guid sourceId,
        string receiverUserId,
        string senderUserId,
        NoeBarAvord? targetType = null)
    {
        var source = await _context.BaravordUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == sourceId && x.IsDeleted != true);

        bool isContractSource = source?.Type == NoeBarAvord.Gharardad && targetType.HasValue;
        bool isStatementSource = source != null &&
            (source.Type == NoeBarAvord.SooratVaziat || source.Type == NoeBarAvord.AfzayeshKahesh) &&
            source.ParentId.HasValue;

        if (source == null || (!isContractSource && !isStatementSource))
            throw new Exception("سند مبدأ برای ایجاد کپی صورت‌وضعیت یا افزایش/کاهش معتبر نیست.");

        var now = DateTime.Now;
        var contractId = isContractSource ? source.ID : source.ParentId!.Value;
        var copy = new clsBaravordUser
        {
            ID = Guid.NewGuid(),
            UserId = Guid.Parse(receiverUserId),
            Num = source.Num,
            VersionNo = isContractSource ? 1 : source.VersionNo + 1,
            Type = targetType ?? source.Type,
            ParentId = contractId,
            Name = source.Name,
            Year = source.Year,
            NoeFBs = source.NoeFBs,
            FromDate = source.FromDate,
            ToDate = source.ToDate,
            ZaribBalasari = source.ZaribBalasari,
            ZaribManteghe = source.ZaribManteghe,
            IsApprovedAmountSource = source.IsApprovedAmountSource,
            ApprovedAmountSourceId = source.ApprovedAmountSourceId,
            InsertDateTime = now,
            UserInserter = Guid.Parse(senderUserId),
            IsDeleted = false
        };

        _context.BaravordUsers.Add(copy);

        // ابتدا تمام FBهای نسخه مبدأ کپی می‌شوند تا شناسه جدید هر FB در دسترس باشد.
        var sourceFBs = await _context.FBs.AsNoTracking()
            .Where(x => x.BarAvordId == sourceId).ToListAsync();

        var fbIdMap = new Dictionary<Guid, Guid>();
        foreach (var item in sourceFBs)
        {
            var newFbId = Guid.NewGuid();
            fbIdMap[item.ID] = newFbId;

            _context.FBs.Add(new clsFB
            {
                ID = newFbId,
                BarAvordId = copy.ID,
                NoeFBId = item.NoeFBId,
                Shomareh = item.Shomareh,
                BahayeVahedZarib = item.BahayeVahedZarib,
                ItemZarib = item.ItemZarib,
                BahayeVahedSharh = item.BahayeVahedSharh,
                BahayeVahedNew = item.BahayeVahedNew,
                SumRizMetre = item.SumRizMetre,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        // ریزمتره‌های هر FB با شناسه‌های مستقل کپی می‌شوند.
        var sourceFbIds = fbIdMap.Keys.ToList();
        // ریزمتره‌های حمل ممکن است IsDeleted داشته باشند اما هنوز در جدول ارتباط حمل
        // ارجاع شده باشند؛ فیلتر سراسری EF نباید آن‌ها را از نگاشت حذف کند.
        var sourceRizMetres = await _context.RizMetreUserses
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => sourceFbIds.Contains(x.FBId))
            .ToListAsync();

        var rizMetreIdMap = new Dictionary<Guid, Guid>();
        foreach (var item in sourceRizMetres)
        {
            var newId = Guid.NewGuid();
            rizMetreIdMap[item.ID] = newId;
            _context.RizMetreUserses.Add(new clsRizMetreUsers
            {
                ID = newId,
                Shomareh = item.Shomareh,
                ShomarehNew = item.ShomarehNew,
                TajmieItem = item.TajmieItem,
                Sharh = item.Sharh,
                Tedad = item.Tedad,
                Tool = item.Tool,
                Arz = item.Arz,
                Ertefa = item.Ertefa,
                Vazn = item.Vazn,
                MeghdarJoz = item.MeghdarJoz,
                Des = item.Des,
                FBId = fbIdMap[item.FBId],
                OperationsOfHamlId = item.OperationsOfHamlId,
                ForItem = item.ForItem,
                Type = item.Type,
                UseItem = item.UseItem,
                ConditionContextId = item.ConditionContextId,
                ConditionContextRel = item.ConditionContextRel,
                LevelNumber = item.LevelNumber,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId),
                IsDeleted = item.IsDeleted
            });
        }

        // ارتباط ریزمتره‌های آیتم‌های دارای شرط نیز باید به شناسه‌های نسخه جدید منتقل شود.
        var sourceConditionRows = await _context.ItemsHasConditionAddedToFBs.AsNoTracking()
            .Where(x => x.BarAvordId == sourceId).ToListAsync();
        var conditionIdMap = new Dictionary<Guid, Guid>();
        foreach (var condition in sourceConditionRows)
        {
            var newConditionId = Guid.NewGuid();
            conditionIdMap[condition.ID] = newConditionId;
            _context.ItemsHasConditionAddedToFBs.Add(new clsItemsHasConditionAddedToFB
            {
                ID = newConditionId,
                FBShomareh = condition.FBShomareh,
                BarAvordId = copy.ID,
                Meghdar = condition.Meghdar,
                Meghdar2 = condition.Meghdar2,
                ItemsHasCondition_ConditionContextId = condition.ItemsHasCondition_ConditionContextId,
                ConditionGroupId = condition.ConditionGroupId,
                NoeFB = condition.NoeFB,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        var sourceConditionIds = conditionIdMap.Keys.ToList();
        var sourceConditionLinks = await _context.ItemsHasConditionAddedToFBRizMetres.AsNoTracking()
            .Where(x => sourceConditionIds.Contains(x.ItemsHasConditionAddedToFBId)).ToListAsync();
        foreach (var conditionLink in sourceConditionLinks)
        {
            if (!conditionIdMap.TryGetValue(conditionLink.ItemsHasConditionAddedToFBId, out var newConditionId))
                throw new InvalidOperationException($"شرط {conditionLink.ItemsHasConditionAddedToFBId} در نگاشت نسخه گیرنده وجود ندارد.");
            if (!rizMetreIdMap.TryGetValue(conditionLink.RizMetreId, out var newRizMetreId))
                throw new InvalidOperationException($"ریزمتره {conditionLink.RizMetreId} برای شرط در نسخه گیرنده کپی نشده است.");
            if (!rizMetreIdMap.TryGetValue(conditionLink.BaseRizMetreId, out var newBaseRizMetreId))
                throw new InvalidOperationException($"ریزمتره پایه {conditionLink.BaseRizMetreId} برای شرط در نسخه گیرنده کپی نشده است.");

            _context.ItemsHasConditionAddedToFBRizMetres.Add(new clsItemsHasConditionAddedToFBRizMetre
            {
                ID = Guid.NewGuid(),
                ItemsHasConditionAddedToFBId = newConditionId,
                RizMetreId = newRizMetreId,
                BaseRizMetreId = newBaseRizMetreId,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        // تاریخچه ویرایش هر ریزمتره نیز به شناسه ریزمتره جدید متصل می‌شود.
        var sourceRizIds = rizMetreIdMap.Keys.ToList();
        var sourceRizHistories = await _context.RizMetreUsersHistories.AsNoTracking()
            .Where(x => sourceRizIds.Contains(x.RizMetreUsersId)).ToListAsync();
        foreach (var history in sourceRizHistories)
        {
            _context.RizMetreUsersHistories.Add(new clsRizMetreUsersHistory
            {
                ID = Guid.NewGuid(),
                RizMetreUsersId = rizMetreIdMap[history.RizMetreUsersId],
                Shomareh = history.Shomareh,
                ShomarehNew = history.ShomarehNew,
                Sharh = history.Sharh,
                Tedad = history.Tedad,
                Tool = history.Tool,
                Arz = history.Arz,
                Ertefa = history.Ertefa,
                Vazn = history.Vazn,
                MeghdarJoz = history.MeghdarJoz,
                Des = history.Des,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        // کپی ضرایب/مقادیر حمل و ارتباط آن‌ها با ریزمتره مبدأ و ریزمتره حمل.
        var sourceHamls = await _context.BarAvordHamls.AsNoTracking()
            .Where(x => x.BarAvordId == sourceId).ToListAsync();
        var hamlIdMap = new Dictionary<Guid, Guid>();
        foreach (var haml in sourceHamls)
        {
            var newHamlId = Guid.NewGuid();
            hamlIdMap[haml.ID] = newHamlId;
            _context.BarAvordHamls.Add(new clsBarAvordHaml
            {
                ID = newHamlId,
                BarAvordId = copy.ID,
                NoeFBId = haml.NoeFBId,
                FBShomareh = haml.FBShomareh,
                FBShomarehHaml = haml.FBShomarehHaml,
                Value = haml.Value,
                ValueBase = haml.ValueBase,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        var sourceHamlIds = hamlIdMap.Keys.ToList();
        var sourceHamlLinks = await _context.BarAvordHamlRizMetres.AsNoTracking()
            .Where(x => sourceHamlIds.Contains(x.BarAvordHamlId)).ToListAsync();
        foreach (var link in sourceHamlLinks)
        {
            if (!rizMetreIdMap.TryGetValue(link.RizMetreId, out var newRizMetreId))
                throw new InvalidOperationException($"ریزمتره حمل {link.RizMetreId} در نسخه گیرنده کپی نشده است.");

            Guid? newSourceRizMetreId = null;
            if (link.SourceRizMetreId.HasValue)
            {
                if (!rizMetreIdMap.TryGetValue(link.SourceRizMetreId.Value, out var mappedSourceId))
                    throw new InvalidOperationException($"ریزمتره مبدأ حمل {link.SourceRizMetreId.Value} در نسخه گیرنده کپی نشده است.");
                newSourceRizMetreId = mappedSourceId;
            }

            _context.BarAvordHamlRizMetres.Add(new clsBarAvordHamlRizMetre
            {
                ID = Guid.NewGuid(),
                BarAvordHamlId = hamlIdMap[link.BarAvordHamlId],
                RizMetreId = newRizMetreId,
                SourceRizMetreId = newSourceRizMetreId,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        var sourceStars = await _context.ItemFBStars.AsNoTracking()
            .Where(x => x.BaravordId == sourceId).ToListAsync();

        foreach (var item in sourceStars)
        {
            _context.ItemFBStars.Add(new clsItemFBStar
            {
                ID = Guid.NewGuid(),
                BaravordId = copy.ID,
                NoeFBId = item.NoeFBId,
                Shomareh = item.Shomareh,
                BahayeVahed = item.BahayeVahed,
                VahedId = item.VahedId,
                Sharh = item.Sharh,
                blnKharidTajhizat = item.blnKharidTajhizat,
                ItemZaribStar = item.ItemZaribStar,
                InsertDateTime = now,
                UserInserter = Guid.Parse(senderUserId)
            });
        }

        var balaSari = await _context.BaravordZaribBalaSaris
            .AsNoTracking().FirstOrDefaultAsync(x => x.BaravordId == sourceId);
        if (balaSari != null)
        {
            _context.BaravordZaribBalaSaris.Add(new clsBaravordZaribBalaSari
            {
                BaravordId = copy.ID,
                Monaghese = balaSari.Monaghese,
                Tarh = balaSari.Tarh
            });
        }

        var manteghe = await _context.BaravordZaribManteghes
            .AsNoTracking().FirstOrDefaultAsync(x => x.BaravordId == sourceId);
        if (manteghe != null)
        {
            _context.BaravordZaribManteghes.Add(new clsBaravordZaribManteghe
            {
                BaravordId = copy.ID,
                OstanId = manteghe.OstanId,
                ShahrId = manteghe.ShahrId,
                BakhshId = manteghe.BakhshId
            });
        }

        await SooratVaziatSpecializedCopy.CopyAsync(
            _context, sourceId, copy.ID, Guid.Parse(senderUserId), now, rizMetreIdMap);

        return copy;
    }

    private async Task GoNextStepAsync(
        clsWorkflowInstance instance,
        string senderUserId,
        List<string>? selectedUsers = null)
    {
        var currentStep = await _context.WorkflowSteps
            .Include(x => x.Users)
            .Include(x => x.Roles)
            .FirstAsync(x => x.ID == instance.CurrentStepId);

        if (currentStep.NextStepId == null)
        {
            instance.Status = WorkflowInstanceStatus.Completed;

            if (instance.Workflow.proccesType == ProccesType.BarAvordAvalieh ||
                instance.Workflow.proccesType == ProccesType.SooratVaziat)
            {
                var finalProjection = await _context.BarAvordProjectionWorkFlows
                    .SingleOrDefaultAsync(x =>
                        x.BarAvordUserId == instance.EntityId &&
                        x.proccesType == instance.Workflow.proccesType &&
                        !x.IsComplete &&
                        x.IsDeleted != true);

                if (finalProjection != null)
                    finalProjection.IsComplete = true;
            }

            if (instance.Workflow.proccesType == ProccesType.BarAvordAvalieh)
            {
                var baravord = await _context.BaravordUsers
                    .FirstOrDefaultAsync(x => x.ID == instance.EntityId);
                if (baravord != null)
                    baravord.Type++;
            }

            await ChangeProjectAccessToReadOnly(instance.EntityId);
            return;
        }

        var nextStep = await _context.WorkflowSteps
            .Include(x => x.Users)
            .Include(x => x.Roles)
            .FirstAsync(x => x.ID == currentStep.NextStepId);

        var users = await ResolveStepReceiversAsync(nextStep, selectedUsers);
        if (users.Count == 0)
            throw new Exception("برای مرحله بعد هیچ گیرنده‌ای تعریف نشده است.");

        // صورت‌وضعیت در هر مرحله نسخه مستقل دارد؛ گردش‌های دیگر همان رفتار قبلی را حفظ می‌کنند.
        if (instance.Workflow.proccesType == ProccesType.SooratVaziat)
        {
            // برای هر مرحله یک گیرنده/نسخه فعال در نظر گرفته می‌شود.
            var nextReceiver = users[0];
            var previousEntityId = instance.EntityId;
            var nextReceiverCopy = await CreateSooratVaziatReceiverCopyAsync(
                previousEntityId, nextReceiver, senderUserId);
            var nextEntityId = nextReceiverCopy.ID;

            await ChangeProjectAccessToReadOnly(previousEntityId);

            // Projection فعال و WorkflowInstance با هم به نسخه جدید منتقل می‌شوند.
            var activeProjection = await _context.BarAvordProjectionWorkFlows
                .SingleOrDefaultAsync(x =>
                    x.BarAvordUserId == previousEntityId &&
                    x.proccesType == ProccesType.SooratVaziat &&
                    !x.IsComplete &&
                    x.IsDeleted != true);

            if (activeProjection == null)
                throw new Exception("Projection فعال صورت‌وضعیت برای انتقال به گیرنده بعدی یافت نشد.");

            activeProjection.BarAvordUserId = nextEntityId;
            instance.EntityId = nextEntityId;
            instance.CurrentStepId = nextStep.ID;

            await SetUserAccess(previousEntityId, senderUserId, ProjectAccessType.View);
            await SetUserAccess(nextEntityId, senderUserId, ProjectAccessType.View);
            await SetUserAccess(nextEntityId, nextReceiver, ProjectAccessType.Edit);

            _context.WorkflowAssignments.Add(new clsWorkflowAssignment
            {
                ID = Guid.NewGuid(),
                WorkflowInstanceId = instance.ID,
                WorkflowStepId = nextStep.ID,
                UserId = nextReceiver,
                AssignedByUserId = senderUserId,
                AssignDate = DateTime.Now,
                IsCompleted = false,
                Result = WorkflowAssignmentResult.Pending
            });

            return;
        }

        instance.CurrentStepId = nextStep.ID;
        await RemoveCurrentAccesses(instance.EntityId);

        foreach (var userId in users)
        {
            _context.WorkflowAssignments.Add(new clsWorkflowAssignment
            {
                ID = Guid.NewGuid(),
                WorkflowInstanceId = instance.ID,
                WorkflowStepId = nextStep.ID,
                UserId = userId,
                AssignedByUserId = senderUserId,
                AssignDate = DateTime.Now,
                IsCompleted = false
            });
        }

        await SetUserAccess(instance.EntityId, senderUserId, ProjectAccessType.View);
        foreach (var userId in users)
            await SetUserAccess(instance.EntityId, userId, ProjectAccessType.Edit);
    }

    private async Task ExecuteActionAsync(
    Guid workflowInstanceId,
    string currentUserId,
    WorkflowAction action,
    string? comment,
    List<string>? selectedUsers = null)
    {
        // اگر فراخواننده از قبل تراکنش باز کرده باشد، همان تراکنش را استفاده می‌کنیم.
        if (_context.Database.CurrentTransaction != null)
        {
            await ExecuteActionCoreAsync(
                workflowInstanceId, currentUserId, action, comment, selectedUsers);
            return;
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);
            try
            {
                await ExecuteActionCoreAsync(
                    workflowInstanceId, currentUserId, action, comment, selectedUsers);
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    private async Task ExecuteActionCoreAsync(
        Guid workflowInstanceId,
        string currentUserId,
        WorkflowAction action,
        string? comment,
        List<string>? selectedUsers)
    {
        var instance = await GetInstance(workflowInstanceId);

        // فقط گردش متناظر با Projection فعال اجازه دریافت اقدام دارد.
        if (instance.EntityType == nameof(clsBaravordUser))
        {
            var currentProjection = await _context.BarAvordProjectionWorkFlows
                .SingleOrDefaultAsync(x =>
                    x.BarAvordUserId == instance.EntityId &&
                    !x.IsComplete);

            if (currentProjection == null ||
                currentProjection.proccesType != instance.Workflow.proccesType)
            {
                throw new Exception("این گردش دیگر گردش جاری برآورد نیست.");
            }
        }

        var currentStepId = instance.CurrentStepId;
        var assignment = await GetCurrentAssignment(
            workflowInstanceId,
            currentStepId,
            currentUserId);

        assignment.IsCompleted = true;
        assignment.CompletedDate = DateTime.Now;
        assignment.Comment = comment;
        assignment.Result = action switch
        {
            WorkflowAction.Submit => WorkflowAssignmentResult.Submitted,
            WorkflowAction.Approve => WorkflowAssignmentResult.Approved,
            WorkflowAction.Revision => WorkflowAssignmentResult.RevisionRequested,
            WorkflowAction.Reject => WorkflowAssignmentResult.Rejected,
            WorkflowAction.Cancel => WorkflowAssignmentResult.Cancelled,
            _ => WorkflowAssignmentResult.Pending
        };

        // در گام انتخاب‌شده برای پیمانکارانِ گردش پیشنهاد قیمت،
        // تأیید اولین پیمانکار کل همین گام را خاتمه می‌دهد.
        // این رفتار به مراحل بعدی (از جمله تأیید کارفرما) تعمیم داده نمی‌شود.
        if (action == WorkflowAction.Approve &&
            instance.Workflow.proccesType == ProccesType.PishnahadGhaimat &&
            instance.CurrentStep.NeedSelectReceiver)
        {
            var otherPendingAssignments = await _context.WorkflowAssignments
                .Where(x =>
                    x.WorkflowInstanceId == instance.ID &&
                    x.WorkflowStepId == currentStepId &&
                    x.ID != assignment.ID &&
                    !x.IsCompleted)
                .ToListAsync();

            var completedAt = DateTime.Now;
            foreach (var otherAssignment in otherPendingAssignments)
            {
                otherAssignment.IsCompleted = true;
                otherAssignment.Result = WorkflowAssignmentResult.Cancelled;
                otherAssignment.CompletedDate = completedAt;
                otherAssignment.Comment = "به دلیل تأیید اولین پیمانکار، مرحله خاتمه یافت.";
            }
        }

        await AddHistory(
            instance,
            currentUserId,
            action,
            comment);

        switch (action)
        {
            case WorkflowAction.Submit:
                await GoNextStepAsync(
                    instance,
                    currentUserId,
                    selectedUsers);
                break;

            case WorkflowAction.Revision:
                await GoPreviousStepAsync(
                    instance,
                    currentUserId);
                break;

            case WorkflowAction.Approve:
                await GoNextStepAsync(
                    instance,
                    currentUserId,
                    selectedUsers);
                break;

            case WorkflowAction.Reject:
                instance.Status = WorkflowInstanceStatus.Rejected;
                break;

            case WorkflowAction.Cancel:
                instance.Status = WorkflowInstanceStatus.Cancelled;
                break;
        }

        await _context.SaveChangesAsync();
    }


    private async Task GoPreviousStepAsync(
        clsWorkflowInstance instance,
        string senderUserId)
    {
        var currentStep = await _context.WorkflowSteps
            .FirstAsync(x => x.ID == instance.CurrentStepId);

        if (currentStep.PreviousStepId == null)
            throw new Exception("مرحله قبلی وجود ندارد.");

        var previousStep = await _context.WorkflowSteps
            .Include(x => x.Users)
            .Include(x => x.Roles)
            .FirstAsync(x => x.ID == currentStep.PreviousStepId);

        instance.CurrentStepId = previousStep.ID;

        await RemoveCurrentAccesses(instance.EntityId);

        // در زمان عودت، ابتدا همان کاربرانی را برگردان که قبلاً همین مرحله
        // را دریافت کرده بودند؛ نقش‌ها نباید باعث ارجاع مجدد به تمام اعضا شوند.
        var users = await _context.WorkflowAssignments
            .Where(x =>
                x.WorkflowInstanceId == instance.ID &&
                x.WorkflowStepId == previousStep.ID)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync();

        if (users.Count == 0)
            users = await GetStepUsers(previousStep);

        if (users.Count == 0)
            throw new Exception("برای مرحله قبلی گیرنده مشخصی ثبت نشده است.");

        foreach (var userId in users)
        {
            _context.WorkflowAssignments.Add(
                new clsWorkflowAssignment
                {
                    ID = Guid.NewGuid(),
                    WorkflowInstanceId = instance.ID,
                    WorkflowStepId = previousStep.ID,
                    UserId = userId,
                    AssignedByUserId = senderUserId,
                    AssignDate = DateTime.Now,
                    IsCompleted = false,
                    Result = WorkflowAssignmentResult.Pending
                });
        }

        await SetUserAccess(
            instance.EntityId,
            senderUserId,
            ProjectAccessType.View);

        foreach (var userId in users)
        {
            await SetUserAccess(
                instance.EntityId,
                userId,
                ProjectAccessType.Edit);
        }
    }


    private async Task RemoveCurrentAccesses(Guid entityId)
    {
        var accesses = await _context.BaravordUserAccesses
            .Where(x =>
                x.BaravordUserId == entityId &&
                x.AccessType == ProjectAccessType.Edit &&
                (x.IsDeleted == false || x.IsDeleted == null))
            .ToListAsync();

        foreach (var access in accesses)
            access.AccessType = ProjectAccessType.View;
    }


    private async Task<clsWorkflowInstance> GetInstance(
    Guid workflowInstanceId)
    {
        var instance = await _context.WorkflowInstances

            .Include(x => x.Workflow)

            .Include(x => x.CurrentStep)
                .ThenInclude(x => x.Users)

            .Include(x => x.CurrentStep)
                .ThenInclude(x => x.Roles)

            .FirstOrDefaultAsync(x => x.ID == workflowInstanceId);

        if (instance == null)
            throw new Exception("گردش کار یافت نشد.");

        if (instance.Status != WorkflowInstanceStatus.Running)
            throw new Exception("گردش کار خاتمه یافته است.");

        return instance;
    }

    private async Task<clsWorkflowAssignment> GetCurrentAssignment(
    Guid workflowInstanceId,
    Guid stepId,
    string currentUserId)
    {
        var assignment = await _context.WorkflowAssignments

            .FirstOrDefaultAsync(x =>

                x.WorkflowInstanceId == workflowInstanceId
                &&

                x.WorkflowStepId == stepId
                &&

                x.UserId == currentUserId
                &&

                !x.IsCompleted);

        if (assignment == null)
            throw new Exception("این مرحله به شما ارجاع نشده است.");

        return assignment;
    }


    private async Task AddHistory(
    clsWorkflowInstance instance,
    string currentUserId,
    WorkflowAction action,
    string? comment)
    {
        clsWorkflowHistory? workflowHistory = await _context.WorkflowHistories
            .Where(x => x.WorkflowInstanceId == instance.ID)
            .OrderByDescending(x => x.ActionDate)
            .FirstOrDefaultAsync();
        int roundNo = 1;
        if (workflowHistory != null)
        {
            roundNo = workflowHistory.RoundNo + 1;
        }

        _context.WorkflowHistories.Add(
            new clsWorkflowHistory
            {
                ID = Guid.NewGuid(),

                WorkflowInstanceId = instance.ID,

                WorkflowStepId = instance.CurrentStepId,

                UserId = currentUserId,

                Action = action,

                Comment = comment,

                ActionDate = DateTime.Now,

                RoundNo = roundNo
            });

        await Task.CompletedTask;
    }


    public async Task<Guid> StartWorkflowAsync(
        Guid workflowId,
        Guid entityId,
        string entityType,
        Guid senderUserId,
        List<string>? selectedUsers = null)
    {
        if (_context.Database.CurrentTransaction != null)
        {
            return await StartWorkflowCoreAsync(
                workflowId, entityId, entityType, senderUserId, selectedUsers);
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);
            try
            {
                var result = await StartWorkflowCoreAsync(
                    workflowId, entityId, entityType, senderUserId, selectedUsers);
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    private async Task<Guid> StartWorkflowCoreAsync(
        Guid workflowId,
        Guid entityId,
        string entityType,
        Guid senderUserId,
        List<string>? selectedUsers)
    {
        var workflow = await _context.Workflows
            .FirstOrDefaultAsync(x =>
                x.ID == workflowId &&
                x.IsActive &&
                x.IsDeleted != true);

        if (workflow == null)
            throw new Exception("گردش کار فعال یافت نشد.");

        // اولین مرحله فعال باید از میان مراحل فعال انتخاب شود.
        var firstStep = await _context.WorkflowSteps
            .Include(x => x.Users)
            .Include(x => x.Roles)
            .Where(x => x.WorkflowId == workflow.ID && x.IsDeleted != true)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.InsertDateTime)
            .FirstOrDefaultAsync();

        if (firstStep == null)
            throw new Exception("برای این گردش هیچ مرحله فعالی تعریف نشده است.");

        if (workflow.proccesType == ProccesType.PishnahadGhaimat)
            firstStep.NeedSelectReceiver = true;

        var now = DateTime.Now;

        // Projection تنها مرجع تشخیص گردش جاری برآورد است.
        if (entityType == nameof(clsBaravordUser))
        {
            var baravordExists = _context.BaravordUsers.Local
                .Any(x => x.ID == entityId)
                || await _context.BaravordUsers
                    .AnyAsync(x => x.ID == entityId);

            if (!baravordExists)
                throw new Exception("برآورد موردنظر یافت نشد.");

            var activeProjections = await _context.BarAvordProjectionWorkFlows
                .Where(x => x.BarAvordUserId == entityId && !x.IsComplete)
                .ToListAsync();

            // شروع مجدد همان گردش در حالی که اجرای قبلی هنوز فعال است، مجاز نیست.
            if (activeProjections.Any(x => x.proccesType == workflow.proccesType))
            {
                var sameProcessRunning = await _context.WorkflowInstances
                    .AnyAsync(x =>
                        x.EntityId == entityId &&
                        x.Status == WorkflowInstanceStatus.Running &&
                        x.Workflow.proccesType == workflow.proccesType);

                if (sameProcessRunning)
                    throw new Exception("این نوع گردش هم‌اکنون برای برآورد در حال اجراست.");
            }

            // گردش‌های قبلی بسته می‌شوند و اجرای بازمانده آن‌ها نیز لغو می‌شود
            // تا گیرندگان قبلی نتوانند روی گردش قدیمی اقدام کنند.
            // تمام اجراهای باز قبلی این برآورد بسته می‌شوند؛ حتی اگر Projection قدیمی نداشته باشند.
            var previousInstances = await _context.WorkflowInstances
                .Where(x =>
                    x.EntityId == entityId &&
                    x.Status != WorkflowInstanceStatus.Completed &&
                    x.Status != WorkflowInstanceStatus.Rejected &&
                    x.Status != WorkflowInstanceStatus.Cancelled)
                .ToListAsync();

            var previousInstanceIds = previousInstances
                .Select(x => x.ID)
                .ToList();

            foreach (var previousInstance in previousInstances)
                previousInstance.Status = WorkflowInstanceStatus.Cancelled;

            if (previousInstanceIds.Count > 0)
            {
                var pendingAssignments = await _context.WorkflowAssignments
                    .Where(x =>
                        previousInstanceIds.Contains(x.WorkflowInstanceId) &&
                        !x.IsCompleted)
                    .ToListAsync();

                foreach (var assignment in pendingAssignments)
                {
                    assignment.IsCompleted = true;
                    assignment.Result = WorkflowAssignmentResult.Cancelled;
                    assignment.CompletedDate = now;
                    assignment.Comment = "به دلیل شروع گردش جدید بسته شد.";
                }
            }

            foreach (var projection in activeProjections)
                projection.IsComplete = true;

            _context.BarAvordProjectionWorkFlows.Add(
                new clsBarAvordProjectionWorkFlow
                {
                    ID = Guid.NewGuid(),
                    BarAvordUserId = entityId,
                    proccesType = workflow.proccesType,
                    IsComplete = false,
                    IsDeleted = false,
                    UserInserter = senderUserId,
                    InsertDateTime = now
                });
        }

        var instance = new clsWorkflowInstance
        {
            ID = Guid.NewGuid(),
            WorkflowId = workflow.ID,
            EntityId = entityId,
            EntityType = entityType,
            CurrentStepId = firstStep.ID,
            Status = WorkflowInstanceStatus.Running,
            UserInserter = senderUserId,
            InsertDateTime = now
        };

        _context.WorkflowInstances.Add(instance);

        await AssignStepAsync(
            instance,
            firstStep,
            senderUserId.ToString(),
            selectedUsers);

        await UpdateProjectAccessAsync(
            entityId,
            firstStep,
            selectedUsers);

        await _context.SaveChangesAsync();

        return instance.ID;
    }

    private async Task AssignStepAsync(
        clsWorkflowInstance instance,
        clsWorkflowStep step,
        string senderUserId,
        List<string>? selectedUsers = null)
    {
        // نقش‌ها فقط فهرست کاربران مجاز برای انتخاب را مشخص می‌کنند؛
        // هیچ‌گاه به‌تنهایی باعث ارجاع خودکار به تمام اعضای نقش نمی‌شوند.
        var users = await ResolveStepReceiversAsync(step, selectedUsers);

        if (users.Count == 0)
            throw new Exception("برای مرحله اول هیچ گیرنده‌ای تعریف نشده است.");

        foreach (var userId in users)
        {
            _context.WorkflowAssignments.Add(
                new clsWorkflowAssignment
                {
                    ID = Guid.NewGuid(),

                    WorkflowInstanceId = instance.ID,

                    WorkflowStepId = step.ID,

                    UserId = userId,

                    AssignedByUserId = senderUserId,

                    AssignDate = DateTime.Now,

                    IsCompleted = false,

                    Result = WorkflowAssignmentResult.Pending
                });
        }
    }

    /// <summary>
    /// گیرندگان ثابت مرحله؛ فقط کاربرانی که مستقیماً در خود مرحله ثبت شده‌اند.
    /// وجود نقش به معنی ارجاع خودکار تمام اعضای آن نقش نیست.
    /// </summary>
    private Task<List<string>> GetStepUsers(clsWorkflowStep step)
    {
        var users = step.Users
            .Select(x => x.UserId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        return Task.FromResult(users);
    }

    /// <summary>
    /// کاربران مجاز برای انتخاب دستی: کاربران صریح مرحله به‌علاوه اعضای نقش‌های
    /// تعریف‌شده به‌عنوان دامنه مجاز انتخاب.
    /// </summary>
    private async Task<List<string>> GetSelectableStepUsersAsync(clsWorkflowStep step)
    {
        var users = (await GetStepUsers(step)).ToHashSet();

        var roleIds = step.Roles
            .Select(x => x.RoleId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        if (roleIds.Count > 0)
        {
            var roleUsers = await _context.UserRoles
                .Where(x => roleIds.Contains(x.RoleId))
                .Select(x => x.UserId)
                .Distinct()
                .ToListAsync();

            users.UnionWith(roleUsers.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        return users.ToList();
    }

    /// <summary>
    /// گیرندگان واقعی مرحله را با توجه به تنظیم انتخاب دستی تعیین می‌کند.
    /// </summary>
    private async Task<List<string>> ResolveStepReceiversAsync(
        clsWorkflowStep step,
        List<string>? selectedUsers)
    {
        if (!step.NeedSelectReceiver)
            return await GetStepUsers(step);

        if (selectedUsers == null || selectedUsers.Count == 0)
            throw new Exception("حداقل یک گیرنده برای این مرحله انتخاب کنید.");

        var allowedUsers = await GetSelectableStepUsersAsync(step);
        var receivers = selectedUsers
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        if (receivers.Count == 0)
            throw new Exception("گیرنده معتبری انتخاب نشده است.");

        if (receivers.Any(x => !allowedUsers.Contains(x)))
            throw new Exception("یکی از گیرندگان انتخاب‌شده در فهرست مجاز این مرحله نیست.");

        return receivers;
    }


    private async Task UpdateProjectAccessAsync(
    Guid entityId,
    clsWorkflowStep step,
    List<string>? selectedUsers = null)
    {
        var accesses = await _context.BaravordUserAccesses
            .Where(x => x.BaravordUserId == entityId)
            .ToListAsync();

        // دسترسی‌های ثبت‌نشده در همین DbContext (مثلاً مالک برآورد تازه‌ساخته‌شده)
        // نیز باید در محاسبه لحاظ شوند تا رکورد تکراری ایجاد نشود.
        var localAccesses = _context.BaravordUserAccesses.Local
            .Where(x =>
                x.BaravordUserId == entityId &&
                accesses.All(dbAccess => dbAccess.ID != x.ID))
            .ToList();

        accesses.AddRange(localAccesses);

        foreach (var access in accesses)
        {
            if (access.AccessType != ProjectAccessType.Owner)
                access.AccessType = ProjectAccessType.View;
        }

        var users = await ResolveStepReceiversAsync(step, selectedUsers);

        foreach (var userId in users)
        {
            var access = accesses
                .FirstOrDefault(x => x.UserId == userId);

            if (access == null)
            {
                _context.BaravordUserAccesses.Add(
                    new clsBaravordUserAccess
                    {
                        ID = Guid.NewGuid(),

                        BaravordUserId = entityId,

                        UserId = userId,

                        AccessType = ProjectAccessType.Edit
                    });
            }
            else
            {
                if (access.AccessType != ProjectAccessType.Owner)
                    access.AccessType = ProjectAccessType.Edit;
            }
        }
    }



    private async Task ChangeProjectAccessToReadOnly(
    Guid entityId)
    {
        var accesses = await _context.BaravordUserAccesses

            .Where(x =>
                x.BaravordUserId == entityId)

            .ToListAsync();

        foreach (var access in accesses)
        {
            if (access.AccessType != ProjectAccessType.Owner)
                access.AccessType = ProjectAccessType.View;
        }
    }

}
