namespace VeterinerKlinik.Web.Models.ViewModels;

public class PaginationViewModel
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasPrevious { get; set; }
    public bool HasNext { get; set; }
    public int StartItem { get; set; }
    public int EndItem { get; set; }
    public Dictionary<string, string?> RouteValues { get; set; } = new();

    public static PaginationViewModel From<T>(Services.Common.PagedResult<T> result, Dictionary<string, string?>? routeValues = null) => new()
    {
        Page = result.Page,
        PageSize = result.PageSize,
        TotalCount = result.TotalCount,
        TotalPages = result.TotalPages,
        HasPrevious = result.HasPrevious,
        HasNext = result.HasNext,
        StartItem = result.StartItem,
        EndItem = result.EndItem,
        RouteValues = routeValues ?? new()
    };
}
