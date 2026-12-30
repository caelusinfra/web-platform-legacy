using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Notifications
{
    [ApiController]
    [Route("/v2/stream-notifications")]
    [Host("notifications.caelus.lol")]
    public class StreamNotificationsControllerV2 : ControllerBase
    {
        [HttpGet("unread-count")]
        public dynamic GetUnreadCount()
        {
            return new
            {
                unreadNotifications = 0,
                statusMessage = (string?)null,
            };
        }

        [HttpPost("clear-unread")]
        [HttpPost("mark-interacted")]
        public dynamic ClearUnread()
        {
            return new
            {
                statusMessage = "Success",
            };
        }

        [HttpGet("get-recent")]
        public dynamic GetRecent()
        {
            return new List<int>();
        }
    }
}