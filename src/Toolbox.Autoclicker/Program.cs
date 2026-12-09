using Toolbox.Core;

namespace Toolbox.Autoclicker 
{
    public static class AutoclickerApp
    {
        private const string Banner = """
            __        ___           _                             _         _             _ _      _
            \ \      / (_)_ __   __| | _____      _____          / \  _   _| |_ ___   ___| (_) ___| | _____ _ __
            \ \ /\ / /| | '_ \ / _` |/ _ \ \ /\ / / __|        / _ \| | | | __/ _ \ / __| | |/ __| |/ / _ \ '__|
            \ V  V / | | | | | (_| | (_) \ V  V /\__ \       / ___ \ |_| | || (_) | (__| | | (__|   <  __/ |
                \_/\_/  |_|_| |_|\__,_|\___/ \_/\_/ |___/      /_/   \_\__,_|\__\___/ \___|_|_|\___|_|\_\___|_|
            """;

        public static void Run()
        {
            WindowsGuard.EnsureWindows();
            ConsoleUi.WriteBanner(Banner, "Windows Autoclicker - by ohSystemmm", ConsoleColor.Cyan);

            Console.Write("Input the interval in ms (default 100): ");
            string? rawInterval = Console.ReadLine();
            int intervalMs = AutoclickerService.ParseIntervalMs(rawInterval, 100);

            if (!int.TryParse(rawInterval, out int parsed) || parsed < 1)
            {
                ConsoleUi.WriteWarning($"Using default interval of {intervalMs} ms.");
            }
            else
            {
                ConsoleUi.WriteInfo($"Interval set to {intervalMs} ms.");
            }

            Console.WriteLine();
            ConsoleUi.WriteInfo("Press F6 to start/stop clicking. Press ESC to exit to menu.");

            AutoclickerService service = new();
            service.RunLoop(intervalMs, isClicking =>
            {
                if (isClicking)
                {
                    ConsoleUi.WriteSuccess("Clicking started.");
                }
                else
                {
                    ConsoleUi.WriteWarning("Clicking stopped.");
                }
            });

            ConsoleUi.WriteInfo("Autoclicker stopped.");
        }
    }

    internal static class Program
    {
        public static void Main()
        {
            AutoclickerApp.Run();
        }
    }
}