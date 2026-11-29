namespace LisMoi;

sealed class HotKeyWindow : NativeWindow, IDisposable
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModWin = 0x0008;
    const uint ModNoRepeat = 0x4000;
    const int WmHotKey = 0x0312;
    const int Id = 1;

    public HotKeyWindow(uint modifiers, Keys key)
    {
        CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
        Registered = Native.RegisterHotKey(Handle, Id, modifiers | ModNoRepeat, (uint)key);
    }

    public event Action? Pressed;

    public bool Registered { get; }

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

        if (Registered)
            Native.UnregisterHotKey(Handle, Id);

        DestroyHandle();
    }
}
