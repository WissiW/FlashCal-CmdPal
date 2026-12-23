using System.Diagnostics;
using Microsoft.Win32;

namespace FlashCalCmdPal;

/// <summary>
/// Picks the FlashCal.exe the extension talks to. An installed FlashCal wins when it is recent
/// enough to speak the Command Palette contract (2.0.10+), because it is the copy that syncs the
/// user's calendar. Otherwise the copy bundled in this package answers.
/// </summary>
public static class FlashCalLocator
{
    /// <summary>First FlashCal release with --cmdpal-json / --cmdpal-join (exit codes 0, 2, 3).</summary>
    public static readonly Version MinimumVersion = new(2, 0, 10);

    private const string InstallKey = @"Software\WissiW\FlashCal";

    public static string BundledPath => Path.Combine(AppContext.BaseDirectory, "FlashCal.exe");

    public static string? Find()
        => Choose(InstalledCandidates(ReadInstallPath(), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
                  BundledPath, File.Exists, ReadVersion);

    /// <summary>
    /// Installed copies in order: the InstallPath FlashCal writes at each normal start (a folder,
    /// or a full path to the exe), then the two default install folders.
    /// </summary>
    public static IReadOnlyList<string> InstalledCandidates(string? installPath, string localAppData)
    {
        var list = new List<string>();
        if (!string.IsNullOrWhiteSpace(installPath))
        {
            var p = installPath.Trim().Trim('"');
            list.Add(p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? p : Path.Combine(p, "FlashCal.exe"));
        }
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            list.Add(Path.Combine(localAppData, "FlashCal-Rust", "app", "FlashCal.exe"));
            list.Add(Path.Combine(localAppData, "FlashCal-Rust", "FlashCal.exe"));
        }
        return list.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// The first installed candidate that exists with FileVersion >= 2.0.10, else the bundled exe
    /// when present, else null. Pure apart from the two delegates, so tests drive it directly.
    /// </summary>
    public static string? Choose(IEnumerable<string> installed, string bundled, Func<string, bool> exists, Func<string, Version?> versionOf)
    {
        foreach (var candidate in installed)
        {
            if (!exists(candidate)) continue;
            var v = versionOf(candidate);
            if (v is not null && v >= MinimumVersion) return candidate;
        }
        return exists(bundled) ? bundled : null;
    }

    /// <summary>FileVersion as major.minor.build, or null when the file has none.</summary>
    public static Version? ReadVersion(string path)
    {
        try
        {
            var vi = FileVersionInfo.GetVersionInfo(path);
            if (vi.FileMajorPart == 0 && vi.FileMinorPart == 0 && vi.FileBuildPart == 0) return null;
            return new Version(vi.FileMajorPart, vi.FileMinorPart, vi.FileBuildPart);
        }
        catch { return null; }
    }

    private static string? ReadInstallPath()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(InstallKey);
            return key?.GetValue("InstallPath") as string;
        }
        catch { return null; }
    }
}
