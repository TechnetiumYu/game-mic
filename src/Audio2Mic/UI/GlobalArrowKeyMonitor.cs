using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Audio2Mic.UI;

/// <summary>
/// Observes the four arrow keys through a low-level keyboard hook. Key events
/// are always passed to the next hook so the foreground game still receives them.
/// </summary>
internal sealed class GlobalArrowKeyMonitor : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;

    private readonly LogService log;
    private readonly bool[] keyDown = new bool[256];
    private LowLevelKeyboardProc? callback;
    private IntPtr hook;

    internal GlobalArrowKeyMonitor(LogService log) => this.log = log;

    internal bool IsRunning => hook != IntPtr.Zero;
    internal event Action<Keys>? Pressed;

    internal bool Start(out string message)
    {
        Stop();
        callback = HookCallback;
        hook = SetWindowsHookEx(WhKeyboardLl, callback, GetModuleHandle(null), 0);
        if (hook == IntPtr.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            callback = null;
            message = new Win32Exception(error).Message;
            log.Write($"KEYBOARD HOOK ERROR {error}: {message}");
            return false;
        }

        message = "方向键全局监听已开启。";
        log.Write("KEYBOARD HOOK READY: UP LEFT RIGHT DOWN");
        return true;
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var virtualKey = Marshal.ReadInt32(lParam);
            if (IsArrowKey(virtualKey))
            {
                var message = wParam.ToInt32();
                var isDown = message is WmKeyDown or WmSysKeyDown;
                var isUp = message is WmKeyUp or WmSysKeyUp;

                if (isUp)
                {
                    keyDown[virtualKey] = false;
                }
                else if (isDown && !keyDown[virtualKey])
                {
                    keyDown[virtualKey] = true;
                    try { Pressed?.Invoke((Keys)virtualKey); }
                    catch (Exception exception) { log.Write("KEYBOARD HOOK CALLBACK ERROR " + exception); }
                }
            }
        }

        return CallNextHookEx(hook, code, wParam, lParam);
    }

    private static bool IsArrowKey(int key) =>
        key is (int)Keys.Up or (int)Keys.Left or (int)Keys.Right or (int)Keys.Down;

    internal void Stop()
    {
        var activeHook = hook;
        hook = IntPtr.Zero;
        if (activeHook != IntPtr.Zero)
            UnhookWindowsHookEx(activeHook);
        Array.Clear(keyDown);
        callback = null;
    }

    public void Dispose() => Stop();

    private delegate IntPtr LowLevelKeyboardProc(int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int hookId, LowLevelKeyboardProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}
