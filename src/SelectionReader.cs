using System.Runtime.InteropServices;

namespace LisMoi;

static class SelectionReader
{
    static readonly int[] HeldKeys = [Native.VkShift, Native.VkControl, Native.VkMenu, Native.VkLWin, Native.VkRWin, Native.VkSpace];

    public static async Task<string?> CaptureAsync()
    {
        await WaitForKeysReleasedAsync();

        var backup = ClipboardBackup.Take();
        uint before = Native.GetClipboardSequenceNumber();
        Native.SendCtrlC();

        string? text = null;
        bool changed = false;
        long deadline = Environment.TickCount64 + 800;
        while (Environment.TickCount64 < deadline)
        {
            await Task.Delay(25);
            if (Native.GetClipboardSequenceNumber() == before)
                continue;

            changed = true;
            await Task.Delay(40);
            text = await ReadTextAsync();
            break;
        }

        if (changed)
            backup.Restore();

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    static async Task WaitForKeysReleasedAsync()
    {
        long deadline = Environment.TickCount64 + 1500;
        while (Environment.TickCount64 < deadline && HeldKeys.Any(Native.IsKeyDown))
            await Task.Delay(15);
    }

    static async Task<string?> ReadTextAsync()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (ExternalException)
            {
                await Task.Delay(30);
            }
        }

        return null;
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
