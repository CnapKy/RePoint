using Microsoft.AspNetCore.Identity;
namespace RePoint.Data.Entities;
public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public ICollection<HandoverRequest> HandoverRequests { get; set; } = new List<HandoverRequest>();
}
