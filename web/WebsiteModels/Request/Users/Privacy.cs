using Aisaka.Models.Users;

namespace Aisaka.Web.WebsiteModels;

public class SetInventoryPrivacyRequest
{
    public InventoryPrivacy inventoryPrivacy { get; set; }
}

public class SetTradePrivacyRequest
{
    public GeneralPrivacy tradePrivacy { get; set; }
}

public class SetTradeValueRequest
{
    public TradeQualityFilter tradeValue { get; set; }
}