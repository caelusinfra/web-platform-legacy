using Microsoft.EntityFrameworkCore;

using Aisaka.DataAccess;
using Aisaka.DataAccess.Entities;

namespace Aisaka.ClientSettings
{
    public class FeatureFlagsRepository: IFeatureFlagsRepository
    {
        private readonly AisakaDbContext _context;

        public FeatureFlagsRepository(AisakaDbContext context)
        {
            _context = context;
        }

        public async Task<List<FeatureFlag>> GetByApplication(string application)
        {
            return await _context.FeatureFlags
                .AsNoTracking()
                .Where(ff => ff.Group == application)
                .ToListAsync();
        }

        public async Task<List<string>> GetApplicationsGroups()
        {
            return await _context.FeatureFlags
                .AsNoTracking()
                .Select(ff => ff.Group)
                .Distinct()
                .ToListAsync();
        }

        public async Task Add(FeatureFlag featureFlag)
        {
            _context.FeatureFlags.Add(featureFlag);
            await _context.SaveChangesAsync();
        }

        public async Task Update(FeatureFlag featureFlag)
        {
            _context.FeatureFlags.Update(featureFlag);
            await _context.SaveChangesAsync();
        }

        public async Task Delete(FeatureFlag featureFlag)
        {
            _context.FeatureFlags.Remove(featureFlag);
            await _context.SaveChangesAsync();
        }
    }
}
