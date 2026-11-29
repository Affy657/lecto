using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

namespace LisMoi;

static class TrayIcons
{
    const string SpeakerIdle = "";
    const string SpeakerActive = "";

    public static Icon Create(bool active)
    {
        bool lightTaskbar = IsLightTaskbar();
        var color = active
            ? (lightTaskbar ? Color.FromArgb(0, 95, 184) : Color.FromArgb(76, 194, 255))
            : (lightTaskbar ? Color.FromArgb(28, 28, 28) : Color.White);

        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font(IconFontFamily(), 22, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            graphics.DrawString(active ? SpeakerActive : SpeakerIdle, font, brush, new RectangleF(0, 0, 32, 32), format);
        }

        nint handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            Native.DestroyIcon(handle);
        }
    }

    static string IconFontFamily()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }

    static bool IsLightTaskbar()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int value && value == 1;
    }
}
