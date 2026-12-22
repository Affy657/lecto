namespace Lecto;

sealed class HotKeyWindow : NativeWindow, IDisposable
{
    const uint ModNoRepeat = 0x4000;
    const int WmHotKey = 0x0312;
    const int Id = 1;

    public HotKeyWindow() => CreateHandle(new CreateParams { Parent = new IntPtr(-3) });

    public event Action? Pressed;

    public bool Registered { get; private set; }

    public bool Register(Shortcut shortcut)
    {
        Unregister();
        Registered = Native.RegisterHotKey(Handle, Id, (uint)shortcut.Modifiers | ModNoRepeat, (uint)shortcut.Key);
        return Registered;
    }

    public void Unregister()
    {
        if (Registered)
            Native.UnregisterHotKey(Handle, Id);

        Registered = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotKey && (int)m.WParam == Id)
            Pressed?.Invoke();

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (Handle == IntPtr.Zero)
            return;

        Unregister();
        DestroyHandle();
    }
}
