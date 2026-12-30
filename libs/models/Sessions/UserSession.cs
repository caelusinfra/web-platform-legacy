using System.Text.Json.Serialization;
using Aisaka.Models.Users;

namespace Aisaka.Models.Sessions
{
    public class UserSession
    {
        public string sessionId { get; set; }
        public long userId { get; set; }
        public string username { get; set; }
        public string displayName {get; set;}
        public DateTime created { get; set; }
        public Users.AccountStatus accountStatus { get; set; }
        public int sessionKey { get; set; }

        public UserSession(long userId, string username, string displayName, DateTime created,
            Users.AccountStatus accountStatus, int sessionKey, string sessionId)
        {
            this.userId = userId;
            this.username = username;
            this.displayName = displayName;
            this.created = created;
            this.accountStatus = accountStatus;
            this.sessionKey = sessionKey;
            this.sessionId = sessionId;
        }
    }

}

