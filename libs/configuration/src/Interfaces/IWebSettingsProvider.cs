namespace Aisaka.ConfigurationV2
{
    public interface IWebSettingsProvider
    {
        /// <summary>
        /// Fetches a website setting.
        /// </summary>
        /// <param name="group">The group to which the setting belongs.</param>
        /// <param name="name">The name of the setting.</param>
        /// <param name="defaultValue">The default value of the setting.</param>
        /// <returns>The value of the setting.</returns>
        Task<string?> GetSettingAsync(string group, string name, string defaultValue = "does_not_exist");

        /// <summary>
        /// Sets a website setting.
        /// </summary>
        /// <param name="group">The group to which the setting belongs.</param>
        /// <param name="name">The name of the setting.</param>
        /// <param name="value">The value of the setting.</param>
        /// <returns>True if the setting was updated, false otherwise.</returns>
        Task<bool> UpdateSettingAsync(string group, string name, string value);

        /// <summary>
        /// Deletes a website setting.
        /// </summary>
        /// <param name="group">The group to which the setting belongs.</param>
        /// <param name="name">The name of the setting.</param>
        /// <returns>True if the setting was deleted, false otherwise.</returns>
        Task<bool> DeleteSettingAsync(string group, string name);

        /// <summary>
        /// Fetches all website settings in a group.
        /// </summary>
        /// <param name="group">The group to which the settings belong.</param>
        /// <returns>
        /// A dictionary of all website settings in the specified group.
        /// </returns>
        Task<Dictionary<string, string>> GetAllSettingsInGroupAsync(string group);

        /// <summary>
        /// Fetches all groups of website settings.
        /// </summary>
        /// <returns>A list of all groups of website settings.</returns>
        Task<List<string>> GetAllGroupsAsync();

        /// <summary>
        /// Checks if a website setting exists.
        /// </summary>
        /// <param name="group">The group to which the setting belongs.</param>
        /// <param name="name">The name of the setting.</param>
        /// <returns>True if the setting exists, false otherwise.</returns>
        Task<bool> SettingExistsAsync(string group, string name);

        /// <summary>
        /// Deletes all website settings.
        /// </summary>
        /// <returns>True if the settings were deleted, false otherwise.</returns>
        Task<bool> DeleteAllSettingsAsync();
    }
}