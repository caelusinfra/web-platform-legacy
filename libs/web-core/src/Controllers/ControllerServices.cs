using Aisaka.Libraries.RobloxApi;
using Aisaka.Services;
using Aisaka.Services.Assets;

namespace Aisaka.WebCore.Controllers
{
    public class ControllerServices
    {
        public AssetsService assets { get; } = new();
        public UsersService users { get; } = new();
        public TextFilterService textFilter { get; } = new();
        public AccountInformationService accountInformation { get; } = new();
        public AssetValidationService assetsValidation { get; } = new();
        public AvatarService avatar { get; } = new();
        public FriendsService friends { get; } = new();
        public GamesService games { get; } = new();
        public BadgesService badges { get; } = new();
        public GroupsService groups { get; } = new();
        public InventoryService inventory { get; } = new();
        public PrivateMessagesService privateMessages { get; } = new();
        public ThumbnailsService thumbnails { get; } = new();
        public TradesService trades { get; } = new();
        public GameInstancesService gameServer { get; } = new();
        public AbuseReportService abuseReport { get; } = new();
        public EconomyService economy { get; } = new();
        public CooldownService cooldown { get; } = new();
        public RobloxApi robloxApi { get; } = new();
        public ChatService chat { get; } = new();
        public AdministrationService administration { get; } = new();
    }
}
