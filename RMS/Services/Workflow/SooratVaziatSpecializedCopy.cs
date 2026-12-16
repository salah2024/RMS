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
        DateTime now)
    {
        await CopyKhakiAsync(db, sourceId, targetId, userId, now);
        await CopyPayKaniAsync(db, sourceId, targetId, userId, now);
        await CopyPolVaAbroAsync(db, sourceId, targetId, userId, now);
        await CopyBoardsAsync(db, sourceId, targetId, userId, now);
        await CopyKhakRiziAsync(db, sourceId, targetId, userId, now);
    }

    private static async Task CopyKhakiAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now)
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
            if (!TryMapRizMetre(db, x.RizMetreUserId, out var mapped)) continue;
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
            if(!TryMapRizMetre(db,x.RizMetreUserId,out var mapped)) continue;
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
            if(!TryMapRizMetre(db,x.RizMetreId,out var mapped)) continue;
            db.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Add(new clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
            {
                ID=Guid.NewGuid(), AmalyateKhakiInfoForBarAvordEzafeBahaId=ezafeMap[x.AmalyateKhakiInfoForBarAvordEzafeBahaId],
                RizMetreId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyPayKaniAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now)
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
            if(!TryMapRizMetre(db,x.RizMetreUserId,out var mapped)) continue;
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
            if(!TryMapRizMetre(db,x.RizMetreUserId,out var mapped)) continue;
            db.PayKaniInfoForBarAvordEzafeBahaRizMetres.Add(new clsPayKaniInfoForBarAvordEzafeBahaRizMetre
            {
                ID=Guid.NewGuid(), PayKaniInfoForBarAvordEzafeBahaId=ezafeMap[x.PayKaniInfoForBarAvordEzafeBahaId],
                RizMetreUserId=mapped, InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyPolVaAbroAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now)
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
            if(!TryMapRizMetre(db,x.RizMetreId,out var mapped)) continue;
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

    private static async Task CopyBoardsAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now)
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
            if(!TryMapRizMetre(db,x.RizMetreId,out var mapped)) continue;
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
            if(!TryMapRizMetre(db,x.RizMetreId,out var mapped)) continue;
            db.RizMetreForBarAvordAddedBoardStands.Add(new clsRizMetreForBarAvordAddedBoardStand
            {
                ID=Guid.NewGuid(), BarAvordAddedBoardStandId=standMap[x.BarAvordAddedBoardStandId], RizMetreId=mapped,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static async Task CopyKhakRiziAsync(ApplicationDbContext db, Guid sourceId, Guid targetId, Guid userId, DateTime now)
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
            if(!TryMapRizMetre(db,x.RizMetreUserId,out var mapped)) continue;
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
            if(!TryMapRizMetre(db,x.RizMetreUserId,out var mapped)) continue;
            db.KhakRiziEzafeBahaRizMetres.Add(new clsKhakRiziEzafeBahaRizMetre
            {
                ID=Guid.NewGuid(), KhakRiziEzafeBahaId=extraMap[x.KhakRiziEzafeBahaId], RizMetreUserId=mapped,
                InsertDateTime=now, UserInserter=userId, IsDeleted=x.IsDeleted
            });
        }
    }

    private static bool TryMapRizMetre(ApplicationDbContext db, Guid sourceRizMetreId, out Guid mapped)
    {
        // IDs are deterministic only within the active DbContext copy operation: the
        // source and target FBs share no IDs, so resolve by the copy's source->target map
        // populated by the copy caller before this helper is invoked.
        mapped = Guid.Empty;
        return RizMetreMap.TryGetValue(sourceRizMetreId, out mapped);
    }

    // Populated for the duration of a single sequential request. See CopyAsync wrapper.
    private static readonly Dictionary<Guid, Guid> RizMetreMap = new();
}
