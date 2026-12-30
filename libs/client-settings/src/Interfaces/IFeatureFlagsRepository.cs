using Aisaka.DataAccess.Entities;

namespace Aisaka.ClientSettings
{
    public interface IFeatureFlagsRepository
    {
        /// <summary>
        /// Gets all feature flags for a specific application from the database.
        /// </summary>
        /// <param name="application"></param>
        /// <returns>
        /// A list of feature flags for the specified application.
        /// </returns>
        Task<List<FeatureFlag>> GetByApplication(string application);

        /// <summary>
        /// Gets all distinct application groups from the feature flags in the database.
        /// </summary>
        /// <returns>
        /// A list of distinct application groups.
        /// </returns>
        Task<List<string>> GetApplicationsGroups();

        /// <summary>
        /// Adds a new feature flag to the database.
        /// </summary>
        /// <param name="featureFlag"></param>
        Task Add(FeatureFlag featureFlag);

        /// <summary>
        /// Updates an existing feature flag in the database.
        /// </summary>
        /// <param name="featureFlag"></param>
        Task Update(FeatureFlag featureFlag);

        /// <summary>
        /// Deletes a feature flag from the database.
        /// </summary>
        /// <param name="featureFlag"></param>  
        Task Delete(FeatureFlag featureFlag);
    }
}