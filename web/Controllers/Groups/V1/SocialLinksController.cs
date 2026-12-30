using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Groups;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Groups;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Groups;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v1/groups")]
    [Host("groups.caelus.lol")]
    public class SocialLinksControllerV1 : ControllerBase
    {
        private void FeatureCheck() => FeatureFlags.FeatureCheck(FeatureFlag.GroupsEnabled);

        private async Task CheckPermission(long groupId, GroupPermission permission)
        {
            if (userSession == null || !await services.groups.DoesUserHavePermission(userSession.userId, groupId, permission))
                throw new ForbiddenException();
        }

        [HttpGet("{groupId:long}/social-links")]
        public async Task<RobloxCollection<SocialLinkEntry>> GetSocialLinks(long groupId)
        {
            FeatureCheck();
            var result = await services.groups.GetSocialLinks(groupId);
            return new() { data = result };
        }

        [HttpDelete("{groupId:long}/social-links/{socialId:long}")]
        public async Task DeleteSocialLink(long groupId, long socialId)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.DeleteSocialLink(groupId, socialId);
        }

        [HttpPatch("{groupId:long}/social-links/{socialId:long}")]
        public async Task UpdateSocialLink(long groupId, long socialId, [Required, FromBody] UpdateSocialLinkRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.UpdateSocialLink(groupId, socialId, request.type, request.url, request.title);
        }

        [HttpPost("{groupId:long}/social-links")]
        public async Task AddSocialLink(long groupId, [Required, FromBody] UpdateSocialLinkRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.AddSocialLink(groupId, request.type, request.url, request.title);
        }
    }
}
