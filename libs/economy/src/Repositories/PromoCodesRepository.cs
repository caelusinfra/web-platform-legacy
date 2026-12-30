using Microsoft.EntityFrameworkCore;

using Aisaka.DataAccess;
using Aisaka.DataAccess.Entities;
using Aisaka.Economy;

namespace Aisaka.Economy;

public class PromoCodesRepository : IPromoCodesRepository
{
    private readonly AisakaDbContext _context;

    public PromoCodesRepository(AisakaDbContext context)
    {
        _context = context;
    }

    public async Task<PromoCode?> Get(long id)
    {
        return await _context.PromoCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(pc => pc.Id == id);
    }

    public async Task<long> GetTotalCount()
    {
        return await _context.PromoCodes
            .AsNoTracking()
            .CountAsync();
    }

    public async Task<PromoCode?> GetByCode(string code)
    {
        return await _context.PromoCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(pc => pc.Code == code);
    }

    public async Task Insert(PromoCode promoCode)
    {
        _context.PromoCodes.Add(promoCode);
        await _context.SaveChangesAsync();
    }

    public async Task<List<PromoCode>> GetAll(int page, int pageSize)
    {
        return await _context.PromoCodes
            .AsNoTracking()
            .OrderBy(pc => pc.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<List<PromoCode>> MultiGet(List<long> ids)
    {
        return await _context.PromoCodes
            .AsNoTracking()
            .Where(pc => ids.Contains(pc.Id))
            .ToListAsync();
    }

    public async Task Update(PromoCode promoCode)
    {
        var entry = _context.PromoCodes.Attach(promoCode);
        entry.Property(pc => pc.Code).IsModified = true;
        entry.Property(pc => pc.IsEnabled).IsModified = true;
        entry.Property(pc => pc.StartDate).IsModified = true;
        entry.Property(pc => pc.EndDate).IsModified = true;
        entry.Property(pc => pc.UpdatedAt).IsModified = true;
        await _context.SaveChangesAsync();
    }

    public async Task Delete(long id)
    {
        var promoCode = await _context.PromoCodes.FindAsync(id);
        if (promoCode is null)
        {
            return;
        }

        _context.PromoCodes.Remove(promoCode);
        await _context.SaveChangesAsync();
    }
}
