using System.Runtime.InteropServices;

namespace Toolbox.Autoclicker 
{
    public sealed class AutoclickerService
    {
        private const int VkF6 = 0x75;
        private const int VkEscape = 0x1B;
        private const uint InputMouse = 0;
        private const uint MouseEventFLeftDown = 0x0002;
        private const uint MouseEventFLeftUp = 0x0004;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public nint dwExtraInfo;
        }

        public static int ParseIntervalMs(string? input, int defaultIntervalMs = 100)
        {
            if (int.TryParse(input, out int parsed) && parsed >= 1)
            {
                return parsed;
            }

            return defaultIntervalMs;
        }

        public static void SendLeftClick()
        {
            INPUT[] inputs =
            [
                new INPUT
                {
                    type = InputMouse,
                    mi = new MOUSEINPUT { dwFlags = MouseEventFLeftDown }
                },
                new INPUT
                {
                    type = InputMouse,
                    mi = new MOUSEINPUT { dwFlags = MouseEventFLeftUp }
                }
            ];

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }

        public void RunLoop(int intervalMs, Action<bool> onToggleChanged, CancellationToken externalToken = default)
        {
            if (intervalMs < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(intervalMs), "Interval must be at least 1 ms.");
            }

            using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
            bool isClicking = false;
            bool wasF6Down = false;

            Thread listenerThread = new(() =>
            {
                while (!cts.IsCancellationRequested)
                {
                    bool isF6Down = IsKeyDown(VkF6);
                    if (isF6Down && !wasF6Down)
                    {
                        isClicking = !isClicking;
                        onToggleChanged(isClicking);
                    }
                    wasF6Down = isF6Down;

                    if (IsKeyDown(VkEscape))
                    {
                        cts.Cancel();
                        break;
                    }

                    Thread.Sleep(40);
                }
            })
            {
                IsBackground = true,
                Name = "AutoclickerKeyListener"
            };

            listenerThread.Start();

            while (!cts.IsCancellationRequested)
            {
                if (isClicking)
                {
                    SendLeftClick();
                    Thread.Sleep(intervalMs);
                }
                else
                {
                    Thread.Sleep(25);
                }
            }

            listenerThread.Join(200);
        }

        private static bool IsKeyDown(int virtualKey) => (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
    }
}