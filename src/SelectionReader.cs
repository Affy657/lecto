using System.Runtime.InteropServices;
using System.Text;

namespace Lecto;

/// <summary>Le texte sélectionné, avec sa version HTML si l'appli la donne.</summary>
/// <param name="IsWholeLine">Rien n'était sélectionné : l'éditeur a copié toute la ligne du curseur.</param>
sealed record Selection(string Text, string? Html, bool IsWholeLine);

static class SelectionReader
{
    static readonly int[] HeldKeys = [Native.VkShift, Native.VkControl, Native.VkMenu, Native.VkLWin, Native.VkRWin];

    public static async Task<Selection?> CaptureAsync(Keys shortcutKey, TimeSpan timeout)
    {
        await WaitForKeysReleasedAsync(shortcutKey);

        var backup = ClipboardBackup.Take();
        uint before = Native.GetClipboardSequenceNumber();
        Native.SendCopy();

        Selection? selection = null;
        bool changed = false;
        long deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
        while (Environment.TickCount64 < deadline)
        {
            await Task.Delay(25);
            if (Native.GetClipboardSequenceNumber() == before)
                continue;

            changed = true;
            await Task.Delay(40);
            selection = await ReadAsync();
            break;
        }

        if (changed)
            backup.Restore();

        return selection;
    }

    static async Task WaitForKeysReleasedAsync(Keys shortcutKey)
    {
        long deadline = Environment.TickCount64 + 1500;
        while (Environment.TickCount64 < deadline && HeldKeys.Append((int)shortcutKey).Any(Native.IsKeyDown))
            await Task.Delay(15);
    }

    static async Task<Selection?> ReadAsync()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                var text = Clipboard.ContainsText() ? Clipboard.GetText() : null;
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                var html = Clipboard.ContainsText(TextDataFormat.Html) ? Clipboard.GetText(TextDataFormat.Html) : null;
                return new Selection(text, html, IsWholeLineCopy());
            }
            catch (ExternalException)
            {
                await Task.Delay(30);
            }
        }

        return null;
    }

    // Visual Studio pose un format à lui, VS Code et ses dérivés une note dans les données de Chromium.
    static bool IsWholeLineCopy()
    {
        if (Clipboard.ContainsData("VisualStudioEditorOperationsLineCutCopyClipboardTag"))
            return true;

        return Clipboard.TryGetData<MemoryStream>("Chromium Web Custom MIME Data Format", out var data)
            && Encoding.Unicode.GetString(data.ToArray()).Contains("\"isFromEmptySelection\":true", StringComparison.Ordinal);
    }

    sealed class ClipboardBackup(DataObject? data)
    {
        public static ClipboardBackup Take()
        {
            try
            {
                var source = Clipboard.GetDataObject();
                if (source is null)
                    return new(null);

                var copy = new DataObject();
                int kept = 0;
                foreach (var format in source.GetFormats(false))
                {
                    try
                    {
                        var value = source.GetData(format, false);
                        if (value is null)
                            continue;

                        copy.SetData(format, false, value);
                        kept++;
                    }
                    catch (Exception)
                    {
                    }
                }

                return new(kept > 0 ? copy : null);
            }
            catch (Exception ex)
            {
                Log.Write($"Sauvegarde du presse-papiers impossible : {ex.Message}");
                return new(null);
            }
        }

        public void Restore()
        {
            try
            {
                if (data is null)
                    Clipboard.Clear();
                else
                    Clipboard.SetDataObject(data, true, 5, 50);
            }
            catch (Exception ex)
            {
                Log.Write($"Restauration du presse-papiers impossible : {ex.Message}");
            }
        }
    }
}
