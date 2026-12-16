using Microsoft.EntityFrameworkCore;
using RMS.Models.Entity;

namespace RMS.Services.Workflow;

/// <summary>
/// Copies project-specific estimate data to a receiver's independent Soorat Vaziat.
/// Lookup/configuration rows are deliberately reused; only rows owned by the source
/// BaravordUser are duplicated and all dependent foreign keys are remapped.
/// </summary>
public static class SooratVaziatSpecializedCopy
{
    public static async Task CopyAsync(
        ApplicationDbContext db,
        Guid sourceId,
        Guid targetId,
        Guid userId,
        DateTime now,
        IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        await CopyKhakiAsync(db, sourceId, targetId, userId, now, rizMetreMap);
        await CopyPayKaniAsync(db, sourceId, targetId, userId, now, rizMetreMap);
        await CopyPolVaAbroAsync(db, sourceId, targetId, userId, now, rizMetreMap);
        await CopyBoardsAsync(db, sourceId, targetId, userId, now, rizMetreMap);
        await CopyKhakRiziAsync(db, sourceId, targetId, userId, now, rizMetreMap);
        await CopyTajmieAndConditionLinksAsync(db, sourceId, targetId, userId, now, rizMetreMap);
    }

    private static async Task CopyKhakiAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now, IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        var roots = await db.AmalyateKhakiInfoForBarAvords.AsNoTracking()
            .Where(x => x.BaravordUserId == sourceId).ToListAsync();
        var rootMap = new Dictionary<Guid, Guid>();
        foreach (var x in roots)
        {
            var id = Guid.NewGuid(); rootMap[x.ID] = id;
            db.AmalyateKhakiInfoForBarAvords.Add(new clsAmalyateKhakiInfoForBarAvord
            {
                ID=id, BaravordUserId=targetId, NoeFBId=x.NoeFBId, Type=x.Type,
                FromKM=x.FromKM, ToKM=x.ToKM, Name=x.Name, Value=x.Value, KMNum=x.KMNum,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }

        var rootIds = rootMap.Keys.ToList();
        var details = await db.AmalyateKhakiInfoForBarAvordDetailses.AsNoTracking()
            .Where(x => rootIds.Contains(x.AmalyateKhakiInfoForBarAvordId)).ToListAsync();
        var detailMap = new Dictionary<Guid, Guid>();
        foreach (var x in details)
        {
            var id=Guid.NewGuid(); detailMap[x.ID]=id;
            db.AmalyateKhakiInfoForBarAvordDetailses.Add(new clsAmalyateKhakiInfoForBarAvordDetails
            {
                ID=id, AmalyateKhakiInfoForBarAvordId=rootMap[x.AmalyateKhakiInfoForBarAvordId],
                NoeKhakBardariId=x.NoeKhakBardariId, Value=x.Value, Name=x.Name, boolValue=x.boolValue,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }

        var detailIds=detailMap.Keys.ToList();
        var more=await db.AmalyateKhakiInfoForBarAvordDetailsMores.AsNoTracking()
            .Where(x=>detailIds.Contains(x.AmalyateKhakiInfoForBarAvordDetailsId)).ToListAsync();
        foreach(var x in more)
            db.AmalyateKhakiInfoForBarAvordDetailsMores.Add(new clsAmalyateKhakiInfoForBarAvordDetailsMore
            {
                ID=Guid.NewGuid(), AmalyateKhakiInfoForBarAvordDetailsId=detailMap[x.AmalyateKhakiInfoForBarAvordDetailsId],
                Name=x.Name, Value=x.Value, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });

        var rizDetails=await db.AmalyateKhakiInfoForBarAvordDetailsRizMetres.AsNoTracking()
            .Where(x=>detailIds.Contains(x.AmalyateKhakiInfoForBarAvordDetailsId)).ToListAsync();
        foreach(var x in rizDetails)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreUserId);
            db.AmalyateKhakiInfoForBarAvordDetailsRizMetres.Add(new clsAmalyateKhakiInfoForBarAvordDetailsRizMetre
            {
                ID=Guid.NewGuid(), AmalyateKhakiInfoForBarAvordDetailsId=detailMap[x.AmalyateKhakiInfoForBarAvordDetailsId],
                RizMetreUserId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }

        var moreRoots=await db.AmalyateKhakiInfoForBarAvordMores.AsNoTracking()
            .Where(x=>rootIds.Contains(x.AmalyateKhakiInfoForBarAvordId)).ToListAsync();
        foreach(var x in moreRoots)
            db.AmalyateKhakiInfoForBarAvordMores.Add(new clsAmalyateKhakiInfoForBarAvordMore
            {
                ID=Guid.NewGuid(), AmalyateKhakiInfoForBarAvordId=rootMap[x.AmalyateKhakiInfoForBarAvordId],
                Name=x.Name, Value=x.Value, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });

        var ezafes=await db.AmalyateKhakiInfoForBarAvordEzafeBahas.AsNoTracking()
            .Where(x=>rootIds.Contains(x.AmalyateKhakiInfoForBarAvordId)).ToListAsync();
        var ezafeMap=new Dictionary<Guid,Guid>();
        foreach(var x in ezafes)
        {
            var id=Guid.NewGuid(); ezafeMap[x.ID]=id;
            db.AmalyateKhakiInfoForBarAvordEzafeBahas.Add(new clsAmalyateKhakiInfoForBarAvordEzafeBaha
            {
                ID=id, AmalyateKhakiInfoForBarAvordId=rootMap[x.AmalyateKhakiInfoForBarAvordId],
                NoeKhakBardariEzafeBahaId=x.NoeKhakBardariEzafeBahaId,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var ezafeIds=ezafeMap.Keys.ToList();
        var ezafeRiz=await db.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.AsNoTracking()
            .Where(x=>ezafeIds.Contains(x.AmalyateKhakiInfoForBarAvordEzafeBahaId)).ToListAsync();
        foreach(var x in ezafeRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreUserId);
            db.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.Add(new clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
            {
                ID=Guid.NewGuid(), AmalyateKhakiInfoForBarAvordEzafeBahaId=ezafeMap[x.AmalyateKhakiInfoForBarAvordEzafeBahaId],
                RizMetreUserId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var hamlRiz=await db.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.AsNoTracking()
            .Where(x=>ezafeIds.Contains(x.AmalyateKhakiInfoForBarAvordEzafeBahaId)).ToListAsync();
        foreach(var x in hamlRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreId);
            db.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Add(new clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
            {
                ID=Guid.NewGuid(), AmalyateKhakiInfoForBarAvordEzafeBahaId=ezafeMap[x.AmalyateKhakiInfoForBarAvordEzafeBahaId],
                RizMetreId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyPayKaniAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now, IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        var roots=await db.PayKaniInfoForBarAvords.AsNoTracking().Where(x=>x.BaravordUserId==sourceId).ToListAsync();
        var rootMap=new Dictionary<Guid,Guid>();
        foreach(var x in roots)
        {
            var id=Guid.NewGuid(); rootMap[x.ID]=id;
            db.PayKaniInfoForBarAvords.Add(new clsPayKaniInfoForBarAvord
            {
                ID=id, BaravordUserId=targetId, NoeFBId=x.NoeFBId, Name=x.Name, Value=x.Value,
                Type=x.Type, FromKM=x.FromKM, ToKM=x.ToKM, KMNum=x.KMNum,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var rootIds=rootMap.Keys.ToList();
        var details=await db.PayKaniInfoForBarAvordDetailses.AsNoTracking()
            .Where(x=>rootIds.Contains(x.PayKaniInfoForBarAvordId)).ToListAsync();
        var detailMap=new Dictionary<Guid,Guid>();
        foreach(var x in details)
        {
            var id=Guid.NewGuid(); detailMap[x.ID]=id;
            db.PayKaniInfoForBarAvordDetailses.Add(new clsPayKaniInfoForBarAvordDetails
            {
                ID=id, PayKaniInfoForBarAvordId=rootMap[x.PayKaniInfoForBarAvordId],
                NoeKhakBardariId=x.NoeKhakBardariId, Value=x.Value, Name=x.Name, boolValue=x.boolValue,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var detailIds=detailMap.Keys.ToList();
        var more=await db.PayKaniInfoForBarAvordDetailsMores.AsNoTracking()
            .Where(x=>detailIds.Contains(x.PayKaniInfoForBarAvordDetailsId)).ToListAsync();
        foreach(var x in more)
            db.PayKaniInfoForBarAvordDetailsMores.Add(new clsPayKaniInfoForBarAvordDetailsMore
            {
                ID=Guid.NewGuid(), PayKaniInfoForBarAvordDetailsId=detailMap[x.PayKaniInfoForBarAvordDetailsId],
                Name=x.Name, Value=x.Value, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        var detailRiz=await db.PayKaniInfoForBarAvordDetailsRizMetres.AsNoTracking()
            .Where(x=>detailIds.Contains(x.PayKaniInfoForBarAvordDetailsId)).ToListAsync();
        foreach(var x in detailRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreUserId);
            db.PayKaniInfoForBarAvordDetailsRizMetres.Add(new clsPayKaniInfoForBarAvordDetailsRizMetre
            {
                ID=Guid.NewGuid(), PayKaniInfoForBarAvordDetailsId=detailMap[x.PayKaniInfoForBarAvordDetailsId],
                RizMetreUserId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var moreRoots=await db.PayKaniInfoForBarAvordMores.AsNoTracking()
            .Where(x=>rootIds.Contains(x.PayKaniInfoForBarAvordId)).ToListAsync();
        foreach(var x in moreRoots)
            db.PayKaniInfoForBarAvordMores.Add(new clsPayKaniInfoForBarAvordMore
            {
                ID=Guid.NewGuid(), PayKaniInfoForBarAvordId=rootMap[x.PayKaniInfoForBarAvordId],
                Name=x.Name, Value=x.Value, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        var ezafes=await db.PayKaniInfoForBarAvordEzafeBahas.AsNoTracking()
            .Where(x=>rootIds.Contains(x.PayKaniInfoForBarAvordId)).ToListAsync();
        var ezafeMap=new Dictionary<Guid,Guid>();
        foreach(var x in ezafes)
        {
            var id=Guid.NewGuid(); ezafeMap[x.ID]=id;
            db.PayKaniInfoForBarAvordEzafeBahas.Add(new clsPayKaniInfoForBarAvordEzafeBaha
            {
                ID=id, PayKaniInfoForBarAvordId=rootMap[x.PayKaniInfoForBarAvordId],
                NoeKhakBardariEzafeBahaId=x.NoeKhakBardariEzafeBahaId,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var ezafeIds=ezafeMap.Keys.ToList();
        var ezafeRiz=await db.PayKaniInfoForBarAvordEzafeBahaRizMetres.AsNoTracking()
            .Where(x=>ezafeIds.Contains(x.PayKaniInfoForBarAvordEzafeBahaId)).ToListAsync();
        foreach(var x in ezafeRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreUserId);
            db.PayKaniInfoForBarAvordEzafeBahaRizMetres.Add(new clsPayKaniInfoForBarAvordEzafeBahaRizMetre
            {
                ID=Guid.NewGuid(), PayKaniInfoForBarAvordEzafeBahaId=ezafeMap[x.PayKaniInfoForBarAvordEzafeBahaId],
                RizMetreUserId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyPolVaAbroAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now, IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        var roots=await db.PolVaAbroBarAvords.AsNoTracking().Where(x=>x.BarAvordId==sourceId).ToListAsync();
        var map=new Dictionary<Guid,Guid>();
        foreach(var x in roots)
        {
            var id=Guid.NewGuid(); map[x.ID]=id;
            db.PolVaAbroBarAvords.Add(new clsPolVaAbroBarAvord
            {
                ID=id, BarAvordId=targetId, TedadDahaneh=x.TedadDahaneh, DahaneAbro=x.DahaneAbro,
                HadAksarErtefaKoole=x.HadAksarErtefaKoole, Hs=x.Hs, ZavieBie=x.ZavieBie,
                ToolAbro=x.ToolAbro, X=x.X, Y=x.Y, NoeBanaii=x.NoeBanaii, NahveEjraDal=x.NahveEjraDal,
                PolNum=x.PolNum, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var ids=map.Keys.ToList();
        var riz=await db.PolVaAbroBarAvordRizMetres.AsNoTracking().Where(x=>ids.Contains(x.PolVaAbroBarAvordId)).ToListAsync();
        foreach(var x in riz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreId);
            db.PolVaAbroBarAvordRizMetres.Add(new clsPolVaAbroBarAvordRizMetre
            {
                ID=Guid.NewGuid(), PolVaAbroBarAvordId=map[x.PolVaAbroBarAvordId], RizMetreId=mapped,
                PolDetailType=x.PolDetailType, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var questions=await db.QuesForAbnieFaniValuess.AsNoTracking().Where(x=>ids.Contains(x.PolVaAbroId)).ToListAsync();
        foreach(var x in questions)
            db.QuesForAbnieFaniValuess.Add(new clsQuesForAbnieFaniValues
            {
                ID=Guid.NewGuid(), QuestionForAbnieFaniId=x.QuestionForAbnieFaniId, Value=x.Value,
                ShomarehFBSelectedId=x.ShomarehFBSelectedId, PolVaAbroId=map[x.PolVaAbroId],
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        var dastaks=await db.DastakPolInfos.AsNoTracking().Where(x=>ids.Contains(x.PolVaAbroId)).ToListAsync();
        foreach(var x in dastaks)
            db.DastakPolInfos.Add(new clsDastakPolInfo { PolVaAbroId=map[x.PolVaAbroId], Shomareh=x.Shomareh, ToolW=x.ToolW, Zavie=x.Zavie, hMin=x.hMin });
    }

    private static async Task CopyBoardsAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now, IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        var boards=await db.BarAvordAddedBoards.AsNoTracking().Where(x=>x.BarAvordId==sourceId).ToListAsync();
        var boardMap=new Dictionary<Guid,Guid>();
        foreach(var x in boards)
        {
            var id=Guid.NewGuid(); boardMap[x.ID]=id;
            db.BarAvordAddedBoards.Add(new clsBarAvordAddedBoard
            {
                ID=id, BarAvordId=targetId, NoeFBId=x.NoeFBId, BoardType=x.BoardType, Size=x.Size,
                Material=x.Material, Thickness=x.Thickness, BoardTip=x.BoardTip, PrintType=x.PrintType,
                MeghdarPrintType=x.MeghdarPrintType, Ertefa=x.Ertefa, Arz=x.Arz, Sharh=x.Sharh,
                Tedad=x.Tedad, UsePOP=x.UsePOP, PercentPrintPOP=x.PercentPrintPOP,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var boardIds=boardMap.Keys.ToList();
        var boardRiz=await db.RizMetreForBarAvordAddedBoards.AsNoTracking()
            .Where(x=>boardIds.Contains(x.BarAvordAddedBoardId)).ToListAsync();
        foreach(var x in boardRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreId);
            db.RizMetreForBarAvordAddedBoards.Add(new clsRizMetreForBarAvordAddedBoard
            {
                ID=Guid.NewGuid(), BarAvordAddedBoardId=boardMap[x.BarAvordAddedBoardId], RizMetreId=mapped,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var stands=await db.BarAvordAddedBoardStands.AsNoTracking().Where(x=>x.BarAvordId==sourceId).ToListAsync();
        var standMap=new Dictionary<Guid,Guid>();
        foreach(var x in stands)
        {
            var id=Guid.NewGuid(); standMap[x.ID]=id;
            db.BarAvordAddedBoardStands.Add(new clsBarAvordAddedBoardStand
            {
                ID=id, BarAvordId=targetId, NoeFBId=x.NoeFBId, BoardStandItemId=x.BoardStandItemId,
                Tedad=x.Tedad, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var standIds=standMap.Keys.ToList();
        var standRiz=await db.RizMetreForBarAvordAddedBoardStands.AsNoTracking()
            .Where(x=>standIds.Contains(x.BarAvordAddedBoardStandId)).ToListAsync();
        foreach(var x in standRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreId);
            db.RizMetreForBarAvordAddedBoardStands.Add(new clsRizMetreForBarAvordAddedBoardStand
            {
                ID=Guid.NewGuid(), BarAvordAddedBoardStandId=standMap[x.BarAvordAddedBoardStandId], RizMetreId=mapped,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyKhakRiziAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now, IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        var roots=await db.KhakRiziBarAvords.AsNoTracking().Where(x=>x.BarAvordId==sourceId).ToListAsync();
        var map=new Dictionary<Guid,Guid>();
        foreach(var x in roots)
        {
            var id=Guid.NewGuid(); map[x.ID]=id;
            db.KhakRiziBarAvords.Add(new clsKhakRiziBarAvord
            {
                ID=id, KMNum=x.KMNum, FromKM=x.FromKM, ToKM=x.ToKM, BarAvordId=targetId,
                NoeRah=x.NoeRah, NoeDaneBandi=x.NoeDaneBandi, NoeHajmKhakRizi_Value=x.NoeHajmKhakRizi_Value,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var ids=map.Keys.ToList();
        var riz=await db.KhakRiziBarAvordRizMetres.AsNoTracking().Where(x=>ids.Contains(x.KhakRiziBarAvordId)).ToListAsync();
        foreach(var x in riz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreUserId);
            db.KhakRiziBarAvordRizMetres.Add(new clsKhakRiziBarAvordRizMetre
            {
                ID=Guid.NewGuid(), KhakRiziBarAvordId=map[x.KhakRiziBarAvordId], RizMetreUserId=mapped,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var extras=await db.KhakRiziEzafeBahas.AsNoTracking().Where(x=>ids.Contains(x.KhakRiziBarAvordId)).ToListAsync();
        var extraMap=new Dictionary<Guid,Guid>();
        foreach(var x in extras)
        {
            var id=Guid.NewGuid(); extraMap[x.ID]=id;
            db.KhakRiziEzafeBahas.Add(new clsKhakRiziEzafeBaha
            {
                ID=id, KhakRiziBarAvordId=map[x.KhakRiziBarAvordId], EzafeBahaKhakRiziId=x.EzafeBahaKhakRiziId,
                Meghdar=x.Meghdar, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
        var extraIds=extraMap.Keys.ToList();
        var extraRiz=await db.KhakRiziEzafeBahaRizMetres.AsNoTracking().Where(x=>extraIds.Contains(x.KhakRiziEzafeBahaId)).ToListAsync();
        foreach(var x in extraRiz)
        {
            var mapped = MapRizMetre(rizMetreMap, x.RizMetreUserId);
            db.KhakRiziEzafeBahaRizMetres.Add(new clsKhakRiziEzafeBahaRizMetre
            {
                ID=Guid.NewGuid(), KhakRiziEzafeBahaId=extraMap[x.KhakRiziEzafeBahaId], RizMetreUserId=mapped,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyTajmieAndConditionLinksAsync(
        ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now,
        IReadOnlyDictionary<Guid, Guid> rizMetreMap)
    {
        var timings = await db.GeneralProjectTimings.AsNoTracking()
            .Where(x => x.BaravordUserId == sourceId).ToListAsync();
        foreach (var x in timings)
            db.GeneralProjectTimings.Add(new clsGeneralProjectTiming
            {
                ID = Guid.NewGuid(), BaravordUserId = targetId, StartDate = x.StartDate,
                CountDaies = x.CountDaies, CourseCountDaies = x.CourseCountDaies,
                HolyCourseCountDaies = x.HolyCourseCountDaies,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        var equipment = await db.TajhizKargahDarsads.AsNoTracking()
            .Where(x => x.BarAvordUserId == sourceId).ToListAsync();
        foreach (var x in equipment)
            db.TajhizKargahDarsads.Add(new clsTajhizKargahDarsad
            {
                ID = Guid.NewGuid(), BarAvordUserId = targetId, NoeFB = x.NoeFB,
                Darsad = x.Darsad, Meghdar = x.Meghdar,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        var consultants = await db.BarAvordMoshavers.AsNoTracking()
            .Where(x => x.BarAvordUserId == sourceId).ToListAsync();
        foreach (var x in consultants)
            db.BarAvordMoshavers.Add(new clsBarAvordMoshaver
            {
                ID = Guid.NewGuid(), BarAvordUserId = targetId, MoshaverId = x.MoshaverId,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        var employers = await db.BarAvordKarfarmas.AsNoTracking()
            .Where(x => x.BarAvordUserId == sourceId).ToListAsync();
        foreach (var x in employers)
            db.BarAvordKarfarmas.Add(new clsBarAvordKarfarma
            {
                ID = Guid.NewGuid(), BarAvordUserId = targetId, KarFarmaId = x.KarFarmaId,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        var contractors = await db.BarAvordPaymanKars.AsNoTracking()
            .Where(x => x.BarAvordUserId == sourceId).ToListAsync();
        foreach (var x in contractors)
            db.BarAvordPaymanKars.Add(new clsBarAvordPaymanKar
            {
                ID = Guid.NewGuid(), BarAvordUserId = targetId, PayManKarId = x.PayManKarId,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        var tajmies = await db.BarAvordUserTajmies.AsNoTracking()
            .Where(x => x.BarAvordUserId == sourceId).ToListAsync();
        foreach (var x in tajmies)
            db.BarAvordUserTajmies.Add(new clsBarAvordUserTajmie
            {
                ID = Guid.NewGuid(), BarAvordUserId = targetId,
                TajmieFosoulItemId = x.TajmieFosoulItemId,
                BahayeVahed = x.BahayeVahed, Meghdar = x.Meghdar, BahayeKol = x.BahayeKol,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        var removedBaseItems = await db.ItemHasConditionBaseItemRemoveds.AsNoTracking()
            .Where(x => x.BarAvordId == sourceId).ToListAsync();
        foreach (var x in removedBaseItems)
            db.ItemHasConditionBaseItemRemoveds.Add(new clsItemHasConditionBaseItemRemoved
            {
                ID = Guid.NewGuid(), BarAvordId = targetId,
                RizMetreId = MapRizMetre(rizMetreMap, x.RizMetreId),
                ConditionContextId = x.ConditionContextId,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });

        // ItemFBStar rows are already copied by both existing paths. Match those newly
        // tracked rows by their business key, then remap each star's detailed measures.
        var sourceStars = await db.ItemFBStars.AsNoTracking()
            .Where(x => x.BaravordId == sourceId).ToListAsync();
        var targetStars = db.ItemFBStars.Local
            .Where(x => x.BaravordId == targetId).ToList();
        var starMap = new Dictionary<Guid, Guid>();
        foreach (var sourceStar in sourceStars)
        {
            var targetStar = targetStars.FirstOrDefault(x =>
                x.NoeFBId == sourceStar.NoeFBId &&
                x.Shomareh == sourceStar.Shomareh &&
                x.BahayeVahed == sourceStar.BahayeVahed &&
                x.VahedId == sourceStar.VahedId &&
                x.Sharh == sourceStar.Sharh &&
                x.blnKharidTajhizat == sourceStar.blnKharidTajhizat &&
                x.ItemZaribStar == sourceStar.ItemZaribStar);
            if (targetStar == null)
                throw new InvalidOperationException($"کپی آیتم ستاره‌دار {sourceStar.Shomareh} برای نسخه گیرنده پیدا نشد.");
            targetStars.Remove(targetStar);
            starMap[sourceStar.ID] = targetStar.ID;
        }

        var sourceStarIds = starMap.Keys.ToList();
        var starMeasures = await db.RizMetreStars.AsNoTracking()
            .Where(x => sourceStarIds.Contains(x.ItemFBStarId)).ToListAsync();
        foreach (var x in starMeasures)
            db.RizMetreStars.Add(new clsRizMetreStar
            {
                ID = Guid.NewGuid(), ItemFBStarId = starMap[x.ItemFBStarId],
                Shomareh = x.Shomareh, ShomarehNew = x.ShomarehNew, Sharh = x.Sharh,
                TajmieItem = x.TajmieItem, Tedad = x.Tedad, Tool = x.Tool, Arz = x.Arz,
                Ertefa = x.Ertefa, Vazn = x.Vazn, MeghdarJoz = x.MeghdarJoz, Des = x.Des,
                InsertDateTime = now, UserInserter = userId, IsDeleted = x.IsDeleted
            });
    }

    private static Guid MapRizMetre(IReadOnlyDictionary<Guid, Guid> rizMetreMap, Guid sourceRizMetreId)
        => rizMetreMap.TryGetValue(sourceRizMetreId, out var mapped)
            ? mapped
            : throw new InvalidOperationException($"RizMetre {sourceRizMetreId} was not included in the receiver copy map.");
}
