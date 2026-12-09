using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Toolbox.Core;

namespace Toolbox.SpotifyManager
{
    public enum SpotifyAction
    {
        DownloadAlbumCovers = 1,
        PlaySong = 2,
        ExportPlaylistToText = 3
    }

    public sealed class SpotifyService : IDisposable
    {
        private readonly HttpClient _httpClient = new();

        public static string ExtractPlaylistId(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                throw new ArgumentException("Playlist URL or ID cannot be empty.", nameof(input));
            }

            string trimmed = input.Trim();

            if (trimmed.StartsWith("spotify:playlist:", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed["spotify:playlist:".Length..].Trim();
            }

            if (Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
            {
                string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                int playlistIdx = Array.FindIndex(segments, s => s.Equals("playlist", StringComparison.OrdinalIgnoreCase));
                if (playlistIdx >= 0 && playlistIdx + 1 < segments.Length)
                {
                    return segments[playlistIdx + 1];
                }
            }

            return trimmed;
        }

        public static string NormalizeRedirectUri(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return "http://127.0.0.1:8888/callback";
            }

            string trimmed = input.Trim();
            if (int.TryParse(trimmed, out int port) && port is >= 1 and <= 65535)
            {
                return $"http://127.0.0.1:{port}/callback";
            }

            return trimmed;
        }

