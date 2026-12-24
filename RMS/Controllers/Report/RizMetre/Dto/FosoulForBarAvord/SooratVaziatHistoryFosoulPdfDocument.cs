using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace RMS.Controllers.Report.RizMetre.Dto.FosoulForBarAvord;

public sealed class SooratVaziatHistoryFosoulPdfVersion
{
    public Guid Id { get; set; }
    public string RoleInitials { get; set; } = "-";
    public string SignerName { get; set; } = "";
    public string SignerRole { get; set; } = "";
}

public sealed class SooratVaziatHistoryFosoulPdfAmounts
{
    public decimal BaseWithoutCoefficients { get; set; }
    public decimal BaseWithCoefficients { get; set; }
    public decimal StarWithoutCoefficients { get; set; }
    public decimal StarWithCoefficients { get; set; }
}

public sealed class SooratVaziatHistoryFosoulPdfRow
{
    public int NoeFB { get; set; }
    public string NoeFBName { get; set; } = "";
    public string ChapterCode { get; set; } = "";
    public string ChapterName { get; set; } = "";
    public Dictionary<Guid, SooratVaziatHistoryFosoulPdfAmounts> Versions { get; set; } = new();
}

public sealed class SooratVaziatHistoryFosoulPdfDocument : IDocument
{
    private readonly string _title;
    private readonly string _projectName;
    private readonly string _contractNumber;
    private readonly int _year;
    private readonly List<SooratVaziatHistoryFosoulPdfVersion> _versions;
    private readonly List<SooratVaziatHistoryFosoulPdfRow> _rows;

