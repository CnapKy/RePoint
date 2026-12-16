using RePoint.Data.Entities;
namespace RePoint.Services;
public interface IHandoverPolicy
{
    bool IsValidEstimate(decimal kg);
    bool CanConfirm(HandoverStatus status, bool hasConfirmation);
}
