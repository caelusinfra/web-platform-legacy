using Aisaka.DataAccess.Entities;

namespace Aisaka.Economy;

public interface IPromoCodeAwardsRepository
{
    Task<PromoCodeAward?> Get(long id);
    Task<List<PromoCodeAward>> GetByPromoCodeId(long promoCodeId);
    Task Insert(PromoCodeAward promoCodeAward);
    Task Update(PromoCodeAward promoCodeAward);
    Task Delete(long id);
}
