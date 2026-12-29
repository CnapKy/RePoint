namespace RePoint.Web.ViewModels;
public class HomeViewModel
{
    public required IReadOnlyList<RePoint.Data.Entities.CollectionPoint> Locations { get; init; }
    public required IReadOnlyList<RePoint.Data.Entities.Campaign> Events { get; init; }
    public int ActivePoints { get; set; }
    public required PointSearchViewModel Search { get; init; }
    public int Campaigns { get; set; }
}
