using System.Runtime.Versioning;
using System.Text;

[assembly: SupportedOSPlatform("windows")]

namespace Toolbox.Core
{
    public static class WindowsGuard
    {
        public static void EnsureWindows()
        {
            if (!OperatingSystem.IsWindows())
            {
                Console.Error.WriteLine("Toolbox is supported on Windows only.");
                Environment.Exit(1);
            }

            try
            {
                if (!Console.IsOutputRedirected)
                {
                    Console.OutputEncoding = Encoding.UTF8;
                }
                if (!Console.IsInputRedirected)
                {
                    Console.InputEncoding = Encoding.UTF8;
                }
            }
            catch
            {
                // Ignore encoding failures when console handle is redirected.
            }
        }
    }
}