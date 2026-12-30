using Newtonsoft.Json;

using Aisaka.Logging;
using Aisaka.DataAccess.Entities;

namespace Aisaka.ClientSettings
{
    public class ClientSettingsService : IClientSettingsService
    {
        private readonly IFeatureFlagsRepository _featureFlagsRepository;

        private string GetClientSettingsCacheKey(string bucket) => $"clientsettings:application:{bucket}";

        public ClientSettingsService(IFeatureFlagsRepository featureFlagsRepository)
        {
            _featureFlagsRepository = featureFlagsRepository;
        }

        public async Task<List<FeatureFlag>> FetchNewData(string application)
        {
            if (string.IsNullOrWhiteSpace(application))
                throw new Exception(string.Format("'{0}' cannot be null or whitespace!", nameof(application)));

            try
            {
                return await _featureFlagsRepository.GetByApplication(application);
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.ClientSettingsService, "Failed to fetch new data for {0}: {1}", application, e.Message);
                throw new Exception(string.Format("Failed to fetch new data for {0}", application), e);
            }
        }

        public async Task<List<string>> GetApplicationsGroups()
        {
            try
            {
                return await _featureFlagsRepository.GetApplicationsGroups();
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.ClientSettingsService, "Failed to get applications groups: {0}", e.Message);
                throw new Exception("Failed to get applications groups", e);
            }
        }

        public async Task DoRefresh()
        {
            List<string> applications = await GetApplicationsGroups();

            if (applications == null)
                throw new Exception("Applications cannot be null!");

            foreach (string application in applications)
            {
                try
                {
                    await Services.Cache.distributed.KeyDeleteAsync(GetClientSettingsCacheKey(application));

                    List<FeatureFlag> featureFlags = await FetchNewData(application);
                    Dictionary<string, object> settings = featureFlags.ToDictionary(
                        f => f.Name,
                        f => (object)f.Value
                    );

                    await Services.Cache.distributed.StringSetAsync(GetClientSettingsCacheKey(application), JsonConvert.SerializeObject(settings), TimeSpan.FromDays(365));
                }
                catch (Exception e)
                {
                    Writer.Info(LogGroup.ClientSettingsService, "Failed to refresh client settings for {0}: {1}", application, e.Message);
                    throw new Exception(string.Format("Failed to refresh client settings for {0}", application), e);
                }
            }
        }

        public async Task<Dictionary<string, object>> GetSettingsForApplication(string application)
        {
            if (string.IsNullOrWhiteSpace(application))
                throw new Exception(string.Format("'{0}' cannot be null or whitespace!", nameof(application)));

            try
            {
                var cache = await Services.Cache.distributed.StringGetAsync(GetClientSettingsCacheKey(application));
                if (cache == null)
                    throw new Exception(string.Format("Settings for application '{0}' not found!", application));

                var settings = JsonConvert.DeserializeObject<Dictionary<string, object>>(cache);
                if (settings == null)
                    throw new Exception(string.Format("Settings for application '{0}' are invalid!", application));

                return settings;
            }
            catch(Exception e)
            {
                Writer.Info(LogGroup.ClientSettingsService, "Failed to load client settings for {0}: {1}", application, e.Message);
                throw new Exception(string.Format("Failed to load client settings for {0}", application), e);
            }
        }
    }
}