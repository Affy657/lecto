namespace Lecto;

enum ShortcutAction
{
    Read,
    Repeat,
}

/// <summary>Les raccourcis actifs partout dans Windows, avec leur changement depuis les réglages.</summary>
sealed class Shortcuts : IDisposable
{
    readonly Settings settings;
    readonly Dictionary<ShortcutAction, HotKeyWindow> windows = [];

    public Shortcuts(Settings settings)
    {
        this.settings = settings;
        foreach (var action in Enum.GetValues<ShortcutAction>())
        {
            var window = new HotKeyWindow();
            window.Pressed += () => Pressed?.Invoke(action);
            windows[action] = window;
        }

        Resume();
    }

    public event Action<ShortcutAction>? Pressed;

    public event Action? Changed;

    public Shortcut this[ShortcutAction action] => action == ShortcutAction.Read
        ? Shortcut.Parse(settings.ReadShortcut) ?? Settings.DefaultRead
        : Shortcut.Parse(settings.RepeatShortcut) ?? Settings.DefaultRepeat;

    /// <summary>Faux quand une autre appli a déjà pris ce raccourci.</summary>
    public bool IsActive(ShortcutAction action) => windows[action].Registered;

    /// <summary>Change le raccourci s'il est libre. Sinon, l'ancien reste en place.</summary>
    public bool TrySet(ShortcutAction action, Shortcut shortcut)
    {
        if (windows.Keys.Any(other => other != action && this[other] == shortcut))
            return false;

        var previous = this[action];
        if (!windows[action].Register(shortcut))
        {
            windows[action].Register(previous);
            return false;
        }

        if (action == ShortcutAction.Read)
            settings.ReadShortcut = shortcut.ToString();
        else
            settings.RepeatShortcut = shortcut.ToString();

        settings.Save();
        Log.Write($"Raccourci {action} : {shortcut}");
        Changed?.Invoke();
        return true;
    }

    /// <summary>Rend les touches à Windows, le temps d'en choisir de nouvelles.</summary>
    public void Suspend()
    {
        foreach (var window in windows.Values)
            window.Unregister();
    }

    public void Resume()
    {
        foreach (var (action, window) in windows)
        {
            if (!window.Registered && !window.Register(this[action]))
                Log.Write($"Raccourci {action} déjà pris : {this[action]}");
        }
    }

    public void Dispose()
    {
        foreach (var window in windows.Values)
            window.Dispose();
    }
}
