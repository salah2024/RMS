using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.Operation.Common;

public static class ContractorBarAvordEditGuard
{
    // Returns true only when a contractor is attempting to change a historical
    // estimate/statement. Other roles retain their existing behavior.
    public static async Task<bool> IsReadOnlyAsync(
        ApplicationDbContext context,
        ClaimsPrincipal user,
        Guid barAvordUserId)
    {
        string? userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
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

        if (!isContractor)
            return false;

        var entity = await context.BaravordUsers
            .AsNoTracking()
            .Where(x => x.ID == barAvordUserId && x.IsDeleted != true)
            .Select(x => new { x.ID, x.Type, x.ParentId })
            .FirstOrDefaultAsync();

        if (entity == null)
            return true;

        if (entity.Type == NoeBarAvord.SooratVaziat)
        {
            if (!entity.ParentId.HasValue)
                return true;

            // Only the latest statement under a contract can be edited.
            Guid latestStatementId = await context.BaravordUsers
                .AsNoTracking()
                .Where(x => x.ParentId == entity.ParentId &&
                            x.Type == NoeBarAvord.SooratVaziat &&
                            x.IsDeleted != true)
                .OrderByDescending(x => x.Num)
                .ThenByDescending(x => x.InsertDateTime)
                .Select(x => x.ID)
                .FirstOrDefaultAsync();

            if (latestStatementId != entity.ID)
                return true;

            // Creating a projection means the statement has been referred into workflow.
            // From that moment onward the contractor must not edit or delete it,
            // regardless of whether the workflow is currently running or completed.
            bool hasBeenReferred = await context.BarAvordProjectionWorkFlows
                .AsNoTracking()
                .AnyAsync(x => x.BarAvordUserId == entity.ID && x.IsDeleted != true);

            // هر نسخه ناظری به‌عنوان فرزند مستقیم صورت‌وضعیت اصلی ثبت می‌شود؛
            // وجود حتی یک نسخه مستقل، صورت‌وضعیت اصلی پیمانکار را قفل می‌کند.
            bool hasObserverCopies = await context.BaravordUsers
                .AsNoTracking()
                .AnyAsync(x =>
                    x.ParentId == entity.ParentId &&
                    x.Num == await context.BaravordUsers
                        .Where(original => original.ID == entity.ID)
                        .Select(original => original.Num)
                        .FirstOrDefaultAsync() &&
                    x.UserId != await context.BaravordUsers
                        .Where(original => original.ID == entity.ID)
                        .Select(original => original.UserId)
                        .FirstOrDefaultAsync() &&
                    x.Type == NoeBarAvord.SooratVaziat &&
                    x.IsDeleted != true);

            return hasBeenReferred || hasObserverCopies;
        }

        if (entity.Type == NoeBarAvord.BarAvord)
        {
            // Once the estimate has entered the price-proposal/contract chain,
            // it becomes historical and must no longer accept edits.
            bool hasProposalOrContract = await context.BaravordUsers
                .AsNoTracking()
                .AnyAsync(x => x.ParentId == entity.ID &&
                               (x.Type == NoeBarAvord.PishnahadGhaimat ||
                                x.Type == NoeBarAvord.Gharardad) &&
                               x.IsDeleted != true);

            return hasProposalOrContract;
        }

        // Proposal and contract records are not editable through historical tabs.
        return entity.Type == NoeBarAvord.PishnahadGhaimat ||
               entity.Type == NoeBarAvord.Gharardad;
    }
}
