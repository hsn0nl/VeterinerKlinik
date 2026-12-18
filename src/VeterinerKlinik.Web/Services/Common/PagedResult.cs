namespace VeterinerKlinik.Web.Services.Common;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    public int StartItem => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
    public int EndItem => Math.Min(Page * PageSize, TotalCount);

    public static (int Page, int PageSize) NormalizePage(int page, int pageSize, int defaultSize = 20, int maxSize = 100)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedSize = pageSize < 1 ? defaultSize : (pageSize > maxSize ? maxSize : pageSize);
        return (normalizedPage, normalizedSize);
    }
}
