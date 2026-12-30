using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Staff;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Catalog;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/comments")]
    [Host("www.caelus.lol")]
    public class CommentsController : ControllerBase
    {
        [HttpGet("get-json")]
        public async Task<dynamic> GetAssetComments(long assetId, int startIndex)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.AssetCommentsEnabled);
            var details = (await services.assets.MultiGetAssetDeveloperDetails(new []{assetId})).First();
            if (!details.enableComments)
            {
                return new
                {
                    IsUserModerator = false,
                    Comments = new List<dynamic>(),
                    MaxRows = 10,
                    AreCommentsDisabled = true,
                };
            }

            var com = await services.assets.GetComments(assetId, startIndex, 10);
            var isModerator = userSession != null && (await services.users.GetStaffPermissions(userSession.userId))
                .Any(a => a.permission == Access.DeleteComment);

            return new
            {
                IsUserModerator = isModerator,
                MaxRows = 10,
                AreCommentsDisabled = false,
                Comments = com.Select(c => new
                {
                    Id = c.id,
                    PostedDate = c.createdAt.ToString("MMM").Replace(".", "") + c.createdAt.ToString(" dd, yyyy | h:mm ") + c.createdAt.ToString("tt").ToUpper().Replace(".", ""),
                    AuthorName = c.username,
                    AuthorId = c.userId,
                    Text = c.comment,
                    ShowAuthorOwnsAsset = false,
                    AuthorThumbnail = new
                    {
                        AssetId = 0,
                        AssetHash = (string?) null,
                        AssetTypeId = 0,
                        Url = "/Thumbs/avatar.ashx?userId=" + c.userId,
                        IsFinal = true,
                    },
                })
            };
        }

        [HttpPost("post")]
        public async Task<dynamic> AddComment([Required, FromBody] AddCommentRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.AssetCommentsEnabled);
            try
            {
                await services.assets.AddComment(request.assetId, userSession.userId, request.text);
                return new
                {
                    ErrorCode = (string?)null,
                };
            }
            catch (ArgumentException e)
            {
                return new
                {
                    ErrorCode = e.Message,
                };
            }
        }
    }
}