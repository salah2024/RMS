using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.Operation.Common;

public static class ContractorBarAvordEditGuard
{
    // صورت‌وضعیت فقط برای کاربری قابل ویرایش است که Assignment فعالِ
    // مرحله جاری گردش را روی همان نسخه در اختیار دارد.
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
            .Select(x => new { x.ID, x.Type, x.ParentId })
            .FirstOrDefaultAsync();

        if (entity == null)
            return true;

        // برخلاف مالکیت رکورد، فقط وضعیت فعال گردش تعیین‌کننده حق ویرایش است.
        // با ارجاع، Assignment شخص قبلی تکمیل و Assignment گیرنده فعال می‌شود.
        if (entity.Type == NoeBarAvord.SooratVaziat)
        {
            if (!entity.ParentId.HasValue)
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

        bool isContractor = await (
            from userRole in context.UserRoles
            join role in context.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == userId &&
                  (role.NormalizedName == "PEYMANKAR" ||
                   role.Name == "peymankar" ||
                   role.Name == "پیمانکار")
            select userRole.UserId
        ).AnyAsync();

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
