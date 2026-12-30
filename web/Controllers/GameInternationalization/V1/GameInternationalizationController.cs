using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.GameInternationalization
{
	[ApiController, Route("/v1"), Host("gameinternationalization.caelus.lol")]
	public class GameInternationalizationControllerV1 : ControllerBase
	{
		[HttpGet("name-description/games/{universeId:long}")]
		public async Task<dynamic> GetGameDesc(long universeId)
		{
			var uni = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
			return new
			{
				data = new[]
				{
					new
					{
						name = uni.name,
						description = uni.description,
						languageCode = "en"
					}
				}
			};
		}

		[HttpGet("player-policies-client"), HttpPost("player-policies-client")]
		public dynamic PlayerPolicies()
		{
			return new
			{
				isSubjectToChinaPolicies = false,
				arePaidRandomItemsRestricted = false,
				isPaidItemTradingAllowed = true,
				allowedExternalLinkReferences = new[]
				{
				"Discord",
				"YouTube",
				"Twitch",
				"Facebook"
			    }
			};
		}

		[HttpGet("autolocalization/games/{universeId:long}")]
		public dynamic Autolocalization()
		{
			return new {};
		}
	}
}