using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.Dto.Users;
using Aisaka.Services.Exceptions;


using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages.Internal;

public class CollectibleInventory : RobloxPageModel
{
    [BindProperty(SupportsGet = true)]
    public long userId { get; set; }
    public List<CollectibleItemEntry> inventory { get; set; }
    public string username { get; set; }
    public string? errorMessage { get; set; }
    public long totalRap { get; set; }
    public string headshotUrl { get; set; }

    public async Task OnGet()
    {
        try
        {
            var info = await services.users.GetUserById(userId);
            username = info.username;
        }
        catch (RecordNotFoundException)
        {
            errorMessage = "User ID is invalid or does not exist.";
            return;
        }

        try
        {
            var thumb = (await services.thumbnails.GetUserHeadshots(new[] { userId })).ToList();
            headshotUrl = thumb.FirstOrDefault()?.imageUrl ?? "/img/placeholder.png";
        }
        catch (Exception)
        {
            errorMessage = "Failed to get user headshot.";
        }

        inventory = new ();
        var offset = 0;
        while (true)
        {
            var results = (await services.inventory.GetCollectibleInventory(userId, null, "asc", 100, offset)).ToArray();
            if (results.Length == 0) break;
            offset += 100;
            inventory.AddRange(results);
        }

        foreach (var item in inventory)
        {
            totalRap += item.recentAveragePrice;
        }

        inventory.Sort((a, b) =>
        {
            return a.recentAveragePrice > b.recentAveragePrice ? -1 :
                a.recentAveragePrice == b.recentAveragePrice ? 0 : 1;
        });
    }
}