using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DJARVIS;

public class SpotifyClient
{
    private readonly string clientId;
    private readonly string clientSecret;
    private readonly string refreshToken;
    private string accessToken;
    private readonly HttpClient http = new HttpClient();

    public SpotifyClient(string clientId, string clientSecret, string refreshToken)
    {
        this.clientId = clientId;
        this.clientSecret = clientSecret;
        this.refreshToken = refreshToken;
    }

    // Обновляем токен
    private async Task RefreshAccessTokenAsync()
    {
        var authHeader = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));

        var body = new Dictionary<string, string>
        {
            { "grant_type", "refresh_token" },
            { "refresh_token", refreshToken }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, "https://accounts.spotify.com/api/token");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authHeader);
        request.Content = new FormUrlEncodedContent(body);

        var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);
        accessToken = doc.RootElement.GetProperty("access_token").GetString();
    }

    //  Поиск трека/плейлиста/альбома
    public async Task<string?> SearchAsync(string query, string type = "track")
    {
        if (string.IsNullOrEmpty(accessToken))
            await RefreshAccessTokenAsync();

        var url = $"https://api.spotify.com/v1/search?q={Uri.EscapeDataString(query)}&type={type}&limit=1";

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return null;

        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);

        if (type == "track" && doc.RootElement.TryGetProperty("tracks", out var tracks))
        {
            if (tracks.GetProperty("items").GetArrayLength() > 0)
                return tracks.GetProperty("items")[0].GetProperty("uri").GetString();
        }

        if (type == "playlist" && doc.RootElement.TryGetProperty("playlists", out var playlists))
        {
            if (playlists.GetProperty("items").GetArrayLength() > 0)
                return playlists.GetProperty("items")[0].GetProperty("uri").GetString();
        }

        return null;
    }

    // Запускаем воспроизведение
    public async Task PlayAsync(string uri, string deviceId = null)
    {
        if (string.IsNullOrEmpty(accessToken))
            await RefreshAccessTokenAsync();

        var body = new
        {
            uris = new[] { uri }
        };

        var request = new HttpRequestMessage(HttpMethod.Put, $"https://api.spotify.com/v1/me/player/play{(deviceId != null ? $"?device_id={deviceId}" : "")}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
}
