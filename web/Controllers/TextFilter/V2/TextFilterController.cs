using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.TextFilter;
using NetCord;
using NetCord.Rest;
using Aisaka.Dto.Users;
using Aisaka.Dto.Thumbnails;
using Aisaka.Web.Discord;

namespace Aisaka.Web.Controllers
{
    [ApiController]
    [Route("/v2/moderation")]
    [Host("textfilter.caelus.lol")]
    public class TextFilterController : ControllerBase
    {
        private async Task SendModerationAlert(TextFilterRequest textFilterRequest)
        {
            // I think it would be more efficent to send messages in chunks,
            // IE, cache last 5 - 10 chats, send one big message to discord
            // containing multiple embeds, if possible.
            //
            // If it's not, we can always sort out another way until we have
            // chatlogs available in the admin panel.
            try
            {
                UserInfo user = await services.users.GetUserById(textFilterRequest.userId);
                if (user == null)
                    return;

                ThumbnailEntry result = (await services.thumbnails.GetUserHeadshots(new List<long> { user.userId })).First();

                var embed = new EmbedProperties()
                    .WithColor(new Color(0xED4245))
                    .WithTitle($"{user.username}")
                    .WithThumbnail(new EmbedThumbnailProperties(result.imageUrl))
                    .WithUrl($"https://www.{Aisaka.Configuration.ReallyBasedUrl}/admin/manage-user/{user.userId}")
                    .WithDescription(textFilterRequest.text);

                //todo: dehardcode this
                await Logs.SendAsync(1487137913086152754, embed);
            }
            catch (Exception ex)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.TextFilter, "{0}\n{1}", ex.Message, ex.StackTrace);
            }

        }

        [HttpPost("textfilter")]
        public TextFilterResponse GetModerationText([FromForm] TextFilterRequest textFilterRequest)
        {
            string text = services.textFilter.FilterText(textFilterRequest.text);
            text = services.textFilter.ReplaceEmojis(text);
            _ = SendModerationAlert(textFilterRequest);

            return new TextFilterResponse
            {
                success = true,
                data = new Dictionary<string, string>
                {
                    { "AgeUnder13", text },
                    { "Age13OrOver", text }
                }
            };
        }
    }
}
