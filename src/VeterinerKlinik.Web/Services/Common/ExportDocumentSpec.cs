namespace VeterinerKlinik.Web.Services.Common;

public enum ExportAlignment
{
    Left = 0,
    Center = 1,
    Right = 2
}

public enum ExportColumnFormat
{
    Text = 0,
    Currency = 1,
    Integer = 2,
    Decimal = 3,
    Date = 4,
    DateTime = 5,
    StatusBadge = 6
}

public record ExportKpiItem(string Label, string Value, bool Highlight = false);

public record ExportColumnSpec(
    string Header,
    ExportColumnFormat Format,
    ExportAlignment Alignment,
    double ExcelWidth,
    float PdfWeight);

public class ExportDocumentSpec
{
    public string ReportTitle { get; set; } = string.Empty;
    public string SheetName { get; set; } = "Rapor";
    public string FileBaseName { get; set; } = "patiklinik_rapor";
    public string? FilterSummary { get; set; }
    public string PreparedBy { get; set; } = "PatiKlinik Kullanıcısı";
    public bool Landscape { get; set; } = true;
    public DateTime GeneratedAt { get; set; } = DateTime.Now;
    public List<ExportKpiItem> Kpis { get; set; } = [];
    public List<ExportColumnSpec> Columns { get; set; } = [];
    public List<object?[]> Rows { get; set; } = [];
    public object?[]? TotalRow { get; set; }
    public string? Footnote { get; set; }
}
