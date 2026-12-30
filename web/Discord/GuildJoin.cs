using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Aisaka.Web.Discord;

public static class GuildJoin
{
    private static readonly HttpClient http = new();

    public static async Task TryAddToGuild(string accessToken, long discordId)
    {
        if (string.IsNullOrEmpty(DiscordConfiguration.GuildId) || string.IsNullOrEmpty(DiscordConfiguration.Token))
            return;

        try
        {
            var body = JsonSerializer.Serialize(new { access_token = accessToken });
            using var request = new HttpRequestMessage(
                HttpMethod.Put,
                $"https://discord.com/api/v10/guilds/{DiscordConfiguration.GuildId}/members/{discordId}")
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bot", DiscordConfiguration.Token);

            var response = await http.SendAsync(request);

            if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NoContent)
            {
                var error = await response.Content.ReadAsStringAsync();
                Logging.Writer.Info(Logging.LogGroup.Discord, "GuildJoin failed for {0}: {1} {2}", discordId, (int)response.StatusCode, error);
            }
        }
        catch (Exception ex)
        {
            Logging.Writer.Info(Logging.LogGroup.Discord, "GuildJoin exception for {0}: {1}", discordId, ex.Message);
        }
    }
}
