namespace RePoint.Web.ViewModels;
public class HomeViewModel
{
    public int ActivePoints { get; set; }
    public required PointSearchViewModel Search { get; init; }
    public int Campaigns { get; set; }
}