    public SooratVaziatHistoryFosoulPdfDocument(string title,
        string projectName,
        string contractNumber,
        int year,
        List<SooratVaziatHistoryFosoulPdfVersion> versions,
        List<SooratVaziatHistoryFosoulPdfRow> rows)
    {
        _title = title;
        _projectName = projectName;
        _contractNumber = contractNumber;
        _year = year;
        _versions = versions;
        _rows = rows;
    }

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A3.Landscape());
            page.Margin(15);
            page.DefaultTextStyle(x => x.FontFamily("Tahoma").FontSize(8));
            page.Header().Element(Header);
            page.Content().ContentFromRightToLeft().Element(ComposeTable);
            page.Footer().Element(Footer);
        });
    }

    private void Header(IContainer container)
    {
        var persianCalendar = new System.Globalization.PersianCalendar();
        var today = DateTime.Now;
        var date = ToPersianDigits(
            $"{persianCalendar.GetYear(today)}/{persianCalendar.GetMonth(today):00}/{persianCalendar.GetDayOfMonth(today):00}");

        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem(2).AlignLeft().Text(text =>
                {
                    text.Span("تاریخ پیمان : ").FontSize(8).Bold();
                    text.Span(date).FontSize(8);
                });

                row.RelativeItem(4).AlignCenter()
                    .Text($"« برگه مالی {_title} »").Bold().FontSize(12);

                row.RelativeItem(2).AlignRight().Text(text =>
                {
                    text.Span("شماره پیمان : ").FontSize(8).Bold();
                    text.Span(_contractNumber).FontSize(8);
                });
            });

            column.Item().PaddingTop(8).AlignCenter()
                .Text($"سال فهرست بها : {ToPersianDigits(_year.ToString())}")
                .Bold().FontSize(9);

            column.Item().PaddingTop(10).Row(row =>
            {
                row.RelativeItem(1).AlignCenter().Text("").FontSize(8);
                row.RelativeItem(2).AlignRight().Text(text =>
                {
                    text.Span("دستگاه اجرایی : ").FontSize(10).Bold();
                    text.Span("ساکار").FontSize(10);
                });
                row.RelativeItem(2).AlignRight().Text(text =>
                {
                    text.Span("عنوان پروژه : ").FontSize(10).Bold();
                    text.Span(_projectName).FontSize(10);
                });
            });

            column.Item().PaddingTop(4).Row(row =>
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

            column.Item().PaddingTop(5).LineHorizontal(2);
            column.Item().PaddingTop(2).LineHorizontal(1);
        });
    }

    private void Footer(IContainer container)
    {
        var signers = _versions
            .Where(x => !string.IsNullOrWhiteSpace(x.SignerName))
            .Select(x => new { x.SignerName, x.SignerRole })
            .Distinct()
            .ToList();

        container.Column(column =>
        {
            column.Item().LineHorizontal(1);

            const int signersPerRow = 3;
            for (var i = 0; i < signers.Count; i += signersPerRow)
            {
                var rowSigners = signers.Skip(i).Take(signersPerRow).ToList();
                column.Item().PaddingTop(8).Row(row =>
                {
                    // افراد به ترتیب نسخه‌ها و از راست به چپ چیده می‌شوند.
                    for (var j = rowSigners.Count; j < signersPerRow; j++)
                        row.RelativeItem();

                    foreach (var signer in rowSigners.AsEnumerable().Reverse())
                    {
                        row.RelativeItem().AlignCenter().Column(person =>
                        {
                            person.Item().AlignCenter().Text(signer.SignerName).FontSize(9).Bold();
                            person.Item().AlignCenter().Text(signer.SignerRole).FontSize(8);
                            person.Item().Height(50);
                        });
                    }
                });
            }
        });
    }

    private void ComposeTable(IContainer container)
    {
        var groups = _rows
            .GroupBy(x => new { x.NoeFB, x.NoeFBName })
            .ToList();

        container.Column(column =>
        {
            foreach (var group in groups)
            {
                // نام فهرست بها فقط بالای جدول مربوط به همان فهرست نمایش داده می‌شود.
                column.Item().PaddingTop(8).PaddingBottom(4)
                    .AlignRight()
                    .Text(group.Key.NoeFBName)
                    .Bold()
                    .FontSize(10);

                column.Item().Element(c => ComposeGroupTable(c, group.ToList()));
            }
        });
    }

    private void ComposeGroupTable(IContainer container, List<SooratVaziatHistoryFosoulPdfRow> rows)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2.5f); // شرح فصل

                for (var i = 0; i < 6; i++)
                    columns.RelativeColumn(1);

                columns.ConstantColumn(55); // نقش
            });

            table.Header(header =>
            {
                header.Cell().RowSpan(2).Element(HeaderCell).Text("شرح فصل").Bold();

                header.Cell().ColumnSpan(3).Element(HeaderCell)
                    .Text("جمع فصل بدون ضرایب (ریال)").Bold();
                header.Cell().ColumnSpan(3).Element(HeaderCell)
                    .Text("جمع فصل با ضرایب (ریال)").Bold();

                header.Cell().RowSpan(2).Element(HeaderCell).Text("نقش").Bold();

                header.Cell().Element(SubHeaderCell).Text("پایه").Bold();
                header.Cell().Element(SubHeaderCell).Text("غیرپایه").Bold();
                header.Cell().Element(SubHeaderCell).Text("جمع").Bold();
                header.Cell().Element(SubHeaderCell).Text("پایه").Bold();
                header.Cell().Element(SubHeaderCell).Text("غیرپایه").Bold();
                header.Cell().Element(SubHeaderCell).Text("جمع").Bold();
            });

            var chapterIndex = 0;
            foreach (var row in rows)
            {
                chapterIndex++;
                var background = chapterIndex % 2 == 0 ? "#E6E6E6" : "#FFFFFF";

                // نام فهرست بها در عنوان بالای جدول آمده و در شرح فصل تکرار نمی‌شود.
                table.Cell().RowSpan((uint)_versions.Count)
                    .Element(c => BodyCell(c, background)).AlignRight()
                    .Text(row.ChapterName);

                SooratVaziatHistoryFosoulPdfAmounts? previousAmounts = null;

                foreach (var version in _versions)
                {
                    var amounts = row.Versions.GetValueOrDefault(version.Id)
                                  ?? new SooratVaziatHistoryFosoulPdfAmounts();

                    WriteAmount(table, amounts.BaseWithoutCoefficients, previousAmounts?.BaseWithoutCoefficients, background);
                    WriteAmount(table, amounts.StarWithoutCoefficients, previousAmounts?.StarWithoutCoefficients, background);
                    WriteAmount(table,
                        amounts.BaseWithoutCoefficients + amounts.StarWithoutCoefficients,
                        previousAmounts == null ? null : previousAmounts.BaseWithoutCoefficients + previousAmounts.StarWithoutCoefficients,
                        background);

                    WriteAmount(table, amounts.BaseWithCoefficients, previousAmounts?.BaseWithCoefficients, background);
                    WriteAmount(table, amounts.StarWithCoefficients, previousAmounts?.StarWithCoefficients, background);
                    WriteAmount(table,
                        amounts.BaseWithCoefficients + amounts.StarWithCoefficients,
                        previousAmounts == null ? null : previousAmounts.BaseWithCoefficients + previousAmounts.StarWithCoefficients,
                        background);

                    table.Cell().Element(c => BodyCell(c, background))
                        .Text(version.RoleInitials);

                    // نسخه بعدی با همین نسخه مقایسه می‌شود؛ مقایسه برای هر فصل مستقل است.
                    previousAmounts = amounts;
                }
            }

            if (_versions.Count > 0)
            {
                var lastVersion = _versions[^1];
                table.Cell().Element(TotalCell).AlignRight()
                    .Text("جمع").Bold();

                var totalBaseWithout = rows.Sum(x => x.Versions.GetValueOrDefault(lastVersion.Id)?.BaseWithoutCoefficients ?? 0m);
                var totalStarWithout = rows.Sum(x => x.Versions.GetValueOrDefault(lastVersion.Id)?.StarWithoutCoefficients ?? 0m);
                var totalBaseWith = rows.Sum(x => x.Versions.GetValueOrDefault(lastVersion.Id)?.BaseWithCoefficients ?? 0m);
                var totalStarWith = rows.Sum(x => x.Versions.GetValueOrDefault(lastVersion.Id)?.StarWithCoefficients ?? 0m);

                WriteTotal(table, totalBaseWithout);
                WriteTotal(table, totalStarWithout);
                WriteTotal(table, totalBaseWithout + totalStarWithout);

                WriteTotal(table, totalBaseWith);
                WriteTotal(table, totalStarWith);
                WriteTotal(table, totalBaseWith + totalStarWith);

                table.Cell().Element(TotalCell).Text("");
            }
        });
    }

    private static void WriteAmount(TableDescriptor table, decimal amount, decimal? previousAmount, string background)
    {
        var cell = table.Cell().Element(c => BodyCell(c, background));

        if (previousAmount.HasValue && amount == previousAmount.Value)
            cell.Text("✓").Bold();
        else
            cell.Text(ToPersianDigits(amount.ToString("#,##0.##")));
    }

    private static void WriteTotal(TableDescriptor table, decimal amount) =>
        table.Cell().Element(TotalCell).Text(ToPersianDigits(amount.ToString("#,##0.##"))).Bold();

    private static IContainer HeaderCell(IContainer c) =>
        c.Background("#CFCFCF").Border(0.7f).Padding(3).AlignCenter().AlignMiddle();

    private static IContainer SubHeaderCell(IContainer c) =>
        c.Background("#E2E2E2").Border(0.5f).Padding(3).AlignCenter().AlignMiddle();

    private static IContainer BodyCell(IContainer c, string background) =>
        c.Background(background).Border(0.5f).Padding(3).AlignCenter().AlignMiddle();

    private static IContainer TotalCell(IContainer c) =>
        c.Background("#D9D9D9").Border(0.7f).Padding(3).AlignCenter().AlignMiddle();

    private static string ToPersianDigits(string value) =>
        value.Replace("0", "۰").Replace("1", "۱").Replace("2", "۲")
            .Replace("3", "۳").Replace("4", "۴").Replace("5", "۵")
            .Replace("6", "۶").Replace("7", "۷").Replace("8", "۸").Replace("9", "۹");
}
