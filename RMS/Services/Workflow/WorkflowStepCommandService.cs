using Microsoft.EntityFrameworkCore;
using RMS.Interfaces.Workflow;
using RMS.Models.Entity;
using RMS.ViewModels.WorkflowStep;

namespace RMS.Services.Workflow;

public class WorkflowStepCommandService
    : IWorkflowStepCommandService
{

    private readonly ApplicationDbContext _context;


    public WorkflowStepCommandService(
        ApplicationDbContext context)
    {
        _context = context;
    }


    public async Task<Guid> SaveAsync(WorkflowStepVm model)
    {
        if (model.WorkflowId == Guid.Empty)
            throw new Exception("گردش کار مشخص نشده است.");

        if (string.IsNullOrWhiteSpace(model.Title))
            throw new Exception("عنوان مرحله را وارد کنید.");

        if (!model.RoleIds.Any() && !model.UserIds.Any())
            throw new Exception("حداقل یک نقش یا یک کاربر انتخاب کنید.");

        var workflow = await _context.Workflows
            .FirstOrDefaultAsync(x => x.ID == model.WorkflowId);

        if (workflow == null)
            throw new Exception("گردش کار یافت نشد.");

        // مرحله اول بر اساس ترتیب واقعی مراحل فعال تعیین می‌شود؛
        // فرض Order == 1 پس از حذف یا جابه‌جایی مراحل قابل اتکا نیست.
        var firstActiveStepId = await _context.WorkflowSteps
            .Where(x =>
                x.WorkflowId == model.WorkflowId &&
                x.IsDeleted != true)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.InsertDateTime)
            .Select(x => x.ID)
            .FirstOrDefaultAsync();

        bool isFirstStep = model.Id == Guid.Empty
            ? firstActiveStepId == Guid.Empty
            : firstActiveStepId == model.Id;

        if (workflow.proccesType == RMS.Models.Common.EnumForEntity.ProccesType.PishnahadGhaimat &&
            isFirstStep)
        {
            model.NeedSelectReceiver = true;
        }

        bool duplicateTitle = await _context.WorkflowSteps
            .AnyAsync(x =>
                x.WorkflowId == model.WorkflowId &&
                x.Title == model.Title &&
                x.ID != model.Id);

        if (duplicateTitle)
            throw new Exception("عنوان مرحله تکراری است.");

        if (model.IsFinal)
        {
            bool hasFinal = await _context.WorkflowSteps
                .AnyAsync(x =>
                    x.WorkflowId == model.WorkflowId &&
                    x.IsFinal &&
                    x.ID != model.Id);

            if (hasFinal)
                throw new Exception("این گردش قبلاً مرحله پایانی دارد.");
        }

        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                clsWorkflowStep? step;

            #region Insert

            if (model.Id == Guid.Empty)
            {
                int maxOrder = await _context.WorkflowSteps
                    .Where(x => x.WorkflowId == model.WorkflowId)
                    .Select(x => (int?)x.Order)
                    .MaxAsync() ?? 0;

                step = new clsWorkflowStep
                {
                    ID = Guid.NewGuid(),
                    WorkflowId = model.WorkflowId,
                    Title = model.Title.Trim(),
                    Order = maxOrder + 1,
                    AllowReturn = model.AllowReturn,
                    IsFinal = model.IsFinal,
                    NeedSelectReceiver = model.NeedSelectReceiver,
                    WorkflowActionId = (int)workflow.proccesType,
                    InsertDateTime = DateTime.Now,
                    IsDeleted = false
                };

                _context.WorkflowSteps.Add(step);

                await _context.SaveChangesAsync();
            }

            #endregion

            #region Update

            else
            {
                step = await _context.WorkflowSteps
                     .Include(x => x.Roles)
                     .Include(x => x.Users)
                     .FirstOrDefaultAsync(x => x.ID == model.Id);

                if (step == null)
                    throw new Exception("مرحله یافت نشد.");

                step.Title = model.Title.Trim();
                step.AllowReturn = model.AllowReturn;
                step.IsFinal = model.IsFinal;
                step.NeedSelectReceiver = model.NeedSelectReceiver;

                if (step.Roles.Any())
                    _context.WorkflowStepRoles.RemoveRange(step.Roles);

                if (step.Users.Any())
                    _context.WorkflowStepUsers.RemoveRange(step.Users);

                await _context.SaveChangesAsync();
            }

            #endregion

            await SaveReceivers(step.ID, model);

            await UpdateStepRelations(model.WorkflowId);

            await transaction.CommitAsync();

                return step.ID;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    private async Task UpdateStepRelations(Guid workflowId)
    {
        // از ردیابی موجودیت‌ها خودداری می‌کنیم؛ به‌روزرسانی set-based
        // مانع ارسال UPDATE با مقادیر قدیمی ChangeTracker می‌شود.
        var steps = await _context.WorkflowSteps
            .AsNoTracking()
            .Where(x => x.WorkflowId == workflowId &&
                        (x.IsDeleted == false || x.IsDeleted == null))
            .OrderBy(x => x.Order)
            .ThenBy(x => x.InsertDateTime)
            .Select(x => x.ID)
            .ToListAsync();

        for (int i = 0; i < steps.Count; i++)
        {
            Guid? previousStepId = i == 0 ? null : steps[i - 1];
            Guid? nextStepId = i == steps.Count - 1 ? null : steps[i + 1];

            await _context.WorkflowSteps
                .Where(x => x.ID == steps[i])
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.PreviousStepId, previousStepId)
                    .SetProperty(x => x.NextStepId, nextStepId));
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        // تمام عملیات، از بررسی وجود مرحله تا حذف و مرتب‌سازی،
        // باید داخل Execution Strategy اجرا شوند تا تراکنش قابل retry باشد.
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // مرحله باید در ابتدای عملیات وجود داشته باشد.
                var step = await _context.WorkflowSteps
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.ID == id);

                if (step == null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                Guid workflowId = step.WorkflowId;

                // مرحله‌ای که در حال حاضر به‌عنوان مرحله جاری یک نمونه استفاده می‌شود
                // قابل حذف نیست. فیلترهای نرم‌حذف عمداً نادیده گرفته می‌شوند تا
                // نمونه‌های قدیمی نیز مانع حذف ناخواسته شوند.
                bool hasInstances = await _context.WorkflowInstances
                    .IgnoreQueryFilters()
                    .AnyAsync(x => x.CurrentStepId == id);

                if (hasInstances)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // وابستگی‌ها به‌صورت مستقیم و در همان تراکنش حذف می‌شوند.
                // این روش از نگهداری نسخه‌های قدیمی این رکوردها در ChangeTracker
                // و بروز خطای concurrency هنگام SaveChanges جلوگیری می‌کند.
                await _context.WorkflowAssignments
                    .IgnoreQueryFilters()
                    .Where(x => x.WorkflowStepId == id)
                    .ExecuteDeleteAsync();

                await _context.WorkflowStepRoles
                    .IgnoreQueryFilters()
                    .Where(x => x.WorkflowStepId == id)
                    .ExecuteDeleteAsync();

                await _context.WorkflowStepUsers
                    .IgnoreQueryFilters()
                    .Where(x => x.WorkflowStepId == id)
                    .ExecuteDeleteAsync();

                // حذف خود مرحله به‌صورت شرطی؛ اگر درخواست دیگری هم‌زمان آن را
                // حذف کرده باشد، تعداد ردیف‌های حذف‌شده صفر خواهد بود.
                int deletedRows = await _context.WorkflowSteps
                    .IgnoreQueryFilters()
                    .Where(x => x.ID == id)
                    .ExecuteDeleteAsync();

                if (deletedRows == 0)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // اصلاح ترتیب مراحل باقی‌مانده بدون ردیابی و SaveChanges.
                var remainingStepIds = await _context.WorkflowSteps
                    .AsNoTracking()
                    .Where(x => x.WorkflowId == workflowId &&
                                (x.IsDeleted == false || x.IsDeleted == null))
                    .OrderBy(x => x.Order)
                    .ThenBy(x => x.InsertDateTime)
                    .Select(x => x.ID)
                    .ToListAsync();

                for (int i = 0; i < remainingStepIds.Count; i++)
                {
                    int newOrder = i + 1;

                    await _context.WorkflowSteps
                        .Where(x => x.ID == remainingStepIds[i])
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(x => x.Order, newOrder));
                }

                // به‌روزرسانی روابط مراحل نیز در همین تراکنش انجام می‌شود.
                await UpdateStepRelations(workflowId);

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    //public async Task<bool> DeleteAsync(Guid id)
    //{
    //    var step = await _context.WorkflowSteps
    //        .Include(x => x.Roles)
    //        .Include(x => x.Users)
    //        .FirstOrDefaultAsync(x => x.ID == id);

    //    if (step == null)
    //        return false;

    //    await using var transaction =
    //        await _context.Database.BeginTransactionAsync();

    //    //try
    //    //{

    //    // حذف تخصیص‌های وابسته به مرحله
    //    var assignments = await _context.WorkflowAssignments
    //        .Where(x => x.WorkflowStepId == id)
    //        .ToListAsync();

    //    if (assignments.Any())
    //        _context.WorkflowAssignments.RemoveRange(assignments);

    //    if (step.Roles.Any())
    //            _context.WorkflowStepRoles.RemoveRange(step.Roles);

    //        if (step.Users.Any())
    //            _context.WorkflowStepUsers.RemoveRange(step.Users);

    //        Guid workflowId = step.WorkflowId;

    //        _context.WorkflowSteps.Remove(step);

    //        await _context.SaveChangesAsync();

    //        var steps = await _context.WorkflowSteps
    //            .Where(x => x.WorkflowId == workflowId)
    //            .OrderBy(x => x.Order)
    //            .ToListAsync();

    //        int order = 1;

    //        foreach (var item in steps)
    //        {
    //            item.Order = order++;
    //        }

    //        await _context.SaveChangesAsync();

    //        await UpdateStepRelations(step.WorkflowId);

    //        await transaction.CommitAsync();

    //        return true;
    //    //}
    //    //catch
    //    //{
    //        //await transaction.RollbackAsync();
    //        //throw;
    //    //}
    //}

    public async Task MoveUpAsync(Guid id)
    {
        var step = await _context.WorkflowSteps
            .FirstOrDefaultAsync(x => x.ID == id);

        if (step == null)
            return;

        var previous = await _context.WorkflowSteps
            .Where(x =>
                x.WorkflowId == step.WorkflowId &&
                x.Order < step.Order)
            .OrderByDescending(x => x.Order)
            .FirstOrDefaultAsync();

        if (previous == null)
            return;

        int temp = step.Order;
        step.Order = previous.Order;
        previous.Order = temp;

        await _context.SaveChangesAsync();
    }

    public async Task MoveDownAsync(Guid id)
    {
        var step = await _context.WorkflowSteps
            .FirstOrDefaultAsync(x => x.ID == id);

        if (step == null)
            return;

        var next = await _context.WorkflowSteps
            .Where(x =>
                x.WorkflowId == step.WorkflowId &&
                x.Order > step.Order)
            .OrderBy(x => x.Order)
            .FirstOrDefaultAsync();

        if (next == null)
            return;

        int temp = step.Order;
        step.Order = next.Order;
        next.Order = temp;

        await _context.SaveChangesAsync();
    }

    private async Task SaveReceivers(Guid workflowStepId, WorkflowStepVm model)
    {
        if (model.RoleIds.Any())
        {
            foreach (var roleId in model.RoleIds.Distinct())
            {
                _context.WorkflowStepRoles.Add(new clsWorkflowStepRole
                {
                    ID = Guid.NewGuid(),
                    WorkflowStepId = workflowStepId,
                    RoleId = roleId,
                    InsertDateTime = DateTime.Now,
                    IsDeleted = false
                });
            }
        }

        if (model.UserIds.Any())
        {
            foreach (var userId in model.UserIds.Distinct())
            {
                _context.WorkflowStepUsers.Add(new clsWorkflowStepUser
                {
                    ID = Guid.NewGuid(),
                    WorkflowStepId = workflowStepId,
                    UserId = userId,
                    InsertDateTime = DateTime.Now,
                    IsDeleted = false
                });
            }
        }

        await _context.SaveChangesAsync();
    }
}