namespace Aisaka.Web.WebsiteModels.Authentication;

public class LoginRequest
{
    public string ctype { get; set; }
    public string cvalue { get; set; }
    public string username { get; set; }
    public string password { get; set; }
}

