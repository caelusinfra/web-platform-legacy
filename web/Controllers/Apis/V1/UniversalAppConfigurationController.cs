using System.Dynamic;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace Aisaka.Web.Controllers.Apis
{
    [ApiController]
    [Route("/universal-app-configuration")]
    [Host("apis.caelus.lol")]
    public class UniversalAppConfigurationControllerV1 : ControllerBase
    {
        [HttpGet("v1/behaviors/robux-product-policy/content")]
		public dynamic GetRobuxProductPolicy()
		{
			return new
			{
				allowViews = new string[] { "RobuxPackage" },
			};
		}

		[HttpGet("v1/behaviors/account-settings-ui/content")]
		public dynamic GetAccountSettingsStuff()
		{
			return new
			{
				displayTwoStepVerification = true,
				displayAccountPIN = true,
				displayEmailAddress = true,
				displayWeChat = false,
				displayQQ = false,
				displayConnectedAccounts = true,
				displayNotificationStream = true,
				displayDesktopPush = true,
				displayMobilePush = true,
				displayPhoneNumber = true,
				displaySocialMedia = true,
				displayDescription = true,
				displayAccountRestrictions = true,
				displayCountryList = true,
				displayWhoCanMessageMe = true,
				displayWhoCanFindMeByPhoneNumber = true,
				displayWhoCanInviteMeToVIPServers = true,
				displayWhoCanTradeWithMe = true,
				displayTradeQualityFilter = true,
				displayLanguageList = true,
				displayChangeUsername = true,
				displayChangePassword = true,
				displayBillingTab = true,
				displayPrivacyModeToolTip = true,
				displayIdentityVerification = true,
				displayVoiceChatSettings = true,
				displayPasswordRow = true
			};
		}

        // whoever you are that did the version after purchase-warning i will find you and kill you
		[HttpGet("purchase-warning/v1/purchase-warnings/pre-purchase-authorization")]
		public dynamic GetPurchaseWarning()
		{
			return new
			{
				Action = "ParentalAuthorization13To17",
			};
		}

		[HttpGet("v1/behaviors/group-details-ui/content")]
		public async Task<dynamic> GetGroupConfig()
		{
			return new
			{
				displayShout = true,
				displayDescription = true,
				displayMembers = true,
				displayWall = true,
				displayRank = true,
				checkGroupOrigin = false
			};
		}

		[HttpGet("v1/behaviors/configure-group-ui/content")]
		public dynamic GetGroupConfigureData()
		{
			return new
			{
				displayUploadGroupIcon = true,
				displayJoinRequirementsSetting = true,
				displayGroupPrivacySettings = true,
				displayPlayerUsername = true,
				displayGroupFundsAndRobuxIcon = true,
			};
		}

		private static readonly object _appPolicyLock = new();
		private static dynamic? _appPolicyCache;

		[HttpGet("v1/behaviors/app-policy/content")]
		public dynamic AppPolicy()
		{
			if (_appPolicyCache != null)
				return _appPolicyCache;
			lock (_appPolicyLock)
			{
				if (_appPolicyCache != null)
					return _appPolicyCache;
				string policyContent = System.IO.File.ReadAllText(Configuration.JsonDataDirectory + "AppPolicy.json");
				dynamic? policyJson = JsonConvert.DeserializeObject<ExpandoObject>(policyContent);
				_appPolicyCache = policyJson ?? (dynamic)"";
				return _appPolicyCache;
			}
		}

        [HttpGet("v1/behaviors/app-patch/content")]
        public dynamic AppPatch()
        {
            List<long> CanaryUserIds = new List<long>();
            return new
            {
                SchemeVersion = "1",
                CanaryUserIds,
                CanaryPercentage = 0,
            };
        }

        [HttpGet("v1/behaviors/studio/content")]
        public dynamic StudioContent()
        {
            return new {};
        }
    }
}