using Aisaka.Models.Staff;

namespace Aisaka.Web.WebsiteModels;

public class StaffEntry
{
    public IEnumerable<Access> permissions { get; set; }
    public bool isAdmin { get; set; }
    public bool isModerator { get; set; }
}