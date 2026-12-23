using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace RMS.Controllers.Report.RizMetre.Dto.FosoulForBarAvord;

public sealed class SooratVaziatHistoryFosoulPdfVersion
{
    public Guid Id { get; set; }
    public string RoleInitials { get; set; } = "-";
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
    private readonly List<SooratVaziatHistoryFosoulPdfVersion> _versions;
    private readonly List<SooratVaziatHistoryFosoulPdfRow> _rows;

    public SooratVaziatHistoryFosoulPdfDocument(string title,
        List<SooratVaziatHistoryFosoulPdfVersion> versions,
        List<SooratVaziatHistoryFosoulPdfRow> rows)
    {
        _title = title;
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
            page.Header().Column(column =>
            {
                column.Item().AlignCenter().Text($"« گزارش مالی گردش فصول - {_title} »").Bold().FontSize(12);
                column.Item().PaddingTop(5).LineHorizontal(1);
            });
            page.Content().ContentFromRightToLeft().Element(ComposeTable);
            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("صفحه ");
                text.CurrentPageNumber().Format(x => ToPersianDigits(x.ToString()));
                text.Span(" از ");
                text.TotalPages().Format(x => ToPersianDigits(x.ToString()));
            });
        });
    }

    private void ComposeTable(IContainer container)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(30);
                columns.ConstantColumn(48);
                columns.RelativeColumn(2.2f);
                foreach (var _ in _versions)
                    for (var i = 0; i < 4; i++)
                        columns.RelativeColumn(1);
            });

            table.Header(header =>
            {
                header.Cell().RowSpan(2).Element(HeaderCell).Text("ردیف").Bold();
                header.Cell().RowSpan(2).Element(HeaderCell).Text("کد فصل").Bold();
                header.Cell().RowSpan(2).Element(HeaderCell).Text("شرح فصل").Bold();
                foreach (var version in _versions)
                    header.Cell().ColumnSpan(4).Element(HeaderCell)
                        .Text(version.RoleInitials).Bold();
                foreach (var _ in _versions)
                {
                    header.Cell().Element(SubHeaderCell).Text("پایه بدون ضریب").Bold();
                    header.Cell().Element(SubHeaderCell).Text("پایه با ضریب").Bold();
                    header.Cell().Element(SubHeaderCell).Text("غیرپایه بدون ضریب").Bold();
                    header.Cell().Element(SubHeaderCell).Text("غیرپایه با ضریب").Bold();
                }
            });

            var index = 0;
            foreach (var row in _rows)
            {
                index++;
                var background = index % 2 == 0 ? "#E6E6E6" : "#FFFFFF";
                table.Cell().Element(c => BodyCell(c, background)).Text(ToPersianDigits(index.ToString()));
                table.Cell().Element(c => BodyCell(c, background)).Text(ToPersianDigits(row.ChapterCode));
                table.Cell().Element(c => BodyCell(c, background)).AlignRight().Text(row.ChapterName);
                foreach (var version in _versions)
                {
                    var amounts = row.Versions.GetValueOrDefault(version.Id) ?? new SooratVaziatHistoryFosoulPdfAmounts();
                    WriteAmount(table, amounts.BaseWithoutCoefficients, background);
                    WriteAmount(table, amounts.BaseWithCoefficients, background);
                    WriteAmount(table, amounts.StarWithoutCoefficients, background);
                    WriteAmount(table, amounts.StarWithCoefficients, background);
                }
            }

            table.Cell().ColumnSpan(3).Element(TotalCell).AlignRight().Text("جمع کل").Bold();
            foreach (var version in _versions)
            {
                WriteTotal(table, _rows.Sum(x => x.Versions.GetValueOrDefault(version.Id)?.BaseWithoutCoefficients ?? 0m));
                WriteTotal(table, _rows.Sum(x => x.Versions.GetValueOrDefault(version.Id)?.BaseWithCoefficients ?? 0m));
                WriteTotal(table, _rows.Sum(x => x.Versions.GetValueOrDefault(version.Id)?.StarWithoutCoefficients ?? 0m));
                WriteTotal(table, _rows.Sum(x => x.Versions.GetValueOrDefault(version.Id)?.StarWithCoefficients ?? 0m));
            }
        });
    }

    private static void WriteAmount(TableDescriptor table, decimal amount, string background) =>
        table.Cell().Element(c => BodyCell(c, background)).Text(ToPersianDigits(amount.ToString("#,##0.##")));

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
