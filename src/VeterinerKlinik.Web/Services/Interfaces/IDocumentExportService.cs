using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IDocumentExportService
{
    byte[] BuildExcel(ExportDocumentSpec spec);
    byte[] BuildPdf(ExportDocumentSpec spec);
}
