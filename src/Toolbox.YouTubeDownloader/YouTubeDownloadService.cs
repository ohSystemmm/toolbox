using System.Diagnostics;
using Toolbox.Core;
using YoutubeExplode;
using YoutubeExplode.Videos;
using YoutubeExplode.Videos.Streams;

namespace Toolbox.YouTubeDownloader
{
    public sealed class YouTubeDownloadService
    {
        private readonly YoutubeClient _youtube = new();

        public static bool TryParseVideoId(string? urlOrId, out VideoId videoId)
        {
            VideoId? parsed = VideoId.TryParse(urlOrId ?? string.Empty);
            if (parsed.HasValue)
            {
                videoId = parsed.Value;
                return true;
            }

            videoId = default;
            return false;
        }

        public async Task<Video> GetVideoMetadataAsync(VideoId videoId, CancellationToken cancellationToken = default)
            => await _youtube.Videos.GetAsync(videoId, cancellationToken);

        public async Task<string> DownloadVideoAsync(Video video, string outputDir, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(outputDir);
            StreamManifest manifest = await _youtube.Videos.Streams.GetManifestAsync(video.Id, cancellationToken);

            IVideoStreamInfo streamInfo = manifest.GetMuxedStreams()
                .Where(s => s.Container == Container.Mp4)
                .OrderByDescending(s => s.VideoQuality.MaxHeight)
                .FirstOrDefault()
                ?? manifest.GetMuxedStreams().GetWithHighestVideoQuality();

            string safeTitle = AppPaths.SanitizeFileName(video.Title);
            string outputPath = Path.Combine(outputDir, $"{safeTitle}.{streamInfo.Container.Name}");

            await _youtube.Videos.Streams.DownloadAsync(streamInfo, outputPath, progress, cancellationToken);
            return outputPath;
        }

        public async Task<(string OutputPath, bool ConvertedToMp3)> DownloadAudioAsync(Video video, string outputDir, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(outputDir);
            StreamManifest manifest = await _youtube.Videos.Streams.GetManifestAsync(video.Id, cancellationToken);
            IStreamInfo audioStream = manifest.GetAudioOnlyStreams().GetWithHighestBitrate();

            string safeTitle = AppPaths.SanitizeFileName(video.Title);
            string rawPath = Path.Combine(outputDir, $"{safeTitle}.{audioStream.Container.Name}");

            await _youtube.Videos.Streams.DownloadAsync(audioStream, rawPath, progress, cancellationToken);

            string? ffmpegPath = FindFfmpegOnWindows();
            if (ffmpegPath is null)
            {
                return (rawPath, false);
            }

            string mp3Path = Path.Combine(outputDir, $"{safeTitle}.mp3");
            bool converted = await ConvertToMp3Async(ffmpegPath, rawPath, mp3Path, cancellationToken);
            if (converted)
            {
                try
                {
                    File.Delete(rawPath);
                }
                catch
                {
                    // Keep original if cleanup fails.
                }
                return (mp3Path, true);
            }

            return (rawPath, false);
        }

        private static string? FindFfmpegOnWindows()
        {
            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrWhiteSpace(pathEnv))
            {
                return null;
            }

            foreach (string dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static async Task<bool> ConvertToMp3Async(string ffmpegPath, string inputPath, string outputPath, CancellationToken cancellationToken)
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = ffmpegPath,
                ArgumentList = { "-y", "-i", inputPath, "-vn", "-acodec", "libmp3lame", "-q:a", "2", outputPath },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using Process? process = Process.Start(startInfo);
            if (process is null)
            {
                return false;
            }

            Task<string> stdOutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> stdErrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            await Task.WhenAll(stdOutTask, stdErrTask);

            return process.ExitCode == 0 && File.Exists(outputPath);
        }
    }
}