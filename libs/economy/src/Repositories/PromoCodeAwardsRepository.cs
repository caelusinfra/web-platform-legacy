using Microsoft.EntityFrameworkCore;

using Aisaka.DataAccess;
using Aisaka.DataAccess.Entities;

namespace Aisaka.Economy;

public class PromoCodeAwardsRepository : IPromoCodeAwardsRepository
{
    private readonly AisakaDbContext _context;

    public PromoCodeAwardsRepository(AisakaDbContext context)
    {
        _context = context;
    }

    public async Task<PromoCodeAward?> Get(long id)
    {
        return await _context.PromoCodeAwards
            .AsNoTracking()
            .FirstOrDefaultAsync(pca => pca.Id == id);
    }

    public async Task<List<PromoCodeAward>> GetByPromoCodeId(long promoCodeId)
    {
        return await _context.PromoCodeAwards
            .AsNoTracking()
            .Where(pca => pca.PromoCodeID == promoCodeId)
            .ToListAsync();
    }

    public async Task Insert(PromoCodeAward promoCodeAward)
    {
        _context.PromoCodeAwards.Add(promoCodeAward);
        await _context.SaveChangesAsync();
    }

    public async Task Update(PromoCodeAward promoCodeAward)
    {
        var entry = _context.PromoCodeAwards.Attach(promoCodeAward);
        entry.Property(pca => pca.PromoCodeID).IsModified = true;
        entry.Property(pca => pca.AwardType).IsModified = true;
        entry.Property(pca => pca.AwardValue).IsModified = true;
        entry.Property(pca => pca.UpdatedAt).IsModified = true;
        await _context.SaveChangesAsync();
    }

    public async Task Delete(long id)
    {
        var promoCodeAward = await _context.PromoCodeAwards.FindAsync(id);
        if (promoCodeAward is null)
        {
            return;
        }

        _context.PromoCodeAwards.Remove(promoCodeAward);
        await _context.SaveChangesAsync();
    }
}
