using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Users;

namespace Aisaka.Web.Controllers.PrivateMessages
{
    [ApiController]
    [Route("/v1/messages")]
    [Host("privatemessages.caelus.lol")]
    public class PrivateMessagesControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.PrivateMessagesEnabled);
        }

        [HttpGet]
        public async Task<dynamic> GetMessages(string messageTab, int pageSize, int pageNumber)
        {
            FeatureCheck();
            if (pageSize is > 100 or < 0) pageSize = 10;
            return await services.privateMessages.GetMessages(userSession.userId, messageTab, pageSize,
                pageSize * pageNumber);
        }

        [HttpGet("{messageId:long}")]
        public async Task<dynamic> GetMessageById(long messageId)
        {
            FeatureCheck();
            var msg = await services.privateMessages.GetMessageById(messageId);
            if (msg.receiverId != userSession.userId && msg.senderId != userSession.userId)
            {
                throw new BadRequestException();
            }

            return new
            {
                id = messageId,
                sender = new
                {
                    id = msg.senderId,
                    name = msg.senderUsername,
                    displayName = msg.senderUsername,
                },
                recipient = new
                {
                    id = msg.receiverId,
                    name = msg.receiverUsername,
                    displayName = msg.receiverUsername,
                },
                subject = msg.subject,
                body = msg.body,
                created = msg.created,
                updated = msg.updated,
                isRead = msg.isRead,
                isSystemMessage = msg.isSystemMessage,
                isReportAbuseDisplayed = msg.isReportAbuseDisplayed,
            };
        }

        [HttpPost("send")]
        public async Task<dynamic> SendMessage([Required, FromBody] SendMessageRequest request)
        {
            FeatureCheck();
            if (await services.privateMessages.IsFloodChecked(userSession.userId))
                return new
                {
                    success = false,
                    shortMessage = "FloodCheck",
                    message = "Too many messages. Try again in a few minutes.",
                };

            try
            {
                await services.privateMessages.CreateMessage(request.recipientid, userSession.userId, request.subject,
                    request.body, request.replyMessageId, request.includePreviousMessage);
            }
            catch (ArgumentException e)
            {
                return new
                {
                    success = false,
                    shortMessage = "GeneralError",
                    message = e.Message,
                };
            }
            return new
            {
                success = true,
                shortMessage = "Success",
                message = "Successfully sent message.",
            };
        }

        private const int MaxBulkMessageIds = 100;
        private List<long> ClampMessageIds(IEnumerable<long>? ids)
        {
            var list = (ids ?? Enumerable.Empty<long>()).Distinct().ToList();
            if (list.Count > MaxBulkMessageIds)
                throw new BadRequestException();
            return list;
        }

        [HttpPost("mark-read")]
        public async Task MarkMessagesAsRead([Required, FromBody] MultiUpdateMessagesRequest request)
        {
            FeatureCheck();
            var ids = ClampMessageIds(request.messageIds);
            await services.privateMessages.SetReadStatusForReceiver(userSession.userId, ids, true);
        }

        [HttpPost("mark-unread")]
        public async Task MarkMessagesAsUnread([Required, FromBody] MultiUpdateMessagesRequest request)
        {
            FeatureCheck();
            var ids = ClampMessageIds(request.messageIds);
            await services.privateMessages.SetReadStatusForReceiver(userSession.userId, ids, false);
        }

        [HttpPost("archive")]
        public async Task MarkMessagesAsArchived([Required, FromBody] MultiUpdateMessagesRequest request)
        {
            FeatureCheck();
            var ids = ClampMessageIds(request.messageIds);
            await services.privateMessages.SetArchiveStatusForReceiver(userSession.userId, ids, true);
        }

        [HttpPost("unarchive")]
        public async Task MarkMessagesAsUnarchived([Required, FromBody] MultiUpdateMessagesRequest request)
        {
            FeatureCheck();
            var ids = ClampMessageIds(request.messageIds);
            await services.privateMessages.SetArchiveStatusForReceiver(userSession.userId, ids, false);
        }

        [HttpGet("unread/count")]
        public async Task<dynamic> GetUnreadMessagesCount()
        {
            FeatureCheck();
            var res = await services.privateMessages.CountUnreadMessages(userSession.userId);
            return new
            {
                count = res,
            };
        }
    }
}