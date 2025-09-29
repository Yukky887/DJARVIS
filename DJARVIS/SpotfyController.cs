using Microsoft.AspNetCore.CookiePolicy;
using System.Configuration;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace DJARVIS;

public class SpotfyController
{
    

    private readonly HttpClient client = new HttpClient();
    private string accessToken;
    private string deviceId;
    
    private readonly SpotifyClient _spotifyClient;

    public SpotfyController(SpotifyClient spotifyClient)
    {
        _spotifyClient = spotifyClient;
    }
    
    /*
    private readonly string clientId;
    private readonly string clientSecret;
    private readonly string refreshToken;
    private readonly string playlistUri;
    private readonly string computerName;
    private readonly string spotifyPath;

    private readonly HttpClient client = new HttpClient();

    public SpotfyController(IConfiguration configuration)
    { 
        clientId = configuration["clientId"];
        clientSecret =  configuration["clientSecret"];
        refreshToken = configuration["refreshToken"];
        playlistUri = configuration["playlistUri"];
        computerName = configuration["computerName"];
        spotifyPath = configuration["spotifyPath"];
    }*/
     private async Task<string> GetAccessToken()
    {
        var authHeader = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{clientId}:{clientSecret}"));
        var request = new HttpRequestMessage(HttpMethod.Post, "https://accounts.spotify.com/api/token");
        request.Headers.Add("Authorization", $"Basic {authHeader}");
        request.Content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string,string>("grant_type", "refresh_token"),
            new KeyValuePair<string,string>("refresh_token", refreshToken)
        });

        var response = await client.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("access_token").GetString();
    }

    private async Task EnsureReady()
    {
        if (accessToken == null) 
            accessToken = await GetAccessToken();

        if (Process.GetProcessesByName("Spotify").Length == 0)
        {
            if (System.IO.File.Exists(spotifyPath))
            {
                Process.Start(spotifyPath);
                await Task.Delay(5000);
            }
        }

        if (deviceId == null)
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                var req = new HttpRequestMessage(HttpMethod.Get, "https://api.spotify.com/v1/me/player/devices");
                req.Headers.Add("Authorization", $"Bearer {accessToken}");
                var resp = await client.SendAsync(req);
                var json = await resp.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(json);
                foreach (var dev in doc.RootElement.GetProperty("devices").EnumerateArray())
                {
                    if (dev.GetProperty("name").GetString() == computerName)
                    {
                        deviceId = dev.GetProperty("id").GetString();
                        return;
                    }
                }
                await Task.Delay(2000);
            }
        }
    }

    public async Task PlayPlaylist()
    {
        await EnsureReady();

        var play = new StringContent($"{{\"context_uri\":\"{playlistUri}\"}}", Encoding.UTF8, "application/json");
        var req = new HttpRequestMessage(HttpMethod.Put, $"https://api.spotify.com/v1/me/player/play?device_id={deviceId}") { Content = play };
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        await client.SendAsync(req);
    }

    public async Task Pause()
    {
        await EnsureReady();
        var req = new HttpRequestMessage(HttpMethod.Put, "https://api.spotify.com/v1/me/player/pause");
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        await client.SendAsync(req);
    }

    public async Task Resume()
    {
        await EnsureReady();
        var req = new HttpRequestMessage(HttpMethod.Put, "https://api.spotify.com/v1/me/player/play");
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        await client.SendAsync(req);
    }

    public async Task Next()
    {
        await EnsureReady();
        var req = new HttpRequestMessage(HttpMethod.Post, "https://api.spotify.com/v1/me/player/next");
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        await client.SendAsync(req);
    }

    public async Task Previous()
    {
        await EnsureReady();
        var req = new HttpRequestMessage(HttpMethod.Post, "https://api.spotify.com/v1/me/player/previous");
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        await client.SendAsync(req);
    }

    public async Task SetVolume(int volume)
    {
        await EnsureReady();
        var req = new HttpRequestMessage(HttpMethod.Put, $"https://api.spotify.com/v1/me/player/volume?volume_percent={volume}&device_id={deviceId}");
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        await client.SendAsync(req);
    }

    public async Task<string> GetCurrentTrack()
    {
        await EnsureReady();
        var req = new HttpRequestMessage(HttpMethod.Get, "https://api.spotify.com/v1/me/player/currently-playing");
        req.Headers.Add("Authorization", $"Bearer {accessToken}");
        var resp = await client.SendAsync(req);
        var json = await resp.Content.ReadAsStringAsync();

        if (string.IsNullOrWhiteSpace(json)) return "Ничего не играет";

        using var doc = JsonDocument.Parse(json);
        var item = doc.RootElement.GetProperty("item");
        var name = item.GetProperty("name").GetString();
        var artists = string.Join(", ", item.GetProperty("artists").EnumerateArray().Select(a => a.GetProperty("name").GetString()));

        return $"{name} — {artists}";
    }
    
    public async Task PlayTrack(string trackName)
    {
        var trackUri = await _spotifyClient.SearchAsync(trackName, "track");
        if (trackUri != null)
        {
            await _spotifyClient.PlayAsync(trackUri);
            Console.WriteLine($"🎵 Воспроизводится: {trackName}");
        }
        else
        {
            Console.WriteLine($"❌ Трек '{trackName}' не найден");
        }
    }

    // Метод для воспроизведения плейлиста по названию
    public async Task PlayPlaylistByName(string playlistName)
    {
        var playlistUri = await _spotifyClient.SearchAsync(playlistName, "playlist");
        if (playlistUri != null)
        {
            await _spotifyClient.PlayAsync(playlistUri);
            Console.WriteLine($"🎵 Воспроизводится плейлист: {playlistName}");
        }
        else
        {
            Console.WriteLine($"❌ Плейлист '{playlistName}' не найден");
        }
    }
}