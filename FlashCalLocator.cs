using Microsoft.Win32;

namespace FlashCalCmdPal;

public static class FlashCalLocator
{
    public static string? Find()
    {
        var candidates = new List<string>
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlashCal-Rust", "FlashCal.exe"),
            Path.Combine(AppContext.BaseDirectory, "FlashCal.exe"),
        };
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\WissiW\FlashCal");
            var configured = key?.GetValue("InstallPath") as string;
            if (!string.IsNullOrWhiteSpace(configured)) candidates.Insert(0, Path.Combine(configured, "FlashCal.exe"));
        }
        catch { /* absence is handled honestly below */ }
        return candidates.FirstOrDefault(File.Exists);
    }
}
