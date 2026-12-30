namespace Aisaka.Web.WebsiteModels.Authentication;

public class ChangePasswordRequest
{
    public string currentPassword { get; set; }
    public string newPassword { get; set; }
}

