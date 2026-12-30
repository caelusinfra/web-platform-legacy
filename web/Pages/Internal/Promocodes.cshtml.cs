
using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.Economy;
using Aisaka.DataAccess.Entities;
using System.Text;

using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages;

public class Promocodes : RobloxPageModel
{
    private readonly IPromoCodesService _promoCodesService;
    public string? errorMessage { get; set; }

    public string? awardMessage { get; set; }

    public Promocodes(IPromoCodesService promoCodesService)
    {
        _promoCodesService = promoCodesService;
    }

    public void OnGet()
    {
        
    }

    public async Task OnPost()
    {
        if (userSession == null)
        {
            errorMessage = "Not logged in.";
            return;
        }

        long accountAgeDays = DateTime.Now.Subtract(userSession.created).Days;
        if (accountAgeDays < 3)
        {
            errorMessage = "Your account is too new";
            return;
        }

        bool isDiscordLinked = await services.users.IsUserDiscordLinked(userSession.userId);
        if (!isDiscordLinked)
        {
            errorMessage = "Link discord idiot :P - paranoiaa (aexo)";
            return;
        }

        var code = Request.Form["promocode"];
        if (string.IsNullOrEmpty(code))
        {
            errorMessage = "Please enter a promocode.";
            return;
        }

        try
        {
            await _promoCodesService.RedeemPromoCode(code, userSession.userId);
            
            PromoCode promoCode = await _promoCodesService.GetPromoCodeByCode(code) ?? throw new Exception("promocode not found");
            List<PromoCodeAward> awards = await _promoCodesService.GetAwards(promoCode.Id);

            var sb = new StringBuilder("you received ");
            foreach (var award in awards)
            {
                if (award.AwardType == (int)AwardType.Robux)
                {
                    sb.Append(string.Format("{0} robux ", award.AwardValue));
                }
                else if (award.AwardType == (int)AwardType.Asset)
                {
                    sb.Append(string.Format(" asset {0}", award.AwardValue));
                }
            }
            awardMessage = sb.ToString();
            return;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
        }
    }
}
