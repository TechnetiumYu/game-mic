using System.Runtime.InteropServices;

namespace Audio2Mic.UI;

internal sealed class HotKeyWindow : NativeWindow, IDisposable
{
    private const int WmHotKey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private readonly Dictionary<int, Keys> registrations = new();

    internal HotKeyWindow()
    {
        CreateHandle(new CreateParams { Caption = "Audio2MicHotKeys" });
    }

    internal event Action<Keys>? Pressed;

    internal bool Register(int id, Keys key)
    {
        if (!RegisterHotKey(Handle, id, ModNoRepeat, (uint)key))
            return false;
        registrations[id] = key;
        return true;
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WmHotKey && registrations.TryGetValue(message.WParam.ToInt32(), out var key))
            Pressed?.Invoke(key);
        base.WndProc(ref message);
    }

    public void Dispose()
    {
        foreach (var id in registrations.Keys)
            UnregisterHotKey(Handle, id);
        registrations.Clear();
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);
}
