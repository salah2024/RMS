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

        if (!isContractor)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        var currentEntity = await _context.BaravordUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID == contractId && x.IsDeleted != true);

        if (currentEntity == null)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        // Walk up the ParentId chain to find the original estimate and contract.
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

        // When opened from the original estimate, find its proposal/contract descendants.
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

        Guid accessRootId = contract?.ID ?? (estimate?.ID ?? currentEntity.ID);
        bool canAccess =
            (contract != null && contract.UserId == userId) ||
            (estimate != null && estimate.UserId == userId) ||
            await _context.BaravordUserAccesses.AnyAsync(x =>
                (x.BaravordUserId == accessRootId ||
                 (estimate != null && x.BaravordUserId == estimate.ID) ||
                 (contract != null && x.BaravordUserId == contract.ID)) &&
                x.UserId == currentUserId &&
                x.IsDeleted != true) ||
            await _context.WorkflowAssignments.AnyAsync(a =>
                a.WorkflowInstance.EntityId == currentEntity.ID &&
                a.WorkflowInstance.EntityType == nameof(clsBaravordUser) &&
                a.UserId == currentUserId);

        if (!canAccess)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        var tabs = new List<object>();

        if (estimate != null)
        {
            bool estimateReadOnly = await ContractorBarAvordEditGuard.IsReadOnlyAsync(
                _context, User, estimate.ID);
            tabs.Add(new
            {
                id = estimate.ID,
                title = estimate.Name,
                year = estimate.Year,
                type = estimate.Type.ToString(),
                noeFBs = estimate.NoeFBs,
                isEditable = !estimateReadOnly
            });
        }

        if (contract != null)
        {
            var statements = await _context.BaravordUsers
                .AsNoTracking()
                .Where(x => x.ParentId == contract.ID &&
                            x.Type == NoeBarAvord.SooratVaziat &&
                            x.IsDeleted != true)
                .OrderBy(x => x.Num)
                .ThenBy(x => x.InsertDateTime)
                .Select(x => new
                {
                    x.ID, x.Name, x.Year, x.NoeFBs
                })
                .ToListAsync();

            foreach (var statement in statements)
            {
                bool readOnly = await ContractorBarAvordEditGuard.IsReadOnlyAsync(
                    _context, User, statement.ID);
                tabs.Add(new
                {
                    id = statement.ID,
                    title = statement.Name,
                    year = statement.Year,
                    type = NoeBarAvord.SooratVaziat.ToString(),
                    noeFBs = statement.NoeFBs,
                    isEditable = !readOnly
                });
            }
        }

        if (tabs.Count == 0)
            return new JsonResult(new { success = false, items = Array.Empty<object>() });

        return new JsonResult(new
        {
            success = true,
            activeId = currentEntity.ID,
            items = tabs
        });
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