        public static string GetRequiredScope(SpotifyAction action) => action switch
        {
            SpotifyAction.DownloadAlbumCovers => "playlist-read-private",
            SpotifyAction.ExportPlaylistToText => "playlist-read-private",
            SpotifyAction.PlaySong => "user-modify-playback-state user-read-playback-state",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        public async Task<string> AuthenticateAsync(SpotifyConfig config, string scope, CancellationToken cancellationToken = default)
        {
            string redirectUri = NormalizeRedirectUri(config.RedirectUri);
            string listenerPrefix = redirectUri.EndsWith('/') ? redirectUri : redirectUri + "/";
            string state = Guid.NewGuid().ToString("N");

            using HttpListener listener = new();
            listener.Prefixes.Add(listenerPrefix);
            listener.Start();

            string authUrl =
                "https://accounts.spotify.com/authorize" +
                $"?response_type=code" +
                $"&client_id={Uri.EscapeDataString(config.ClientId)}" +
                $"&scope={Uri.EscapeDataString(scope)}" +
                $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                $"&state={Uri.EscapeDataString(state)}";

            ConsoleUi.WriteInfo("Opening your browser for Spotify authorization...");
            Process.Start(new ProcessStartInfo
            {
                FileName = authUrl,
                UseShellExecute = true
            });

            HttpListenerContext context = await listener.GetContextAsync().WaitAsync(cancellationToken);
            string? code = context.Request.QueryString["code"];
            string? returnedState = context.Request.QueryString["state"];
            string? error = context.Request.QueryString["error"];

            byte[] responseBytes = Encoding.UTF8.GetBytes(
                "<html><body style='font-family:sans-serif'><h2>Toolbox Spotify Manager</h2><p>Authorization received. You can close this tab and return to the console.</p></body></html>");
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = responseBytes.Length;
            await context.Response.OutputStream.WriteAsync(responseBytes, cancellationToken);
            context.Response.Close();
            listener.Stop();

            if (!string.IsNullOrWhiteSpace(error))
            {
                throw new InvalidOperationException($"Spotify authorization failed: {error}");
            }

            if (returnedState != state || string.IsNullOrWhiteSpace(code))
            {
                throw new InvalidOperationException("Spotify authorization state mismatch or missing code.");
            }

            return await ExchangeCodeForTokenAsync(config, code, redirectUri, cancellationToken);
        }

        public async Task<int> DownloadAlbumCoversAsync(string accessToken, string playlistInput, string outputDir, CancellationToken cancellationToken = default)
        {
            string playlistId = ExtractPlaylistId(playlistInput);
            Directory.CreateDirectory(outputDir);

            List<JsonElement> tracks = await GetAllPlaylistTracksAsync(accessToken, playlistId, cancellationToken);
            HashSet<string> downloadedAlbums = new(StringComparer.OrdinalIgnoreCase);
            int count = 0;

            foreach (JsonElement item in tracks)
            {
                if (!item.TryGetProperty("track", out JsonElement track) || track.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (!track.TryGetProperty("album", out JsonElement album) || album.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string albumId = album.TryGetProperty("id", out JsonElement idEl) ? idEl.GetString() ?? "" : "";
                if (!string.IsNullOrEmpty(albumId) && !downloadedAlbums.Add(albumId))
                {
                    continue;
                }

                if (!album.TryGetProperty("images", out JsonElement images) || images.GetArrayLength() == 0)
                {
                    continue;
                }

                string? imageUrl = images[0].GetProperty("url").GetString();
                if (string.IsNullOrWhiteSpace(imageUrl))
                {
                    continue;
                }

                string albumName = album.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() ?? "Unknown" : "Unknown";
                string artistName = "Unknown";
                if (album.TryGetProperty("artists", out JsonElement artists) && artists.GetArrayLength() > 0)
                {
                    artistName = artists[0].GetProperty("name").GetString() ?? "Unknown";
                }

                string fileName = AppPaths.SanitizeFileName($"{albumName}_{artistName}") + ".jpg";
                string filePath = Path.Combine(outputDir, fileName);

                byte[] imageBytes = await _httpClient.GetByteArrayAsync(imageUrl, cancellationToken);
                await File.WriteAllBytesAsync(filePath, imageBytes, cancellationToken);
                count++;
            }

            return count;
        }

        public async Task<int> ExportPlaylistToTextAsync(string accessToken, string playlistInput, string outputFilePath, CancellationToken cancellationToken = default)
        {
            string playlistId = ExtractPlaylistId(playlistInput);
            string? dir = Path.GetDirectoryName(outputFilePath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            List<JsonElement> tracks = await GetAllPlaylistTracksAsync(accessToken, playlistId, cancellationToken);
            List<string> lines = [];

            foreach (JsonElement item in tracks)
            {
                if (!item.TryGetProperty("track", out JsonElement track) || track.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string songName = track.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() ?? "Unknown" : "Unknown";
                string artistName = "Unknown";
                if (track.TryGetProperty("artists", out JsonElement artists) && artists.GetArrayLength() > 0)
                {
                    artistName = artists[0].GetProperty("name").GetString() ?? "Unknown";
                }

                lines.Add($"{songName} - {artistName}");
            }

            await File.WriteAllLinesAsync(outputFilePath, lines, Encoding.UTF8, cancellationToken);
            return lines.Count;
        }

        public async Task<string> PlaySongAsync(string accessToken, string query, CancellationToken cancellationToken = default)
        {
            using HttpRequestMessage searchReq = new(
                HttpMethod.Get,
                $"https://api.spotify.com/v1/search?q={Uri.EscapeDataString(query)}&type=track&limit=1");
            searchReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using HttpResponseMessage searchResp = await _httpClient.SendAsync(searchReq, cancellationToken);
            string searchJson = await searchResp.Content.ReadAsStringAsync(cancellationToken);
            if (!searchResp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Spotify search failed ({(int)searchResp.StatusCode}): {searchJson}");
            }

            using JsonDocument searchDoc = JsonDocument.Parse(searchJson);
            JsonElement items = searchDoc.RootElement.GetProperty("tracks").GetProperty("items");
            if (items.GetArrayLength() == 0)
            {
                throw new InvalidOperationException($"No track found matching '{query}'.");
            }

            JsonElement track = items[0];
            string trackUri = track.GetProperty("uri").GetString() ?? throw new InvalidOperationException("Track URI missing.");
            string trackName = track.GetProperty("name").GetString() ?? query;
            string artistName = track.GetProperty("artists")[0].GetProperty("name").GetString() ?? "Unknown";

            using HttpRequestMessage playReq = new(HttpMethod.Put, "https://api.spotify.com/v1/me/player/play");
            playReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            playReq.Content = new StringContent(
                JsonSerializer.Serialize(new { uris = new[] { trackUri } }),
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage playResp = await _httpClient.SendAsync(playReq, cancellationToken);
            if (!playResp.IsSuccessStatusCode)
            {
                string body = await playResp.Content.ReadAsStringAsync(cancellationToken);
                if (playResp.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new InvalidOperationException("No active Spotify device found. Open Spotify on your Windows PC first.");
                }
                if (playResp.StatusCode == HttpStatusCode.Forbidden)
                {
                    throw new InvalidOperationException("Playback requires a Spotify Premium account.");
                }
                throw new InvalidOperationException($"Spotify playback failed ({(int)playResp.StatusCode}): {body}");
            }

            return $"{trackName} - {artistName}";
        }

        private async Task<string> ExchangeCodeForTokenAsync(SpotifyConfig config, string code, string redirectUri, CancellationToken cancellationToken)
        {
            using HttpRequestMessage request = new(HttpMethod.Post, "https://accounts.spotify.com/api/token");
            string basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{config.ClientId}:{config.ClientSecret}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicAuth);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = redirectUri
            });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Token exchange failed ({(int)response.StatusCode}): {body}");
            }

            using JsonDocument doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("access_token").GetString()
                ?? throw new InvalidOperationException("Access token missing in Spotify response.");
        }

        private async Task<List<JsonElement>> GetAllPlaylistTracksAsync(string accessToken, string playlistId, CancellationToken cancellationToken)
        {
            List<JsonElement> allTracks = [];
            string? nextUrl = $"https://api.spotify.com/v1/playlists/{Uri.EscapeDataString(playlistId)}/tracks?limit=100";

            while (!string.IsNullOrWhiteSpace(nextUrl))
            {
                using HttpRequestMessage request = new(HttpMethod.Get, nextUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
                string json = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"Failed to read playlist ({(int)response.StatusCode}): {json}");
                }

                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("items", out JsonElement items))
                {
                    foreach (JsonElement item in items.EnumerateArray())
                    {
                        allTracks.Add(item.Clone());
                    }
                }

                nextUrl = doc.RootElement.TryGetProperty("next", out JsonElement nextEl) && nextEl.ValueKind == JsonValueKind.String
                    ? nextEl.GetString()
                    : null;
            }

            return allTracks;
        }

        public void Dispose() => _httpClient.Dispose();
    }
}