using Aisaka.DataAccess.Entities;

namespace Aisaka.Economy;

public interface IPromoCodesRepository
{
    Task<PromoCode?> Get(long id);
    Task<long> GetTotalCount();
    Task<PromoCode?> GetByCode(string code);
    Task Insert(PromoCode promoCode);
    Task<List<PromoCode>> GetAll(int page, int pageSize);
    Task<List<PromoCode>> MultiGet(List<long> ids);
    Task Update(PromoCode promoCode);
    Task Delete(long id);
}
