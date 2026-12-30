using Aisaka.DataAccess.Entities;

namespace Aisaka.ClientSettings
{
    public interface IClientSettingsService
    {
        /// <summary>
        /// Fetches new data from the database for a given application.
        /// </summary>
        /// <param name="application">The application name for which to fetch feature flags.</param>
        /// <returns>A collection of feature flags for the specified application.</returns>
        Task<List<FeatureFlag>> FetchNewData(string application);

        /// <summary>
        /// Retrieves a list of distinct application groups from the feature flags.
        /// </summary>
        /// <returns>A collection of distinct application group names.</returns>
        Task<List<string>> GetApplicationsGroups();

        /// <summary>
        /// Refreshes the cached client settings for all applications by fetching new data from the database.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task DoRefresh();

        /// <summary>
        /// Retrieves the settings for a specific application from the cache or database.
        /// </summary>
        /// <param name="application">The application name for which to retrieve settings.</param>
        /// <returns>A dictionary containing the settings for the specified application.</returns>
        Task<Dictionary<string, object>> GetSettingsForApplication(string application);
    }
}