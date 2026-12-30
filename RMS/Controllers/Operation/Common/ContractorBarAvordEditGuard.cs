using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.Operation.Common;

public static class ContractorBarAvordEditGuard
{
    // صورت‌وضعیت پیش‌نویس تا پیش از شروع گردش برای پیمانکارِ مالک قابل ویرایش است.
    // پس از شروع گردش، فقط دارنده Assignment فعالِ مرحله جاری حق ویرایش دارد.
    public static async Task<bool> IsReadOnlyAsync(
        ApplicationDbContext context,
        ClaimsPrincipal user,
        Guid barAvordUserId)
    {
        string? userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return true;

        var entity = await context.BaravordUsers
            .AsNoTracking()
            .Where(x => x.ID == barAvordUserId && x.IsDeleted != true)
            .Select(x => new { x.ID, x.Type, x.ParentId, x.UserId })
            .FirstOrDefaultAsync();

        if (entity == null)
            return true;

        bool isContractor = await (
            from userRole in context.UserRoles
            join role in context.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == userId &&
                  (role.NormalizedName == "PEYMANKAR" ||
                   role.Name == "peymankar" ||
                   role.Name == "پیمانکار")
            select userRole.UserId
        ).AnyAsync();

        if ((entity.Type == NoeBarAvord.SooratVaziat || entity.Type == NoeBarAvord.AfzayeshKahesh))
        {
            // صورت‌وضعیت تازه ایجادشده هنوز وارد گردش نشده است؛
            // در این وضعیت مالک پیمانکار باید بتواند در فهرست بها و دستیار کار کند.
            bool hasStartedWorkflow = await context.WorkflowInstances
                .AsNoTracking()
                .AnyAsync(w =>
                    w.EntityId == entity.ID &&
                    w.EntityType == nameof(clsBaravordUser) &&
                    w.Workflow.proccesType == ProccesType.SooratVaziat &&
                    w.IsDeleted != true);

            if (!hasStartedWorkflow)
                return !(isContractor && entity.UserId.ToString() == userId);

            // بعد از شروع گردش، صرف مالکیت نسخه یا داشتن دسترسی مشاهده/ویرایش پروژه کافی نیست.
            // ابتدا باید Projection فعال همین نسخه وجود داشته باشد؛ سپس فقط Assignment
            // تکمیل‌نشده کاربر در مرحله جاری همان WorkflowInstance مجوز ویرایش می‌دهد.
            bool hasActiveProjection = await context.BarAvordProjectionWorkFlows
                .AsNoTracking()
                .AnyAsync(p =>
                    p.BarAvordUserId == entity.ID &&
                    p.proccesType == ProccesType.SooratVaziat &&
                    !p.IsComplete &&
                    p.IsDeleted != true);

            if (!hasActiveProjection)
                return true;

            bool hasCurrentAssignment = await context.WorkflowAssignments
                .AsNoTracking()
                .AnyAsync(a =>
                    a.UserId == userId &&
                    !a.IsCompleted &&
                    a.WorkflowStepId == a.WorkflowInstance.CurrentStepId &&
                    a.WorkflowInstance.EntityId == entity.ID &&
                    a.WorkflowInstance.EntityType == nameof(clsBaravordUser) &&
                    a.WorkflowInstance.Status == WorkflowInstanceStatus.Running &&
                    a.WorkflowInstance.Workflow.proccesType == ProccesType.SooratVaziat &&
                    a.WorkflowInstance.IsDeleted != true);

            return !hasCurrentAssignment;
        }

        if (!isContractor)
            return false;

        if (entity.Type == NoeBarAvord.BarAvord)
        {
            bool hasProposalOrContract = await context.BaravordUsers
                .AsNoTracking()
                .AnyAsync(x => x.ParentId == entity.ID &&
                               (x.Type == NoeBarAvord.PishnahadGhaimat ||
                                x.Type == NoeBarAvord.Gharardad) &&
                               x.IsDeleted != true);

            return hasProposalOrContract;
        }

        return entity.Type == NoeBarAvord.PishnahadGhaimat ||
               entity.Type == NoeBarAvord.Gharardad;
    }
}
