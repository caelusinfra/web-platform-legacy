using Microsoft.EntityFrameworkCore;

using Aisaka.DataAccess;

namespace Aisaka.ConfigurationV2
{
    public class WebSettingsProvider : IWebSettingsProvider
    {
        private readonly AisakaDbContext _context;

        public WebSettingsProvider(AisakaDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc cref="IWebSettingsProvider.GetSettingAsync"/>
        public async Task<string?> GetSettingAsync(string group, string name, string defaultValue = "does_not_exist")
        {
            return await _context.WebSettings
                .AsNoTracking()
                .Where(ws => ws.GroupName == group && ws.Name == name)
                .Select(ws => ws.Value)
                .FirstOrDefaultAsync() ?? defaultValue;
        }

        /// <inheritdoc cref="IWebSettingsProvider.UpdateSettingAsync"/>
        public async Task<bool> UpdateSettingAsync(string group, string name, string value)
        {
            return await _context.WebSettings
                .Where(ws => ws.GroupName == group && ws.Name == name)
                .ExecuteUpdateAsync(setters => setters.SetProperty(ws => ws.Value, value)) > 0;
        }

        /// <inheritdoc cref="IWebSettingsProvider.DeleteSettingAsync"/>
        public async Task<bool> DeleteSettingAsync(string group, string name)
        {
            return await _context.WebSettings
                .Where(ws => ws.GroupName == group && ws.Name == name)
                .ExecuteDeleteAsync() > 0;
        }

        /// <inheritdoc cref="IWebSettingsProvider.GetAllSettingsInGroupAsync"/>
        public async Task<Dictionary<string, string>> GetAllSettingsInGroupAsync(string group)
        {
            return await _context.WebSettings
                .AsNoTracking()
                .Where(ws => ws.GroupName == group)
                .ToDictionaryAsync(ws => ws.Name, ws => ws.Value);
        }

        /// <inheritdoc cref="IWebSettingsProvider.GetAllGroupsAsync"/>
        public async Task<List<string>> GetAllGroupsAsync()
        {
            return await _context.WebSettings
                .AsNoTracking()
                .Select(ws => ws.GroupName)
                .Distinct()
                .ToListAsync();
        }

        /// <inheritdoc cref="IWebSettingsProvider.SettingExistsAsync"/>
        public async Task<bool> SettingExistsAsync(string group, string name)
        {
            return await _context.WebSettings
                .AsNoTracking()
                .AnyAsync(ws => ws.GroupName == group && ws.Name == name);
        }

        /// <inheritdoc cref="IWebSettingsProvider.DeleteAllSettingsAsync"/>
        public async Task<bool> DeleteAllSettingsAsync()
        {
            return await _context.WebSettings
                .ExecuteDeleteAsync() > 0;
        }
    }
}