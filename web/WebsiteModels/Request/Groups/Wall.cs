using System.ComponentModel.DataAnnotations;

namespace Aisaka.Web.WebsiteModels.Groups;

public class CreateWallPostRequest
{
    [MaxLength(500), MinLength(1)]
    public string body { get; set; }
}