using RePoint.Web.Models;

namespace RePoint.Web.ViewModels;

public class MyRequestsViewModel
{
    public const int PageSize = 12;

    public IReadOnlyList<HandoverRequest> Requests { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
