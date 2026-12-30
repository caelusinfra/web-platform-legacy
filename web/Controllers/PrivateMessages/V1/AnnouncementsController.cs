using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.PrivateMessages
{
    [ApiController]
    [Route("/v1")]
    [Host("privatemessages.caelus.lol")]
    public class AnnouncementsControllerV1 : ControllerBase
    {
        //TODO: it'd be nice to actually have a way to send out announcements

        [HttpGet("announcements/metadata")]
        public dynamic GetAnnouncementsMetadata()
        {
            return new
            {
                numOfAnnouncements = GlobalMessages.Count,
            };
        }

        [HttpGet("announcements")]
        public dynamic GetAnnouncements()
        {
            return new
            {
                collection = GlobalMessages,
                totalCollectionSize = GlobalMessages.Count,
            };
        }

        public static List<dynamic> GlobalMessages = new List<dynamic>()
        {
            new
            {
                id = 1,
                sender = new
                {
                    id = 1,
                    name = "Aisaka",
                    displayName = "Aisaka",
                },
                subject = "Welcome!",
                body = "For more information, you can join our Discord at https://discord.gg/caelus.",
                created = "2025-09-11T12:00:00.00Z",
                updated = "2025-09-11T12:00:00.00Z",
            }
        };
    }
}