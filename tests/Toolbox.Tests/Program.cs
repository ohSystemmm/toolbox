using Toolbox.Autoclicker;
using Toolbox.Core;
using Toolbox.SpotifyManager;
using Toolbox.TodoList;
using Toolbox.YouTubeDownloader;

namespace Toolbox.Tests 
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            WindowsGuard.EnsureWindows();

            RunTest("AppPaths.SanitizeFileName handles invalid Windows chars", TestSanitizeFileName);
            RunTest("AutoclickerService.ParseIntervalMs validates bounds", TestParseIntervalMs);
            RunTest("TodoListService manages items and persistence cleanly", TestTodoListService);
            RunTest("SpotifyService extracts playlist IDs and normalizes redirect URIs", TestSpotifyServiceHelpers);
            RunTest("SpotifyConfig saves and loads JSON round-trip", TestSpotifyConfigRoundTrip);
            RunTest("YouTubeDownloadService parses valid and invalid video URLs", TestYouTubeVideoIdParsing);

            Console.WriteLine();
            Console.WriteLine($"Results: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void TestSanitizeFileName()
        {
            AssertEqual("My_ Video_ Test", AppPaths.SanitizeFileName("My: Video? Test..."), "Invalid chars and trailing dots");
            AssertEqual("untitled", AppPaths.SanitizeFileName("   "), "Whitespace fallback");
            AssertEqual("a_b_c_d_e", AppPaths.SanitizeFileName("a/b\\c*d|e"), "Path separators");
        }

        private static void TestParseIntervalMs()
        {
            AssertEqual(250, AutoclickerService.ParseIntervalMs("250"), "Valid positive interval");
            AssertEqual(100, AutoclickerService.ParseIntervalMs("0"), "Zero falls back to default");
            AssertEqual(100, AutoclickerService.ParseIntervalMs("-50"), "Negative falls back to default");
            AssertEqual(100, AutoclickerService.ParseIntervalMs("abc"), "Non-numeric falls back to default");
            AssertEqual(100, AutoclickerService.ParseIntervalMs(null), "Null falls back to default");
        }

        private static void TestTodoListService()
        {
            TodoListService service = new();
            AssertEqual("No tasks found.", service.Display(), "Empty display");

            service.Add("Buy milk");
            service.Add("Write tests");
            AssertEqual(2, service.Items.Count, "Count after two adds");

            string tempFile = Path.Combine(Path.GetTempPath(), $"toolbox-todo-{Guid.NewGuid():N}.txt");
            try
            {
                service.SaveToFile(tempFile);
                File.AppendAllText(tempFile, Environment.NewLine + "   " + Environment.NewLine);

                TodoListService reloaded = new();
                reloaded.LoadFromFile(tempFile);
                AssertEqual(2, reloaded.Items.Count, "Blank lines ignored on load");
                AssertEqual("Buy milk", reloaded.Items[0], "First item restored");

                reloaded.DeleteAt(0);
                AssertEqual(1, reloaded.Items.Count, "Count after delete");
                AssertEqual("Write tests", reloaded.Items[0], "Remaining item");

                reloaded.Clear();
                AssertEqual(0, reloaded.Items.Count, "Count after clear");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }

            AssertThrows<ArgumentException>(() => service.Add("  "), "Empty task throws");
            AssertThrows<ArgumentOutOfRangeException>(() => service.DeleteAt(99), "Out of range delete throws");
        }

        private static void TestSpotifyServiceHelpers()
        {
            AssertEqual(
                "2OVfi2tB0gt2wFkKWopikx",
                SpotifyService.ExtractPlaylistId("https://open.spotify.com/playlist/2OVfi2tB0gt2wFkKWopikx?si=7ab9749b98574e15"),
                "Extract from URL");
            AssertEqual(
                "2OVfi2tB0gt2wFkKWopikx",
                SpotifyService.ExtractPlaylistId("spotify:playlist:2OVfi2tB0gt2wFkKWopikx"),
                "Extract from URI");
            AssertEqual(
                "2OVfi2tB0gt2wFkKWopikx",
                SpotifyService.ExtractPlaylistId("2OVfi2tB0gt2wFkKWopikx"),
                "Raw ID passthrough");
            AssertThrows<ArgumentException>(() => SpotifyService.ExtractPlaylistId(""), "Empty playlist throws");

            AssertEqual("http://127.0.0.1:8888/callback", SpotifyService.NormalizeRedirectUri(""), "Default redirect URI");
            AssertEqual("http://127.0.0.1:8881/callback", SpotifyService.NormalizeRedirectUri("8881"), "Port-only redirect URI");
            AssertEqual("http://localhost:9000/cb", SpotifyService.NormalizeRedirectUri("http://localhost:9000/cb"), "Full redirect URI");
        }

        private static void TestSpotifyConfigRoundTrip()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), $"toolbox-spotify-{Guid.NewGuid():N}.json");
            try
            {
                SpotifyConfig original = new()
                {
                    Username = "tester",
                    ClientId = "cid-123",
                    ClientSecret = "sec-456",
                    RedirectUri = "http://127.0.0.1:8888/callback"
                };
                original.Save(tempFile);

                SpotifyConfig? loaded = SpotifyConfig.Load(tempFile);
                if (loaded is null)
                {
                    throw new InvalidOperationException("Loaded config was null.");
                }

                AssertEqual(original.Username, loaded.Username, "Username round-trip");
                AssertEqual(original.ClientId, loaded.ClientId, "ClientId round-trip");
                AssertEqual(original.ClientSecret, loaded.ClientSecret, "ClientSecret round-trip");
                AssertEqual(original.RedirectUri, loaded.RedirectUri, "RedirectUri round-trip");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void TestYouTubeVideoIdParsing()
        {
            if (!YouTubeDownloadService.TryParseVideoId("https://www.youtube.com/watch?v=dQw4w9WgXcQ", out var id1) || id1.Value != "dQw4w9WgXcQ")
            {
                throw new InvalidOperationException("Failed to parse standard YouTube watch URL.");
            }

            if (!YouTubeDownloadService.TryParseVideoId("https://youtu.be/dQw4w9WgXcQ", out var id2) || id2.Value != "dQw4w9WgXcQ")
            {
                throw new InvalidOperationException("Failed to parse short youtu.be URL.");
            }

            if (YouTubeDownloadService.TryParseVideoId("not-a-valid-url", out _))
            {
                throw new InvalidOperationException("Invalid YouTube URL unexpectedly parsed.");
            }
        }

        private static void RunTest(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string label)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException($"{label}: expected '{expected}', got '{actual}'.");
            }
        }

        private static void AssertThrows<TException>(Action action, string label) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }

            throw new InvalidOperationException($"{label}: expected {typeof(TException).Name} was not thrown.");
        }
    }
}