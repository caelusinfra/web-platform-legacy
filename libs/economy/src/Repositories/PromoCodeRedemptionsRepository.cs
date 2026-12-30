using Microsoft.EntityFrameworkCore;

using Aisaka.DataAccess;
using Aisaka.DataAccess.Entities;

namespace Aisaka.Economy;

public class PromoCodeRedemptionsRepository : IPromoCodeRedemptionsRepository
{
    private readonly AisakaDbContext _context;

    public PromoCodeRedemptionsRepository(AisakaDbContext context)
    {
        _context = context;
    }

    public async Task<PromoCodeRedemption?> Get(long id)
    {
        return await _context.PromoCodeRedemptions
            .AsNoTracking()
            .FirstOrDefaultAsync(pcr => pcr.Id == id);
    }

    public async Task<List<PromoCodeRedemption>> GetByPromoCodeId(long promoCodeId)
    {
        return await _context.PromoCodeRedemptions
            .AsNoTracking()
            .Where(pcr => pcr.PromoCodeID == promoCodeId)
            .ToListAsync();
    }

    public async Task<List<PromoCodeRedemption>> GetByUserId(long userId)
    {
        return await _context.PromoCodeRedemptions
            .AsNoTracking()
            .Where(pcr => pcr.UserID == userId)
            .ToListAsync();
    }

    public async Task<long> GetCountByPromoCodeId(long promoCodeId)
    {
        return await _context.PromoCodeRedemptions
            .AsNoTracking()
            .CountAsync(pcr => pcr.PromoCodeID == promoCodeId);
    }

    public async Task<bool> HasUserRedeemed(long promoCodeId, long userId)
    {
        return await _context.PromoCodeRedemptions
            .AsNoTracking()
            .AnyAsync(pcr => pcr.PromoCodeID == promoCodeId && pcr.UserID == userId);
    }

    public async Task Insert(PromoCodeRedemption promoCodeRedemption)
    {
        _context.PromoCodeRedemptions.Add(promoCodeRedemption);
        await _context.SaveChangesAsync();
    }

    public async Task Delete(long id)
    {
        var promoCodeRedemption = await _context.PromoCodeRedemptions.FindAsync(id);
        if (promoCodeRedemption is null)
        {
            return;
        }

        _context.PromoCodeRedemptions.Remove(promoCodeRedemption);
        await _context.SaveChangesAsync();
    }
}
