using System.Runtime.InteropServices;

namespace Lecto;

static partial class Native
{
    public const int VkShift = 0x10;
    public const int VkControl = 0x11;
    public const int VkMenu = 0x12;
    public const int VkLWin = 0x5B;
    public const int VkRWin = 0x5C;
    const int VkC = 0x43;
    const int VkInsert = 0x2D;
    const uint InputKeyboard = 1;
    const uint KeyEventExtended = 0x0001;
    const uint KeyEventKeyUp = 0x0002;

    [LibraryImport("user32.dll")]
    public static partial uint GetClipboardSequenceNumber();

    [LibraryImport("user32.dll")]
    private static partial short GetAsyncKeyState(int vKey);

    [LibraryImport("user32.dll")]
    private static partial short GetKeyState(int vKey);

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

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetClassName(nint window, [Out] char[] name, int size);

    [LibraryImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    private static partial uint MapVirtualKey(uint code, uint type);

    public static string? KeyCharacter(Keys key)
    {
        const uint toCharacter = 2;
        char character = (char)(MapVirtualKey((uint)key, toCharacter) & 0xFFFF);
        return character > ' ' ? char.ToUpperInvariant(character).ToString() : null;
    }

    static bool IsTerminalInFront()
    {
        var name = new char[64];
        int length = GetClassName(GetForegroundWindow(), name, name.Length);
        return new string(name, 0, length) is "CASCADIA_HOSTING_WINDOW_CLASS" or "ConsoleWindowClass";
    }

    /// <summary>Les touches de contrôle appuyées au moment de la frappe en cours de traitement.</summary>
    public static Modifiers HeldModifiers()
    {
        static bool Held(int vk) => GetKeyState(vk) < 0;

        return (Held(VkLWin) || Held(VkRWin) ? Modifiers.Win : 0)
            | (Held(VkControl) ? Modifiers.Ctrl : 0)
            | (Held(VkMenu) ? Modifiers.Alt : 0)
            | (Held(VkShift) ? Modifiers.Shift : 0);
    }

    /// <summary>Copie la sélection. Dans un terminal, Ctrl+C arrêterait la commande en cours : c'est Ctrl+Inser.</summary>
    public static void SendCopy()
    {
        int key = IsTerminalInFront() ? VkInsert : VkC;
        Input[] inputs =
        [
            Key(VkControl, false),
            Key(key, false),
            Key(key, true),
            Key(VkControl, true),
        ];
        uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        if (sent != inputs.Length)
            Log.Write($"Envoi de la copie incomplet ({sent}/{inputs.Length}, erreur {Marshal.GetLastPInvokeError()})");
    }

    static Input Key(int vk, bool up) => new()
    {
        Type = InputKeyboard,
        Union = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = (ushort)vk, Flags = (up ? KeyEventKeyUp : 0) | (vk == VkInsert ? KeyEventExtended : 0) } },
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
