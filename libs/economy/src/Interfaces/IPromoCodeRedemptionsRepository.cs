using Aisaka.DataAccess.Entities;

namespace Aisaka.Economy;

public interface IPromoCodeRedemptionsRepository
{
    Task<PromoCodeRedemption?> Get(long id);
    Task<List<PromoCodeRedemption>> GetByPromoCodeId(long promoCodeId);
    Task<List<PromoCodeRedemption>> GetByUserId(long userId);
    Task<long> GetCountByPromoCodeId(long promoCodeId);
    Task<bool> HasUserRedeemed(long promoCodeId, long userId);
    Task Insert(PromoCodeRedemption promoCodeRedemption);
    Task Delete(long id);
}
