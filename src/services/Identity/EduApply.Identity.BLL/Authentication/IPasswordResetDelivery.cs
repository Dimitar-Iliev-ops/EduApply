namespace EduApply.Identity.BLL.Authentication;
public interface IPasswordResetDelivery
{
    Task DeliverAsync(string email, string token, CancellationToken ct);
}
