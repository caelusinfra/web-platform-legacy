using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Web.WebsiteModels;

namespace Aisaka.Web.Controllers.AccountSettings
{
    [ApiController]
    [Route("/v1")]
    [Host("accountsettings.caelus.lol")]
    public class AccountSettingsControllerV1 : ControllerBase
    {
        [HttpGet("content-restriction")]
        public dynamic GetContentRestriction()
        {
            return new
            {
                contentRestrictionLevel = "NoRestrictions",
            };
        }

        [HttpGet("inventory-privacy")]
        public async Task<dynamic> GetInventoryPrivacy()
        {
            return await services.accountInformation.GetUserInventoryPrivacy(safeUserSession.userId);
        }

        [HttpPost("inventory-privacy")]
        public async Task SetInventoryPrivacy([Required, FromBody] SetInventoryPrivacyRequest request)
        {
            await services.accountInformation.SetUserInventoryPrivacy(safeUserSession.userId, request.inventoryPrivacy);
        }

        [HttpGet("trade-privacy")]
        public async Task<dynamic> GetTradePrivacy()
        {
            var res = await services.accountInformation.GetUserTradePrivacy(safeUserSession.userId);
            return new
            {
                tradePrivacy = res,
            };
        }

        [HttpPost("trade-privacy")]
        public async Task SetTradePrivacy([Required, FromBody] SetTradePrivacyRequest request)
        {
            await services.accountInformation.SetUserTradePrivacy(safeUserSession.userId, request.tradePrivacy);
        }

        [HttpGet("trade-value")]
        public async Task<dynamic> GetTradeValue()
        {
            var res = await services.accountInformation.GetUserTradeValue(safeUserSession.userId);
            return new
            {
                tradeValue = res,
            };
        }

        [HttpPost("trade-value")]
        public async Task SetTradeValue([Required, FromBody] SetTradeValueRequest request)
        {
            await services.accountInformation.SetUserTradeValue(safeUserSession.userId, request.tradeValue);
        }
    }
}