using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.Dto.Users;
using Aisaka.Models.Sessions;
using Aisaka.Models.Users;
using Aisaka.Services.Exceptions;
using Aisaka.Web.Controllers;

using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages;

public class NotApproved : RobloxPageModel
{
    public UserBanEntry? ban { get; set; }
    public bool unlockAccount { get; set; }

    private async Task LoadBan()
    {
        if (userSession == null) return;
        try
        {
            ban = await services.users.GetBanData(userSession.userId);
        }
        catch (RecordNotFoundException)
        {
            var results = await services.users.MultiGetAccountStatus(new List<long> { userSession.userId });
            var entry = results.FirstOrDefault();

            if (entry?.accountStatus == AccountStatus.Ok) return;
            // TODO: Report this - means accountStatus is invalid or ban doesn't exist when it should.
            ban = new()
            {
                reason = "Reason was not specified. Please contact us via our contact page.",
                createdAt = DateTime.UtcNow,
            };
        }
    }
    public async Task<IActionResult> OnGet()
    {
        await LoadBan();
        if (ban == null)
            return Redirect("/home");
        return new PageResult();
    }

    public async Task<IActionResult> OnPost()
    {
        await LoadBan();
        if (ban == null)
            return Redirect("/home");
        if (ban.canUnlock && userSession != null)
        {
            await services.users.DeleteBan(userSession.userId);
            return new RedirectResult("/home");
        }

        return new PageResult();
    }
}