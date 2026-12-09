using Toolbox.Core;

namespace Toolbox.SpotifyManager 
{
    public static class SpotifyManagerApp
    {
        private const string Banner = """
            ____              _   _  __             __  __
            / ___| _ __   ___ | |_(_)/ _|_   _      |  \/  | __ _ _ __   __ _  __ _  ___ _ __
            \___ \| '_ \ / _ \| __| | |_| | | |_____| |\/| |/ _` | '_ \ / _` |/ _` |/ _ \ '__|
            ___) | |_) | (_) | |_| |  _| |_| |_____| |  | | (_| | | | | (_| | (_| |  __/ |
            |____/| .__/ \___/ \__|_|_|  \__, |     |_|  |_|\__,_|_| |_|\__,_|\__, |\___|_|
                |_|                    |___/                                |___/
            """;

        public static async Task RunAsync()
        {
            WindowsGuard.EnsureWindows();
            ConsoleUi.WriteBanner(Banner, "Spotify Manager - by ohSystemmm", ConsoleColor.Green);

            Console.WriteLine("1. Go to https://developer.spotify.com/dashboard, log in, and create an app.");
            Console.WriteLine("2. Copy your Client ID, Client Secret, and add the Redirect URI in app settings.");
            Console.WriteLine("3. Playback requires an active Spotify Premium session.");
            Console.WriteLine();

            string configPath = Path.Combine(AppPaths.AppDataDirectory, "spotify_client.json");
            SpotifyConfig config = LoadOrPromptConfig(configPath);

            Console.WriteLine();
            Console.WriteLine("Available Actions:");
            Console.WriteLine("1. Download Album Covers    | Playlist -> JPG files   | Basic");
            Console.WriteLine("2. Play Song                | Spotify Connect         | Premium");
            Console.WriteLine("3. Export Playlist to .txt  | Playlist -> Text file   | Basic");
            Console.WriteLine();

            int actionNum = ConsoleUi.PromptIntInRange("Select action", 1, 3);
            SpotifyAction action = (SpotifyAction)actionNum;

            using SpotifyService service = new();
            try
            {
                string scope = SpotifyService.GetRequiredScope(action);
                string token = await service.AuthenticateAsync(config, scope);

                switch (action)
                {
                    case SpotifyAction.DownloadAlbumCovers:
                    {
                        string playlist = ConsoleUi.PromptRequired("Enter Spotify playlist URL or ID");
                        string defaultDir = Path.Combine(AppPaths.DefaultDownloadsDirectory, "album_covers");
                        string outputDir = ConsoleUi.Prompt("Output directory", defaultDir);
                        int downloaded = await service.DownloadAlbumCoversAsync(token, playlist, outputDir);
                        ConsoleUi.WriteSuccess($"Downloaded {downloaded} album cover(s) to '{outputDir}'.");
                        break;
                    }
                    case SpotifyAction.PlaySong:
                    {
                        string song = ConsoleUi.PromptRequired("Enter song name or artist");
                        string played = await service.PlaySongAsync(token, song);
                        ConsoleUi.WriteSuccess($"Now playing: {played}");
                        break;
                    }
                    case SpotifyAction.ExportPlaylistToText:
                    {
                        string playlist = ConsoleUi.PromptRequired("Enter Spotify playlist URL or ID");
                        string defaultFile = Path.Combine(AppPaths.DefaultDownloadsDirectory, "playlist_songs.txt");
                        string outputFile = ConsoleUi.Prompt("Output text file", defaultFile);
                        int exported = await service.ExportPlaylistToTextAsync(token, playlist, outputFile);
                        ConsoleUi.WriteSuccess($"Exported {exported} song(s) to '{outputFile}'.");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                ConsoleUi.WriteError($"Spotify Manager error: {ex.Message}");
            }
        }

        private static SpotifyConfig LoadOrPromptConfig(string configPath)
        {
            SpotifyConfig? existing = SpotifyConfig.Load(configPath);
            if (existing is not null && !string.IsNullOrWhiteSpace(existing.ClientId))
            {
                ConsoleUi.WriteInfo($"Saved configuration found for '{existing.Username}' (Redirect URI: {existing.RedirectUri}).");
                string reuse = ConsoleUi.Prompt("Use saved credentials? (y/n)", "y");
                if (reuse.Equals("y", StringComparison.OrdinalIgnoreCase))
                {
                    return existing;
                }
            }

            string username = ConsoleUi.PromptRequired("Enter your Spotify Username");
            string clientId = ConsoleUi.PromptRequired("Enter your Client ID");
            string clientSecret = ConsoleUi.PromptRequired("Enter your Client Secret");
            string redirectInput = ConsoleUi.Prompt("Enter your Redirect URI or port", "http://127.0.0.1:8888/callback");

            SpotifyConfig config = new()
            {
                Username = username,
                ClientId = clientId,
                ClientSecret = clientSecret,
                RedirectUri = SpotifyService.NormalizeRedirectUri(redirectInput)
            };

            config.Save(configPath);
            ConsoleUi.WriteSuccess($"Saved Spotify configuration to '{configPath}'.");
            return config;
        }
    }

    internal static class Program
    {
        public static async Task Main()
        {
            await SpotifyManagerApp.RunAsync();
        }
    }
}