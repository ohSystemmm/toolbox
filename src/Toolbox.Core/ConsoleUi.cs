namespace Toolbox.Core
{
    public static class ConsoleUi
    {
        public static void ClearSafe()
        {
            try
            {
                if (!Console.IsOutputRedirected)
                {
                    Console.Clear();
                }
            }
            catch
            {
                // Ignore when no interactive console buffer is attached.
            }
        }

        public static void WriteBanner(string asciiArt, string? subtitle = null, ConsoleColor color = ConsoleColor.Cyan)
        {
            ClearSafe();
            WriteColored(asciiArt, color);
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                WriteColored(subtitle, ConsoleColor.DarkGray);
            }
            Console.WriteLine();
        }

        public static void WriteColored(string text, ConsoleColor color)
        {
            ConsoleColor previous = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ForegroundColor = previous;
        }

        public static void WriteInfo(string message) => WriteColored(message, ConsoleColor.Cyan);
        public static void WriteSuccess(string message) => WriteColored(message, ConsoleColor.Green);
        public static void WriteWarning(string message) => WriteColored(message, ConsoleColor.Yellow);
        public static void WriteError(string message) => WriteColored(message, ConsoleColor.Red);

        public static string? CleanInput(string? raw) => raw?.Trim().TrimStart('\uFEFF');

        public static string Prompt(string label, string? defaultValue = null)
        {
            if (string.IsNullOrEmpty(defaultValue))
            {
                Console.Write($"{label}: ");
            }
            else
            {
                Console.Write($"{label} [{defaultValue}]: ");
            }

            string? input = CleanInput(Console.ReadLine());
            if (string.IsNullOrWhiteSpace(input))
            {
                return defaultValue ?? string.Empty;
            }

            return input;
        }

        public static string PromptRequired(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                string? input = CleanInput(Console.ReadLine());
                if (input is null)
                {
                    throw new EndOfStreamException("Input stream closed.");
                }
                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input;
                }

                WriteWarning("Input cannot be empty. Please try again.");
            }
        }

        public static int PromptIntInRange(string label, int min, int max)
        {
            while (true)
            {
                Console.Write($"{label} ({min}-{max}): ");
                string? raw = CleanInput(Console.ReadLine());
                if (raw is null)
                {
                    throw new EndOfStreamException("Input stream closed.");
                }
                if (int.TryParse(raw, out int value) && value >= min && value <= max)
                {
                    return value;
                }

                WriteWarning($"Please enter a valid number between {min} and {max}.");
            }
        }

        public static void WaitForKey(string message = "Press any key to continue...")
        {
            Console.WriteLine();
            Console.Write(message);
            try
            {
                if (!Console.IsInputRedirected)
                {
                    Console.ReadKey(intercept: true);
                }
                else
                {
                    Console.ReadLine();
                }
            }
            catch
            {
                // Ignore in non-interactive hosts.
            }
            Console.WriteLine();
        }
    }
}