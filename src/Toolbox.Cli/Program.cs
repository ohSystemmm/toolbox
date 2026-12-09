using Toolbox.Autoclicker;
using Toolbox.Core;
using Toolbox.SpotifyManager;
using Toolbox.TodoList;
using Toolbox.YouTubeDownloader;

namespace Toolbox.Cli
{
    internal static class Program
    {
        private const string MainBanner = """
            _____           _ _
            |_   _|__   ___ | | |__   _____  __
            | |/ _ \ / _ \| | '_ \ / _ \ \/ /
            | | (_) | (_) | | |_) | (_) >  <
            |_|\___/ \___/|_|_.__/ \___/_/\_\
            """;

        public static async Task<int> Main(string[] args)
        {
            WindowsGuard.EnsureWindows();

            if (args.Length > 0)
            {
                return await RunDirectToolAsync(args[0]);
            }

            while (true)
            {
                ConsoleUi.WriteBanner(MainBanner, "by ohSystemmm & WeizenMehl  |  Windows Edition", ConsoleColor.Yellow);

                ConsoleUi.WriteInfo("Select a tool:");
                Console.WriteLine("  1. Autoclicker        (Win32 left-click automation, F6 toggle)");
                Console.WriteLine("  2. Spotify Manager    (Album covers, playlist export, playback)");
                Console.WriteLine("  3. To-Do List         (Manage & persist daily tasks)");
                Console.WriteLine("  4. YouTube Downloader (Download MP4 video or audio)");
                Console.WriteLine("  5. Quit");
                Console.WriteLine();

                int choice;
                try
                {
                    choice = ConsoleUi.PromptIntInRange("Your choice", 1, 5);
                }
                catch (EndOfStreamException)
                {
                    return 0;
                }

                if (choice == 5)
                {
                    ConsoleUi.WriteInfo("Goodbye!");
                    return 0;
                }

                try
                {
                    await ExecuteChoiceAsync(choice);
                }
                catch (EndOfStreamException)
                {
                    return 0;
                }

                ConsoleUi.WaitForKey();
            }
        }

        private static async Task<int> RunDirectToolAsync(string toolArg)
        {
            string normalized = toolArg.Trim().TrimStart('-').ToLowerInvariant();
            int? choice = normalized switch
            {
                "1" or "autoclicker" => 1,
                "2" or "spotify" or "spotify-manager" => 2,
                "3" or "todo" or "todolist" => 3,
                "4" or "youtube" or "youtube-downloader" => 4,
                _ => null
            };

            if (choice is null)
            {
                ConsoleUi.WriteError($"Unknown tool '{toolArg}'. Valid options: autoclicker, spotify, todo, youtube.");
                return 1;
            }

            try
            {
                await ExecuteChoiceAsync(choice.Value);
            }
            catch (EndOfStreamException)
            {
                return 0;
            }

            return 0;
        }

        private static async Task ExecuteChoiceAsync(int choice)
        {
            switch (choice)
            {
                case 1:
                    AutoclickerApp.Run();
                    break;
                case 2:
                    await SpotifyManagerApp.RunAsync();
                    break;
                case 3:
                    TodoListApp.Run();
                    break;
                case 4:
                    await YouTubeDownloaderApp.RunAsync();
                    break;
            }
        }
    }
}