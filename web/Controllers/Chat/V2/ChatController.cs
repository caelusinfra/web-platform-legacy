using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Chat;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Chat
{
    [ApiController]
    [Route("/v2")]
    [Host("chat.caelus.lol")]
    public class ChatControllerV2 : ControllerBase
    {
        [HttpGet("metadata")]
        public dynamic GetMetadata()
        {
            return new
            {
                isChatEnabledByPrivacySetting = 0,
                languageForPrivacySettingUnavailable = "Chat is currently unavailable",
                maxConversationTitleLength = 150,
                numberOfMembersForPartyChrome = 6,
                partyChromeDisplayTimeStampInterval = 300000,
                signalRDisconnectionResponseInMilliseconds = 3000,
                typingInChatFromSenderThrottleMs = 5000,
                typingInChatForReceiverExpirationMs = 8000,
                relativeValueToRecordUiPerformance = 0.0,
                isChatDataFromLocalStorageEnabled = false,
                chatDataFromLocalStorageExpirationSeconds = 30,
                isUsingCacheToLoadFriendsInfoEnabled = false,
                cachedDataFromLocalStorageExpirationMS = 30000,
                senderTypesForUnknownMessageTypeError = new List<string>() { "User" },
                isInvalidMessageTypeFallbackEnabled = false,
                isRespectingMessageTypeEnabled = true,
                validMessageTypesWhiteList = new List<string>() { "PlainText", "Link" },
                shouldRespectConversationHasUnreadMessageToMarkAsRead = true,
                isVoiceChatForClientSideEnabled = false,
                isAliasChatForClientSideEnabled = true,
                isPlayTogetherForGameCardsEnabled = true,
                isRoactChatEnabled = false
            };
        }

        [HttpGet("get-unread-conversation-count")]
        public dynamic GetUnreadConversationCount()
        {
            // stub
            return new
            {
                count = 0,
            };
        }

        [HttpGet("chat-settings")]
        public async Task<dynamic> GetChatSettings()
        {
            return new
            {
                chatEnabled = FeatureFlags.IsEnabled(FeatureFlag.WebsiteChat),
                isActiveChatUser = true, // todo
            };
        }

        [HttpGet("get-user-conversations")]
        public async Task<dynamic> GetAuthenticatedUserConversations(int pageNumber, int pageSize)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            if (pageSize > 100 || pageSize < 0)
                throw new RobloxException(400, 0, "BadRequest");
            var offset = pageNumber * pageSize - pageSize;
            var conversations = (await services.chat.GetUserConversations(safeUserSession.userId)).ToList();
            var candidates = conversations.Skip(offset).ToList();
            var candidateIds = candidates.Select(c => c.id).ToList();

            var participantsByConvo = await services.chat.MultiGetChatParticipants(candidateIds);
            var allParticipantIds = participantsByConvo.Values
                .SelectMany(ps => ps.Select(p => p.userId)).Distinct().ToList();
            var names = (await services.users.MultiGetUsersById(allParticipantIds)).ToArray();
            var latestByConvo = await services.chat.MultiGetLatestMessageInConversations(candidateIds);
            var lastReadByConvo = await services.chat.MultiGetLastReadAt(candidateIds, safeUserSession.userId);

            var otherUserIds = new List<long>();
            foreach (var item in candidates)
            {
                if (item.conversationType == ConversationType.OneToOneConversation
                    && participantsByConvo.TryGetValue(item.id, out var ps) && ps.Length >= 2)
                {
                    otherUserIds.Add(ps[0].userId == safeUserSession.userId ? ps[1].userId : ps[0].userId);
                }
            }
            var friendUserIds = new HashSet<long>();
            if (otherUserIds.Count > 0)
            {
                foreach (var status in await services.friends.MultiGetFriendshipStatus(safeUserSession.userId, otherUserIds.Distinct()))
                    if (status.status == "Friends")
                        friendUserIds.Add(status.id);
            }

            var response = new List<dynamic>();
            foreach (var item in candidates)
            {
                if (response.Count >= pageSize)
                    break;
                participantsByConvo.TryGetValue(item.id, out var participants);
                participants ??= Array.Empty<Aisaka.Dto.Chat.Participant>();
                if (item.conversationType == ConversationType.OneToOneConversation)
                {
                    if (participants.Length < 2)
                        continue;
                    var other = participants[0].userId == safeUserSession.userId ? participants[1].userId : participants[0].userId;
                    if (!friendUserIds.Contains(other))
                        continue;
                }

                latestByConvo.TryGetValue(item.id, out var latest);
                var hasUnRead = latest != null
                    && (!lastReadByConvo.TryGetValue(item.id, out var lastReadAt) || latest.createdAt > lastReadAt);

                response.Add(new
                {
                    id = item.id,
                    title = item.title,
                    hasUnreadMessages = hasUnRead,
                    participants = participants.Select(c => new
                    {
                        type = "User",
                        targetId = c.userId,
                        name = names.FirstOrDefault(a => a.id == c.userId)?.name,
                    }),
                    conversationType = item.conversationType,
                    conversationTitle = new
                    {
                        titleForViewer = item.title,
                        isDefaultTitle = item.title == null,
                    },
                    conversationUniverse = (object?)null, // todo?
                });
            }

            return response;
        }

        [HttpPost("mark-as-read")]
        public async Task MarkMessageAsRead([Required, FromBody] Dto.Chat.MarkAsReadRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            await services.chat.MarkMessageAsRead(request.conversationId, request.endMessageId, safeUserSession.userId);
        }

        [HttpPost("start-one-to-one-conversation")]
        public async Task<dynamic> StartOneToOneConversation([Required, FromBody] Dto.Chat.StartConversationRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            var result = await services.chat.CreateOneToOneConversation(safeUserSession.userId, request.participantUserId);
            return new
            {
                conversation = new
                {
                    id = result.id,
                },
            };
        }

        [HttpPost("update-user-typing-status")]
        public async Task UpdateUserTypingStatus([Required, FromBody] Dto.Chat.UpdateTypingStatusRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            await services.chat.StartTyping(request.conversationId, safeUserSession.userId);
        }

        [HttpPost("send-message")]
        public async Task<dynamic> SendMessage([Required, FromBody] Dto.Chat.SendMessageRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            var resp = await services.chat.SendMessage(request.conversationId, safeUserSession.userId, request.message);
            return new
            {
                content = resp.message,
                messageId = resp.id,
                sent = resp.createdAt,
                messageType = "PlainText",
            };
        }

        [HttpGet("multi-get-latest-messages")]
        public async Task<dynamic> MultiGetLatestMessages(string conversationIds)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            var ids = conversationIds.Split(",").Select(long.Parse).Distinct().ToArray();
            if (ids.Length == 0 || ids.Length > 100)
                throw new RobloxException(400, 0, "BadRequest");

            // Batch the per-conversation lookups instead of ~3 sequential round-trips per id.
            var memberOf = await services.chat.MultiGetConversationsUserIsIn(ids, safeUserSession.userId);
            if (memberOf.Count != ids.Length)
                throw new RobloxException(403, 0, "Forbidden");

            var latestByConvo = await services.chat.MultiGetLatestMessageInConversations(ids);
            var lastReadByConvo = await services.chat.MultiGetLastReadAt(ids, safeUserSession.userId);

            var result = new List<dynamic>();
            foreach (var id in ids)
            {
                latestByConvo.TryGetValue(id, out var latest);
                var isRead = latest == null
                    || (lastReadByConvo.TryGetValue(id, out var lastReadAt) && latest.createdAt <= lastReadAt);

                result.Add(new
                {
                    conversationId = id,
                    chatMessages = latest != null ? new[]
                    {
                        new
                        {
                            id = latest.id,
                            sent = latest.createdAt,
                            read = isRead,
                            senderTargetId = latest.userId,
                            content = latest.message,
                        }
                    } : Array.Empty<dynamic>(),
                });
            }

            return result;
        }

        [HttpGet("get-messages")]
        public async Task<dynamic> GetMessages(long conversationId, int pageSize, string? exclusiveStartMessageId = null)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.WebsiteChat);
            exclusiveStartMessageId ??= "";
            if (pageSize > 100 || pageSize < 0)
                throw new RobloxException(400, 0, "BadRequest");
            if (!await services.chat.IsUserInConversation(conversationId, safeUserSession.userId))
                throw new RobloxException(403, 0, "Forbidden");

            var messages = await services.chat.GetLatestMessagesInConversation(conversationId, exclusiveStartMessageId, pageSize);

            var response = new List<dynamic>();
            foreach (var message in messages)
            {
                response.Add(new
                {
                    id = message.id,
                    sent = message.createdAt,
                    read = await services.chat.IsRead(message.id, message.conversationId, safeUserSession.userId),
                    messageType = "PlainText",
                    senderTargetId = message.userId,
                    content = message.message,
                });
            }

            return response;
        }
    }
}