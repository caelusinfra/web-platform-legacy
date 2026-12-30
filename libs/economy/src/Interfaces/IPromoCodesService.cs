using Aisaka.DataAccess.Entities;

namespace Aisaka.Economy;

public interface IPromoCodesService
{
    Task<PromoCode> CreatePromoCode(string code, DateTime startDate, DateTime endDate, bool isEnabled = true);
    Task<PromoCode?> GetPromoCode(long id);
    Task<PromoCode?> GetPromoCodeByCode(string code);
    Task<List<PromoCode>> GetPromoCodes(int page, int pageSize);
    Task<long> GetPromoCodeCount();
    Task UpdatePromoCode(long id, string? code, DateTime? startDate, DateTime? endDate, bool? isEnabled);
    Task DeletePromoCode(long id);
    Task<PromoCodeRedemption?> RedeemPromoCode(string code, long userId);
    Task<List<PromoCodeRedemption>> GetRedemptions(long promoCodeId);
    Task<List<PromoCodeRedemption>> GetUserRedemptions(long userId);
    Task<long> GetRedemptionCount(long promoCodeId);
    Task<bool> HasUserRedeemed(long promoCodeId, long userId);
    Task AddAward(long promoCodeId, int awardType, long awardValue);
    Task<List<PromoCodeAward>> GetAwards(long promoCodeId);
    Task RemoveAward(long awardId);
}
