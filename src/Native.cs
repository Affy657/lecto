using System.Runtime.InteropServices;

namespace Lecto;

static partial class Native
{
    public const int VkShift = 0x10;
    public const int VkControl = 0x11;
    public const int VkMenu = 0x12;
    public const int VkSpace = 0x20;
    public const int VkLWin = 0x5B;
    public const int VkRWin = 0x5C;
    const ushort VkC = 0x43;
    const uint InputKeyboard = 1;
    const uint KeyEventKeyUp = 0x0002;

    [LibraryImport("user32.dll")]
    public static partial uint GetClipboardSequenceNumber();

    [LibraryImport("user32.dll")]
    private static partial short GetAsyncKeyState(int vKey);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool RegisterHotKey(nint hWnd, int id, uint modifiers, uint vk);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnregisterHotKey(nint hWnd, int id);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint SendInput(uint count, [In] Input[] inputs, int size);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(nint icon);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(int processId);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);

    /// <summary>Laisse l'instance déjà lancée passer sa fenêtre au premier plan.</summary>
    public static void AllowAnyForegroundWindow() => AllowSetForegroundWindow(-1);

    /// <summary>Barre de titre sombre, de la couleur donnée (0xBBGGRR) sur Windows 11.</summary>
    public static void SetTitleBar(nint window, int color)
    {
        const int useDarkMode = 20;
        const int captionColor = 35;
        DwmSetWindowAttribute(window, useDarkMode, 1, sizeof(int));
        DwmSetWindowAttribute(window, captionColor, color, sizeof(int));
    }

    public static bool IsKeyDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    public static void SendCtrlC()
    {
        Input[] inputs =
        [
            Key(VkControl, false),
            Key(VkC, false),
            Key(VkC, true),
            Key(VkControl, true),
        ];
        uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        if (sent != inputs.Length)
            Log.Write($"Envoi de Ctrl+C incomplet ({sent}/{inputs.Length}, erreur {Marshal.GetLastPInvokeError()})");
    }

    static Input Key(int vk, bool up) => new()
    {
        Type = InputKeyboard,
        Union = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = (ushort)vk, Flags = up ? KeyEventKeyUp : 0 } },
    };

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint Type;
        public InputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MouseInput
    {
        public int X;
        public int Y;
        public uint Data;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }
}
