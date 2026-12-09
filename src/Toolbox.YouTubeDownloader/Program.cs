using Toolbox.Core;
using YoutubeExplode.Videos;

namespace Toolbox.YouTubeDownloader
{
    public static class YouTubeDownloaderApp
    {
        private const string Banner = """
            __   __         _____      _
            \ \ / /__  _   |_   _|   _| |__   ___
            \ V / _ \| | | || || | | | '_ \ / _ \
            | | (_) | |_| || || |_| | |_) |  __/
            |_|\___/ \__,_||_| \__,_|_.__/ \___|
            ____                      _                 _
            |  _ \  _____      ___ __ | | ___   __ _  __| | ___ _ __
            | | | |/ _ \ \ /\ / / '_ \| |/ _ \ / _` |/ _` |/ _ \ '__|
            | |_| | (_) \ V  V /| | | | | (_) | (_| | (_| |  __/ |
            |____/ \___/ \_/\_/ |_| |_|_|\___/ \__,_|\__,_|\___|_|
            """;

        public static async Task RunAsync()
        {
            WindowsGuard.EnsureWindows();
            ConsoleUi.WriteBanner(Banner, "YouTube Downloader - by WeizenMehl", ConsoleColor.Red);

            string outputDir = ConsoleUi.Prompt("Save directory", AppPaths.DefaultDownloadsDirectory);
            string url = ConsoleUi.PromptRequired("YouTube video URL or ID");

            if (!YouTubeDownloadService.TryParseVideoId(url, out VideoId videoId))
            {
                ConsoleUi.WriteError("Invalid YouTube video URL or ID.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Choose an action:");
            Console.WriteLine("1. Download video (.mp4)");
            Console.WriteLine("2. Download audio (.mp3 if ffmpeg is installed, else native audio)");
            Console.WriteLine("3. Download both");
            int choice = ConsoleUi.PromptIntInRange("Your choice", 1, 3);

            YouTubeDownloadService service = new();
            try
            {
                ConsoleUi.WriteInfo("Fetching video metadata...");
                Video video = await service.GetVideoMetadataAsync(videoId);
                ConsoleUi.WriteInfo($"Title: {video.Title} ({video.Author.ChannelTitle})");

                Progress<double> progress = new(p => Console.Write($"\rDownloading: {p:P0}   "));

                if (choice is 1 or 3)
                {
                    string videoFile = await service.DownloadVideoAsync(video, outputDir, progress);
                    Console.WriteLine();
                    ConsoleUi.WriteSuccess($"Video saved: {videoFile}");
                }

                if (choice is 2 or 3)
                {
                    (string audioFile, bool convertedToMp3) = await service.DownloadAudioAsync(video, outputDir, progress);
                    Console.WriteLine();
                    ConsoleUi.WriteSuccess($"Audio saved: {audioFile}");
                    if (!convertedToMp3)
                    {
                        ConsoleUi.WriteWarning("ffmpeg was not found on PATH, so native audio format was saved.");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                ConsoleUi.WriteError($"Download failed: {ex.Message}");
            }
        }
    }

    internal static class Program
    {
        public static async Task Main()
        {
            await YouTubeDownloaderApp.RunAsync();
        }
    }
}