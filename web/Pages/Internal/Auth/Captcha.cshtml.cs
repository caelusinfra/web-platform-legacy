using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages.Auth;

public class Captcha : RobloxPageModel
{
    public string siteKey => Aisaka.Configuration.HCaptchaPublicKey;
    
    [FromForm(Name = "h-captcha-response")]
    public string hCaptchaResponse { get; set; }

    
    public void OnGet()
    {
        HttpContext.Response.StatusCode = 401;
    }

    public async Task<IActionResult> OnPost()
    {
        if (string.IsNullOrEmpty(hCaptchaResponse))
        {
            HttpContext.Response.StatusCode = 401;
            return Page();
        }

        var result = await Aisaka.Libraries.Captcha.HCaptcha.IsValid(rawIpAddress, hCaptchaResponse);
        if (result)
        {
            return new RedirectResult("/auth/home");
        }
        
        return Page();
    }
}