using Microsoft.Win32;

namespace Lecto;

static class TrayIcons
{
    public static Icon Create(bool active)
    {
        var name = (active ? "lecture" : "repos") + (IsLightTaskbar() ? "-clair" : "-sombre");
        using var stream = typeof(TrayIcons).Assembly.GetManifestResourceStream(name)!;
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    static bool IsLightTaskbar()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int value && value == 1;
    }
}
