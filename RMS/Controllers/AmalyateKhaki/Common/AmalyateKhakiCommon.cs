using Azure.Core;
using Microsoft.EntityFrameworkCore;
using RMS.Controllers.AmalyateKhaki.Dto;
using RMS.Controllers.Operation.Common;
using RMS.Controllers.Operation.Dto;
using RMS.Models.Common;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.AmalyateKhaki.Common;

public class AmalyateKhakiCommon
{
    public async Task<bool> SaveEzafeBahaAKh(SaveEzafeBahaAKhDto request, ApplicationDbContext _context)
    {
        long Year = request.Year;
        NoeFehrestBaha NoeFBId = request.NoeFBId;

        clsNoeKhakBardariEzafeBaha? NoeKhB_EB = await _context.NoeKhakBardariEzafeBahas.FirstOrDefaultAsync(x => x.Id == request.NoeKhakBardariEzafeBahaId);
        string strCurrentShomareh = "";
        string? strCondition = "";
        if (NoeKhB_EB != null)
        {
            strCurrentShomareh = NoeKhB_EB.FBItemShomareh;
            strCondition = NoeKhB_EB.Condition;
        }
        else
        {
            return false;
        }
        DateTime Now = DateTime.Now;
        Guid BarAvordUserId = request.BarAvordUserId;

        long Shomareh = 1;
        clsRizMetreUsers? rizMetreUser = await _context.RizMetreUserses.Include(x => x.FB).OrderByDescending(x => x.Shomareh).FirstOrDefaultAsync(x => x.FB.BarAvordId == BarAvordUserId);
        if (rizMetreUser != null)
        {
            Shomareh = rizMetreUser.Shomareh + 1;
        }

        List<long> noeKhB = await _context.NoeKhakBardari_NoeKhakBardariEzafeBahas
              .Where(x => x.NoeKhakBardariEzafeBahaId == request.NoeKhakBardariEzafeBahaId).Select(x => x.NoeKhakBardariId).ToListAsync();


        List<AmalyateKhakiInfoForBarAvordDetailsInsertedDto> lstAKhForBD =
           await _context.AmalyateKhakiInfoForBarAvordDetailsRizMetres.Include(x => x.AmalyateKhakiInfoForBarAvordDetails)
                .ThenInclude(x => x.lstAmalyateKhakiInfoForBarAvordDetailsMore)
                .Include(x => x.AmalyateKhakiInfoForBarAvordDetails).ThenInclude(x => x.NoeKhakBardari)
             .Where(x => x.AmalyateKhakiInfoForBarAvordDetails.AmalyateKhakiInfoForBarAvordId == request.AmalyateKhakiInfoForBarAvordId
                         && noeKhB.Contains(x.AmalyateKhakiInfoForBarAvordDetails.NoeKhakBardariId))
             .Select(x => new AmalyateKhakiInfoForBarAvordDetailsInsertedDto
             {
                 RizMetreId = x.RizMetreUserId,
                 //AmalyateKhakiInfoForBarAvordDetailId = x.AmalyateKhakiInfoForBarAvordDetailsId,
                 //AmalyateKhakiInfoForBarAvordId = x.AmalyateKhakiInfoForBarAvordDetails.AmalyateKhakiInfoForBarAvordId,
                 NoeKhakBardariId = x.AmalyateKhakiInfoForBarAvordDetails.NoeKhakBardariId,
                 NoeKhakBardariName = x.AmalyateKhakiInfoForBarAvordDetails.NoeKhakBardari.Title,
                 FBShomareh = x.AmalyateKhakiInfoForBarAvordDetails.NoeKhakBardari.FBItemShomareh,
                 lstAmalyateKhakiInfoForBarAvordDetailsMore = x.AmalyateKhakiInfoForBarAvordDetails.lstAmalyateKhakiInfoForBarAvordDetailsMore.ToList()
             }).ToListAsync();



        clsAmalyateKhakiInfoForBarAvordEzafeBaha amalyateKhakiInfoForBarAvordEzafeBaha = new clsAmalyateKhakiInfoForBarAvordEzafeBaha
        {
            AmalyateKhakiInfoForBarAvordId = request.AmalyateKhakiInfoForBarAvordId,
            NoeKhakBardariEzafeBahaId = NoeKhB_EB.Id,
            InsertDateTime = Now
        };
        _context.AmalyateKhakiInfoForBarAvordEzafeBahas.Add(amalyateKhakiInfoForBarAvordEzafeBaha);

        clsFB? FB = await _context.FBs.FirstOrDefaultAsync(x => x.BarAvordId == BarAvordUserId && x.Shomareh == strCurrentShomareh && x.NoeFBId == NoeFBId);
        Guid gFBId = new Guid();
        if (FB != null)
        {
            gFBId = FB.ID;
        }
        else
        {
            clsFB newFB = new clsFB
            {
                BarAvordId = BarAvordUserId,
                InsertDateTime = Now,
                Shomareh = strCurrentShomareh,
                NoeFBId = NoeFBId
            };
            _context.FBs.Add(newFB);
            gFBId = newFB.ID;
            FB = newFB;
        }


        List<clsItemsRelatedToItemHaml> lstRelatedToItemHaml = await _context.ItemsRelatedToItemHamls.Where(x => x.NoeFB == NoeFBId && x.Year == Year).ToListAsync();

        foreach (var item in lstAKhForBD)
        {
            decimal? MeghdarJoz = 0;
            clsAmalyateKhakiInfoForBarAvordDetailsMore? AmalyateKhakiInfoForBarAvordDetailsMore = null;
            switch (strCondition)
            {
                case "z*m":
                    {
                        AmalyateKhakiInfoForBarAvordDetailsMore =
                                            item.lstAmalyateKhakiInfoForBarAvordDetailsMore.FirstOrDefault(x => x.Name.ToLower() == "haml");
                        if (AmalyateKhakiInfoForBarAvordDetailsMore != null)
                        {
                            MeghdarJoz = AmalyateKhakiInfoForBarAvordDetailsMore.Value;
                            clsRizMetreUsers RizMetre = new clsRizMetreUsers();
                            RizMetre.Shomareh = Shomareh++;
                            RizMetre.Sharh = item.NoeKhakBardariName + " - " + "پخش در محل دپو";
                            RizMetre.Tedad = null;
                            RizMetre.Tool = null;
                            RizMetre.Arz = null;
                            RizMetre.Ertefa = null;
                            RizMetre.Vazn = null;
                            RizMetre.Des = "شماره آیتم اصلی: " + item.FBShomareh.Trim();
                            RizMetre.FBId = gFBId;
                            RizMetre.OperationsOfHamlId = 1;
                            RizMetre.Type = "2";
                            RizMetre.ForItem = "";
                            RizMetre.UseItem = "";
                            RizMetre.MeghdarJoz = MeghdarJoz;
                            _context.RizMetreUserses.Add(RizMetre);


                            clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                                = new clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                                {
                                    AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID,
                                    RizMetreUserId = RizMetre.ID
                                };
                            _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre);


                            //Start///////////////////////
                            ////////////حمل///////////////
                            //////////////////////////////
                            ///آیتم های حمل درج میگردد
                            ///

                            string FBShomareh = item.FBShomareh.Trim();
                            SaveHamlDto requestSaveHaml = new SaveHamlDto
                            {
                                BarAvordUserId = BarAvordUserId,

                                SourceRizMetreId = RizMetre.ID,
                                Year = Year,
                                ItemFBShomareh = FBShomareh,
                                NoeFBId = NoeFBId,
                                Shomareh = RizMetre.Shomareh,
                                MeghdarJoz = MeghdarJoz,
                                LevelNumber = 1,
                            };
                            List<Guid> lstRMHaml = await HamlCommon.SaveHaml(requestSaveHaml, _context);

                            clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
                                = new clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
                                {
                                    AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID
                                };

                            foreach (var RMHaml in lstRMHaml)
                            {
                                AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre.RizMetreId = RMHaml;
                                _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre);
                            }

                        }
                        break;
                    }
                case "(z+y)*m":
                    {
                        //decimal? d1 = 0;
                        //decimal? d2 = 0;
                        AmalyateKhakiInfoForBarAvordDetailsMore =
                                     item.lstAmalyateKhakiInfoForBarAvordDetailsMore.FirstOrDefault(x => x.Name.ToLower() == "haml");
                        if (AmalyateKhakiInfoForBarAvordDetailsMore != null)
                        {
                            MeghdarJoz = AmalyateKhakiInfoForBarAvordDetailsMore.Value;
                            clsRizMetreUsers RizMetre = new clsRizMetreUsers();
                            RizMetre.Shomareh = Shomareh++;
                            RizMetre.Sharh = item.NoeKhakBardariName + " - " + "بارگیری جهت حمل به دپو";
                            RizMetre.Tedad = null;
                            RizMetre.Tool = null;
                            RizMetre.Arz = null;
                            RizMetre.Ertefa = null;
                            RizMetre.Vazn = null;
                            RizMetre.Des = "شماره آیتم اصلی: " + item.FBShomareh.Trim();
                            RizMetre.FBId = gFBId;
                            RizMetre.OperationsOfHamlId = 1;
                            RizMetre.Type = "2";
                            RizMetre.ForItem = "";
                            RizMetre.UseItem = "";
                            RizMetre.MeghdarJoz = MeghdarJoz;
                            _context.RizMetreUserses.Add(RizMetre);

                            clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                                = new clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                                {
                                    AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID,
                                    RizMetreUserId = RizMetre.ID
                                };
                            _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre);
                        }


                        AmalyateKhakiInfoForBarAvordDetailsMore =
                                     item.lstAmalyateKhakiInfoForBarAvordDetailsMore.FirstOrDefault(x => x.Name.ToLower() == "reusehajm");
                        if (AmalyateKhakiInfoForBarAvordDetailsMore != null)
                        {
                            MeghdarJoz = AmalyateKhakiInfoForBarAvordDetailsMore.Value;
                            clsRizMetreUsers RizMetre = new clsRizMetreUsers();
                            RizMetre.Shomareh = Shomareh++;
                            RizMetre.Sharh = item.NoeKhakBardariName + " - " + "بارگیری جهت حمل به خاکریزی";
                            RizMetre.Tedad = null;
                            RizMetre.Tool = null;
                            RizMetre.Arz = null;
                            RizMetre.Ertefa = null;
                            RizMetre.Vazn = null;
                            RizMetre.Des = "شماره آیتم اصلی: " + item.FBShomareh.Trim();
                            RizMetre.FBId = gFBId;
                            RizMetre.OperationsOfHamlId = 1;
                            RizMetre.Type = "2";
                            RizMetre.ForItem = "";
                            RizMetre.UseItem = "";
                            RizMetre.MeghdarJoz = MeghdarJoz;
                            _context.RizMetreUserses.Add(RizMetre);


                            clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                                = new clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                                {
                                    AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID,
                                    RizMetreUserId = RizMetre.ID
                                };
                            _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre);

                            //Start///////////////////////
                            ////////////حمل///////////////
                            //////////////////////////////
                            ///آیتم های حمل درج میگردد
                            ///

                            string FBShomareh = item.FBShomareh.Trim();
                            SaveHamlDto requestSaveHaml = new SaveHamlDto
                            {
                                BarAvordUserId = BarAvordUserId,

                                SourceRizMetreId = RizMetre.ID,
                                Year = Year,
                                ItemFBShomareh = FBShomareh,
                                NoeFBId = NoeFBId,
                                Shomareh = RizMetre.Shomareh,
                                MeghdarJoz = MeghdarJoz,
                                LevelNumber = 1,
                            };
                            List<Guid> lstRMHaml = await HamlCommon.SaveHaml(requestSaveHaml, _context);

                            clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
                                = new clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
                                {
                                    AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID
                                };

                            foreach (var RMHaml in lstRMHaml)
                            {
                                AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre.RizMetreId = RMHaml;
                                _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre);
                            }

