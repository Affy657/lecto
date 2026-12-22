using System.Numerics;

namespace Lecto;

[Flags]
enum Modifiers : uint
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>Une combinaison de touches. <see cref="ToString"/> sert à l'enregistrer, <see cref="Label"/> à l'afficher.</summary>
readonly record struct Shortcut(Modifiers Modifiers, Keys Key)
{
    static readonly (Modifiers Modifier, string Label)[] Order =
        [(Modifiers.Win, "Win"), (Modifiers.Ctrl, "Ctrl"), (Modifiers.Alt, "Alt"), (Modifiers.Shift, "Maj")];

    static readonly Dictionary<Keys, string> KeyLabels = new()
    {
        [Keys.Space] = "Espace", [Keys.Back] = "Retour arrière", [Keys.Return] = "Entrée", [Keys.Tab] = "Tab",
        [Keys.Left] = "Gauche", [Keys.Right] = "Droite", [Keys.Up] = "Haut", [Keys.Down] = "Bas",
        [Keys.Insert] = "Inser", [Keys.Delete] = "Suppr", [Keys.Home] = "Début", [Keys.End] = "Fin",
        [Keys.PageUp] = "Page préc.", [Keys.PageDown] = "Page suiv.",
    };

    /// <summary>Au moins deux touches de contrôle, pour ne jamais voler Ctrl+C ou Alt+F4 aux autres applis.</summary>
    public bool IsAllowed => BitOperations.PopCount((uint)Modifiers) >= 2 && !IsModifier(Key);

    public string Label
    {
        get
        {
            var modifiers = Modifiers;
            var parts = Order.Where(entry => modifiers.HasFlag(entry.Modifier)).Select(entry => entry.Label);
            return string.Join(" + ", parts.Append(KeyLabel(Key)));
        }
    }

    public override string ToString()
    {
        var modifiers = Modifiers;
        var parts = Order.Where(entry => modifiers.HasFlag(entry.Modifier)).Select(entry => entry.Modifier.ToString());
        return string.Join("+", parts.Append(Key.ToString()));
    }

    public static Shortcut? Parse(string? text)
    {
        var parts = (text ?? "").Split('+', StringSplitOptions.TrimEntries);
        var modifiers = Modifiers.None;
        foreach (var part in parts[..^1])
        {
            if (!Enum.TryParse<Modifiers>(part, ignoreCase: true, out var modifier))
                return null;

            modifiers |= modifier;
        }

        return Enum.TryParse<Keys>(parts[^1], ignoreCase: true, out var key) && new Shortcut(modifiers, key) is { IsAllowed: true } shortcut
            ? shortcut
            : null;
    }

    public static bool IsModifier(Keys key) => key is Keys.None
        or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey
        or Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
        or Keys.Menu or Keys.LMenu or Keys.RMenu
        or Keys.LWin or Keys.RWin;

    static string KeyLabel(Keys key)
    {
        if (KeyLabels.TryGetValue(key, out var label))
            return label;

        if (key is >= Keys.NumPad0 and <= Keys.NumPad9)
            return $"Pavé {key - Keys.NumPad0}";

        // Chiffres et ponctuation : le caractère dessiné sur la touche de ce clavier.
        return key is >= Keys.D0 and <= Keys.D9 || key.ToString().StartsWith("Oem", StringComparison.Ordinal)
            ? Native.KeyCharacter(key) ?? key.ToString()
            : key.ToString();
    }
}
