using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Notifications
{
    [ApiController]
    [Route("/v2/notifications")]
    [Host("notifications.caelus.lol")]
    public class NotificationsControllerV2 : ControllerBase
    {
        [HttpGet("get-settings")]
        public dynamic GetSettings()
        {
            return new
            {
                notificationBandSettings = new List<dynamic>()
                {
                    new {
                        notificationSourceType = "Test",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "Test",
                        receiverDestinationType = "MobilePush",
                        isEnabled = true,
                        isOverridable = false,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "Test",
                        receiverDestinationType = "NotificationStream",
                        isEnabled = true,
                        isOverridable = false,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "FriendRequestReceived",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "FriendRequestReceived",
                        receiverDestinationType = "NotificationStream",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "FriendRequestReceived",
                        receiverDestinationType = "MobilePush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "FriendRequestAccepted",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "FriendRequestAccepted",
                        receiverDestinationType = "NotificationStream",
                        isEnabled = true,
                        isOverridable = false,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "FriendRequestAccepted",
                        receiverDestinationType = "MobilePush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "ChatNewMessage",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "ChatNewMessage",
                        receiverDestinationType = "MobilePush",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "PrivateMessageReceived",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "PrivateMessageReceived",
                        receiverDestinationType = "MobilePush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "PrivateMessageReceived",
                        receiverDestinationType = "NotificationStream",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "UserAddedToPrivateServerWhiteList",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = false,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "TeamCreateInvite",
                        receiverDestinationType = "DesktopPush",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "GameUpdate",
                        receiverDestinationType = "NotificationStream",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                    new {
                        notificationSourceType = "DeveloperMetricsAvailable",
                        receiverDestinationType = "NotificationStream",
                        isEnabled = true,
                        isOverridable = true,
                        isSetByReceiver = false,
                        pushNotificationDestinationPreferences = Array.Empty<int>(),
                    },
                },
                optedOutNotificationSourceTypes = Array.Empty<int>(),
                optedOutReceiverDestinationTypes = Array.Empty<int>(),
            };
        }
    }
}