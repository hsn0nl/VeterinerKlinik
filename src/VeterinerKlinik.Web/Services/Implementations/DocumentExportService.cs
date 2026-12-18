using System.Globalization;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class DocumentExportService : IDocumentExportService
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    // PatiKlinik Marka Paleti
    private const string PineHex = "#284B3E";
    private const string PineDarkHex = "#1E3A30";
    private const string TerracottaHex = "#C76846";
    private const string IvoryHex = "#FAF7F1";
    private const string SageHex = "#EEF3EF";
    private const string SandHex = "#FAF4EE";
    private const string BorderHex = "#E3DDD2";
    private const string InkHex = "#1D2722";
    private const string MutedHex = "#5C6660";
    private const string WhiteHex = "#FFFFFF";

    private const string BrandName = "PatiKlinik";
    private const string BrandSubtitle = "Sakarya Veteriner Randevu ve Hasta Takip Sistemi";
    private const string BrandSignature = "PatiKlinik · Sakarya Veteriner Randevu ve Hasta Takip Sistemi · Resmi Sistem Çıktısı · b231210011 · Hasan Önal";

    public byte[] BuildExcel(ExportDocumentSpec spec)
    {
        var colCount = Math.Max(spec.Columns.Count, 1);
        var safeSheetName = SanitizeSheetName(spec.SheetName);

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(safeSheetName);
        ws.ShowGridLines = false;
        ws.Style.Font.FontName = "Segoe UI";
        ws.Style.Font.FontSize = 9.5;
        ws.Style.Font.FontColor = XLColor.FromHtml(InkHex);

        var row = 1;

        // 1. Marka Başlık Satırı
        var titleRange = ws.Range(row, 1, row, colCount).Merge();
        titleRange.Value = $"PK  |  {BrandName} — {spec.ReportTitle}";
        titleRange.Style.Fill.BackgroundColor = XLColor.FromHtml(PineHex);
        titleRange.Style.Font.FontColor = XLColor.White;
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 13;
        titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        titleRange.Style.Alignment.Indent = 1;
        ws.Row(row).Height = 30;
        row++;

        // 2. Meta Satırı
        var metaRange = ws.Range(row, 1, row, colCount).Merge();
        metaRange.Value = $"{BrandSubtitle}  ·  Oluşturulma: {spec.GeneratedAt:dd.MM.yyyy HH:mm}  ·  Hazırlayan: {spec.PreparedBy}";
        metaRange.Style.Fill.BackgroundColor = XLColor.FromHtml(IvoryHex);
        metaRange.Style.Font.FontColor = XLColor.FromHtml(MutedHex);
        metaRange.Style.Font.FontSize = 9;
        metaRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        metaRange.Style.Alignment.Indent = 1;
        metaRange.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
        metaRange.Style.Border.BottomBorderColor = XLColor.FromHtml(TerracottaHex);
        ws.Row(row).Height = 20;
        row++;

        // 3. Filtre Özeti (varsa)
        if (!string.IsNullOrWhiteSpace(spec.FilterSummary))
        {
            var filterRange = ws.Range(row, 1, row, colCount).Merge();
            filterRange.Value = $"Filtreler: {spec.FilterSummary}";
            filterRange.Style.Fill.BackgroundColor = XLColor.FromHtml(SageHex);
            filterRange.Style.Font.FontColor = XLColor.FromHtml(PineDarkHex);
            filterRange.Style.Font.Italic = true;
            filterRange.Style.Font.FontSize = 9;
            filterRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            filterRange.Style.Alignment.Indent = 1;
            filterRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            filterRange.Style.Border.BottomBorderColor = XLColor.FromHtml(BorderHex);
            ws.Row(row).Height = 19;
            row++;
        }

        // Boşluk satırı
        ws.Row(row).Height = 8;
        row++;

        // 4. KPI Özet Kutuları (varsa)
        if (spec.Kpis.Count > 0)
        {
            var kpiLabelRow = row;
            var kpiValueRow = row + 1;
            ws.Row(kpiLabelRow).Height = 16;
            ws.Row(kpiValueRow).Height = 23;

            var kpiCount = Math.Min(spec.Kpis.Count, colCount);
            var spans = DistributeSpans(colCount, kpiCount);
            var cStart = 1;

            for (var i = 0; i < kpiCount; i++)
            {
                var cEnd = cStart + spans[i] - 1;
                var kpi = spec.Kpis[i];

                var lblRange = cStart == cEnd ? ws.Cell(kpiLabelRow, cStart).AsRange() : ws.Range(kpiLabelRow, cStart, kpiLabelRow, cEnd).Merge();
                var valRange = cStart == cEnd ? ws.Cell(kpiValueRow, cStart).AsRange() : ws.Range(kpiValueRow, cStart, kpiValueRow, cEnd).Merge();

                lblRange.Value = kpi.Label.ToUpper(TrCulture);
                lblRange.Style.Fill.BackgroundColor = XLColor.FromHtml(IvoryHex);
                lblRange.Style.Font.FontColor = XLColor.FromHtml(MutedHex);
                lblRange.Style.Font.Bold = true;
                lblRange.Style.Font.FontSize = 8;
                lblRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                lblRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Bottom;
                lblRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                lblRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                lblRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                lblRange.Style.Border.TopBorderColor = XLColor.FromHtml(BorderHex);
                lblRange.Style.Border.LeftBorderColor = XLColor.FromHtml(BorderHex);
                lblRange.Style.Border.RightBorderColor = XLColor.FromHtml(BorderHex);

                valRange.Value = kpi.Value;
                valRange.Style.Fill.BackgroundColor = XLColor.FromHtml(IvoryHex);
                valRange.Style.Font.FontColor = XLColor.FromHtml(kpi.Highlight ? TerracottaHex : PineHex);
                valRange.Style.Font.Bold = true;
                valRange.Style.Font.FontSize = 11.5;
                valRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                valRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                valRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                valRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                valRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                valRange.Style.Border.BottomBorderColor = XLColor.FromHtml(BorderHex);
                valRange.Style.Border.LeftBorderColor = XLColor.FromHtml(BorderHex);
                valRange.Style.Border.RightBorderColor = XLColor.FromHtml(BorderHex);

                cStart = cEnd + 1;
            }

            row += 2;
            ws.Row(row).Height = 8;
            row++;
        }

        // 5. Tablo Başlık Satırı
        var headerRow = row;
        ws.Row(headerRow).Height = 25;
        for (var c = 0; c < spec.Columns.Count; c++)
        {
            var col = spec.Columns[c];
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = col.Header;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(PineHex);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontSize = 9.5;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = MapExcelAlign(col.Alignment);
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
            cell.Style.Border.BottomBorderColor = XLColor.FromHtml(TerracottaHex);
            cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.LeftBorderColor = XLColor.FromHtml(PineDarkHex);
            cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.RightBorderColor = XLColor.FromHtml(PineDarkHex);
        }
        row++;

        // 6. Veri Satırları
        var firstDataRow = row;
        if (spec.Rows.Count == 0)
        {
            var emptyRange = ws.Range(row, 1, row, colCount).Merge();
            emptyRange.Value = "Seçilen kriterlere uygun kayıt bulunamadı.";
            emptyRange.Style.Fill.BackgroundColor = XLColor.White;
            emptyRange.Style.Font.FontColor = XLColor.FromHtml(MutedHex);
            emptyRange.Style.Font.Italic = true;
            emptyRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            emptyRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            emptyRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            emptyRange.Style.Border.OutsideBorderColor = XLColor.FromHtml(BorderHex);
            ws.Row(row).Height = 24;
            row++;
        }
        else
        {
            for (var rIdx = 0; rIdx < spec.Rows.Count; rIdx++)
            {
                var rowValues = spec.Rows[rIdx];
                var bgColor = XLColor.FromHtml(rIdx % 2 == 0 ? WhiteHex : IvoryHex);
                var maxLines = 1;

                for (var c = 0; c < spec.Columns.Count; c++)
                {
                    var col = spec.Columns[c];
                    var cell = ws.Cell(row, c + 1);
                    var rawVal = c < rowValues.Length ? rowValues[c] : null;

                    cell.Style.Fill.BackgroundColor = bgColor;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Alignment.Horizontal = MapExcelAlign(col.Alignment);
                    cell.Style.Alignment.WrapText = true;
                    cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.BottomBorderColor = XLColor.FromHtml(BorderHex);
                    cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.LeftBorderColor = XLColor.FromHtml(BorderHex);
                    cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.RightBorderColor = XLColor.FromHtml(BorderHex);

                    WriteExcelValue(cell, rawVal, col.Format);

                    if (col.Format == ExportColumnFormat.StatusBadge && rawVal is string statusStr && !string.IsNullOrWhiteSpace(statusStr))
                    {
                        var (badgeBg, badgeFg) = GetStatusColors(statusStr);
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(badgeBg);
                        cell.Style.Font.FontColor = XLColor.FromHtml(badgeFg);
                        cell.Style.Font.Bold = true;
                    }

                    if (rawVal is string strVal && col.ExcelWidth > 4)
                    {
                        var approxCharsPerLine = Math.Max(10, col.ExcelWidth * 1.05);
                        var estLines = strVal.Split('\n')
                            .Sum(line => Math.Max(1, (int)Math.Ceiling(line.Length / approxCharsPerLine)));
                        if (estLines > maxLines) maxLines = estLines;
                    }
                }

                ws.Row(row).Height = Math.Clamp(16 + (maxLines * 12), 21, 72);
                row++;
            }
        }

        var lastDataRow = Math.Max(headerRow, row - 1);

        // 7. Toplam Satırı (varsa)
        if (spec.TotalRow is not null && spec.Rows.Count > 0)
        {
            ws.Row(row).Height = 24;
            for (var c = 0; c < spec.Columns.Count; c++)
            {
                var col = spec.Columns[c];
                var cell = ws.Cell(row, c + 1);
                var rawVal = c < spec.TotalRow.Length ? spec.TotalRow[c] : null;

                cell.Style.Fill.BackgroundColor = XLColor.FromHtml(SandHex);
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.FromHtml(PineDarkHex);
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Alignment.Horizontal = MapExcelAlign(col.Alignment);
                cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.TopBorderColor = XLColor.FromHtml(PineHex);
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                cell.Style.Border.BottomBorderColor = XLColor.FromHtml(PineHex);
                cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.LeftBorderColor = XLColor.FromHtml(BorderHex);
                cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.RightBorderColor = XLColor.FromHtml(BorderHex);

                WriteExcelValue(cell, rawVal, col.Format);
            }
            row++;
        }

        // 8. Dipnot ve PatiKlinik İmza Satırı
        if (!string.IsNullOrWhiteSpace(spec.Footnote))
        {
            ws.Row(row).Height = 18;
            var fnRange = ws.Range(row, 1, row, colCount).Merge();
            fnRange.Value = $"Not: {spec.Footnote}";
            fnRange.Style.Font.Italic = true;
            fnRange.Style.Font.FontSize = 8.5;
            fnRange.Style.Font.FontColor = XLColor.FromHtml(MutedHex);
            fnRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            fnRange.Style.Alignment.Indent = 1;
            row++;
        }

        ws.Row(row).Height = 8;
        row++;
        var sigRange = ws.Range(row, 1, row, colCount).Merge();
        sigRange.Value = BrandSignature;
        sigRange.Style.Fill.BackgroundColor = XLColor.FromHtml(IvoryHex);
        sigRange.Style.Font.Italic = true;
        sigRange.Style.Font.FontSize = 8.5;
        sigRange.Style.Font.FontColor = XLColor.FromHtml(MutedHex);
        sigRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        sigRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sigRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        sigRange.Style.Border.TopBorderColor = XLColor.FromHtml(BorderHex);
        ws.Row(row).Height = 19;

        // 9. Sütun genişlikleri, dondurma ve otomatik filtre
        for (var c = 0; c < spec.Columns.Count; c++)
        {
            ws.Column(c + 1).Width = spec.Columns[c].ExcelWidth;
        }

        ws.SheetView.FreezeRows(headerRow);
        if (spec.Rows.Count > 0)
        {
            ws.Range(headerRow, 1, lastDataRow, spec.Columns.Count).SetAutoFilter();
        }

        // 10. Baskı Ayarları
        ws.PageSetup.PageOrientation = spec.Landscape ? XLPageOrientation.Landscape : XLPageOrientation.Portrait;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(1, headerRow);
        ws.PageSetup.Margins.Left = 0.4;
        ws.PageSetup.Margins.Right = 0.4;
        ws.PageSetup.Margins.Top = 0.5;
        ws.PageSetup.Margins.Bottom = 0.5;
        ws.PageSetup.Footer.Left.AddText($"{BrandName} · {spec.ReportTitle}");
        ws.PageSetup.Footer.Right.AddText("Sayfa &P / &N");

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildPdf(ExportDocumentSpec spec)
    {
        var pageSize = spec.Landscape ? PageSizes.A4.Landscape() : PageSizes.A4;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.Margin(1.0f, Unit.Centimetre);
                page.PageColor(WhiteHex);
                page.DefaultTextStyle(t => t
                    .FontFamily("Lato")
                    .FontSize(8.2f)
                    .FontColor(InkHex));

                // Tekrarlayan Marka Başlığı
                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.AutoItem().AlignMiddle().PaddingRight(8)
                            .Width(28).Height(28)
                            .Background(PineHex)
                            .AlignCenter().AlignMiddle()
                            .Text("PK").FontColor(WhiteHex).Bold().FontSize(11);

                        row.RelativeItem().AlignMiddle().Column(brand =>
                        {
                            brand.Item().Text(BrandName).Bold().FontSize(13).FontColor(PineHex);
                            brand.Item().Text(BrandSubtitle).FontSize(7.8f).FontColor(MutedHex);
                        });

                        row.RelativeItem(1.2f).AlignRight().AlignMiddle().Column(meta =>
                        {
                            meta.Item().AlignRight().Text(spec.ReportTitle).Bold().FontSize(11).FontColor(InkHex);
                            meta.Item().AlignRight().Text($"Oluşturulma: {spec.GeneratedAt:dd.MM.yyyy HH:mm}  ·  Hazırlayan: {spec.PreparedBy}")
                                .FontSize(7.5f).FontColor(MutedHex);
                        });
                    });

                    col.Item().PaddingTop(6).LineHorizontal(1.6f).LineColor(TerracottaHex);

                    if (!string.IsNullOrWhiteSpace(spec.FilterSummary))
                    {
                        col.Item().PaddingTop(5).Background(SageHex)
                            .Border(0.5f).BorderColor(BorderHex)
                            .PaddingVertical(4).PaddingHorizontal(8)
                            .Text(txt =>
                            {
                                txt.Span("Filtreler: ").Bold().FontSize(7.8f).FontColor(PineDarkHex);
                                txt.Span(spec.FilterSummary).Italic().FontSize(7.8f).FontColor(PineDarkHex);
                            });
                    }

                    col.Item().Height(8);
                });

                // İçerik
                page.Content().Column(col =>
                {
                    if (spec.Kpis.Count > 0)
                    {
                        col.Item().PaddingBottom(8).Row(row =>
                        {
                            for (var i = 0; i < spec.Kpis.Count; i++)
                            {
                                var kpi = spec.Kpis[i];
                                if (i > 0) row.ConstantItem(6);
                                row.RelativeItem()
                                    .Background(IvoryHex)
                                    .Border(0.6f).BorderColor(BorderHex)
                                    .PaddingVertical(5).PaddingHorizontal(8)
                                    .Column(box =>
                                    {
                                        box.Item().Text(kpi.Label.ToUpper(TrCulture)).FontSize(6.8f).Bold().FontColor(MutedHex);
                                        box.Item().PaddingTop(1).Text(kpi.Value).FontSize(11).Bold()
                                            .FontColor(kpi.Highlight ? TerracottaHex : PineHex);
                                    });
                            }
                        });
                    }

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            foreach (var specCol in spec.Columns)
                            {
                                cols.RelativeColumn(specCol.PdfWeight);
                            }
                        });

                        table.Header(header =>
                        {
                            foreach (var specCol in spec.Columns)
                            {
                                var cell = header.Cell()
                                    .Background(PineHex)
                                    .BorderBottom(1.2f).BorderColor(TerracottaHex)
                                    .PaddingVertical(5.5f).PaddingHorizontal(5);

                                ApplyPdfAlignment(cell, specCol.Alignment)
                                    .Text(specCol.Header)
                                    .Bold().FontSize(7.8f).FontColor(WhiteHex);
                            }
                        });

                        if (spec.Rows.Count == 0)
                        {
                            table.Cell().ColumnSpan((uint)Math.Max(spec.Columns.Count, 1))
                                .Border(0.5f).BorderColor(BorderHex)
                                .PaddingVertical(14)
                                .AlignCenter()
                                .Text("Seçilen kriterlere uygun kayıt bulunamadı.").Italic().FontColor(MutedHex);
                        }
                        else
                        {
                            for (var rIdx = 0; rIdx < spec.Rows.Count; rIdx++)
                            {
                                var rowValues = spec.Rows[rIdx];
                                var bg = rIdx % 2 == 0 ? WhiteHex : IvoryHex;

                                for (var c = 0; c < spec.Columns.Count; c++)
                                {
                                    var specCol = spec.Columns[c];
                                    var rawVal = c < rowValues.Length ? rowValues[c] : null;
                                    var formatted = FormatPdfValue(rawVal, specCol.Format);

                                    var cell = table.Cell()
                                        .ShowEntire()
                                        .Background(bg)
                                        .BorderBottom(0.5f).BorderColor(BorderHex)
                                        .BorderLeft(0.3f).BorderColor(BorderHex)
                                        .BorderRight(0.3f).BorderColor(BorderHex)
                                        .PaddingVertical(4).PaddingHorizontal(5)
                                        .AlignMiddle();

                                    if (specCol.Format == ExportColumnFormat.StatusBadge && !string.IsNullOrWhiteSpace(formatted))
                                    {
                                        var (badgeBg, badgeFg) = GetStatusColors(formatted);
                                        ApplyPdfAlignment(cell, specCol.Alignment)
                                            .Background(badgeBg)
                                            .PaddingVertical(1.5f).PaddingHorizontal(4)
                                            .Text(formatted).Bold().FontSize(7.1f).FontColor(badgeFg);
                                    }
                                    else
                                    {
                                        var txt = ApplyPdfAlignment(cell, specCol.Alignment)
                                            .Text(formatted)
                                            .FontSize(7.8f);

                                        if (specCol.Format == ExportColumnFormat.Currency)
                                        {
                                            txt.SemiBold().FontColor(PineHex);
                                        }
                                    }
                                }
                            }
                        }

                        if (spec.TotalRow is not null && spec.Rows.Count > 0)
                        {
                            for (var c = 0; c < spec.Columns.Count; c++)
                            {
                                var specCol = spec.Columns[c];
                                var rawVal = c < spec.TotalRow.Length ? spec.TotalRow[c] : null;
                                var formatted = FormatPdfValue(rawVal, specCol.Format);

                                var cell = table.Cell()
                                    .Background(SandHex)
                                    .BorderTop(1f).BorderColor(PineHex)
                                    .BorderBottom(1.2f).BorderColor(PineHex)
                                    .PaddingVertical(5).PaddingHorizontal(5)
                                    .AlignMiddle();

                                ApplyPdfAlignment(cell, specCol.Alignment)
                                    .Text(formatted)
                                    .Bold().FontSize(8f).FontColor(PineDarkHex);
                            }
                        }
                    });

                    if (!string.IsNullOrWhiteSpace(spec.Footnote))
                    {
                        col.Item().PaddingTop(6).Text($"Not: {spec.Footnote}")
                            .Italic().FontSize(7.3f).FontColor(MutedHex);
                    }
                });

                // Tekrarlayan Marka Alt Bilgisi
                page.Footer().Column(col =>
                {
                    col.Item().LineHorizontal(0.6f).LineColor(BorderHex);
                    col.Item().PaddingTop(4).Row(row =>
                    {
                        row.RelativeItem().Text(BrandSignature)
                            .FontSize(7.3f).FontColor(MutedHex);

                        row.AutoItem().Text(txt =>
                        {
                            txt.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(MutedHex));
                            txt.Span("Sayfa ");
                            txt.CurrentPageNumber().SemiBold().FontColor(PineHex);
                            txt.Span(" / ");
                            txt.TotalPages().SemiBold().FontColor(PineHex);
                        });
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void WriteExcelValue(IXLCell cell, object? rawVal, ExportColumnFormat format)
    {
        if (rawVal is null)
        {
            cell.Value = string.Empty;
            return;
        }

        switch (format)
        {
            case ExportColumnFormat.Currency when rawVal is decimal dec:
                cell.Value = dec;
                cell.Style.NumberFormat.Format = "#,##0.00 \"₺\"";
                break;
            case ExportColumnFormat.Currency when rawVal is int iDec:
                cell.Value = (decimal)iDec;
                cell.Style.NumberFormat.Format = "#,##0.00 \"₺\"";
                break;
            case ExportColumnFormat.Decimal when rawVal is decimal dec2:
                cell.Value = dec2;
                cell.Style.NumberFormat.Format = "#,##0.##";
                break;
            case ExportColumnFormat.Integer when rawVal is int intVal:
                cell.Value = intVal;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case ExportColumnFormat.Date when rawVal is DateOnly dOnly:
                cell.Value = dOnly.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = "dd.MM.yyyy";
                break;
            case ExportColumnFormat.Date when rawVal is DateTime dtOnly:
                cell.Value = dtOnly;
                cell.Style.DateFormat.Format = "dd.MM.yyyy";
                break;
            case ExportColumnFormat.DateTime when rawVal is DateTime dt:
                cell.Value = dt;
                cell.Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
                break;
            default:
                cell.Value = rawVal.ToString() ?? string.Empty;
                break;
        }
    }

    private static string FormatPdfValue(object? rawVal, ExportColumnFormat format)
    {
        if (rawVal is null) return "-";
        return format switch
        {
            ExportColumnFormat.Currency when rawVal is decimal dec => $"{dec.ToString("N2", TrCulture)} ₺",
            ExportColumnFormat.Decimal when rawVal is decimal dec => dec.ToString("0.##", TrCulture),
            ExportColumnFormat.Integer when rawVal is int i => i.ToString("N0", TrCulture),
            ExportColumnFormat.Date when rawVal is DateOnly d => d.ToString("dd.MM.yyyy", TrCulture),
            ExportColumnFormat.Date when rawVal is DateTime dt => dt.ToString("dd.MM.yyyy", TrCulture),
            ExportColumnFormat.DateTime when rawVal is DateTime dt => dt.ToString("dd.MM.yyyy HH:mm", TrCulture),
            _ => string.IsNullOrWhiteSpace(rawVal.ToString()) ? "-" : rawVal.ToString()!.Trim()
        };
    }

    private static XLAlignmentHorizontalValues MapExcelAlign(ExportAlignment alignment) => alignment switch
    {
        ExportAlignment.Center => XLAlignmentHorizontalValues.Center,
        ExportAlignment.Right => XLAlignmentHorizontalValues.Right,
        _ => XLAlignmentHorizontalValues.Left
    };

    private static IContainer ApplyPdfAlignment(IContainer container, ExportAlignment alignment) => alignment switch
    {
        ExportAlignment.Center => container.AlignCenter(),
        ExportAlignment.Right => container.AlignRight(),
        _ => container.AlignLeft()
    };

    private static (string BgHex, string FgHex) GetStatusColors(string status)
    {
        var s = status.Trim().ToLower(TrCulture);
        if (s.Contains("tamamlan") || s.Contains("aktif") || s.Contains("planlı"))
            return ("#E6F4EC", "#1F5D3A");
        if (s.Contains("bekliyor"))
            return ("#FFF5DC", "#8C5E00");
        if (s.Contains("onaylan"))
            return ("#E7F0FA", "#1F4F82");
        if (s.Contains("reddedil") || s.Contains("gecikmiş"))
            return ("#FCE8E6", "#8B2C24");
        return ("#EFECE6", "#56544F");
    }

    private static int[] DistributeSpans(int totalCols, int bucketCount)
    {
        var spans = new int[bucketCount];
        var baseSpan = totalCols / bucketCount;
        var remainder = totalCols % bucketCount;
        for (var i = 0; i < bucketCount; i++)
        {
            spans[i] = baseSpan + (i < remainder ? 1 : 0);
        }
        return spans;
    }

    private static string SanitizeSheetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Rapor";
        var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
        var clean = new string(name.Where(ch => !invalid.Contains(ch)).ToArray()).Trim();
        if (clean.Length == 0) return "Rapor";
        return clean.Length <= 31 ? clean : clean[..31];
    }
}
