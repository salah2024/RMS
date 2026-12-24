using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using RMS.Controllers.BarAvordUser.Common;
using RMS.Controllers.BaseInfo.Dto;
using RMS.Controllers.PaymanKar.Common;
using RMS.Controllers.PaymanKar.Dto;
using RMS.Controllers.Report.RizMetre.Dto.BaravordFullPdf;
using RMS.Controllers.Report.RizMetre.Dto.FosoulForBarAvord;
using RMS.Controllers.Report.RizMetre.Dto.RizMetre;
using RMS.Controllers.Report.RizMetre.Dto.FB;
using RMS.Controllers.Report.RizMetre.Dto.Financial;
using RMS.Models.Common;
using RMS.Models.Common.Dto;
using RMS.Models.Entity;
using static RMS.Models.Common.EnumForEntity;
using QuestPDF.Helpers;

namespace RMS.Controllers.Report.RizMetre
{
    public class ReportController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env) : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        private readonly ApplicationDbContext _context = context;
        private readonly IWebHostEnvironment _env = env;
        public IActionResult Index()
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return PartialView("_viewReportForm");


            return View();
        }


        public IActionResult GetInfoItemsWithRizMetre()
        {
            string BAId = TempData["BAId"].ToString();

            Guid BarAvordId = Guid.Parse(BAId);
            // گرفتن اطلاعات از دیتابیس با EF
            var BaravordUser = _context.BaravordUsers
                .FirstOrDefault(x => x.ID == BarAvordId);

            List<RizMetreForReportDto> allItemsWithRizMetre = _context.RizMetreUserses.Include(x => x.FB).ThenInclude(x => x.BaravordUser)
                .Where(x => x.FB.BarAvordId == BarAvordId).Select(x => new RizMetreForReportDto
                {
                    Code = x.ShomarehNew,
                    Sharh = x.Sharh,
                    Tedad = x.Tedad,
                    Tool = x.Tool,
                    Arz = x.Arz,
                    Ertefa = x.Ertefa,
                    Vazn = x.Vazn,
                    JameJoz = x.MeghdarJoz,
                    NoeFB = (int)x.FB.NoeFBId,
                    NoeFBName = x.FB.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" : x.FB.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
                                              : x.FB.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : x.FB.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                                              x.FB.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : x.FB.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                    Year = x.FB.BaravordUser.Year,
                    ItemShomareh = x.FB.Shomareh,
                    ItemSharh = x.FB.BahayeVahedSharh,
                    Tozihat = ""
                })
                .OrderBy(x => x.NoeFB)
                .ThenBy(x => x.ItemShomareh)
                .ToList();

            return new JsonResult(allItemsWithRizMetre);


            // ساخت گزارش
            //var report = new StiReport();

            //var reportPath = Path.Combine(_env.WebRootPath, "Reports", "ItemsWithRizMetre.mrt");

            //report.Load(reportPath);

            //// ساخت متن طرح
            ////string tarh = string.Join("\n",
            ////    shomarehTarh.Select(x => $"{x.ShomarehTarh} - {x.OnvanTarh}")
            ////);

            //// ست کردن متغیرها
            //report.Dictionary.Variables["Date"].Value = DateTime.Now.ToString("yyyy/MM/dd");
            //report.Dictionary.Variables["Onvan"].Value = BaravordUser?.Name?.Trim();
            //report.Dictionary.Variables["KarfarmaName"].Value = "";
            //report.Dictionary.Variables["MoshaverNazer"].Value = "";
            //report.Dictionary.Variables["ShomarayeProje"].Value = "";
            //report.Dictionary.Variables["Tarh"].Value = "";

            //// ثبت دیتا
            //report.RegBusinessObject("ItemsWithRizMetre","ItemsWithRizMetre", allItemsWithRizMetre);
            //report.Dictionary.Synchronize();

            //return StiNetCoreViewer.GetReportResult(this, report);
        }


        [HttpGet]
        public async Task<IActionResult> ItemsWithRizMetre(string BAId)
        {
            // فرض می‌کنیم BarAvordId را از جایی (مثلاً Session یا Query String) دریافت می‌کنیم
            //string BAId = TempData["BAId"].ToString();

            Guid BarAvordId = Guid.Parse(BAId);

            // گرفتن داده‌ها (مشابه کدی که خودتان ارائه دادید)
            var BaravordUser = _context.BaravordUsers.First(x => x.ID == BarAvordId);

            List<RizMetreForReportDto> allItemsWithRizMetre = _context.RizMetreUserses
                .Include(x => x.FB).ThenInclude(x => x.BaravordUser)
                .Where(x => x.FB.BarAvordId == BarAvordId)
                .Select(x => new RizMetreForReportDto
                {
                    Code = x.ShomarehNew,
                    Sharh = x.Sharh,
                    Tedad = x.Tedad,
                    Tool = x.Tool,
                    Arz = x.Arz,
                    Ertefa = x.Ertefa,
                    Vazn = x.Vazn,
                    JameJoz = x.MeghdarJoz,
                    NoeFB = (int)x.FB.NoeFBId,
                    NoeFBName = x.FB.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" : x.FB.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
                                              : x.FB.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : x.FB.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                                              x.FB.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : x.FB.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                    Year = x.FB.BaravordUser.Year,
                    ItemShomareh = x.FB.Shomareh,
                    BahayeVahedNew = x.FB.BahayeVahedNew,
                    Tozihat = x.Des
                })
                .OrderBy(x => x.NoeFB)
                .ThenBy(x => x.ItemShomareh)
                .ToList();


            List<RizMetreForReportDto> lstItemFBStars = await _context.RizMetreStars.Include(x => x.ItemFBStar).ThenInclude(x => x.Vahed).Where(x => x.ItemFBStar.BaravordId == BarAvordId).Select(i => new RizMetreForReportDto
            {
                Code = i.ShomarehNew,
                Sharh = i.Sharh,
                Tedad = i.Tedad,
                Tool = i.Tool,
                Arz = i.Arz,
                Ertefa = i.Ertefa,
                Vazn = i.Vazn,
                JameJoz = i.MeghdarJoz,
                NoeFB = (int)i.ItemFBStar.NoeFBId,
                NoeFBName = i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
                                              : i.ItemFBStar.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                                              i.ItemFBStar.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                Year = i.ItemFBStar.BaravordUser.Year,
                ItemShomareh = i.ItemFBStar.Shomareh,
                ShomarehMain = i.ItemFBStar.Shomareh,
                ItemSharh = i.ItemFBStar.Sharh,
                BahayeVahedNew = i.ItemFBStar.BahayeVahed,
                BahayeVahed = i.ItemFBStar.BahayeVahed,
                BahayeKol = (i.ItemFBStar.BahayeVahed == 0 ?
                                  i.ItemFBStar.BahayeVahed : i.ItemFBStar.BahayeVahed) * i.MeghdarJoz,
                Vahed = i.ItemFBStar.Vahed.Name,
                Tozihat = i.Des
            }).ToListAsync();


            //var fehrest = await _context.FehrestBahas.Where(x=>x.Sal== BaravordUser.Year).ToListAsync();

            var fehrest = await (from FehrestBaha in _context.FehrestBahas
                                 join FehrestBahaItemsReplace in _context.FehrestBahaItemsReplaces
                                 on FehrestBaha.Shomareh equals FehrestBahaItemsReplace.FBShomarehMain into joinGroup
                                 from FehrestBahaItemsReplace in joinGroup.DefaultIfEmpty()
                                 where FehrestBaha.Sal == BaravordUser.Year
                                 select new
                                 {
                                     Id = FehrestBaha.Id,
                                     BahayeVahed = FehrestBaha.BahayeVahed,
                                     Vahed = FehrestBaha.Vahed,
                                     Sharh = FehrestBaha.Sharh,
                                     ShomarehMain = FehrestBaha.Shomareh,
                                     Shomareh = FehrestBahaItemsReplace != null && FehrestBahaItemsReplace.FBShomarehNew != null
                                                               ? FehrestBahaItemsReplace.FBShomarehNew
                                                               : FehrestBaha.Shomareh,
                                     Sal = FehrestBaha.Sal,
                                     NoeFB = FehrestBaha.NoeFB,
                                 }).ToListAsync();

            var itemsByMainCode = allItemsWithRizMetre
                .Where(x => !string.IsNullOrEmpty(x.ItemShomareh) && x.ItemShomareh.Length >= 6)
                .ToLookup(x => x.ItemShomareh.Substring(0, 6), StringComparer.Ordinal);

            List<RizMetreForReportDto> lstFehrestBahas =
                (from f in fehrest
                 from i in itemsByMainCode[f.Shomareh ?? string.Empty]
                 where f.Sal == i.Year
                    && f.NoeFB == (NoeFehrestBaha)i.NoeFB
                 select new RizMetreForReportDto
                 {
                     Code = i.Code,
                     Sharh = i.Sharh,
                     Tedad = i.Tedad,
                     Tool = i.Tool,
                     Arz = i.Arz,
                     Ertefa = i.Ertefa,
                     Vazn = i.Vazn,
                     JameJoz = i.JameJoz,
                     NoeFB = i.NoeFB,
                     NoeFBName = i.NoeFBName,
                     Year = i.Year,
                     ItemShomareh = i.ItemShomareh,
                     ShomarehMain = i.ItemShomareh,
                     ItemSharh = f.Sharh,
                     Vahed = f.Vahed,
                     BahayeVahedNew = i.BahayeVahedNew,
                     BahayeVahed = (i.BahayeVahedNew == null || i.BahayeVahedNew == 0) ?
                                    decimal.Parse(f.BahayeVahed ?? "0") : i.BahayeVahedNew,
                     BahayeKol = ((i.BahayeVahedNew == null || i.BahayeVahedNew == 0) ?
                                  decimal.Parse(f.BahayeVahed ?? "0") : i.BahayeVahedNew) * i.JameJoz,
                     Tozihat = i.Tozihat
                 }).ToList();

            lstFehrestBahas.AddRange(lstItemFBStars);

            List<RizMetreForReportDto> lstFehrestBahas1 = new List<RizMetreForReportDto>();

            lstFehrestBahas1.AddRange(
            lstFehrestBahas.OrderBy(x => x.ShomarehMain).ThenBy(x => x.Code));

            var items = lstFehrestBahas1
                .GroupBy(x => new
                {
                    x.ShomarehMain,
                    x.ItemSharh,
                    x.BahayeVahed,
                    x.BahayeVahedNew,
                    x.Vahed,
                    //x.BahayeKol,
                })
                .Select(g => new RizMetreReportItemVm
                {
                    ItemShomareh = g.Key.ShomarehMain,
                    ItemSharh = g.Key.ItemSharh,
                    ItemBahayeVahed = g.Key.BahayeVahed,
                    ItemBahayeVahedNew = g.Key.BahayeVahedNew,
                    //ItemBahayeKol = g.Key.BahayeKol,
                    ItemVahed = g.Key.Vahed,
                    Details = g.ToList()
                }).ToList();

            //return View(items);




            List<RizMetreReportPageVm> pages = new();

            int currentRows = 0;

            var currentPage = new RizMetreReportPageVm
            {
                PageNo = 1,
                Items = new()
            };

            const int MaxRowsPerPage = 25;

            foreach (var item in items)
            {
                int itemRows = item.Details.Count + 5;

                if (currentRows + itemRows > MaxRowsPerPage)
                {
                    pages.Add(currentPage);

                    currentPage = new RizMetreReportPageVm
                    {
                        PageNo = pages.Count + 1,
                        Items = new()
                    };

                    currentRows = 0;
                }

                currentPage.Items.Add(item);

                currentRows += itemRows;
            }

            if (currentPage.Items.Any())
            {
                pages.Add(currentPage);
            }

            return View(pages);


        }




        [HttpPost]
        public async Task<IActionResult> Tadil(Guid BAId, Guid CompanyId, long Year)
        {
            GetTadilIndexDto request = new GetTadilIndexDto
            {
                SVId = BAId,
                CompanyId = CompanyId,
                Year = Year
            };

            TadilCommon tadilCommon = new TadilCommon();
            ResultGetTadilIndex Result = await tadilCommon.GetTadil(request, _context);


            const int RowsPerPage = 10;

            var pages = new List<TadilReportPageVm>();

            int pageNo = 1;

            foreach (var tadilIndex in Result.lstresultTadilIndexDtos)
            {
                var rows = tadilIndex.lstFaslTadilIndex
                    .SelectMany(f =>
                        (f.lstTadilIndex ?? new List<ResultItem>())
                        .Select(x => new TadilReportRowVm
                        {
                            Fasl = f,
                            Item = x
                        }))
                    .ToList();

                for (int i = 0; i < rows.Count; i += RowsPerPage)
                {
                    pages.Add(new TadilReportPageVm
                    {
                        PageNo = pageNo++,
                        TadilIndex = tadilIndex,
                        Rows = rows.Skip(i)
                                   .Take(RowsPerPage)
                                   .ToList()
                    });
                }
            }

            var vm = new TadilReportVm
            {
                Report = Result,
                Pages = pages
            };

            return View("~/Views/Report/TadilReport.cshtml", vm);


            //return View("~/Views/Report/TadilReport.cshtml", Result);
        }

        //public IActionResult ViewerEvent()
        //{
        //return StiNetCoreViewer.ViewerEventResult(this);
        //}

        [HttpPost]
        public async Task<IActionResult> ExportTadilToPdf(Guid BAId, Guid CompanyId, long Year)
        {
            GetTadilIndexDto request = new GetTadilIndexDto
            {
                SVId = BAId,
                CompanyId = CompanyId,
                Year = Year
            };

            TadilCommon tadilCommon = new TadilCommon();
            ResultGetTadilIndex Result = await tadilCommon.GetTadil(request, _context);

            var reportData =
            Result.lstresultTadilIndexDtos
            .Select(x =>
            new TadilPdfVm
            {
                AllDay = Result.AllDay,
                NoeFBName = x.NoeFBName,
                ProjectName = Result.ProjectName,
                Title = Result.Title,
                FromDate = Result.FromDate,
                ToDate = Result.ToDate,
                MabnaIndexTitle = x.MabnaIndexTitle,

                Rows = x.lstFaslTadilIndex
            .SelectMany(f =>
                f.lstTadilIndex.Select(i =>
                    new TadilPdfRowVm
                    {
                        Fasl = f.FaslCode,
                        Item = i,
                        MablaghCurrent = f.BahayeKolInZarib,
                        MablaghPrev = f.BahayeKolInZaribPrev,
                        Deff = f.Deff
                    }))
            .ToList()
            })
            .ToList();


            var document =
            new TadilPdfDocument(reportData);

            byte[] pdf =
                document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                "TadilReport.pdf");
        }

        /// <summary>
        /// فقط فهرست بها ها
        /// </summary>
        /// <param name="BAId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ExportNoteBookPdf(string BAId)
        {
            ShowBarAvordCommon showBarAvord = new ShowBarAvordCommon();

            Guid barAvordId = Guid.Parse(BAId);

            var baravordUser = _context.BaravordUsers
                .FirstOrDefault(x => x.ID == barAvordId);

            if (baravordUser == null)
                return NotFound();

            string projectName = baravordUser.Name;

            List<clsZaribPishnahadiPaymanKarFosoul> lstZPPaymanKar = new List<clsZaribPishnahadiPaymanKarFosoul>();


            Guid? CompanyId = Guid.Parse("7D9BD20C-6FD3-458C-0B05-08DE745B0EBA");
            if (baravordUser.Type != NoeBarAvord.BarAvord)
            {
                ///در صورتی که صورت وضعیت میباشد بایستی 
                /////پیمانکار گزارش بگیرد
                ///در نتیجه بایستی آیدی کومپانی موجود باشد
                ///تا بتوان ضریب پیشنهادی پبمانکار را پیدا کرد
                ///

                if (baravordUser.ParentId != null)
                {

                    var parent = await _context.BaravordUsers
                        .FirstAsync(x => x.ID == baravordUser.ParentId);

                    projectName = parent.Name;
                }
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    CompanyId = _context.UserDetails.First(x => x.UserId == user.Id).CompanyId;

                    lstZPPaymanKar = _context.ZaribPishnahadiPaymanKarFosouls.Include(x => x.ZaribPishnahadiPaymanKar)
                                         .Where(x => x.ZaribPishnahadiPaymanKar.BarAvordUserId == baravordUser.ParentId && x.ZaribPishnahadiPaymanKar.CompanyId == CompanyId).ToList();

                }

                if (CompanyId == null)
                {
                    return null;
                }
            }
            else
                baravordUser.Name = "برآورد اولیه";


            List<ReportDataForFBSummaryDto> reportData = new();

            //decimal tajhizBase = 0;
            //decimal tajhizStar = 0;
            decimal tajhizTotal = 0;

            foreach (string strNoeFB in baravordUser.NoeFBs.Split(','))
            {
                NoeFehrestBaha noeFB = (NoeFehrestBaha)int.Parse(strNoeFB);

                GetFosoulForBAAndSVInputDto request = new()
                {
                    BarAvordUserId = barAvordId,
                    NoeFBId = noeFB,
                    Year = baravordUser.Year
                };

                var result = await showBarAvord.fnGetFosoulForBarAvord(request, _context);

                //---------------------------------------
                // حذف فصل های صفر
                //---------------------------------------
                result.Fosoul = result.Fosoul
                    .Where(x =>
                        x.JameFasl != 0 ||
                        x.JameFaslStar != 0 ||
                        x.JameFaslAll != 0 ||
                        x.JameFaslWithZarib != 0 ||
                        x.JameFaslStarWithZarib != 0 ||
                        x.JameFaslWithZaribAll != 0)
                    .ToList();

                //----------------------------------------------------
                // استخراج تجهیز کارگاه
                //----------------------------------------------------

                var tajhizFasl = result.Fosoul.FirstOrDefault(x => x.Code == "99");

                if (tajhizFasl != null)
                {
                    //tajhizBase += tajhizFasl.JameFaslWithZarib;
                    //tajhizStar += tajhizFasl.JameFaslStarWithZarib;
                    tajhizTotal += tajhizFasl.JameFaslWithZaribAll;

                    // حذف از گزارش فهرست بها
                    result.Fosoul.Remove(tajhizFasl);
                }
                else
                {
                    var tajhiz = _context.TajhizKargahDarsads.FirstOrDefault(x =>
                        x.BarAvordUserId == barAvordId &&
                        x.NoeFB == noeFB);

                    if (tajhiz != null && tajhiz.Meghdar != 0)
                    {
                        tajhizTotal += tajhiz.Meghdar;
                    }
                }
                //----------------------------------------------------
                // جمع فهرست بها (بدون تجهیز)
                //----------------------------------------------------

                decimal Base = result.Fosoul.Sum(x => x.JameFasl);
                decimal Star = result.Fosoul.Sum(x => x.JameFaslStar);
                decimal Total = result.Fosoul.Sum(x => x.JameFaslAll);

                decimal BaseZ = result.Fosoul.Sum(x => x.JameFaslWithZarib);
                decimal StarZ = result.Fosoul.Sum(x => x.JameFaslStarWithZarib);
                decimal TotalZ = result.Fosoul.Sum(x => x.JameFaslWithZaribAll);

                //decimal baseAmount =
                //    result.Fosoul.Sum(x => x.JameFaslWithZarib);

                //decimal starAmount =
                //    result.Fosoul.Sum(x => x.JameFaslStarWithZarib);

                //decimal totalAmount =
                //    result.Fosoul.Sum(x => x.JameFaslWithZaribAll);

                //---------------------------------------
                // نام فهرست بها
                //---------------------------------------

                string fbName = noeFB switch
                {
                    NoeFehrestBaha.RahDari => "راهداری",
                    NoeFehrestBaha.Abnie => "ابنیه",
                    NoeFehrestBaha.RahoBand => "راه، راه‌آهن و باند فرودگاه",
                    NoeFehrestBaha.Barghi => "تأسیسات برقی",
                    NoeFehrestBaha.Mekaniki => "تأسیسات مکانیکی",
                    NoeFehrestBaha.MareMat => "مرمت بناهای تاریخی",
                    _ => ""
                };

                reportData.Add(new ReportDataForFBSummaryDto
                {
                    NoeFBName = fbName,

                    //BaseAmount = baseAmount,

                    //StarAmount = starAmount,

                    //TotalAmount = totalAmount,

                    Base = Base,
                    Star = Star,
                    Total = Total,

                    BaseZ = BaseZ,
                    StarZ = StarZ,
                    TotalZ = TotalZ,

                    Title = projectName,

                    Year = baravordUser.Year
                });
            }

            decimal? sumFBBase = reportData.Sum(x => x.Base);

            decimal? sumFBStar = reportData.Sum(x => x.Star);

            decimal? sumFBTotal = reportData.Sum(x => x.Total);

            decimal? sumFBBaseZ = reportData.Sum(x => x.BaseZ);

            decimal? sumFBStarZ = reportData.Sum(x => x.StarZ);

            decimal? sumFBTotalZ = reportData.Sum(x => x.TotalZ);

            reportData.Add(new ReportDataForFBSummaryDto
            {
                NoeFBName = "جمع کل فهرست بهاها",

                Base = sumFBBase == 0 ? null : sumFBBase,

                Star = sumFBStar == 0 ? null : sumFBStar,

                Total = sumFBTotal == 0 ? null : sumFBTotal,

                BaseZ = sumFBBaseZ == 0 ? null : sumFBBaseZ,

                StarZ = sumFBStarZ == 0 ? null : sumFBStarZ,

                TotalZ = sumFBTotalZ == 0 ? null : sumFBTotalZ,

                Title = baravordUser.Name,

                Year = baravordUser.Year
            });

            reportData.Add(new ReportDataForFBSummaryDto
            {
                NoeFBName = "تجهیز و برچیدن کارگاه",

                //BaseAmount = tajhizBase,

                //StarAmount = tajhizStar,

                TotalZ = tajhizTotal,

                Title = baravordUser.Name,

                Year = baravordUser.Year
            });

            reportData.Add(new ReportDataForFBSummaryDto
            {
                NoeFBName = "جمع نهایی برآورد",

                //BaseAmount = sumFBBase,

                //StarAmount = sumFBStar,

                TotalZ = sumFBTotalZ + tajhizTotal,

                Title = baravordUser.Name,

                Year = baravordUser.Year
            });

            ReportDataForFBSummaryL1Dto reportDataForFB = new ReportDataForFBSummaryL1Dto
            {
                baravordUser = baravordUser,
                reportDataForFBSummary = reportData
            };

            var document = new FBSummaryPdfDocument(reportDataForFB);


            byte[] pdf = document.GeneratePdf();

            return File(pdf,
                "application/pdf",
                "FBSummary.pdf");
        }


        /// <summary>
        /// فصول تمامی فهرست بها ها
        /// </summary>
        /// <param name="BAId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportFosoulForBarAvordToPdf(string BAId)
        {

            ShowBarAvordCommon showBarAvord = new ShowBarAvordCommon();

            Guid BarAvordId = Guid.Parse(BAId);
            clsBaravordUser? baravordUser = _context.BaravordUsers.FirstOrDefault(x => x.ID == BarAvordId);

            List<ReportDataForFosoulForBarAvordDto> lstReportData = new List<ReportDataForFosoulForBarAvordDto>();
            if (baravordUser != null)
            {
                string[] strNoeFB = baravordUser.NoeFBs.Split(",");
                foreach (var NoeFB in strNoeFB)
                {
                    GetFosoulForBAAndSVInputDto request = new GetFosoulForBAAndSVInputDto
                    {
                        BarAvordUserId = BarAvordId,
                        NoeFBId = (NoeFehrestBaha)int.Parse(NoeFB),
                        Year = baravordUser.Year,
                    };
                    ResultGetFosoulForBarAvordDto Result = await showBarAvord.fnGetFosoulForBarAvord(request, _context);


                    Result.Fosoul = Result.Fosoul
                        .Where(x =>
                            x.JameFasl != 0 ||
                            x.JameFaslStar != 0 ||
                            x.JameFaslAll != 0 ||
                            x.JameFaslWithZarib != 0 ||
                            x.JameFaslStarWithZarib != 0 ||
                            x.JameFaslWithZaribAll != 0)
                        .ToList();

                    string strNoeFBName = "";
                    switch ((NoeFehrestBaha)int.Parse(NoeFB))
                    {
                        case NoeFehrestBaha.RahDari:
                            strNoeFBName = "راهداری";
                            break;
                        case NoeFehrestBaha.Abnie:
                            strNoeFBName = "ابنیه";
                            break;
                        case NoeFehrestBaha.RahoBand:
                            strNoeFBName = "راه، راه‌آهن و باند فرودگاه";
                            break;
                        case NoeFehrestBaha.Barghi:
                            strNoeFBName = "تاسیسات برقی";
                            break;
                        case NoeFehrestBaha.Mekaniki:
                            strNoeFBName = "تاسیسات مکانیکی";
                            break;
                        case NoeFehrestBaha.MareMat:
                            strNoeFBName = "مرمت بناهای تاریخی";
                            break;
                        default:
                            break;
                    }

                    clsTajhizKargahDarsad? TajhizKargahDarsad = _context.TajhizKargahDarsads.FirstOrDefault(x => x.BarAvordUserId == request.BarAvordUserId && x.NoeFB == (NoeFehrestBaha)int.Parse(NoeFB));

                    decimal? MeghdarTajhiz = null;
                    if (TajhizKargahDarsad != null)
                    {
                        MeghdarTajhiz = TajhizKargahDarsad.Meghdar;
                    }

                    if (MeghdarTajhiz.HasValue && MeghdarTajhiz.Value != 0)
                    {
                        Result.Fosoul.Add(new GetFosoulOutputDto
                        {
                            Id = 0,
                            Order = 300,
                            FaslName = "پیوست 3 - دستورالعمل تجهیز و برچیدن کارگاه",

                            JameFasl = 0,
                            JameFaslStar = 0,
                            JameFaslAll = 0,

                            JameFaslWithZarib = 0,
                            JameFaslStarWithZarib = 0,
                            JameFaslWithZaribAll = MeghdarTajhiz.Value,

                            FaslAsli = true
                        });
                    }

                    Result.Fosoul = Result.Fosoul
                            .OrderBy(x => x.Order)
                            .ToList();

                    var reportDate = new ReportDataForFosoulForBarAvordDto
                    {
                        resultGetFosoulForBarAvord = Result,
                        NoeFBName = strNoeFBName,
                        Title = baravordUser.Name,
                        Year = baravordUser.Year
                    };

                    lstReportData.Add(reportDate);

                }
            }

            var document =
            new ReportDataForFosoulForBarAvordPdfDocument(lstReportData);

            byte[] pdf =
                document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                "FosoulForBarAvordReport.pdf");
        }


        [HttpGet]
        public async Task<IActionResult> ExportRizMetrePdf(string BAId)
        {
            Guid BarAvordId = Guid.Parse(BAId);

            // گرفتن داده‌ها (مشابه کدی که خودتان ارائه دادید)
            var BaravordUser = _context.BaravordUsers.First(x => x.ID == BarAvordId);

            string strBATitle = BaravordUser.Name;


            if (BaravordUser.ParentId != null)
            {
                var BaravordUserParent = _context.BaravordUsers.First(x => x.ID == BaravordUser.ParentId);
                strBATitle = BaravordUserParent.Name;
            }
            else
                BaravordUser.Name = "برآورد اولیه";

            //string[] strNoeFB = BaravordUser.NoeFBs.Split(",");

            //foreach (var NoeFB in strNoeFB)
            //{
            //    _context.Fosouls.Where(x => x.Year == BaravordUser.Year && x.NoeFB == (NoeFehrestBaha)int.Parse(NoeFB));

            //}


            List<RizMetreForReportDto> allItemsWithRizMetre = _context.RizMetreUserses
                .Include(x => x.FB).ThenInclude(x => x.BaravordUser)
                .Where(x => x.FB.BarAvordId == BarAvordId)
                .Select(x => new RizMetreForReportDto
                {
                    Code = x.ShomarehNew,
                    Sharh = x.Sharh,
                    Tedad = x.Tedad,
                    Tool = x.Tool,
                    Arz = x.Arz,
                    Ertefa = x.Ertefa,
                    Vazn = x.Vazn,
                    JameJoz = x.MeghdarJoz,
                    NoeFB = (int)x.FB.NoeFBId,
                    NoeFBName = x.FB.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" : x.FB.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
                                              : x.FB.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : x.FB.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                                              x.FB.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : x.FB.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                    Year = x.FB.BaravordUser.Year,
                    ItemShomareh = x.FB.Shomareh,
                    BahayeVahedNew = x.FB.BahayeVahedNew,
                    Tozihat = x.Des
                })
                .OrderBy(x => x.NoeFB)
                .ThenBy(x => x.ItemShomareh)
                .ToList();




            List<RizMetreForReportDto> lstItemFBStars = await _context.RizMetreStars.Include(x => x.ItemFBStar).ThenInclude(x => x.Vahed).Where(x => x.ItemFBStar.BaravordId == BarAvordId).Select(i => new RizMetreForReportDto
            {
                Code = i.ShomarehNew,
                Sharh = i.Sharh,
                Tedad = i.Tedad,
                Tool = i.Tool,
                Arz = i.Arz,
                Ertefa = i.Ertefa,
                Vazn = i.Vazn,
                JameJoz = i.MeghdarJoz,
                NoeFB = (int)i.ItemFBStar.NoeFBId,
                NoeFBName = i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
                                              : i.ItemFBStar.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                                              i.ItemFBStar.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                Year = i.ItemFBStar.BaravordUser.Year,
                ItemShomareh = i.ItemFBStar.Shomareh,
                ShomarehMain = i.ItemFBStar.Shomareh,
                ItemSharh = i.ItemFBStar.Sharh,
                BahayeVahedNew = i.ItemFBStar.BahayeVahed,
                BahayeVahed = i.ItemFBStar.BahayeVahed,
                BahayeKol = (i.ItemFBStar.BahayeVahed == 0 ?
                                  i.ItemFBStar.BahayeVahed : i.ItemFBStar.BahayeVahed) * i.MeghdarJoz,
                Vahed = i.ItemFBStar.Vahed.Name,
                Tozihat = i.Des
            }).ToListAsync();


            //var fehrest = await _context.FehrestBahas.Where(x=>x.Sal== BaravordUser.Year).ToListAsync();

            var fehrest = await (from FehrestBaha in _context.FehrestBahas
                                 join FehrestBahaItemsReplace in _context.FehrestBahaItemsReplaces
                                 on FehrestBaha.Shomareh equals FehrestBahaItemsReplace.FBShomarehMain into joinGroup
                                 from FehrestBahaItemsReplace in joinGroup.DefaultIfEmpty()
                                 where FehrestBaha.Sal == BaravordUser.Year
                                 select new
                                 {
                                     Id = FehrestBaha.Id,
                                     BahayeVahed = FehrestBaha.BahayeVahed,
                                     Vahed = FehrestBaha.Vahed,
                                     Sharh = FehrestBaha.Sharh,
                                     ShomarehMain = FehrestBaha.Shomareh,
                                     Shomareh = FehrestBahaItemsReplace != null && FehrestBahaItemsReplace.FBShomarehNew != null
                                                               ? FehrestBahaItemsReplace.FBShomarehNew
                                                               : FehrestBaha.Shomareh,
                                     Sal = FehrestBaha.Sal,
                                     NoeFB = FehrestBaha.NoeFB,
                                 }).ToListAsync();

            var itemsByMainCode = allItemsWithRizMetre
                .Where(x => !string.IsNullOrEmpty(x.ItemShomareh) && x.ItemShomareh.Length >= 6)
                .ToLookup(x => x.ItemShomareh.Substring(0, 6), StringComparer.Ordinal);

            List<RizMetreForReportDto> lstFehrestBahas =
                (from f in fehrest
                 from i in itemsByMainCode[f.ShomarehMain ?? string.Empty]
                 where f.Sal == i.Year
                    && f.NoeFB == (NoeFehrestBaha)i.NoeFB
                 select new RizMetreForReportDto
                 {
                     Code = i.Code,
                     Sharh = i.Sharh,
                     Tedad = i.Tedad,
                     Tool = i.Tool,
                     Arz = i.Arz,
                     Ertefa = i.Ertefa,
                     Vazn = i.Vazn,
                     JameJoz = i.JameJoz,
                     NoeFB = i.NoeFB,
                     NoeFBName = i.NoeFBName,
                     Year = i.Year,
                     ItemShomareh = i.ItemShomareh,
                     ShomarehMain = f.ShomarehMain!= i.ItemShomareh? i.ItemShomareh: f.ShomarehMain,
                     ItemSharh = f.Sharh,
                     Vahed = f.Vahed,
                     BahayeVahedNew = i.BahayeVahedNew,
                     BahayeVahed = (i.BahayeVahedNew == null || i.BahayeVahedNew == 0) ?
                                    decimal.Parse(f.BahayeVahed ?? "0") : i.BahayeVahedNew,
                     BahayeKol = ((i.BahayeVahedNew == null || i.BahayeVahedNew == 0) ?
                                  decimal.Parse(f.BahayeVahed ?? "0") : i.BahayeVahedNew) * i.JameJoz,
                     Tozihat = i.Tozihat
                 }).ToList();

            lstFehrestBahas.AddRange(lstItemFBStars);

            List<RizMetreForReportDto> lstFehrestBahas1 = new List<RizMetreForReportDto>();

            lstFehrestBahas1.AddRange(
            lstFehrestBahas.OrderBy(x => x.ShomarehMain).ThenBy(x => x.Code));



            var reportGroups = lstFehrestBahas1
             .GroupBy(x => new
             {
                 x.NoeFB,
                 x.NoeFBName,
                 x.Year
             })
             .Select(group => new RizMetreReportGroupVm
             {
                 NoeFB = group.Key.NoeFB,
                 NoeFBName = group.Key.NoeFBName,
                 Year = group.Key.Year,

                 Items = group
                     .GroupBy(x => new
                     {
                         x.ShomarehMain,
                         x.ItemSharh,
                         x.BahayeVahed,
                         x.BahayeVahedNew,
                         x.Vahed
                     })
                     .Select(g => new RizMetreReportItemVm
                     {
                         NoeFBName = group.Key.NoeFBName,

                         ItemShomareh = g.Key.ShomarehMain,

                         ItemSharh = g.Key.ItemSharh,

                         ItemBahayeVahed = g.Key.BahayeVahed,

                         ItemBahayeVahedNew = g.Key.BahayeVahedNew,

                         ItemVahed = g.Key.Vahed,

                         Details = g.ToList()
                     })
                     .ToList()
             })
             .OrderBy(x => x.NoeFB)
             .ToList();




            var document =
                new RizMetrePdfDocument(reportGroups, BaravordUser, strBATitle);

            byte[] pdf =
                document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"ریزه متره پروژه_{strBATitle}.pdf");
        }



        [HttpGet]
        public async Task<IActionResult> ExportSooratVaziatHistoryPdf(string BAId)
        {
            if (!Guid.TryParse(BAId, out var selectedId))
                return BadRequest("شناسه صورت‌وضعیت معتبر نیست.");

            var selected = await _context.BaravordUsers.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ID == selectedId &&
                    x.Type == NoeBarAvord.SooratVaziat && x.ParentId.HasValue);

            if (selected == null)
                return NotFound("صورت‌وضعیت یافت نشد.");

            var versions = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.Type == NoeBarAvord.SooratVaziat &&
                            x.ParentId == selected.ParentId &&
                            x.Num == selected.Num &&
                            x.IsDeleted != true)
                .OrderBy(x => x.VersionNo)
                .ThenBy(x => x.InsertDateTime)
                .ToListAsync();

            if (versions.Count == 0)
                return NotFound("نسخه‌ای برای این صورت‌وضعیت پیدا نشد.");

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            var versionIds = versions.Select(x => x.ID).ToList();
            var contractorVersion = versions.OrderBy(x => x.VersionNo).First();
            var isContractor = contractorVersion.UserId.ToString() == currentUser.Id;

            var assignedEntityIds = await (
                from assignment in _context.WorkflowAssignments
                join instance in _context.WorkflowInstances
                    on assignment.WorkflowInstanceId equals instance.ID
                where assignment.UserId == currentUser.Id &&
                      versionIds.Contains(instance.EntityId) &&
                      instance.EntityType == nameof(clsBaravordUser)
                select instance.EntityId).Distinct().ToListAsync();

            var ownVersion = versions
                .Where(x => x.UserId.ToString() == currentUser.Id)
                .OrderByDescending(x => x.VersionNo)
                .FirstOrDefault();

            if (!isContractor && ownVersion == null && assignedEntityIds.Count == 0)
                return Forbid();

            if (!isContractor)
            {
                int visibleVersionNo = ownVersion?.VersionNo
                    ?? versions.Where(x => assignedEntityIds.Contains(x.ID)).Max(x => x.VersionNo);
                versions = versions.Where(x => x.VersionNo <= visibleVersionNo).ToList();
            }

            var versionUserIds = versions.Select(x => x.UserId.ToString()).Distinct().ToList();
            var userDetails = await _context.UserDetails.AsNoTracking()
                .Where(x => versionUserIds.Contains(x.UserId))
                .ToListAsync();

            var userDetailsLookup = userDetails
                .GroupBy(x => x.UserId)
                .ToDictionary(x => x.Key, x => x.First());

            var versionUserRoleInitials = new Dictionary<string, string>();
            var signaturePeople = new List<(string FullName, string Role)>();
            foreach (var userId in versionUserIds)
            {
                var versionUser = await _userManager.FindByIdAsync(userId);
                var roles = versionUser == null
                    ? new List<string>()
                    : await _userManager.GetRolesAsync(versionUser);
                var role = roles.FirstOrDefault()?.Trim() ?? "بدون نقش";

                // مخفف نقش از حرف اول تمام کلمات نقش ساخته می‌شود؛
                // مانند «مسئول مطالعات» ← «م م».
                versionUserRoleInitials[userId] = string.IsNullOrWhiteSpace(role)
                    ? "-"
                    : string.Join(" ", role.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Select(word => word.Substring(0, 1)));

                var fullName = userDetailsLookup.TryGetValue(userId, out var detail)
                    ? $"{detail.FirstName} {detail.LastName}".Trim()
                    : "";

                if (string.IsNullOrWhiteSpace(fullName))
                    fullName = versionUser?.UserName ?? userId;

                if (!signaturePeople.Any(x => x.FullName == fullName && x.Role == role))
                    signaturePeople.Add((fullName, role));
            }

            var versionIdSet = versions.Select(x => x.ID).ToList();
            var fbRows = await _context.FBs.AsNoTracking()
                .Where(x => versionIdSet.Contains(x.BarAvordId))
                .ToListAsync();

            var starRows = await _context.RizMetreStars.AsNoTracking()
                .Include(x => x.ItemFBStar).ThenInclude(x => x.Vahed)
                .Where(x => versionIdSet.Contains(x.ItemFBStar.BaravordId))
                .ToListAsync();

            var years = versions.Select(x => x.Year).Distinct().ToList();
            var noeFbs = fbRows.Select(x => x.NoeFBId).Distinct().ToList();
            var codes = fbRows.Select(x => x.Shomareh).Distinct().ToList();
            var fehrestRows = await _context.FehrestBahas.AsNoTracking()
                .Where(x => years.Contains((int)x.Sal) && noeFbs.Contains(x.NoeFB.Value) && codes.Contains(x.Shomareh))
                .ToListAsync();

            var fehrestLookup = fehrestRows
                .GroupBy(x => ((int)x.NoeFB!.Value).ToString() + "|" + x.Shomareh)
                .ToDictionary(x => x.Key, x => x.First());

            var reportRows = new Dictionary<string, (int NoeFB, string Code, string Description, string Unit, bool IsStar,
                Dictionary<Guid, (decimal Quantity, decimal UnitPrice, decimal Total)> Values)>();

            foreach (var fb in fbRows)
            {
                var key = ((int)fb.NoeFBId).ToString() + "|" + fb.Shomareh;
                if (!reportRows.TryGetValue(key, out var row))
                {
                    fehrestLookup.TryGetValue(key, out var item1);
                    row = ((int)fb.NoeFBId, fb.Shomareh, item1?.Sharh ?? fb.BahayeVahedSharh ?? "",
                        item1?.Vahed ?? "", false, new Dictionary<Guid, (decimal, decimal, decimal)>());
                }

                decimal quantity = fb.SumRizMetre ?? 0m;
                decimal unitPrice = fb.BahayeVahedNew > 0
                    ? fb.BahayeVahedNew
                    : (fehrestLookup.TryGetValue(key, out var item) &&
                       decimal.TryParse(item.BahayeVahed, out var basePrice) ? basePrice : 0m);

                row.Values[fb.BarAvordId] = (quantity, unitPrice, quantity * unitPrice);
                reportRows[key] = row;
            }

            foreach (var star in starRows)
            {
                var key = ((int)star.ItemFBStar.NoeFBId).ToString() + "|*" + star.ItemFBStar.Shomareh;
                if (!reportRows.TryGetValue(key, out var row))
                    row = ((int)star.ItemFBStar.NoeFBId, star.ItemFBStar.Shomareh, star.ItemFBStar.Sharh,
                        star.ItemFBStar.Vahed?.Name ?? "", true, new Dictionary<Guid, (decimal, decimal, decimal)>());

                var previous = row.Values.TryGetValue(star.ItemFBStar.BaravordId, out var existing)
                    ? existing : (0m, star.ItemFBStar.BahayeVahed, 0m);
                decimal quantity = previous.Item1 + (star.MeghdarJoz ?? 0m);
                decimal price = star.ItemFBStar.BahayeVahed;
                row.Values[star.ItemFBStar.BaravordId] = (quantity, price, quantity * price);
                reportRows[key] = row;
            }

            // آیتمی که مقدار آن در تمام نسخه‌های قابل نمایش صفر است، در گزارش نیاید.
            // نبودن رکورد یک آیتم در یک نسخه نیز از نظر مقدار، صفر در نظر گرفته می‌شود.
            var orderedRows = reportRows.Values
                .Where(row => versions.Any() && versions.Any(version =>
                    row.Values.TryGetValue(version.ID, out var value) && value.Quantity != 0m))
                .OrderBy(x => x.NoeFB)
                .ThenBy(x => x.Code, StringComparer.Ordinal)
                .ToList();

            string Format(decimal value) => ToPersianDigits(value.ToString("#,##0.####"));
            string ToPersianDigits(string input)
            {
                if (string.IsNullOrEmpty(input))
                    return input;

                return input
                    .Replace("0", "۰").Replace("1", "۱").Replace("2", "۲")
                    .Replace("3", "۳").Replace("4", "۴").Replace("5", "۵")
                    .Replace("6", "۶").Replace("7", "۷").Replace("8", "۸")
                    .Replace("9", "۹");
            }

            string projectName = selected.Name;
            if (selected.ParentId.HasValue)
            {
                projectName = await _context.BaravordUsers.AsNoTracking()
                    .Where(x => x.ID == selected.ParentId.Value)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync() ?? selected.Name;
            }

            var noeFBNames = versions
                .SelectMany(x => (x.NoeFBs ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Select(value => int.TryParse(value, out var parsed) ? parsed : 0)
                .Distinct()
                .Select(value => (NoeFehrestBaha)value switch
                {
                    NoeFehrestBaha.RahoBand => "راه، راه‌آهن و باند فرودگاه",
                    NoeFehrestBaha.RahDari => "راهداری",
                    NoeFehrestBaha.Abnie => "ابنیه",
                    NoeFehrestBaha.Barghi => "تأسیسات برقی",
                    NoeFehrestBaha.Mekaniki => "تأسیسات مکانیکی",
                    NoeFehrestBaha.MareMat => "مرمت بناهای تاریخی",
                    _ => string.Empty
                })
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .ToList();

            // فصل‌ها و ضرایب برای هر نسخه جداگانه محاسبه می‌شوند.
            var chapterNoeFbs = versions
                .SelectMany(x => (x.NoeFBs ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Select(value => int.TryParse(value, out var parsed) ? parsed : 0)
                .Where(value => value > 0)
                .Distinct()
                .ToList();

            var chapterDefinitions = await _context.Fosouls.AsNoTracking()
                .Where(chapter => years.Contains(chapter.Year) &&
                                  chapterNoeFbs.Contains((int)chapter.NoeFB))
                .OrderBy(chapter => chapter.NoeFB)
                .ThenBy(chapter => chapter.order)
                .ThenBy(chapter => chapter.Code)
                .Select(chapter => new
                {
                    chapter.Code,
                    chapter.Name,
                    chapter.Year,
                    chapter.NoeFB
                })
                .ToListAsync();

            var contractorUserId = contractorVersion.UserId.ToString();
            var contractorCompanyId = await _context.UserDetails.AsNoTracking()
                .Where(x => x.UserId == contractorUserId)
                .Select(x => x.CompanyId)
                .FirstOrDefaultAsync();

            var contractorChapterCoefficients = contractorCompanyId.HasValue
                ? await _context.ZaribPishnahadiPaymanKarFosouls
                    .Include(x => x.ZaribPishnahadiPaymanKar)
                    .Where(x => x.ZaribPishnahadiPaymanKar.BarAvordUserId == selected.ParentId &&
                                x.ZaribPishnahadiPaymanKar.CompanyId == contractorCompanyId)
                    .ToListAsync()
                : new List<clsZaribPishnahadiPaymanKarFosoul>();

            var chapterCoefficients = new Dictionary<
                (int Year, int NoeFB, string Code),
                Dictionary<Guid, (decimal Balasari, decimal Manteghe, decimal? Pishnahadi)>>();

            foreach (var chapter in chapterDefinitions)
            {
                var chapterKey = (chapter.Year, (int)chapter.NoeFB, chapter.Code);
                if (!chapterCoefficients.TryGetValue(chapterKey, out var coefficientsByVersion))
                {
                    coefficientsByVersion = new Dictionary<Guid, (decimal, decimal, decimal?)>();
                    chapterCoefficients[chapterKey] = coefficientsByVersion;
                }

                foreach (var version in versions.Where(x =>
                    x.Year == chapter.Year &&
                    (x.NoeFBs ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Contains(((int)chapter.NoeFB).ToString())))
                {
                    var zarayeb = RizMetreCommon.GetZarayeb(
                        new RequestGetZarayebDto
                        {
                            BarAvordId = version.ID,
                            NoeFBId = chapter.NoeFB,
                            Year = version.Year
                        },
                        _context);

                    var contractorCoefficient = contractorChapterCoefficients.FirstOrDefault(x =>
                        x.Code == chapter.Code && x.NoeFBId == chapter.NoeFB);

                    // ضرایب بالاسری و منطقه‌ای باید از تنظیمات همان نسخه خوانده شوند.
                    // جدول ضرایب ثابت فصل فقط مشخصات پایه است و نباید بر تنظیمات نسخه اولویت داشته باشد.
                    coefficientsByVersion[version.ID] = (
                        zarayeb.zaribBalaSari ?? 1m,
                        zarayeb.zaribManteghe ?? 1m,
                        contractorCoefficient?.ZaribJoz);
                }
            }

            string FormatCoefficient(decimal? value) =>
                value.HasValue ? ToPersianDigits(value.Value.ToString("0.####")) : "—";

            var document = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    // همان اندازه صفحه، حاشیه و فونت گزارش «دانلود PDF مالی»
                    page.Size(QuestPDF.Helpers.PageSizes.A4);
                    page.Margin(15);
                    page.DefaultTextStyle(x => x.FontFamily("Tahoma").FontSize(9));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem(2).AlignLeft().Text(text =>
                            {
                                text.Span("تاریخ پیمان : ").FontSize(8).Bold();
                                var pc = new System.Globalization.PersianCalendar();
                                var today = DateTime.Now;
                                text.Span(ToPersianDigits($"{pc.GetYear(today)}/{pc.GetMonth(today):00}/{pc.GetDayOfMonth(today):00}")).FontSize(8);
                            });

                            row.RelativeItem(4).AlignCenter()
                                .Text($"« برگه مالی {selected.Name} »")
                                .Bold().FontSize(12);

                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("شماره پیمان : ").FontSize(8).Bold();
                                text.Span("524555").FontSize(8);
                            });
                        });

                        col.Item().PaddingTop(10).Row(row =>
                        {
                            row.RelativeItem(1).AlignRight().Text("").Bold().FontSize(8);
                            row.RelativeItem(4).AlignCenter()
                                .Text($"فهرست بهای پایه رشته {string.Join("، ", noeFBNames)} - سال {ToPersianDigits(selected.Year.ToString())}")
                                .Bold().FontSize(10);
                            row.RelativeItem(1).AlignRight().Text("").Bold().FontSize(8);
                        });

                        col.Item().PaddingTop(15).Row(row =>
                        {
                            row.RelativeItem(1).AlignCenter().Text("").Bold().FontSize(10);
                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("دستگاه اجرایی : ").FontSize(10).Bold();
                                text.Span("ساکار").FontSize(10);
                            });
                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("عنوان پروژه : ").FontSize(10).Bold();
                                text.Span(projectName).FontSize(10);
                            });
                        });

                        col.Item().PaddingTop(4).Row(row =>
                        {
                            row.RelativeItem(1).AlignLeft().Text(text =>
                            {
                                text.DefaultTextStyle(x => x.FontSize(8).Bold());
                                text.Span("صفحه ").FontSize(8);
                                text.CurrentPageNumber().Format(x => ToPersianDigits(x.ToString())).FontSize(8);
                                text.Span(" از ").FontSize(8);
                                text.TotalPages().Format(x => ToPersianDigits(x.ToString())).FontSize(8);
                            });

                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("مشاور : ").FontSize(10).Bold();
                                text.Span("پاد راه").FontSize(10);
                            });

                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("پیمانکار : ").FontSize(10).Bold();
                                text.Span("ساکار").FontSize(10);
                            });
                        });

                        col.Item().PaddingTop(5).LineHorizontal(2);
                        col.Item().PaddingTop(2).LineHorizontal(1);
                    });

                    page.Content()
                        .ContentFromRightToLeft()
                        .Table(table =>
                    {
                        // ستون‌ها ثابت می‌مانند؛ نسخه‌های بیشتر فقط ردیف مالی بیشتری می‌سازند.
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(36); // عرض بیشتر برای نمایش کامل عنوان «ردیف»
                            columns.ConstantColumn(48);
                            columns.RelativeColumn(3);
                            columns.ConstantColumn(42);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.ConstantColumn(28);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("ردیف").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("شماره آیتم").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("شرح آیتم").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("واحد").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("مقدار").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("بهای واحد (ریال)").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("بهای کل (ریال)").FontSize(8).Bold();
                            header.Cell().Border(0.5f).Background("#CFCFCF").Padding(3).AlignCenter().AlignMiddle().Text("نقش").FontSize(8).Bold();
                        });

                        var versionRowSpan = checked((uint)versions.Count);
                        int rowNo = 0;

                        var chapterGroups = orderedRows
                            .GroupBy(row =>
                            {
                                var chapter = chapterDefinitions
                                    .Where(x => x.Year == selected.Year &&
                                                (int)x.NoeFB == row.NoeFB &&
                                                row.Code.StartsWith(x.Code, StringComparison.Ordinal))
                                    .OrderByDescending(x => x.Code.Length)
                                    .FirstOrDefault();

                                return new
                                {
                                    row.NoeFB,
                                    ChapterCode = chapter?.Code ?? "00",
                                    ChapterName = chapter?.Name ?? "سایر آیتم‌ها",
                                    ChapterYear = chapter?.Year ?? selected.Year
                                };
                            })
                            .OrderBy(group => group.Key.NoeFB)
                            .ThenBy(group => group.Key.ChapterCode)
                            .ToList();

                        foreach (var chapterGroup in chapterGroups)
                        {
                            var chapterKey = (
                                chapterGroup.Key.ChapterYear,
                                chapterGroup.Key.NoeFB,
                                chapterGroup.Key.ChapterCode);

                            table.Cell().ColumnSpan(8)
                                .Element(cell => cell.Background("#D9E1F2").Border(0.5f).Padding(4))
                                .AlignRight()
                                .Text($"فصل {ToPersianDigits(chapterGroup.Key.ChapterCode)} - {chapterGroup.Key.ChapterName}")
                                .Bold().FontSize(9);

                            foreach (var isStarItem in new[] { false, true })
                            {
                                var chapterRows = chapterGroup
                                    .Where(row => row.IsStar == isStarItem)
                                    .ToList();

                                if (chapterRows.Count == 0)
                                    continue;

                                foreach (var row in chapterRows)
                                {
                                    rowNo++;
                                    var rowBackground = rowNo % 2 == 0 ? "#E6E6E6" : "#FFFFFF";
                                    (decimal Quantity, decimal UnitPrice, decimal Total)? previous = null;

                                    table.Cell().RowSpan(versionRowSpan).Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2))
                                        .AlignCenter().AlignMiddle().Text(ToPersianDigits(rowNo.ToString())).FontSize(8);
                                    table.Cell().RowSpan(versionRowSpan).Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2))
                                        .AlignCenter().AlignMiddle().Text(ToPersianDigits(row.Code)).FontSize(8);
                                    table.Cell().RowSpan(versionRowSpan).Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2))
                                        .AlignRight().AlignMiddle().Text(ToPersianDigits(row.Description)).FontSize(8).Bold();
                                    table.Cell().RowSpan(versionRowSpan).Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2))
                                        .AlignCenter().AlignMiddle().Text(row.Unit).FontSize(8);

                                    foreach (var version in versions)
                                    {
                                        var value = row.Values.TryGetValue(version.ID, out var storedValue)
                                            ? storedValue
                                            : (Quantity: 0m, UnitPrice: 0m, Total: 0m);

                                        string qtyText = previous.HasValue && previous.Value.Quantity == value.Quantity ? "✓" : Format(value.Quantity);
                                        string unitText = previous.HasValue && previous.Value.UnitPrice == value.UnitPrice ? "✓" : Format(value.UnitPrice);
                                        string totalText = previous.HasValue && previous.Value.Total == value.Total ? "✓" : Format(value.Total);

                                        table.Cell().Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2)).AlignCenter().AlignMiddle().Text(qtyText).FontSize(8);
                                        table.Cell().Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2)).AlignCenter().AlignMiddle().Text(unitText).FontSize(8);
                                        table.Cell().Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2)).AlignCenter().AlignMiddle().Text(totalText).FontSize(8);
                                        table.Cell().Element(cell => cell.Background(rowBackground).Border(0.5f).Padding(2)).AlignCenter().AlignMiddle().Text(
                                            versionUserRoleInitials.GetValueOrDefault(version.UserId.ToString(), "-")).FontSize(8);
                                        previous = value;
                                    }
                                }
                            }

                            // ضرایب فقط برای آخرین نسخه زنجیره نمایش داده می‌شوند.
                            var latestVersion = versions
                                .OrderBy(x => x.VersionNo)
                                .ThenBy(x => x.InsertDateTime)
                                .LastOrDefault();

                            if (latestVersion != null &&
                                chapterCoefficients.TryGetValue(chapterKey, out var chapterVersionCoefficients) &&
                                chapterVersionCoefficients.TryGetValue(latestVersion.ID, out var coefficients))
                            {
                                decimal chapterBaseTotal = chapterGroup
                                    .SelectMany(row => row.Values.TryGetValue(latestVersion.ID, out var value)
                                        ? new[] { value.Total }
                                        : new[] { 0m })
                                    .Sum();

                                decimal chapterFinalTotal = chapterBaseTotal;
                                // همان ترتیب و منطق محاسبه گزارش مالی اصلی
                                chapterFinalTotal *= coefficients.Manteghe;
                                chapterFinalTotal *= coefficients.Balasari;
                                if (coefficients.Pishnahadi.HasValue)
                                    chapterFinalTotal *= coefficients.Pishnahadi.Value;

                                table.Cell().ColumnSpan(8)
                                    .Border(0.5f)
                                    .Padding(4)
                                    .AlignRight()
                                    .Text(text =>
                                    {
                                        text.DefaultTextStyle(style => style.Bold().FontSize(8));
                                        
                                        text.Span(Format(chapterBaseTotal));
                                        text.Span(" × ");
                                        text.Span(FormatCoefficient(coefficients.Manteghe));
                                        text.Span(" (ضریب منطقه‌ای) × ");
                                        text.Span(FormatCoefficient(coefficients.Balasari));
                                        text.Span(" (ضریب بالاسری)");
                                        if (coefficients.Pishnahadi.HasValue)
                                        {
                                            text.Span(" × ");
                                            text.Span(FormatCoefficient(coefficients.Pishnahadi));
                                            text.Span(" (ضریب پیشنهادی پیمانکار)");
                                        }
                                        text.Span(" = ");
                                        text.Span(Format(chapterFinalTotal));
                                        text.Span(" (ریال)");
                                    });
                            }
                        }
                    });

                    page.Footer().Column(col =>
                    {
                        col.Item().LineHorizontal(1);

                        // افراد هر ردیف از راست به چپ و مطابق ترتیب نسخه‌ها نمایش داده می‌شوند.
                        const int signersPerRow = 3;
                        for (int i = 0; i < signaturePeople.Count; i += signersPerRow)
                        {
                            var rowPeople = signaturePeople.Skip(i).Take(signersPerRow).ToList();
                            col.Item().PaddingTop(8).Row(row =>
                            {
                                // Row در QuestPDF از چپ به راست چیده می‌شود.
                                // خانه‌های خالی ابتدا درج می‌شوند تا اولین امضاکننده در سمت راست قرار بگیرد.
                                for (int j = rowPeople.Count; j < signersPerRow; j++)
                                    row.RelativeItem();

                                // درج معکوس افراد باعث نمایش ترتیب نهایی از راست به چپ می‌شود.
                                foreach (var person in rowPeople.AsEnumerable().Reverse())
                                {
                                    row.RelativeItem().AlignCenter().Column(personCol =>
                                    {
                                        personCol.Item().AlignCenter()
                                            .Text(person.FullName).FontSize(9).Bold();
                                        personCol.Item().AlignCenter()
                                            .Text(person.Role).FontSize(8);
                                        // فضای خالی برای درج امضا و مهر زیر نام و نقش
                                        personCol.Item().Height(24);
                                    });
                                }
                            });
                        }
                    });
                });
            });

            var pdf = document.GeneratePdf();
            return File(pdf, "application/pdf", $"SooratVaziat-{selected.Num}-Financial-History.pdf");
        }


        [HttpGet]
        public async Task<IActionResult> ExportSooratVaziatHistoryRizMetrePdf(string BAId)
        {
            if (!Guid.TryParse(BAId, out var selectedId))
                return BadRequest("شناسه صورت‌وضعیت معتبر نیست.");

            var selected = await _context.BaravordUsers.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ID == selectedId &&
                    x.Type == NoeBarAvord.SooratVaziat && x.ParentId.HasValue);

            if (selected == null)
                return NotFound("صورت‌وضعیت یافت نشد.");

            var versions = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.Type == NoeBarAvord.SooratVaziat &&
                            x.ParentId == selected.ParentId &&
                            x.Num == selected.Num && x.IsDeleted != true)
                .OrderBy(x => x.VersionNo)
                .ThenBy(x => x.InsertDateTime)
                .ToListAsync();

            if (versions.Count == 0)
                return NotFound("نسخه‌ای برای این صورت‌وضعیت پیدا نشد.");

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            var versionIds = versions.Select(x => x.ID).ToList();
            var contractorVersion = versions[0];
            var isContractor = contractorVersion.UserId.ToString() == currentUser.Id;

            var assignedEntityIds = await (
                from assignment in _context.WorkflowAssignments
                join instance in _context.WorkflowInstances
                    on assignment.WorkflowInstanceId equals instance.ID
                where assignment.UserId == currentUser.Id &&
                      versionIds.Contains(instance.EntityId) &&
                      instance.EntityType == nameof(clsBaravordUser)
                select instance.EntityId).Distinct().ToListAsync();

            var ownVersion = versions
                .Where(x => x.UserId.ToString() == currentUser.Id)
                .OrderByDescending(x => x.VersionNo)
                .FirstOrDefault();

            if (!isContractor && ownVersion == null && assignedEntityIds.Count == 0)
                return Forbid();

            if (!isContractor)
            {
                var visibleVersionNo = ownVersion?.VersionNo ??
                    versions.Where(x => assignedEntityIds.Contains(x.ID)).Max(x => x.VersionNo);
                versions = versions.Where(x => x.VersionNo <= visibleVersionNo).ToList();
            }

            versionIds = versions.Select(x => x.ID).ToList();

            var versionUserIds = versions.Select(x => x.UserId.ToString()).Distinct().ToList();
            var userDetails = await _context.UserDetails.AsNoTracking()
                .Where(x => versionUserIds.Contains(x.UserId))
                .ToListAsync();
            var userDetailsLookup = userDetails
                .GroupBy(x => x.UserId)
                .ToDictionary(x => x.Key, x => x.First());

            var roleInitials = new Dictionary<string, string>();
            var signaturePeople = new List<(string FullName, string Role)>();

            foreach (var userId in versionUserIds)
            {
                var user = await _userManager.FindByIdAsync(userId);
                var roles = user == null ? new List<string>() : await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault()?.Trim() ?? "بدون نقش";
                roleInitials[userId] = string.IsNullOrWhiteSpace(role)
                    ? "-"
                    : string.Join(" ", role.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Select(word => word.Substring(0, 1)));

                var fullName = userDetailsLookup.TryGetValue(userId, out var detail)
                    ? $"{detail.FirstName} {detail.LastName}".Trim()
                    : "";
                if (string.IsNullOrWhiteSpace(fullName))
                    fullName = user?.UserName ?? userId;

                if (!signaturePeople.Any(x => x.FullName == fullName && x.Role == role))
                    signaturePeople.Add((fullName, role));
            }

            var fbRows = await _context.FBs.AsNoTracking()
                .Where(x => versionIds.Contains(x.BarAvordId))
                .ToListAsync();

            var fbIds = fbRows.Select(x => x.ID).Distinct().ToList();
            var rizMetreRows = fbIds.Count == 0
                ? new List<clsRizMetreUsers>()
                : await _context.RizMetreUserses.AsNoTracking()
                    .Where(x => fbIds.Contains(x.FBId))
                    .OrderBy(x => x.Shomareh)
                    .ThenBy(x => x.LevelNumber)
                    .ThenBy(x => x.ID)
                    .ToListAsync();

            var years = versions.Select(x => x.Year).Distinct().ToList();
            var noeFbs = fbRows.Select(x => x.NoeFBId).Distinct().ToList();
            var itemCodes = fbRows.Select(x => x.Shomareh).Distinct().ToList();

            var fehrestRows = await _context.FehrestBahas.AsNoTracking()
                .Where(x => years.Contains((int)x.Sal) &&
                            x.NoeFB.HasValue &&
                            noeFbs.Contains(x.NoeFB.Value) &&
                            itemCodes.Contains(x.Shomareh))
                .ToListAsync();

            var fehrestLookup = fehrestRows
                .GroupBy(x => ((int)x.NoeFB!.Value, x.Shomareh))
                .ToDictionary(x => x.Key, x => x.First());

            string ToPersianDigits(string input)
            {
                if (string.IsNullOrEmpty(input))
                    return input;

                return input.Replace("0", "۰").Replace("1", "۱").Replace("2", "۲")
                    .Replace("3", "۳").Replace("4", "۴").Replace("5", "۵")
                    .Replace("6", "۶").Replace("7", "۷").Replace("8", "۸").Replace("9", "۹");
            }

            string Format(decimal? value) =>
                ToPersianDigits((value ?? 0m).ToString("#,##0.####"));

            var projectName = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.ID == selected.ParentId.Value)
                .Select(x => x.Name)
                .FirstOrDefaultAsync() ?? selected.Name;

            var itemGroups = fbRows
                .GroupBy(x => new { x.NoeFBId, x.Shomareh })
                .OrderBy(x => (int)x.Key.NoeFBId)
                .ThenBy(x => x.Key.Shomareh, StringComparer.Ordinal)
                .ToList();

            var document = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(QuestPDF.Helpers.PageSizes.A4);
                    page.Margin(15);
                    page.DefaultTextStyle(x => x.FontFamily("Tahoma").FontSize(9));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem(2).AlignLeft().Text(text =>
                            {
                                var pc = new System.Globalization.PersianCalendar();
                                var today = DateTime.Now;
                                text.Span("تاریخ پیمان : ").Bold().FontSize(8);
                                text.Span(ToPersianDigits($"{pc.GetYear(today)}/{pc.GetMonth(today):00}/{pc.GetDayOfMonth(today):00}")).FontSize(8);
                            });
                            row.RelativeItem(4).AlignCenter()
                                .Text($"« ریزه متره {selected.Name} »")
                                .Bold().FontSize(12);
                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("شماره پیمان : ").Bold().FontSize(8);
                                text.Span("524555").FontSize(8);
                            });
                        });

                        col.Item().PaddingTop(8).Row(row =>
                        {
                            row.RelativeItem(2).AlignRight().Text(text =>
                            {
                                text.Span("دستگاه اجرایی : ").Bold();
                                text.Span("ساکار");
                            });
                            row.RelativeItem(3).AlignCenter()
                                .Text($"عنوان پروژه : {projectName}").Bold();
                            row.RelativeItem(2).AlignLeft().Text($"سال فهرست بها : {ToPersianDigits(selected.Year.ToString())}").Bold();
                        });

                        col.Item().PaddingTop(4).Row(row =>
                        {
                            row.RelativeItem(2).AlignRight().Text("مشاور : پاد راه").Bold();
                            row.RelativeItem(2).AlignRight().Text("پیمانکار : ساکار").Bold();
                            row.RelativeItem(2).AlignLeft().Text(text =>
                            {
                                text.Span("صفحه ").FontSize(8);
                                text.CurrentPageNumber().Format(x => ToPersianDigits(x.ToString())).FontSize(8);
                                text.Span(" از ").FontSize(8);
                                text.TotalPages().Format(x => ToPersianDigits(x.ToString())).FontSize(8);
                            });
                        });
                        col.Item().PaddingTop(4).LineHorizontal(2);
                        col.Item().PaddingTop(2).LineHorizontal(1);
                    });

                    page.Content().ContentFromRightToLeft().Column(body =>
                    {
                        var itemIndex = 0;
                        foreach (var itemGroup in itemGroups)
                        {
                            itemIndex++;
                            var firstFb = itemGroup.OrderBy(x => x.BarAvordId == contractorVersion.ID ? 0 : 1).First();
                            fehrestLookup.TryGetValue(((int)itemGroup.Key.NoeFBId, itemGroup.Key.Shomareh), out var fehrest);
                            var itemDescription = fehrest?.Sharh ?? firstFb.BahayeVahedSharh ?? "";
                            var itemUnit = fehrest?.Vahed ?? "";
                            var itemStar = itemGroup.Any(x => x.BahayeVahedNew > 0) ? "*" : "";

                            var measurementsByKey = new Dictionary<string, Dictionary<Guid, clsRizMetreUsers>>();
                            var measurementDescriptions = new Dictionary<string, string>();

                            foreach (var version in versions)
                            {
                                var versionFb = itemGroup.FirstOrDefault(x => x.BarAvordId == version.ID);
                                if (versionFb == null)
                                    continue;

                                var sourceRows = rizMetreRows.Where(x => x.FBId == versionFb.ID)
                                    .OrderBy(x => x.Shomareh)
                                    .ThenBy(x => x.LevelNumber)
                                    .ThenBy(x => x.ID)
                                    .ToList();

                                var occurrenceByBaseKey = new Dictionary<string, int>();
                                foreach (var measurement in sourceRows)
                                {
                                    var baseKey = string.Join("|",
                                        measurement.Shomareh,
                                        measurement.ShomarehNew ?? "",
                                        measurement.Type ?? "",
                                        measurement.LevelNumber?.ToString() ?? "",
                                        measurement.Sharh ?? "",
                                        measurement.Des ?? "");

                                    occurrenceByBaseKey.TryGetValue(baseKey, out var occurrence);
                                    occurrenceByBaseKey[baseKey] = occurrence + 1;
                                    var key = baseKey + "|" + occurrence.ToString();

                                    if (!measurementsByKey.TryGetValue(key, out var values))
                                    {
                                        values = new Dictionary<Guid, clsRizMetreUsers>();
                                        measurementsByKey[key] = values;
                                        measurementDescriptions[key] = measurement.Sharh ?? "";
                                    }
                                    values[version.ID] = measurement;
                                }
                            }

                            var visibleMeasurementKeys = measurementsByKey.Keys
                                .Where(key => measurementsByKey[key].Values.Any(x =>
                                    (x.Tedad ?? 0m) != 0m || (x.Tool ?? 0m) != 0m ||
                                    (x.Arz ?? 0m) != 0m || (x.Ertefa ?? 0m) != 0m ||
                                    (x.Vazn ?? 0m) != 0m || (x.MeghdarJoz ?? 0m) != 0m))
                                .ToList();

                            body.Item().PaddingTop(8)
                                .Background("#d9d9d9").Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignRight()
                                .Text($"{ToPersianDigits(itemIndex.ToString())} - {itemStar}{ToPersianDigits(itemGroup.Key.Shomareh)} | {itemDescription} | واحد: {itemUnit}")
                                .Bold().FontSize(9);

                            // جدول خلاصه آیتم، مشابه گزارش اصلی ریزمتره
                            var latestVersionFb = itemGroup.FirstOrDefault(x => x.BarAvordId == versions[^1].ID);
                            decimal totalQuantity = latestVersionFb == null
                                ? 0m
                                : rizMetreRows.Where(x => x.FBId == latestVersionFb.ID)
                                    .Sum(x => x.MeghdarJoz ?? 0m);
                            decimal unitPrice = latestVersionFb?.BahayeVahedNew ?? 0m;
                            if (unitPrice == 0m && fehrest != null)
                                decimal.TryParse(fehrest.BahayeVahed ?? "0", out unitPrice);
                            decimal totalPrice = totalQuantity * unitPrice;

                            body.Item().PaddingTop(3).Table(summaryTable =>
                            {
                                summaryTable.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(6);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(3);
                                    columns.RelativeColumn(3);
                                });

                                summaryTable.Header(header =>
                                {
                                    string[] summaryTitles = { "شماره", "شرح", "مقدار", "واحد", "بهای واحد(ريال)", "بهای کل(ريال)" };
                                    foreach (var title in summaryTitles)
                                        header.Cell().Background("#9c9c9c").Border(1)
                                            .PaddingVertical(8).PaddingHorizontal(3)
                                            .AlignCenter().AlignMiddle().Text(title).Bold().FontSize(9);
                                });

                                var summaryBackground = "#d9d9d9";
                                summaryTable.Cell().Background(summaryBackground).Border(1).Padding(4)
                                    .AlignCenter().Text(itemStar + " " + ToPersianDigits(itemGroup.Key.Shomareh));
                                summaryTable.Cell().Background(summaryBackground).Border(1).Padding(4)
                                    .AlignRight().Text(ToPersianDigits(itemDescription));
                                summaryTable.Cell().Background(summaryBackground).Border(1).Padding(4)
                                    .AlignCenter().Text(Format(totalQuantity));
                                summaryTable.Cell().Background(summaryBackground).Border(1).Padding(4)
                                    .AlignCenter().Text(itemUnit);
                                summaryTable.Cell().Background(summaryBackground).Border(1).Padding(4)
                                    .AlignCenter().Text(Format(unitPrice));
                                summaryTable.Cell().Background(summaryBackground).Border(1).Padding(4)
                                    .AlignCenter().Text(Format(totalPrice));
                            });

                            body.Item().PaddingTop(3).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(36);
                                    columns.ConstantColumn(70);
                                    columns.RelativeColumn(2);
                                    columns.ConstantColumn(60);
                                    columns.ConstantColumn(60);
                                    columns.ConstantColumn(60);
                                    columns.ConstantColumn(60);
                                    columns.ConstantColumn(65);
                                    columns.ConstantColumn(65);
                                    columns.ConstantColumn(55);
                                });

                                table.Header(header =>
                                {
                                    string[] titles = { "ردیف", "شماره ریزمتره", "شرح", "تعداد", "طول", "عرض", "ارتفاع", "وزن", "مقدار جزء", "نقش" };
                                    foreach (var title in titles)
                                        header.Cell().Background("#9c9c9c").Border(1).PaddingVertical(8).PaddingHorizontal(3)
                                            .AlignCenter().AlignMiddle().Text(title).Bold().FontSize(9);
                                });

                                var rowNo = 0;
                                foreach (var key in visibleMeasurementKeys)
                                {
                                    rowNo++;
                                    var previous = (Tedad: (decimal?)null, Tool: (decimal?)null, Arz: (decimal?)null,
                                        Ertefa: (decimal?)null, Vazn: (decimal?)null, Meghdar: (decimal?)null);

                                    var groupBackground = rowNo % 2 == 0 ? "#E6E6E6" : "#FFFFFF";
                                    var firstMeasurement = measurementsByKey[key].Values.FirstOrDefault();
                                    var measurementNumber = firstMeasurement?.ShomarehNew ??
                                        firstMeasurement?.Shomareh.ToString() ?? "—";

                                    // مشخصات هر ریزمتره برای تمام نسخه‌های کاربران فقط یک‌بار نمایش داده می‌شود.
                                    table.Cell().RowSpan((uint)versions.Count).Background(groupBackground).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                        .AlignMiddle().Text(ToPersianDigits(rowNo.ToString())).FontSize(8);
                                    table.Cell().RowSpan((uint)versions.Count).Background(groupBackground).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                        .AlignMiddle().Text(ToPersianDigits(measurementNumber)).FontSize(8);
                                    table.Cell().RowSpan((uint)versions.Count).Background(groupBackground).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignRight()
                                        .AlignMiddle().Text(ToPersianDigits(measurementDescriptions[key])).FontSize(8);

                                    foreach (var version in versions)
                                    {
                                        measurementsByKey[key].TryGetValue(version.ID, out var measurement);
                                        var current = (
                                            Tedad: measurement?.Tedad ?? 0m,
                                            Tool: measurement?.Tool ?? 0m,
                                            Arz: measurement?.Arz ?? 0m,
                                            Ertefa: measurement?.Ertefa ?? 0m,
                                            Vazn: measurement?.Vazn ?? 0m,
                                            Meghdar: measurement?.MeghdarJoz ?? 0m);

                                        var background = groupBackground;
                                        string Display(decimal value, decimal? oldValue) =>
                                            oldValue.HasValue && oldValue.Value == value ? "✓" : Format(value);

                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(Display(current.Tedad, previous.Tedad)).FontSize(8);
                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(Display(current.Tool, previous.Tool)).FontSize(8);
                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(Display(current.Arz, previous.Arz)).FontSize(8);
                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(Display(current.Ertefa, previous.Ertefa)).FontSize(8);
                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(Display(current.Vazn, previous.Vazn)).FontSize(8);
                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(Display(current.Meghdar, previous.Meghdar)).FontSize(8);
                                        table.Cell().Background(background).Border(1).PaddingVertical(5).PaddingHorizontal(3).AlignCenter()
                                            .Text(roleInitials.GetValueOrDefault(version.UserId.ToString(), "-")).FontSize(8);

                                        previous = current;
                                    }
                                }

                                if (visibleMeasurementKeys.Count == 0)
                                {
                                    table.Cell().ColumnSpan(10).Border(0.5f).Padding(4).AlignCenter()
                                        .Text("برای این آیتم ریزمتره‌ای ثبت نشده است.").FontSize(8);
                                }
                            });
                        }
                    });

                    page.Footer().Height(80).Column(col =>
                    {
                        col.Item().LineHorizontal(1);
                        const int signersPerRow = 3;
                        for (int i = 0; i < signaturePeople.Count; i += signersPerRow)
                        {
                            var rowPeople = signaturePeople.Skip(i).Take(signersPerRow).ToList();
                            col.Item().PaddingTop(7).Row(row =>
                            {
                                for (int j = rowPeople.Count; j < signersPerRow; j++)
                                    row.RelativeItem();

                                foreach (var person in rowPeople.AsEnumerable().Reverse())
                                {
                                    row.RelativeItem().AlignCenter().Column(personCol =>
                                    {
                                        personCol.Item().AlignCenter().Text(person.FullName).FontSize(9).Bold();
                                        personCol.Item().AlignCenter().Text(person.Role).FontSize(8);
                                        personCol.Item().Height(35);
                                    });
                                }
                            });
                        }
                    });
                });
            });

            var pdf = document.GeneratePdf();
            return File(pdf, "application/pdf",
                $"SooratVaziat-{selected.Num}-RizMetre-History.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> ExportSooratVaziatHistoryFosoulPdf(string BAId)
        {
            if (!Guid.TryParse(BAId, out var selectedId))
                return BadRequest("شناسه صورت‌وضعیت معتبر نیست.");

            var selected = await _context.BaravordUsers.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ID == selectedId &&
                    x.Type == NoeBarAvord.SooratVaziat && x.ParentId.HasValue);
            if (selected == null)
                return NotFound("صورت‌وضعیت یافت نشد.");

            var versions = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.Type == NoeBarAvord.SooratVaziat &&
                            x.ParentId == selected.ParentId &&
                            x.Num == selected.Num && x.IsDeleted != true)
                .OrderBy(x => x.VersionNo)
                .ThenBy(x => x.InsertDateTime)
                .ToListAsync();

            if (versions.Count == 0)
                return NotFound("نسخه‌ای برای این صورت‌وضعیت پیدا نشد.");

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            var versionIds = versions.Select(x => x.ID).ToList();
            var contractorVersion = versions.OrderBy(x => x.VersionNo).First();
            var isContractor = contractorVersion.UserId.ToString() == currentUser.Id;
            var assignedEntityIds = await (
                from assignment in _context.WorkflowAssignments
                join instance in _context.WorkflowInstances on assignment.WorkflowInstanceId equals instance.ID
                where assignment.UserId == currentUser.Id &&
                      versionIds.Contains(instance.EntityId) &&
                      instance.EntityType == nameof(clsBaravordUser)
                select instance.EntityId).Distinct().ToListAsync();

            var ownVersion = versions.Where(x => x.UserId.ToString() == currentUser.Id)
                .OrderByDescending(x => x.VersionNo).FirstOrDefault();
            if (!isContractor && ownVersion == null && assignedEntityIds.Count == 0)
                return Forbid();

            if (!isContractor)
            {
                var visibleVersionNo = ownVersion?.VersionNo ??
                    versions.Where(x => assignedEntityIds.Contains(x.ID)).Max(x => x.VersionNo);
                versions = versions.Where(x => x.VersionNo <= visibleVersionNo).ToList();
            }

            var visibleIds = versions.Select(x => x.ID).ToList();
            var versionModels = new List<SooratVaziatHistoryFosoulPdfVersion>();

            foreach (var version in versions)
            {
                var versionUserId = version.UserId.ToString();
                var versionUser = await _userManager.FindByIdAsync(versionUserId);
                var roles = versionUser == null
                    ? new List<string>()
                    : await _userManager.GetRolesAsync(versionUser);
                var role = roles.FirstOrDefault()?.Trim() ?? "-";
                var roleInitials = string.IsNullOrWhiteSpace(role)
                    ? "-"
                    : string.Join(" ", role.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Select(word => word.Substring(0, 1)));

                var userDetail = await _context.UserDetails.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.UserId == versionUserId);
                var signerName = userDetail == null
                    ? ""
                    : $"{userDetail.FirstName} {userDetail.LastName}".Trim();

                if (string.IsNullOrWhiteSpace(signerName))
                    signerName = versionUser?.UserName ?? versionUserId;

                versionModels.Add(new SooratVaziatHistoryFosoulPdfVersion
                {
                    Id = version.ID,
                    RoleInitials = roleInitials,
                    SignerName = signerName,
                    SignerRole = role
                });
            }

            var years = versions.Select(x => x.Year).Distinct().ToList();
            var noeFbs = versions.SelectMany(x =>
                    (x.NoeFBs ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Select(x => int.TryParse(x, out var value) ? value : 0)
                .Where(x => x > 0).Distinct().ToList();

            var chapters = await _context.Fosouls.AsNoTracking()
                .Where(x => years.Contains(x.Year) && noeFbs.Contains((int)x.NoeFB))
                .OrderBy(x => x.NoeFB).ThenBy(x => x.order).ThenBy(x => x.Code)
                .Select(x => new
                {
                    x.Code,
                    x.Name,
                    x.Year,
                    NoeFB = (int)x.NoeFB
                }).ToListAsync();

            var fbRows = await _context.FBs.AsNoTracking()
                .Where(x => visibleIds.Contains(x.BarAvordId))
                .ToListAsync();
            var starRows = await _context.RizMetreStars.AsNoTracking()
                .Include(x => x.ItemFBStar)
                .Where(x => visibleIds.Contains(x.ItemFBStar.BaravordId))
                .ToListAsync();

            var fbCodes = fbRows.Select(x => x.Shomareh).Distinct().ToList();
            var fehrestRows = await _context.FehrestBahas.AsNoTracking()
                .Where(x => years.Contains((int)x.Sal) &&
                            fbCodes.Contains(x.Shomareh) &&
                            x.NoeFB.HasValue &&
                            noeFbs.Contains((int)x.NoeFB.Value))
                .ToListAsync();
            var fehrestLookup = fehrestRows
                .GroupBy(x => ((int)x.NoeFB!.Value, x.Shomareh))
                .ToDictionary(x => x.Key, x => x.First());

            var chapterRows = new Dictionary<(int Year, int NoeFB, string Code),
                SooratVaziatHistoryFosoulPdfRow>();

            foreach (var chapter in chapters)
            {
                var key = (chapter.Year, chapter.NoeFB, chapter.Code);
                if (!chapterRows.ContainsKey(key))
                {
                    chapterRows[key] = new SooratVaziatHistoryFosoulPdfRow
                    {
                        NoeFB = chapter.NoeFB,
                        NoeFBName = ((NoeFehrestBaha)chapter.NoeFB) switch
                        {
                            NoeFehrestBaha.RahoBand => "راه، راه‌آهن و باند فرودگاه",
                            NoeFehrestBaha.RahDari => "راهداری",
                            NoeFehrestBaha.Abnie => "ابنیه",
                            NoeFehrestBaha.Barghi => "تأسیسات برقی",
                            NoeFehrestBaha.Mekaniki => "تأسیسات مکانیکی",
                            NoeFehrestBaha.MareMat => "مرمت بناهای تاریخی",
                            _ => ""
                        },
                        ChapterCode = chapter.Code,
                        ChapterName = chapter.Name
                    };
                }
            }

            var contractorUserId = contractorVersion.UserId.ToString();
            var contractorCompanyId = await _context.UserDetails.AsNoTracking()
                .Where(x => x.UserId == contractorUserId)
                .Select(x => x.CompanyId)
                .FirstOrDefaultAsync();

            var contractorChapterCoefficients = contractorCompanyId.HasValue
                ? await _context.ZaribPishnahadiPaymanKarFosouls
                    .Include(x => x.ZaribPishnahadiPaymanKar)
                    .Where(x => x.ZaribPishnahadiPaymanKar.BarAvordUserId == selected.ParentId &&
                                x.ZaribPishnahadiPaymanKar.CompanyId == contractorCompanyId)
                    .ToListAsync()
                : new List<clsZaribPishnahadiPaymanKarFosoul>();

            var chapterFactors = new Dictionary<(int Year, int NoeFB, string Code, Guid VersionId), decimal>();
            foreach (var chapter in chapters)
            {
                foreach (var version in versions.Where(x => x.Year == chapter.Year &&
                    (x.NoeFBs ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Contains(chapter.NoeFB.ToString())))
                {
                    var factorResult = RizMetreCommon.GetZarayeb(new RequestGetZarayebDto
                    {
                        BarAvordId = version.ID,
                        NoeFBId = (NoeFehrestBaha)chapter.NoeFB,
                        Year = version.Year
                    }, _context);
                    var chapterDefaultFactors = await (
                        from coefficient in _context.ZarayebFosouls.AsNoTracking()
                        join chapterInfo in _context.Fosouls.AsNoTracking()
                            on coefficient.FaslId equals chapterInfo.Id
                        where chapterInfo.Code == chapter.Code &&
                              chapterInfo.Year == chapter.Year &&
                              (int)chapterInfo.NoeFB == chapter.NoeFB
                        select new
                        {
                            coefficient.ZaribBalaSari,
                            coefficient.ZaribManteghe
                        }).FirstOrDefaultAsync();

                    var balasari = chapterDefaultFactors?.ZaribBalaSari ??
                                   factorResult.zaribBalaSari ?? 1m;
                    var manteghe = chapterDefaultFactors?.ZaribManteghe ??
                                  factorResult.zaribManteghe ?? 1m;
                    var proposed = contractorChapterCoefficients
                        .FirstOrDefault(x => x.Code == chapter.Code)
                        ?.ZaribJoz ?? 1m;

                    chapterFactors[(chapter.Year, chapter.NoeFB, chapter.Code, version.ID)] =
                        balasari * manteghe * proposed;
                }
            }

            void AddAmount(int year, int noeFB, string itemCode, Guid versionId, decimal amount, bool isStar)
            {
                var chapter = chapters
                    .Where(x => x.Year == year && (int)x.NoeFB == noeFB &&
                                !string.IsNullOrEmpty(itemCode) &&
                                itemCode.StartsWith(x.Code, StringComparison.Ordinal))
                    .OrderByDescending(x => x.Code.Length)
                    .FirstOrDefault();
                if (chapter == null)
                    return;

                var key = (chapter.Year, (int)chapter.NoeFB, chapter.Code);
                if (!chapterRows.TryGetValue(key, out var row))
                    return;

                if (!row.Versions.TryGetValue(versionId, out var amounts))
                {
                    amounts = new SooratVaziatHistoryFosoulPdfAmounts();
                    row.Versions[versionId] = amounts;
                }

                var factor = chapterFactors.GetValueOrDefault((chapter.Year, (int)chapter.NoeFB, chapter.Code, versionId), 1m);
                if (isStar)
                {
                    amounts.StarWithoutCoefficients += amount;
                    amounts.StarWithCoefficients += amount * factor;
                }
                else
                {
                    amounts.BaseWithoutCoefficients += amount;
                    amounts.BaseWithCoefficients += amount * factor;
                }
            }

            foreach (var fb in fbRows)
            {
                var key = ((int)fb.NoeFBId, fb.Shomareh);
                var unitPrice = fb.BahayeVahedNew > 0
                    ? fb.BahayeVahedNew
                    : fehrestLookup.TryGetValue(key, out var fehrest) &&
                      decimal.TryParse(fehrest.BahayeVahed, out var price) ? price : 0m;

                var version = versions.FirstOrDefault(x => x.ID == fb.BarAvordId);
                if (version != null)
                    AddAmount(version.Year, (int)fb.NoeFBId, fb.Shomareh,
                        fb.BarAvordId, (fb.SumRizMetre ?? 0m) * unitPrice, false);
            }

            foreach (var star in starRows)
            {
                var version = versions.FirstOrDefault(x => x.ID == star.ItemFBStar.BaravordId);
                if (version != null)
                    AddAmount(version.Year, (int)star.ItemFBStar.NoeFBId,
                        star.ItemFBStar.Shomareh, star.ItemFBStar.BaravordId,
                        (star.MeghdarJoz ?? 0m) * star.ItemFBStar.BahayeVahed, true);
            }

            var orderedRows = chapterRows.Values
                .Where(row => row.Versions.Values.Any(value =>
                    value.BaseWithoutCoefficients != 0m || value.StarWithoutCoefficients != 0m))
                .OrderBy(row => row.NoeFB)
                .ThenBy(row => row.ChapterCode, StringComparer.Ordinal)
                .ToList();

            var projectName = await _context.BaravordUsers.AsNoTracking()
                .Where(x => x.ID == selected.ParentId)
                .Select(x => x.Name)
                .FirstOrDefaultAsync() ?? selected.Name;

            var document = new SooratVaziatHistoryFosoulPdfDocument(
                selected.Name,
                projectName,
                "524555",
                selected.Year,
                versionModels,
                orderedRows);
            var pdf = document.GeneratePdf();
            return File(pdf, "application/pdf",
                $"SooratVaziat-{selected.Num}-Fosoul-History.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> ExportFinancialPdf(string BAId)
        {
            Guid barAvordId = Guid.Parse(BAId);

            var baravordUser = await _context.BaravordUsers
                .FirstAsync(x => x.ID == barAvordId);

            string projectName = baravordUser.Name;

            List<clsZaribPishnahadiPaymanKarFosoul> lstZPPaymanKar = new List<clsZaribPishnahadiPaymanKarFosoul>();

            Guid? CompanyId = Guid.Parse("7D9BD20C-6FD3-458C-0B05-08DE745B0EBA");
            if (baravordUser.Type != NoeBarAvord.BarAvord)
            {
                ///در صورتی که صورت وضعیت میباشد بایستی 
                /////پیمانکار گزارش بگیرد
                ///در نتیجه بایستی آیدی کومپانی موجود باشد
                ///تا بتوان ضریب پیشنهادی پبمانکار را پیدا کرد
                ///

                if (baravordUser.ParentId != null)
                {

                    var parent = await _context.BaravordUsers
                        .FirstAsync(x => x.ID == baravordUser.ParentId);

                    projectName = parent.Name;
                }
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    CompanyId = _context.UserDetails.First(x => x.UserId == user.Id).CompanyId;

                    lstZPPaymanKar = _context.ZaribPishnahadiPaymanKarFosouls.Include(x => x.ZaribPishnahadiPaymanKar)
                                         .Where(x => x.ZaribPishnahadiPaymanKar.BarAvordUserId == baravordUser.ParentId && x.ZaribPishnahadiPaymanKar.CompanyId == CompanyId).ToList();

                }

                if (CompanyId == null)
                {
                    return null;
                }
            }
            else
                baravordUser.Name = "برآورد اولیه";




            #region ریز متره ها

            List<RizMetreForReportDto> allItemsWithRizMetre =
                await _context.RizMetreUserses
                .Include(x => x.FB)
                .ThenInclude(x => x.BaravordUser)
                .Where(x => x.FB.BarAvordId == barAvordId)
                .Select(x => new RizMetreForReportDto
                {
                    Code = x.ShomarehNew,
                    Sharh = x.Sharh,
                    Tedad = x.Tedad,
                    Tool = x.Tool,
                    Arz = x.Arz,
                    Ertefa = x.Ertefa,
                    Vazn = x.Vazn,
                    JameJoz = x.MeghdarJoz,
                    NoeFB = (int)x.FB.NoeFBId,
                    NoeFBName =
                        x.FB.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" :
                        x.FB.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری" :
                        x.FB.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" :
                        x.FB.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                        x.FB.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" :
                        x.FB.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                    Year = x.FB.BaravordUser.Year,
                    ItemShomareh = x.FB.Shomareh,
                    BahayeVahedNew = x.FB.BahayeVahedNew
                })
                .OrderBy(x => x.NoeFB)
                .ThenBy(x => x.ItemShomareh)
                .ToListAsync();

            #endregion



            // چون سمت اول Join در حافظه است، جایگزین‌ها را با فیلتر سال و نوع فهرست بها
            // یک‌بار از دیتابیس می‌خوانیم تا کل جدول Replace ناخواسته enumerate نشود.
            var itemYears = allItemsWithRizMetre.Select(x => x.Year).Distinct().ToArray();
            var itemNoeFBs = allItemsWithRizMetre
                .Select(x => (NoeFehrestBaha)x.NoeFB)
                .Distinct()
                .ToArray();

            var replacements = await _context.FehrestBahaItemsReplaces
                .AsNoTracking()
                .Where(x => itemYears.Contains(x.Year) && itemNoeFBs.Contains(x.NoeFB))
                .ToListAsync();

            var allItemsWithRizMetre1 =
    (from itemRM in allItemsWithRizMetre
     join replace in replacements
     on new
     {
         FBShomarehMain = itemRM.ItemShomareh,
         NoeFB = (NoeFehrestBaha)itemRM.NoeFB,
         itemRM.Year
     }
     equals new
     {
         replace.FBShomarehMain,
         replace.NoeFB,
         replace.Year
     }
     into gj
     from replace in gj.DefaultIfEmpty()
     select new RizMetreForReportDto
     {
         Code = itemRM.Code,
         Sharh = itemRM.Sharh,
         Tedad = itemRM.Tedad,
         Tool = itemRM.Tool,
         Arz = itemRM.Arz,
         Ertefa = itemRM.Ertefa,
         Vazn = itemRM.Vazn,
         JameJoz = itemRM.JameJoz,
         NoeFB = itemRM.NoeFB,
         NoeFBName = itemRM.NoeFBName,
         Year = itemRM.Year,

         ShomarehMain = itemRM.ItemShomareh,
         BahayeVahedNew = itemRM.BahayeVahedNew,

         ItemShomareh = replace != null
             ? replace.FBShomarehNew
             : itemRM.ItemShomareh
     }).ToList();

            #region آیتم های ستاره دار

            List<RizMetreForReportDto> lstItemFBStars =
                await _context.RizMetreStars
                .Include(x => x.ItemFBStar)
                .ThenInclude(x => x.Vahed)
                .Where(x => x.ItemFBStar.BaravordId == barAvordId)
                .Select(i => new RizMetreForReportDto
                {
                    JameJoz = i.MeghdarJoz,
                    NoeFB = (int)i.ItemFBStar.NoeFBId,
                    NoeFBName =
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",

                    Year = i.ItemFBStar.BaravordUser.Year,

                    ItemShomareh = i.ItemFBStar.Shomareh,

                    ShomarehMain = i.ItemFBStar.Shomareh,

                    ItemSharh = i.ItemFBStar.Sharh,

                    BahayeVahed = i.ItemFBStar.BahayeVahed,

                    BahayeVahedNew = i.ItemFBStar.BahayeVahed,

                    Vahed = i.ItemFBStar.Vahed.Name,

                    BahayeKol = i.ItemFBStar.BahayeVahed * i.MeghdarJoz
                })
                .ToListAsync();

            #endregion

            #region فهرست بها

            var fehrest =
                await (from fb in _context.FehrestBahas
                       join rep in _context.FehrestBahaItemsReplaces
                       on fb.Shomareh equals rep.FBShomarehMain into grp
                       from rep in grp.DefaultIfEmpty()

                       where fb.Sal == baravordUser.Year

                       select new
                       {
                           fb.Shomareh,
                           fb.Sharh,
                           fb.Vahed,
                           fb.BahayeVahed,
                           fb.NoeFB,
                           fb.Sal,

                           ShomarehMain = fb.Shomareh,

                           NewCode = rep != null
                               ? rep.FBShomarehNew
                               : fb.Shomareh

                       }).ToListAsync();

            #endregion

            #region اتصال ریز متره به آیتم

            var itemsByMainCode = allItemsWithRizMetre1
                .Where(x => !string.IsNullOrEmpty(x.ShomarehMain) && x.ShomarehMain.Length >= 6)
                .ToLookup(x => x.ShomarehMain.Substring(0, 6), StringComparer.Ordinal);

            var items =
                (from f in fehrest
                 from r in itemsByMainCode[f.ShomarehMain ?? string.Empty]

                 where
                     f.NoeFB == (NoeFehrestBaha)r.NoeFB &&
                     f.Sal == r.Year

                 select new RizMetreForReportDto
                 {
                     NoeFB = r.NoeFB,
                     NoeFBName = r.NoeFBName,
                     ItemShomareh = r.ItemShomareh,
                     ShomarehMain = f.ShomarehMain!= r.ItemShomareh? r.ItemShomareh: f.ShomarehMain,

                     ItemSharh = f.Sharh,

                     Vahed = f.Vahed,

                     JameJoz = r.JameJoz,

                     BahayeVahed =
                        (r.BahayeVahedNew == null || r.BahayeVahedNew == 0)
                        ? decimal.Parse(f.BahayeVahed ?? "0")
                        : r.BahayeVahedNew,

                     BahayeKol =
                        ((r.BahayeVahedNew == null || r.BahayeVahedNew == 0)
                        ? decimal.Parse(f.BahayeVahed ?? "0")
                        : r.BahayeVahedNew) * r.JameJoz

                 }).ToList();

            items.AddRange(lstItemFBStars);

            #endregion



            #region فصل ها

            string[] noeFBs = baravordUser.NoeFBs.Split(',');

            List<FosoulForFinancialDto> fosoul = await
            (
                from fosoulItem in _context.Fosouls

                join zarib in _context.ZarayebFosouls
                    on fosoulItem.Id equals zarib.FaslId into zaribGroup

                from zarib in zaribGroup.DefaultIfEmpty()

                where fosoulItem.Year == baravordUser.Year
                      && noeFBs.Contains(((int)fosoulItem.NoeFB).ToString())

                orderby fosoulItem.NoeFB

                select new FosoulForFinancialDto
                {
                    Code = fosoulItem.Code,
                    Description = fosoulItem.Description,
                    Id = fosoulItem.Id,
                    LatinName = fosoulItem.LatinName,
                    Name = fosoulItem.Name,
                    NoeFB = fosoulItem.NoeFB,
                    order = fosoulItem.order,
                    Year = fosoulItem.Year,

                    ZaribBalasari = zarib != null ? zarib.ZaribBalaSari : null,
                    ZaribMantaghe = zarib != null ? zarib.ZaribManteghe : null
                }
            ).ToListAsync();



            //List <FosoulForFinancialDto> fosoul =
            //    await _context.Fosouls.Include(x=>x.zaraye)
            //    .Where(x =>
            //        x.Year == baravordUser.Year &&
            //        noeFBs.Contains(((int)x.NoeFB).ToString()))
            //    .OrderBy(x => x.NoeFB)
            //    .ThenBy(x => x.Code)
            //    .Select(x => new FosoulForFinancialDto
            //    {
            //        Code = x.Code,
            //        Description = x.Description,
            //        Id = x.Id,
            //        LatinName = x.LatinName,
            //        Name = x.Name,
            //        NoeFB = x.NoeFB,
            //        order = x.order,
            //        Year = x.Year,

            //    }).ToListAsync();

            foreach (var fasl in fosoul)
            {
                ////محاسبه ضرایب
                RequestGetZarayebDto requestGetZarayeb = new RequestGetZarayebDto
                {
                    BarAvordId = barAvordId,
                    NoeFBId = fasl.NoeFB,
                    Year = baravordUser.Year
                };
                ResultGetZarayebDto result = RizMetreCommon.GetZarayeb(requestGetZarayeb, _context);
                decimal zaribBalaSari = result.zaribBalaSari != null ? result.zaribBalaSari.Value : 1;
                decimal zaribManteghe = result.zaribManteghe != null ? result.zaribManteghe.Value : 1;

                fasl.ZaribBalasari = fasl.ZaribBalasari == null ? zaribBalaSari : fasl.ZaribBalasari;
                fasl.ZaribMantaghe = fasl.ZaribMantaghe == null ? zaribManteghe : fasl.ZaribMantaghe;

                clsZaribPishnahadiPaymanKarFosoul? ZPPaymanKar = lstZPPaymanKar.FirstOrDefault(x => x.Code == fasl.Code);
                if (ZPPaymanKar != null)
                {
                    fasl.ZaribPishnahadiPK = ZPPaymanKar.ZaribJoz;
                }

            }




            #endregion

            #region مدل گزارش

            var report = fosoul
                .GroupBy(f => new
                {
                    f.NoeFB
                })
                .Select(gNoeFB => new FinancialNoeFBVm
                {
                    NoeFB = (int)gNoeFB.Key.NoeFB,

                    NoeFBName = gNoeFB.Key.NoeFB switch
                    {
                        NoeFehrestBaha.RahoBand => "راه، راه‌آهن و باند فرودگاه",

                        NoeFehrestBaha.RahDari => "راهداری",

                        NoeFehrestBaha.Abnie => "ابنیه",

                        NoeFehrestBaha.Barghi => "تأسیسات برقی",

                        NoeFehrestBaha.Mekaniki => "تأسیسات مکانیکی",

                        NoeFehrestBaha.MareMat => "مرمت بناهای تاریخی",

                        _ => ""
                    },

                    Chapters = gNoeFB
                        .OrderBy(x => x.Code)
                        .Select(f => new FinancialChapterVm
                        {
                            ChapterCode = f.Code,

                            ChapterName = f.Name,

                            NoeFB = (int)f.NoeFB,
                            ZaribBalasari = f.ZaribBalasari,
                            ZaribMantaghe = f.ZaribMantaghe,
                            ZaribPishnahadiPK = f.ZaribPishnahadiPK,

                            BaseItems = items
                                .Where(x =>
                                    x.NoeFB == (int)f.NoeFB &&
                                    x.ItemShomareh.StartsWith(f.Code))
                                .GroupBy(x => new
                                {
                                    x.ItemShomareh,
                                    //x.ShomarehMain,
                                    x.ItemSharh,
                                    x.Vahed,
                                    x.BahayeVahed,
                                    x.BahayeVahedNew
                                })
                                .Select(g => new FinancialItemVm
                                {
                                    ItemCode = g.Key.ItemShomareh,

                                    ItemSharh = g.Key.ItemSharh,

                                    Vahed = g.Key.Vahed,

                                    BahayeVahed = g.Key.BahayeVahed,

                                    IsStarItem =
                                        g.Key.BahayeVahedNew != null &&
                                        g.Key.BahayeVahedNew != 0,

                                    Meghdar = g.Sum(x => x.JameJoz ?? 0),

                                    BahayeKol = g.Sum(x => x.BahayeKol ?? 0)
                                })
                                .Where(x => !x.IsStarItem)
                                .OrderBy(x => x.ItemCode)
                                .ToList(),

                            StarItems = items
                                .Where(x =>
                                    x.NoeFB == (int)f.NoeFB &&
                                    x.ShomarehMain.StartsWith(f.Code))
                                .GroupBy(x => new
                                {
                                    x.ShomarehMain,
                                    x.ItemSharh,
                                    x.Vahed,
                                    x.BahayeVahed,
                                    x.BahayeVahedNew
                                })
                                .Select(g => new FinancialItemVm
                                {
                                    ItemCode = g.Key.ShomarehMain,

                                    ItemSharh = g.Key.ItemSharh,

                                    Vahed = g.Key.Vahed,

                                    BahayeVahed = g.Key.BahayeVahed,

                                    IsStarItem =
                                        g.Key.BahayeVahedNew != null &&
                                        g.Key.BahayeVahedNew != 0,

                                    Meghdar = g.Sum(x => x.JameJoz ?? 0),

                                    BahayeKol = g.Sum(x => x.BahayeKol ?? 0)
                                })
                                .Where(x => x.IsStarItem)
                                .OrderBy(x => x.ItemCode)
                                .ToList()

                        })
                        .ToList()

                })
                .OrderBy(x => x.NoeFB)
                .ToList();

            #endregion

            List<clsFehrestBahaItemsReplace> lstFBItemReplaces = _context.FehrestBahaItemsReplaces.Where(x => x.Year == baravordUser.Year).ToList();

            List<clsTajhizKargahDarsad> lstTajhizKargahDarsad =
                _context.TajhizKargahDarsads.Where(x => x.BarAvordUserId == barAvordId).ToList();

            // Lookupها جای FirstOrDefaultهای تکراری داخل حلقه‌های گزارش را می‌گیرند.
            // GroupBy + First رفتار قبلی (اولین رکورد مطابق ترتیب لیست) را حفظ می‌کند.
            var replaceByNewCode = lstFBItemReplaces
                .Where(x => x.FBShomarehNew != null)
                .GroupBy(x => x.FBShomarehNew)
                .ToDictionary(g => g.Key, g => g.First());

            var tajhizByNoeFB = lstTajhizKargahDarsad
                .Where(x => x.Meghdar != 0)
                .GroupBy(x => (int)x.NoeFB)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var chapter in report)
            {
                foreach (var chap in chapter.Chapters)
                {
                    string strChapterCode = chap.ChapterCode;
                    foreach (var baseItem in chap.BaseItems)
                    {
                        replaceByNewCode.TryGetValue(baseItem.ItemCode, out clsFehrestBahaItemsReplace? fehrestBahaItemsReplace);
                        if (fehrestBahaItemsReplace != null)
                        {
                            baseItem.ItemCode = fehrestBahaItemsReplace.FBShomarehMain;
                            strChapterCode = fehrestBahaItemsReplace.FBShomarehMain.Substring(0, 2);
                        }

                    }
                    chap.ChapterCode = strChapterCode;
                }
                tajhizByNoeFB.TryGetValue(chapter.NoeFB, out var tajhiz);
                if (tajhiz != null)
                {
                    chapter.TajhizKargahAmount = tajhiz.Meghdar;
                    chapter.TajhizKargahPercent = tajhiz.Darsad;
                }

                //chapter.Chapters.Sort((x, y) =>
                //    string.Compare(x.ChapterCode, y.ChapterCode, StringComparison.Ordinal));

                chapter.Chapters = chapter.Chapters
                    .OrderBy(x => x.BaseItems.FirstOrDefault()?.ItemCode)
                    .ThenBy(x => x.ChapterCode)
                    .ToList();
            }



            var document =
                new FinancialPdfDocument(
                    report,
                    baravordUser,
                    projectName);

            byte[] pdf = document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"گزارش مالی_{projectName}.pdf");
        }


        [HttpPost]
        public async Task<IActionResult> ExportBaravordFullPdf(Guid BAId)
        {

            ////////////////////
            //// دفترچه //////////
            ////////////////////

            ShowBarAvordCommon showBarAvord = new ShowBarAvordCommon();

            Guid barAvordId = BAId;

            var baravordUser = _context.BaravordUsers
                .FirstOrDefault(x => x.ID == barAvordId);

            if (baravordUser == null)
                return NotFound();

            string projectName = baravordUser.Name;

            List<clsZaribPishnahadiPaymanKarFosoul> lstZPPaymanKar = new List<clsZaribPishnahadiPaymanKarFosoul>();


            Guid? CompanyId = Guid.Parse("7D9BD20C-6FD3-458C-0B05-08DE745B0EBA");
            if (baravordUser.Type != NoeBarAvord.BarAvord)
            {
                ///در صورتی که صورت وضعیت میباشد بایستی 
                /////پیمانکار گزارش بگیرد
                ///در نتیجه بایستی آیدی کومپانی موجود باشد
                ///تا بتوان ضریب پیشنهادی پبمانکار را پیدا کرد
                ///

                if (baravordUser.ParentId != null)
                {

                    var parent = await _context.BaravordUsers
                        .FirstAsync(x => x.ID == baravordUser.ParentId);

                    projectName = parent.Name;
                }
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    CompanyId = _context.UserDetails.First(x => x.UserId == user.Id).CompanyId;

                    lstZPPaymanKar = _context.ZaribPishnahadiPaymanKarFosouls.Include(x => x.ZaribPishnahadiPaymanKar)
                                         .Where(x => x.ZaribPishnahadiPaymanKar.BarAvordUserId == baravordUser.ParentId && x.ZaribPishnahadiPaymanKar.CompanyId == CompanyId).ToList();

                }

                if (CompanyId == null)
                {
                    return null;
                }
            }
            else
                baravordUser.Name = "برآورد اولیه";


            List<ReportDataForFBSummaryDto> reportData = new();

            //decimal tajhizBase = 0;
            //decimal tajhizStar = 0;
            decimal tajhizTotal = 0;

            foreach (string strNoeFB in baravordUser.NoeFBs.Split(','))
            {
                NoeFehrestBaha noeFB = (NoeFehrestBaha)int.Parse(strNoeFB);

                GetFosoulForBAAndSVInputDto request = new()
                {
                    BarAvordUserId = barAvordId,
                    NoeFBId = noeFB,
                    Year = baravordUser.Year
                };

                var result = await showBarAvord.fnGetFosoulForBarAvord(request, _context);

                //---------------------------------------
                // حذف فصل های صفر
                //---------------------------------------
                result.Fosoul = result.Fosoul
                    .Where(x =>
                        x.JameFasl != 0 ||
                        x.JameFaslStar != 0 ||
                        x.JameFaslAll != 0 ||
                        x.JameFaslWithZarib != 0 ||
                        x.JameFaslStarWithZarib != 0 ||
                        x.JameFaslWithZaribAll != 0)
                    .ToList();

                //----------------------------------------------------
                // استخراج تجهیز کارگاه
                //----------------------------------------------------

                var tajhizFasl = result.Fosoul.FirstOrDefault(x => x.Code == "99");

                if (tajhizFasl != null)
                {
                    //tajhizBase += tajhizFasl.JameFaslWithZarib;
                    //tajhizStar += tajhizFasl.JameFaslStarWithZarib;
                    tajhizTotal += tajhizFasl.JameFaslWithZaribAll;

                    // حذف از گزارش فهرست بها
                    result.Fosoul.Remove(tajhizFasl);
                }
                else
                {
                    var tajhiz = _context.TajhizKargahDarsads.FirstOrDefault(x =>
                        x.BarAvordUserId == barAvordId &&
                        x.NoeFB == noeFB);

                    if (tajhiz != null && tajhiz.Meghdar != 0)
                    {
                        tajhizTotal += tajhiz.Meghdar;
                    }
                }
                //----------------------------------------------------
                // جمع فهرست بها (بدون تجهیز)
                //----------------------------------------------------

                decimal Base = result.Fosoul.Sum(x => x.JameFasl);
                decimal Star = result.Fosoul.Sum(x => x.JameFaslStar);
                decimal Total = result.Fosoul.Sum(x => x.JameFaslAll);

                decimal BaseZ = result.Fosoul.Sum(x => x.JameFaslWithZarib);
                decimal StarZ = result.Fosoul.Sum(x => x.JameFaslStarWithZarib);
                decimal TotalZ = result.Fosoul.Sum(x => x.JameFaslWithZaribAll);

                //decimal baseAmount =
                //    result.Fosoul.Sum(x => x.JameFaslWithZarib);

                //decimal starAmount =
                //    result.Fosoul.Sum(x => x.JameFaslStarWithZarib);

                //decimal totalAmount =
                //    result.Fosoul.Sum(x => x.JameFaslWithZaribAll);

                //---------------------------------------
                // نام فهرست بها
                //---------------------------------------

                string fbName = noeFB switch
                {
                    NoeFehrestBaha.RahDari => "راهداری",
                    NoeFehrestBaha.Abnie => "ابنیه",
                    NoeFehrestBaha.RahoBand => "راه، راه‌آهن و باند فرودگاه",
                    NoeFehrestBaha.Barghi => "تأسیسات برقی",
                    NoeFehrestBaha.Mekaniki => "تأسیسات مکانیکی",
                    NoeFehrestBaha.MareMat => "مرمت بناهای تاریخی",
                    _ => ""
                };

                reportData.Add(new ReportDataForFBSummaryDto
                {
                    NoeFBName = fbName,

                    //BaseAmount = baseAmount,

                    //StarAmount = starAmount,

                    //TotalAmount = totalAmount,

                    Base = Base,
                    Star = Star,
                    Total = Total,

                    BaseZ = BaseZ,
                    StarZ = StarZ,
                    TotalZ = TotalZ,

                    Title = projectName,

                    Year = baravordUser.Year
                });
            }

            decimal? sumFBBase = reportData.Sum(x => x.Base);

            decimal? sumFBStar = reportData.Sum(x => x.Star);

            decimal? sumFBTotal = reportData.Sum(x => x.Total);

            decimal? sumFBBaseZ = reportData.Sum(x => x.BaseZ);

            decimal? sumFBStarZ = reportData.Sum(x => x.StarZ);

            decimal? sumFBTotalZ = reportData.Sum(x => x.TotalZ);

            reportData.Add(new ReportDataForFBSummaryDto
            {
                NoeFBName = "جمع کل فهرست بهاها",

                Base = sumFBBase == 0 ? null : sumFBBase,

                Star = sumFBStar == 0 ? null : sumFBStar,

                Total = sumFBTotal == 0 ? null : sumFBTotal,

                BaseZ = sumFBBaseZ == 0 ? null : sumFBBaseZ,

                StarZ = sumFBStarZ == 0 ? null : sumFBStarZ,

                TotalZ = sumFBTotalZ == 0 ? null : sumFBTotalZ,

                Title = baravordUser.Name,

                Year = baravordUser.Year
            });

            reportData.Add(new ReportDataForFBSummaryDto
            {
                NoeFBName = "تجهیز و برچیدن کارگاه",

                //BaseAmount = tajhizBase,

                //StarAmount = tajhizStar,

                TotalZ = tajhizTotal,

                Title = baravordUser.Name,

                Year = baravordUser.Year
            });

            reportData.Add(new ReportDataForFBSummaryDto
            {
                NoeFBName = "جمع نهایی برآورد",

                //BaseAmount = sumFBBase,

                //StarAmount = sumFBStar,

                TotalZ = sumFBTotalZ + tajhizTotal,

                Title = baravordUser.Name,

                Year = baravordUser.Year
            });

            ReportDataForFBSummaryL1Dto reportDataForFB = new ReportDataForFBSummaryL1Dto
            {
                baravordUser = baravordUser,
                reportDataForFBSummary = reportData
            };

            //var document = new FBSummaryPdfDocument(reportDataForFB);


            ////////////////////
            //// فصول //////////
            ////////////////////
            //ShowBarAvordCommon showBarAvord = new ShowBarAvordCommon();

            Guid BarAvordId = BAId;
            //clsBaravordUser? baravordUser = _context.BaravordUsers.FirstOrDefault(x => x.ID == BarAvordId);
            //var baravordUser = await _context.BaravordUsers
            //        .FirstAsync(x => x.ID == BarAvordId);

            int Year = 0;
            string[] noeFBs = [];

            //string projectName = "";
            //Guid? CompanyId = null;

            //List<clsZaribPishnahadiPaymanKarFosoul> lstZPPaymanKar = new List<clsZaribPishnahadiPaymanKarFosoul>();

            //Guid? CompanyId = Guid.Parse("7D9BD20C-6FD3-458C-0B05-08DE745B0EBA");
            if (baravordUser != null)
            {
                Year = baravordUser.Year;
                noeFBs = baravordUser.NoeFBs.Split(',');
                if (baravordUser.Type != NoeBarAvord.BarAvord)
                {
                    ///در صورتی که صورت وضعیت میباشد بایستی 
                    /////پیمانکار گزارش بگیرد
                    ///در نتیجه بایستی آیدی کومپانی موجود باشد
                    ///تا بتوان ضریب پیشنهادی پبمانکار را پیدا کرد
                    ///

                    if (baravordUser.ParentId != null)
                    {

                        var parent = await _context.BaravordUsers
                            .FirstAsync(x => x.ID == baravordUser.ParentId);

                        projectName = parent.Name;
                    }
                    var user = await _userManager.GetUserAsync(User);
                    if (user != null)
                    {
                        CompanyId = _context.UserDetails.First(x => x.UserId == user.Id).CompanyId;

                        lstZPPaymanKar = _context.ZaribPishnahadiPaymanKarFosouls.Include(x => x.ZaribPishnahadiPaymanKar)
                                             .Where(x => x.ZaribPishnahadiPaymanKar.BarAvordUserId == baravordUser.ParentId && x.ZaribPishnahadiPaymanKar.CompanyId == CompanyId).ToList();

                    }

                    if (CompanyId == null)
                    {
                        return null;
                    }
                }
                else
                    baravordUser.Name = "برآورد اولیه";
            }
            else
                return null;



            List<ReportDataForFosoulForBarAvordDto> lstReportData = new List<ReportDataForFosoulForBarAvordDto>();
            if (baravordUser != null)
            {
                string[] strNoeFB = baravordUser.NoeFBs.Split(",");
                foreach (var NoeFB in strNoeFB)
                {
                    GetFosoulForBAAndSVInputDto request = new GetFosoulForBAAndSVInputDto
                    {
                        BarAvordUserId = BarAvordId,
                        NoeFBId = (NoeFehrestBaha)int.Parse(NoeFB),
                        Year = baravordUser.Year,
                    };
                    ResultGetFosoulForBarAvordDto Result = await showBarAvord.fnGetFosoulForBarAvord(request, _context);


                    Result.Fosoul = Result.Fosoul
                        .Where(x =>
                            x.JameFasl != 0 ||
                            x.JameFaslStar != 0 ||
                            x.JameFaslAll != 0 ||
                            x.JameFaslWithZarib != 0 ||
                            x.JameFaslStarWithZarib != 0 ||
                            x.JameFaslWithZaribAll != 0)
                        .ToList();

                    string strNoeFBName = "";
                    switch ((NoeFehrestBaha)int.Parse(NoeFB))
                    {
                        case NoeFehrestBaha.RahDari:
                            strNoeFBName = "راهداری";
                            break;
                        case NoeFehrestBaha.Abnie:
                            strNoeFBName = "ابنیه";
                            break;
                        case NoeFehrestBaha.RahoBand:
                            strNoeFBName = "راه، راه‌آهن و باند فرودگاه";
                            break;
                        case NoeFehrestBaha.Barghi:
                            strNoeFBName = "تاسیسات برقی";
                            break;
                        case NoeFehrestBaha.Mekaniki:
                            strNoeFBName = "تاسیسات مکانیکی";
                            break;
                        case NoeFehrestBaha.MareMat:
                            strNoeFBName = "مرمت بناهای تاریخی";
                            break;
                        default:
                            break;
                    }

                    clsTajhizKargahDarsad? TajhizKargahDarsad = _context.TajhizKargahDarsads.FirstOrDefault(x => x.BarAvordUserId == request.BarAvordUserId && x.NoeFB == (NoeFehrestBaha)int.Parse(NoeFB));

                    decimal? MeghdarTajhiz = null;
                    if (TajhizKargahDarsad != null)
                    {
                        MeghdarTajhiz = TajhizKargahDarsad.Meghdar;
                    }

                    if (MeghdarTajhiz.HasValue && MeghdarTajhiz.Value != 0)
                    {
                        Result.Fosoul.Add(new GetFosoulOutputDto
                        {
                            Id = 0,
                            Order = 300,
                            FaslName = "پیوست 3 - دستورالعمل تجهیز و برچیدن کارگاه",

                            JameFasl = 0,
                            JameFaslStar = 0,
                            JameFaslAll = 0,

                            JameFaslWithZarib = 0,
                            JameFaslStarWithZarib = 0,
                            JameFaslWithZaribAll = MeghdarTajhiz.Value,

                            FaslAsli = true
                        });
                    }

                    Result.Fosoul = Result.Fosoul
                            .OrderBy(x => x.Order)
                            .ToList();

                    var reportDate = new ReportDataForFosoulForBarAvordDto
                    {
                        resultGetFosoulForBarAvord = Result,
                        NoeFBName = strNoeFBName,
                        Title = projectName,
                        Year=baravordUser.Year
                    };

                    lstReportData.Add(reportDate);

                }
            }

            //var summaryData = lstReportData;


            ////////////////////
            ////خلاصه مالی
            ///////////////////
            ///
            //Guid barAvordId = Guid.Parse(BAId);







            #region ریز متره ها

            List<RizMetreForReportDto> allItemsWithRizMetre =
                await _context.RizMetreUserses
                .Include(x => x.FB)
                .ThenInclude(x => x.BaravordUser)
                .Where(x => x.FB.BarAvordId == BarAvordId)
                .Select(x => new RizMetreForReportDto
                {
                    Code = x.ShomarehNew,
                    Sharh = x.Sharh,
                    Tedad = x.Tedad,
                    Tool = x.Tool,
                    Arz = x.Arz,
                    Ertefa = x.Ertefa,
                    Vazn = x.Vazn,
                    JameJoz = x.MeghdarJoz,
                    NoeFB = (int)x.FB.NoeFBId,
                    NoeFBName =
                        x.FB.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" :
                        x.FB.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری" :
                        x.FB.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" :
                        x.FB.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                        x.FB.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" :
                        x.FB.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
                    Year = x.FB.BaravordUser.Year,
                    ItemShomareh = x.FB.Shomareh,
                    BahayeVahedNew = x.FB.BahayeVahedNew
                })
                .OrderBy(x => x.NoeFB)
                .ThenBy(x => x.ItemShomareh)
                .ToListAsync();

            #endregion



            // چون سمت اول Join در حافظه است، جایگزین‌ها را با فیلتر سال و نوع فهرست بها
            // یک‌بار از دیتابیس می‌خوانیم تا کل جدول Replace ناخواسته enumerate نشود.
            var itemYears = allItemsWithRizMetre.Select(x => x.Year).Distinct().ToArray();
            var itemNoeFBs = allItemsWithRizMetre
                .Select(x => (NoeFehrestBaha)x.NoeFB)
                .Distinct()
                .ToArray();

            var replacements = await _context.FehrestBahaItemsReplaces
                .AsNoTracking()
                .Where(x => itemYears.Contains(x.Year) && itemNoeFBs.Contains(x.NoeFB))
                .ToListAsync();

            var allItemsWithRizMetre1 =
    (from itemRM in allItemsWithRizMetre
     join replace in replacements
     on new
     {
         FBShomarehMain = itemRM.ItemShomareh,
         NoeFB = (NoeFehrestBaha)itemRM.NoeFB,
         itemRM.Year
     }
     equals new
     {
         replace.FBShomarehMain,
         replace.NoeFB,
         replace.Year
     }
     into gj
     from replace in gj.DefaultIfEmpty()
     select new RizMetreForReportDto
     {
         Code = itemRM.Code,
         Sharh = itemRM.Sharh,
         Tedad = itemRM.Tedad,
         Tool = itemRM.Tool,
         Arz = itemRM.Arz,
         Ertefa = itemRM.Ertefa,
         Vazn = itemRM.Vazn,
         JameJoz = itemRM.JameJoz,
         NoeFB = itemRM.NoeFB,
         NoeFBName = itemRM.NoeFBName,
         Year = itemRM.Year,

         ShomarehMain = itemRM.ItemShomareh,
         BahayeVahedNew = itemRM.BahayeVahedNew,

         ItemShomareh = replace != null
             ? replace.FBShomarehNew
             : itemRM.ItemShomareh
     }).ToList();

            #region آیتم های ستاره دار

            List<RizMetreForReportDto> lstItemFBStars =
                await _context.RizMetreStars
                .Include(x => x.ItemFBStar)
                .ThenInclude(x => x.Vahed)
                .Where(x => x.ItemFBStar.BaravordId == BarAvordId)
                .Select(i => new RizMetreForReportDto
                {
                    JameJoz = i.MeghdarJoz,
                    NoeFB = (int)i.ItemFBStar.NoeFBId,
                    NoeFBName =
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه‌آهن و باند فرودگاه" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" :
                        i.ItemFBStar.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",

                    Year = i.ItemFBStar.BaravordUser.Year,

                    ItemShomareh = i.ItemFBStar.Shomareh,

                    ShomarehMain = i.ItemFBStar.Shomareh,

                    ItemSharh = i.ItemFBStar.Sharh,

                    BahayeVahed = i.ItemFBStar.BahayeVahed,

                    BahayeVahedNew = i.ItemFBStar.BahayeVahed,

                    Vahed = i.ItemFBStar.Vahed.Name,

                    BahayeKol = i.ItemFBStar.BahayeVahed * i.MeghdarJoz
                })
                .ToListAsync();

            #endregion

            #region فهرست بها

            var fehrest =
                await (from fb in _context.FehrestBahas
                       join rep in _context.FehrestBahaItemsReplaces
                       on fb.Shomareh equals rep.FBShomarehMain into grp
                       from rep in grp.DefaultIfEmpty()

                       where fb.Sal == Year

                       select new
                       {
                           fb.Shomareh,
                           fb.Sharh,
                           fb.Vahed,
                           fb.BahayeVahed,
                           fb.NoeFB,
                           fb.Sal,

                           ShomarehMain = fb.Shomareh,

                           NewCode = rep != null
                               ? rep.FBShomarehNew
                               : fb.Shomareh

                       }).ToListAsync();

            #endregion

            #region اتصال ریز متره به آیتم

            var itemsByMainCode = allItemsWithRizMetre1
                .Where(x => !string.IsNullOrEmpty(x.ShomarehMain) && x.ShomarehMain.Length >= 6)
                .ToLookup(x => x.ShomarehMain.Substring(0, 6), StringComparer.Ordinal);

            var items =
                (from f in fehrest
                 from r in itemsByMainCode[f.ShomarehMain ?? string.Empty]

                 where
                     f.NoeFB == (NoeFehrestBaha)r.NoeFB &&
                     f.Sal == r.Year

                 select new RizMetreForReportDto
                 {
                     NoeFB = r.NoeFB,
                     NoeFBName = r.NoeFBName,
                     ItemShomareh = r.ItemShomareh,
                     ShomarehMain = f.ShomarehMain!= r.ItemShomareh? r.ItemShomareh: f.ShomarehMain,

                     ItemSharh = f.Sharh,

                     Vahed = f.Vahed,

                     JameJoz = r.JameJoz,

                     BahayeVahed =
                        (r.BahayeVahedNew == null || r.BahayeVahedNew == 0)
                        ? decimal.Parse(f.BahayeVahed ?? "0")
                        : r.BahayeVahedNew,

                     BahayeKol =
                        ((r.BahayeVahedNew == null || r.BahayeVahedNew == 0)
                        ? decimal.Parse(f.BahayeVahed ?? "0")
                        : r.BahayeVahedNew) * r.JameJoz

                 }).ToList();

            items.AddRange(lstItemFBStars);

            #endregion



            #region فصل ها


            List<FosoulForFinancialDto> fosoul = await
            (
                from fosoulItem in _context.Fosouls

                join zarib in _context.ZarayebFosouls
                    on fosoulItem.Id equals zarib.FaslId into zaribGroup

                from zarib in zaribGroup.DefaultIfEmpty()

                where fosoulItem.Year == Year
                      && noeFBs.Contains(((int)fosoulItem.NoeFB).ToString())

                orderby fosoulItem.NoeFB

                select new FosoulForFinancialDto
                {
                    Code = fosoulItem.Code,
                    Description = fosoulItem.Description,
                    Id = fosoulItem.Id,
                    LatinName = fosoulItem.LatinName,
                    Name = fosoulItem.Name,
                    NoeFB = fosoulItem.NoeFB,
                    order = fosoulItem.order,
                    Year = fosoulItem.Year,

                    ZaribBalasari = zarib != null ? zarib.ZaribBalaSari : null,
                    ZaribMantaghe = zarib != null ? zarib.ZaribManteghe : null
                }
            ).ToListAsync();

            foreach (var fasl in fosoul)
            {
                ////محاسبه ضرایب
                RequestGetZarayebDto requestGetZarayeb = new RequestGetZarayebDto
                {
                    BarAvordId = BarAvordId,
                    NoeFBId = fasl.NoeFB,
                    Year = Year
                };
                ResultGetZarayebDto result = RizMetreCommon.GetZarayeb(requestGetZarayeb, _context);
                decimal zaribBalaSari = result.zaribBalaSari != null ? result.zaribBalaSari.Value : 1;
                decimal zaribManteghe = result.zaribManteghe != null ? result.zaribManteghe.Value : 1;

                fasl.ZaribBalasari = fasl.ZaribBalasari == null ? zaribBalaSari : fasl.ZaribBalasari;
                fasl.ZaribMantaghe = fasl.ZaribMantaghe == null ? zaribManteghe : fasl.ZaribMantaghe;

                clsZaribPishnahadiPaymanKarFosoul? ZPPaymanKar = lstZPPaymanKar.FirstOrDefault(x => x.Code == fasl.Code);
                if (ZPPaymanKar != null)
                {
                    fasl.ZaribPishnahadiPK = ZPPaymanKar.ZaribJoz;
                }

            }




            #endregion

            #region مدل گزارش

            var report = fosoul
                .GroupBy(f => new
                {
                    f.NoeFB
                })
                .Select(gNoeFB => new FinancialNoeFBVm
                {
                    NoeFB = (int)gNoeFB.Key.NoeFB,

                    NoeFBName = gNoeFB.Key.NoeFB switch
                    {
                        NoeFehrestBaha.RahoBand => "راه، راه‌آهن و باند فرودگاه",

                        NoeFehrestBaha.RahDari => "راهداری",

                        NoeFehrestBaha.Abnie => "ابنیه",

                        NoeFehrestBaha.Barghi => "تأسیسات برقی",

                        NoeFehrestBaha.Mekaniki => "تأسیسات مکانیکی",

                        NoeFehrestBaha.MareMat => "مرمت بناهای تاریخی",

                        _ => ""
                    },

                    Chapters = gNoeFB
                        .OrderBy(x => x.Code)
                        .Select(f => new FinancialChapterVm
                        {
                            ChapterCode = f.Code,

                            ChapterName = f.Name,

                            NoeFB = (int)f.NoeFB,
                            ZaribBalasari = f.ZaribBalasari,
                            ZaribMantaghe = f.ZaribMantaghe,
                            ZaribPishnahadiPK = f.ZaribPishnahadiPK,

                            BaseItems = items
                                .Where(x =>
                                    x.NoeFB == (int)f.NoeFB &&
                                    x.ItemShomareh.StartsWith(f.Code))
                                .GroupBy(x => new
                                {
                                    x.ItemShomareh,
                                    //x.ShomarehMain,
                                    x.ItemSharh,
                                    x.Vahed,
                                    x.BahayeVahed,
                                    x.BahayeVahedNew
                                })
                                .Select(g => new FinancialItemVm
                                {
                                    ItemCode = g.Key.ItemShomareh,

                                    ItemSharh = g.Key.ItemSharh,

                                    Vahed = g.Key.Vahed,

                                    BahayeVahed = g.Key.BahayeVahed,

                                    IsStarItem =
                                        g.Key.BahayeVahedNew != null &&
                                        g.Key.BahayeVahedNew != 0,

                                    Meghdar = g.Sum(x => x.JameJoz ?? 0),

                                    BahayeKol = g.Sum(x => x.BahayeKol ?? 0)
                                })
                                .Where(x => !x.IsStarItem)
                                .OrderBy(x => x.ItemCode)
                                .ToList(),

                            StarItems = items
                                .Where(x =>
                                    x.NoeFB == (int)f.NoeFB &&
                                    x.ShomarehMain.StartsWith(f.Code))
                                .GroupBy(x => new
                                {
                                    x.ShomarehMain,
                                    x.ItemSharh,
                                    x.Vahed,
                                    x.BahayeVahed,
                                    x.BahayeVahedNew
                                })
                                .Select(g => new FinancialItemVm
                                {
                                    ItemCode = g.Key.ShomarehMain,

                                    ItemSharh = g.Key.ItemSharh,

                                    Vahed = g.Key.Vahed,

                                    BahayeVahed = g.Key.BahayeVahed,

                                    IsStarItem =
                                        g.Key.BahayeVahedNew != null &&
                                        g.Key.BahayeVahedNew != 0,

                                    Meghdar = g.Sum(x => x.JameJoz ?? 0),

                                    BahayeKol = g.Sum(x => x.BahayeKol ?? 0)
                                })
                                .Where(x => x.IsStarItem)
                                .OrderBy(x => x.ItemCode)
                                .ToList()

                        })
                        .ToList()

                })
                .OrderBy(x => x.NoeFB)
                .ToList();

            #endregion

            List<clsFehrestBahaItemsReplace> lstFBItemReplaces = _context.FehrestBahaItemsReplaces.Where(x => x.Year == Year).ToList();

            List<clsTajhizKargahDarsad> lstTajhizKargahDarsad =
                _context.TajhizKargahDarsads.Where(x => x.BarAvordUserId == BarAvordId).ToList();

            // Lookupها جای FirstOrDefaultهای تکراری داخل حلقه‌های گزارش را می‌گیرند.
            // GroupBy + First رفتار قبلی (اولین رکورد مطابق ترتیب لیست) را حفظ می‌کند.
            var replaceByNewCode = lstFBItemReplaces
                .Where(x => x.FBShomarehNew != null)
                .GroupBy(x => x.FBShomarehNew)
                .ToDictionary(g => g.Key, g => g.First());

            var tajhizByNoeFB = lstTajhizKargahDarsad
                .Where(x => x.Meghdar != 0)
                .GroupBy(x => (int)x.NoeFB)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var chapter in report)
            {
                foreach (var chap in chapter.Chapters)
                {
                    string strChapterCode = chap.ChapterCode;
                    foreach (var baseItem in chap.BaseItems)
                    {
                        replaceByNewCode.TryGetValue(baseItem.ItemCode, out clsFehrestBahaItemsReplace? fehrestBahaItemsReplace);
                        if (fehrestBahaItemsReplace != null)
                        {
                            baseItem.ItemCode = fehrestBahaItemsReplace.FBShomarehMain;
                            strChapterCode = fehrestBahaItemsReplace.FBShomarehMain.Substring(0, 2);
                        }

                    }
                    chap.ChapterCode = strChapterCode;
                }
                tajhizByNoeFB.TryGetValue(chapter.NoeFB, out var tajhiz);
                if (tajhiz != null)
                {
                    chapter.TajhizKargahAmount = tajhiz.Meghdar;
                    chapter.TajhizKargahPercent = tajhiz.Darsad;
                }

                //chapter.Chapters.Sort((x, y) =>
                //    string.Compare(x.ChapterCode, y.ChapterCode, StringComparison.Ordinal));

                chapter.Chapters = chapter.Chapters
                    .OrderBy(x => x.BaseItems.FirstOrDefault()?.ItemCode)
                    .ThenBy(x => x.ChapterCode)
                    .ToList();
            }

            /////////////////////
            //////// ریزمتره
            /////////////////////

            //List<RizMetreForReportDto> allItemsWithRizMetre = _context.RizMetreUserses
            //    .Include(x => x.FB).ThenInclude(x => x.BaravordUser)
            //    .Where(x => x.FB.BarAvordId == BarAvordId)
            //    .Select(x => new RizMetreForReportDto
            //    {
            //        Code = x.ShomarehNew,
            //        Sharh = x.Sharh,
            //        Tedad = x.Tedad,
            //        Tool = x.Tool,
            //        Arz = x.Arz,
            //        Ertefa = x.Ertefa,
            //        Vazn = x.Vazn,
            //        JameJoz = x.MeghdarJoz,
            //        NoeFB = (int)x.FB.NoeFBId,
            //        NoeFBName = x.FB.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه آهن و باند فرودگاه" : x.FB.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
            //                                  : x.FB.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : x.FB.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
            //                                  x.FB.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : x.FB.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
            //        Year = x.FB.BaravordUser.Year,
            //        ItemShomareh = x.FB.Shomareh,
            //        BahayeVahedNew = x.FB.BahayeVahedNew,
            //        Tozihat = x.Des
            //    })
            //    .OrderBy(x => x.NoeFB)
            //    .ThenBy(x => x.ItemShomareh)
            //    .ToList();




            //List<RizMetreForReportDto> lstItemFBStars = await _context.RizMetreStars.Include(x => x.ItemFBStar).ThenInclude(x => x.Vahed).Where(x => x.ItemFBStar.BaravordId == BarAvordId).Select(i => new RizMetreForReportDto
            //{
            //    Code = i.ShomarehNew,
            //    Sharh = i.Sharh,
            //    Tedad = i.Tedad,
            //    Tool = i.Tool,
            //    Arz = i.Arz,
            //    Ertefa = i.Ertefa,
            //    Vazn = i.Vazn,
            //    JameJoz = i.MeghdarJoz,
            //    NoeFB = (int)i.ItemFBStar.NoeFBId,
            //    NoeFBName = i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahoBand ? "راه، راه آهن و باند فرودگاه" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.RahDari ? "راهداری"
            //                                  : i.ItemFBStar.NoeFBId == NoeFehrestBaha.Abnie ? "ابنیه" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.Barghi ? "تاسیسات برقی" :
            //                                  i.ItemFBStar.NoeFBId == NoeFehrestBaha.Mekaniki ? "تاسیسات مکانیکی" : i.ItemFBStar.NoeFBId == NoeFehrestBaha.MareMat ? "مرمت بناهای تاریخی" : "",
            //    Year = i.ItemFBStar.BaravordUser.Year,
            //    ItemShomareh = i.ItemFBStar.Shomareh,
            //    ShomarehMain = i.ItemFBStar.Shomareh,
            //    ItemSharh = i.ItemFBStar.Sharh,
            //    BahayeVahedNew = i.ItemFBStar.BahayeVahed,
            //    BahayeVahed = i.ItemFBStar.BahayeVahed,
            //    BahayeKol = (i.ItemFBStar.BahayeVahed == 0 ?
            //                      i.ItemFBStar.BahayeVahed : i.ItemFBStar.BahayeVahed) * i.MeghdarJoz,
            //    Vahed = i.ItemFBStar.Vahed.Name,
            //    Tozihat = i.Des
            //}).ToListAsync();


            //var fehrest = await _context.FehrestBahas.Where(x=>x.Sal== BaravordUser.Year).ToListAsync();

            //var fehrest1 = await (from FehrestBaha in _context.FehrestBahas
            //                     join FehrestBahaItemsReplace in _context.FehrestBahaItemsReplaces
            //                     on FehrestBaha.Shomareh equals FehrestBahaItemsReplace.FBShomarehMain into joinGroup
            //                     from FehrestBahaItemsReplace in joinGroup.DefaultIfEmpty()
            //                     where FehrestBaha.Sal == Year
            //                     select new
            //                     {
            //                         Id = FehrestBaha.Id,
            //                         BahayeVahed = FehrestBaha.BahayeVahed,
            //                         Vahed = FehrestBaha.Vahed,
            //                         Sharh = FehrestBaha.Sharh,
            //                         ShomarehMain = FehrestBaha.Shomareh,
            //                         Shomareh = FehrestBahaItemsReplace != null && FehrestBahaItemsReplace.FBShomarehNew != null
            //                                                   ? FehrestBahaItemsReplace.FBShomarehNew
            //                                                   : FehrestBaha.Shomareh,
            //                         Sal = FehrestBaha.Sal,
            //                         NoeFB = FehrestBaha.NoeFB,
            //                     }).ToListAsync();

            var itemsByMainCode1 = allItemsWithRizMetre
                .Where(x => !string.IsNullOrEmpty(x.ItemShomareh) && x.ItemShomareh.Length >= 6)
                .ToLookup(x => x.ItemShomareh.Substring(0, 6), StringComparer.Ordinal);

            List<RizMetreForReportDto> lstFehrestBahas =
                (from f in fehrest
                 from i in itemsByMainCode1[f.ShomarehMain ?? string.Empty]
                 where f.Sal == i.Year
                    && f.NoeFB == (NoeFehrestBaha)i.NoeFB
                 select new RizMetreForReportDto
                 {
                     Code = i.Code,
                     Sharh = i.Sharh,
                     Tedad = i.Tedad,
                     Tool = i.Tool,
                     Arz = i.Arz,
                     Ertefa = i.Ertefa,
                     Vazn = i.Vazn,
                     JameJoz = i.JameJoz,
                     NoeFB = i.NoeFB,
                     NoeFBName = i.NoeFBName,
                     Year = i.Year,
                     ItemShomareh = i.ItemShomareh,
                     ShomarehMain = f.ShomarehMain!= i.ItemShomareh? i.ItemShomareh: f.ShomarehMain,
                     ItemSharh = f.Sharh,
                     Vahed = f.Vahed,
                     BahayeVahedNew = i.BahayeVahedNew,
                     BahayeVahed = (i.BahayeVahedNew == null || i.BahayeVahedNew == 0) ?
                                    decimal.Parse(f.BahayeVahed ?? "0") : i.BahayeVahedNew,
                     BahayeKol = ((i.BahayeVahedNew == null || i.BahayeVahedNew == 0) ?
                                  decimal.Parse(f.BahayeVahed ?? "0") : i.BahayeVahedNew) * i.JameJoz,
                     Tozihat = i.Tozihat
                 }).ToList();

            lstFehrestBahas.AddRange(lstItemFBStars);

            List<RizMetreForReportDto> lstFehrestBahas1 = new List<RizMetreForReportDto>();

            lstFehrestBahas1.AddRange(
            lstFehrestBahas.OrderBy(x => x.ShomarehMain).ThenBy(x => x.Code));



            var reportGroups = lstFehrestBahas1
             .GroupBy(x => new
             {
                 x.NoeFB,
                 x.NoeFBName,
                 x.Year
             })
             .Select(group => new RizMetreReportGroupVm
             {
                 NoeFB = group.Key.NoeFB,
                 NoeFBName = group.Key.NoeFBName,
                 Year = group.Key.Year,

                 Items = group
                     .GroupBy(x => new
                     {
                         x.ShomarehMain,
                         x.ItemSharh,
                         x.BahayeVahed,
                         x.BahayeVahedNew,
                         x.Vahed
                     })
                     .Select(g => new RizMetreReportItemVm
                     {
                         NoeFBName = group.Key.NoeFBName,

                         ItemShomareh = g.Key.ShomarehMain,

                         ItemSharh = g.Key.ItemSharh,

                         ItemBahayeVahed = g.Key.BahayeVahed,

                         ItemBahayeVahedNew = g.Key.BahayeVahedNew,

                         ItemVahed = g.Key.Vahed,

                         Details = g.ToList()
                     })
                     .ToList()
             })
             .OrderBy(x => x.NoeFB)
             .ToList();

            ////////////////////

            var doc = new BaravordFullPdfDocument(
                reportGroups,
                report,
                lstReportData,
                reportDataForFB,
                baravordUser,
                projectName);

            var pdf = doc.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"گزارش کلی_{projectName}.pdf");
        }
        //public IActionResult ItemsWithRizMetre()
        // {
        //     return View();
        // }


    }
}