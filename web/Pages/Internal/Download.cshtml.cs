using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.Dto.Users;
using Aisaka.Models.Users;
using Aisaka.Web.Controllers;
using System.Threading.Tasks;

using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages.Internal
{
    public class Download : RobloxPageModel
    {
        public IActionResult OnGet()
        {
            // this page is ass and i dont wanna update it anymore
            return Redirect("https://discord.gg/caelus");
        }
    }
}