                            await _context.SaveChangesAsync();

                        }
                        //if (d1 != 0 || d2 != 0)
                        //{
                        //    MeghdarJoz = (d1 == 0 ? 1 : d1) * (d2 == 0 ? 1 : d2);
                        //    break;
                        //}

                        //if (d1 != 0 && d2 != 0)
                        //{
                        //    MeghdarJoz = d1 + d2;
                        //}
                        break;
                    }
                case "x*y":
                    {


                        clsRizMetreUsers RizMetre = new clsRizMetreUsers();
                        RizMetre.Shomareh = Shomareh++;
                        RizMetre.Sharh = item.NoeKhakBardariName;
                        RizMetre.Tedad = null;
                        RizMetre.Tool = null;
                        RizMetre.Arz = null;
                        RizMetre.Ertefa = null;
                        RizMetre.Vazn = null;
                        RizMetre.Des = "شماره آیتم اصلی: " + item.FBShomareh.Trim();
                        RizMetre.FBId = gFBId;
                        RizMetre.OperationsOfHamlId = 1;
                        RizMetre.Type = "2";
                        RizMetre.ForItem = "";
                        RizMetre.UseItem = "";
                        RizMetre.MeghdarJoz = null;
                        _context.RizMetreUserses.Add(RizMetre);

                        clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                            = new clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre
                            {
                                AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID,
                                RizMetreUserId = RizMetre.ID
                            };
                        _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaRizMetre);

                        //Start///////////////////////
                        ////////////حمل///////////////
                        //////////////////////////////
                        ///آیتم های حمل درج میگردد
                        ///

                        string FBShomareh = item.FBShomareh.Trim();
                        SaveHamlDto requestSaveHaml = new SaveHamlDto
                        {
                            BarAvordUserId = BarAvordUserId,

                            SourceRizMetreId = RizMetre.ID,
                            Year = Year,
                            ItemFBShomareh = FBShomareh,
                            NoeFBId = NoeFBId,
                            Shomareh = RizMetre.Shomareh,
                            MeghdarJoz = null,
                            LevelNumber = 1,
                        };
                        List<Guid> lstRMHaml = await HamlCommon.SaveHaml(requestSaveHaml, _context);

                        clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
                            = new clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
                            {
                                AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID
                            };

                        foreach (var RMHaml in lstRMHaml)
                        {
                            AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre.RizMetreId = RMHaml;
                            _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre);
                        }
                        break;
                    }
            }



            //await _context.SaveChangesAsync();

            ///آیتم های حمل درج میگردد
            //bool blnHasHaml = false;
            //clsItemsRelatedToItemHaml? itemsRelatedToItemHaml = lstRelatedToItemHaml.FirstOrDefault(x => x.ItemFB.Trim() == FBShomareh);
            //string strItemHamlFB = "";
            //if (itemsRelatedToItemHaml != null)
            //{
            //    strItemHamlFB = itemsRelatedToItemHaml.ItemHamlFB.Trim();
            //    blnHasHaml = true;
            //}

            //if (blnHasHaml)
            //{
            //    clsFB? FBHaml = _context.FBs.FirstOrDefault(x => x.BarAvordId == BarAvordUserId && x.Shomareh == strItemHamlFB && x.NoeFBId == NoeFBId);
            //    Guid gFBIdHaml = new Guid();
            //    if (FBHaml != null)
            //    {
            //        gFBIdHaml = FBHaml.ID;
            //    }
            //    else
            //    {
            //        clsFB newFBHaml = new clsFB
            //        {
            //            BarAvordId = BarAvordUserId,
            //            InsertDateTime = Now,
            //            Shomareh = strItemHamlFB,
            //            NoeFBId = NoeFBId
            //        };
            //        _context.FBs.Add(newFBHaml);
            //        gFBIdHaml = newFBHaml.ID;
            //    }

            //    ///
            //    ///درج ریز متره
            //    ///

            //    clsRizMetreUsers RizMetre = new clsRizMetreUsers();
            //    RizMetre.Shomareh = Shomareh++;
            //    RizMetre.Sharh = " - حمل " + item.NoeKhakBardariName;
            //    RizMetre.Tedad = null;
            //    RizMetre.Tool = null;
            //    RizMetre.Arz = null;
            //    RizMetre.Ertefa = null;
            //    RizMetre.Vazn = null;
            //    RizMetre.Des = "";
            //    RizMetre.FBId = gFBIdHaml;
            //    RizMetre.OperationsOfHamlId = 1;
            //    RizMetre.Type = "3";
            //    RizMetre.ForItem = "";
            //    RizMetre.UseItem = "";
            //    RizMetre.MeghdarJoz = MeghdarJoz;
            //    _context.RizMetreUserses.Add(RizMetre);

            //    clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
            //        = new clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre
            //        {
            //            AmalyateKhakiInfoForBarAvordEzafeBahaId = amalyateKhakiInfoForBarAvordEzafeBaha.ID,
            //            RizMetreId = RizMetre.ID
            //        };
            //    _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Add(AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre);
            //}
        }

        /////////////////////////////////////
        //////دریافت جمع ریزمتره های جاری///
        /////////////////////////////////////

        return true;
    }

    public async Task<bool> DeleteAmalyateKhakiInfoForBarAvord(DeleteKhakBardariInfoForBarAvordDto request, clsAmalyateKhakiInfoForBarAvord? currentAmalyateKhakiInfoForBarAvord, ApplicationDbContext _context)
    {
        if (currentAmalyateKhakiInfoForBarAvord == null)
            return false;

        Guid operationId = currentAmalyateKhakiInfoForBarAvord.ID;

        var details = await _context.AmalyateKhakiInfoForBarAvordDetailses
            .Where(x => x.AmalyateKhakiInfoForBarAvordId == operationId)
            .ToListAsync();
        var detailIds = details.Select(x => x.ID).ToList();

        var detailMore = await _context.AmalyateKhakiInfoForBarAvordDetailsMores
            .Where(x => detailIds.Contains(x.AmalyateKhakiInfoForBarAvordDetailsId))
            .ToListAsync();
        var detailRizLinks = await _context.AmalyateKhakiInfoForBarAvordDetailsRizMetres
            .Where(x => detailIds.Contains(x.AmalyateKhakiInfoForBarAvordDetailsId))
            .ToListAsync();
        var detailRizIds = detailRizLinks.Select(x => x.RizMetreUserId).Distinct().ToList();
        var detailRizRows = await _context.RizMetreUserses
            .Where(x => detailRizIds.Contains(x.ID))
            .ToListAsync();

        // هر ریزمتره خاکبرداری ممکن است مبدأ یک یا چند رکورد حمل باشد.
        // قبل از حذف ریزمتره مبدأ، تمام FKهای SourceRizMetreId باید حذف شوند.
        var detailSourceHamlLinks = detailRizIds.Count == 0
            ? new List<clsBarAvordHamlRizMetre>()
            : await _context.BarAvordHamlRizMetres
                .Where(x => x.SourceRizMetreId.HasValue && detailRizIds.Contains(x.SourceRizMetreId.Value))
                .ToListAsync();

        // اگر یکی از ریزمتره‌های در حال حذف، خودِ آیتم حمل باشد،
        // لینک‌های اشاره‌کننده به RizMetreId آن نیز باید حذف شوند.
        var detailTransportHamlLinks = detailRizIds.Count == 0
            ? new List<clsBarAvordHamlRizMetre>()
            : await _context.BarAvordHamlRizMetres
                .Where(x => detailRizIds.Contains(x.RizMetreId))
                .ToListAsync();

        var detailHamlLinksToDelete = detailSourceHamlLinks
            .Concat(detailTransportHamlLinks)
            .GroupBy(x => x.ID)
            .Select(g => g.First())
            .ToList();

        _context.BarAvordHamlRizMetres.RemoveRange(detailHamlLinksToDelete);
        _context.AmalyateKhakiInfoForBarAvordDetailsMores.RemoveRange(detailMore);
        _context.AmalyateKhakiInfoForBarAvordDetailsRizMetres.RemoveRange(detailRizLinks);

        // حذف لینک‌ها را قبل از DELETE ریزمتره‌ها در دیتابیس قطعی می‌کنیم.
        if (detailHamlLinksToDelete.Count > 0)
            await _context.SaveChangesAsync();

        _context.RizMetreUserses.RemoveRange(detailRizRows);
        _context.AmalyateKhakiInfoForBarAvordDetailses.RemoveRange(details);

        var operationMore = await _context.AmalyateKhakiInfoForBarAvordMores
            .Where(x => x.AmalyateKhakiInfoForBarAvordId == operationId)
            .ToListAsync();
        _context.AmalyateKhakiInfoForBarAvordMores.RemoveRange(operationMore);

        var extraBahaRows = await _context.AmalyateKhakiInfoForBarAvordEzafeBahas
            .Where(x => x.AmalyateKhakiInfoForBarAvordId == operationId)
            .ToListAsync();
        var extraBahaIds = extraBahaRows.Select(x => x.ID).ToList();

        var extraRizLinks = await _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres
            .Where(x => extraBahaIds.Contains(x.AmalyateKhakiInfoForBarAvordEzafeBahaId))
            .ToListAsync();
        var extraHamlLinks = await _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres
            .Where(x => extraBahaIds.Contains(x.AmalyateKhakiInfoForBarAvordEzafeBahaId))
            .ToListAsync();
        var extraRizIds = extraRizLinks.Select(x => x.RizMetreUserId)
            .Concat(extraHamlLinks.Select(x => x.RizMetreId))
            .Distinct()
            .ToList();
        var extraRizRows = await _context.RizMetreUserses
            .Where(x => extraRizIds.Contains(x.ID))
            .ToListAsync();

        // پاک‌سازی ارتباط حمل برای ریزمتره‌های اضافه‌بها نیز ضروری است؛
        // در غیر این صورت FK_SourceRizMetreId مانع حذف آن‌ها خواهد شد.
        var extraSourceHamlLinks = extraRizIds.Count == 0
            ? new List<clsBarAvordHamlRizMetre>()
            : await _context.BarAvordHamlRizMetres
                .Where(x => x.SourceRizMetreId.HasValue && extraRizIds.Contains(x.SourceRizMetreId.Value))
                .ToListAsync();

        var extraTransportHamlLinks = extraRizIds.Count == 0
            ? new List<clsBarAvordHamlRizMetre>()
            : await _context.BarAvordHamlRizMetres
                .Where(x => extraRizIds.Contains(x.RizMetreId))
                .ToListAsync();

        var extraHamlLinksToDelete = extraSourceHamlLinks
            .Concat(extraTransportHamlLinks)
            .GroupBy(x => x.ID)
            .Select(g => g.First())
            .ToList();

        _context.BarAvordHamlRizMetres.RemoveRange(extraHamlLinksToDelete);
        _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.RemoveRange(extraRizLinks);
        _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.RemoveRange(extraHamlLinks);

        if (extraHamlLinksToDelete.Count > 0)
            await _context.SaveChangesAsync();

        _context.RizMetreUserses.RemoveRange(extraRizRows);
        _context.AmalyateKhakiInfoForBarAvordEzafeBahas.RemoveRange(extraBahaRows);

        return true;
    }

    public async Task<bool> DeleteAmalyateKhakiInfoEBForBarAvord(DeleteEzafeBahaAKhDto request, ApplicationDbContext _context)
    {
        try
        {

            List<long> noeKhB = await _context.NoeKhakBardari_NoeKhakBardariEzafeBahas
                                .Where(x => x.NoeKhakBardariEzafeBahaId == request.NoeKhakBardariEzafeBahaId).Select(x => x.NoeKhakBardariId).ToListAsync();

            clsAmalyateKhakiInfoForBarAvordEzafeBaha? amalyateKhakiInfoForBarAvordEzafeBaha = await
                _context.AmalyateKhakiInfoForBarAvordEzafeBahas.FirstOrDefaultAsync(x => x.NoeKhakBardariEzafeBahaId == request.NoeKhakBardariEzafeBahaId
                                                                            && x.AmalyateKhakiInfoForBarAvordId == request.AmalyateKhakiInfoForBarAvordId);


            if (amalyateKhakiInfoForBarAvordEzafeBaha != null)
            {
                _context.AmalyateKhakiInfoForBarAvordEzafeBahas.Remove(amalyateKhakiInfoForBarAvordEzafeBaha);

                List<clsAmalyateKhakiInfoForBarAvordEzafeBahaRizMetre> lstlstAKhForBERizMetre =
                    await _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.Where(x => x.AmalyateKhakiInfoForBarAvordEzafeBahaId == amalyateKhakiInfoForBarAvordEzafeBaha.ID).ToListAsync();

                _context.AmalyateKhakiInfoForBarAvordEzafeBahaRizMetres.RemoveRange(lstlstAKhForBERizMetre);

                List<Guid> lstRMIds = lstlstAKhForBERizMetre.Select(x => x.RizMetreUserId).ToList();
                List<clsRizMetreUsers> lstRM = await _context.RizMetreUserses.Where(x => lstRMIds.Contains(x.ID)).ToListAsync();
                _context.RizMetreUserses.RemoveRange(lstRM);

                List<clsAmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetre> lstAKhHamlRizMetre = await
                    _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.Where(x => x.AmalyateKhakiInfoForBarAvordEzafeBahaId == amalyateKhakiInfoForBarAvordEzafeBaha.ID).ToListAsync();
                _context.AmalyateKhakiInfoForBarAvordEzafeBahaHamlRizMetres.RemoveRange(lstAKhHamlRizMetre);

                List<clsRizMetreUsers> lstRizMetreHaml = await _context.RizMetreUserses.Where(x => lstAKhHamlRizMetre.Select(x => x.RizMetreId).Contains(x.ID)).ToListAsync();
                _context.RizMetreUserses.RemoveRange(lstRizMetreHaml);
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

}
