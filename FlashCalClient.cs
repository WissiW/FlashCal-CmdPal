using System.Diagnostics;
using System.Text.Json;

namespace FlashCalCmdPal;

/// <summary>
/// Reads FlashCal's read-only Command Palette contract by running
/// <c>FlashCal.exe --cmdpal-json</c>. Never opens cache.json, links.json or settings.json.
/// Zero telemetry: the process runs locally, its output is parsed in memory and not logged.
/// </summary>
public sealed class FlashCalClient
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly Func<string?> _exeResolver;

    public FlashCalClient(Func<string?>? exeResolver = null)
        => _exeResolver = exeResolver ?? FlashCalLocator.Find;

    public string? ExecutablePath => _exeResolver();

    public bool IsAvailable => !string.IsNullOrWhiteSpace(ExecutablePath) && File.Exists(ExecutablePath);

    /// <summary>Queries the contract. Returns null when FlashCal is absent or did not answer.</summary>
    public Agenda? TryGetAgenda(TimeSpan? timeout = null)
    {
        var exe = ExecutablePath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return null;

        try
        {
            var psi = new ProcessStartInfo(exe, "--cmdpal-json")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var p = Process.Start(psi);
            if (p is null) return null;
            var outTask = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit((int)(timeout ?? TimeSpan.FromSeconds(5)).TotalMilliseconds))
            {
                try { p.Kill(entireProcessTree: true); } catch { /* already gone */ }
                return null;
            }
            string json = outTask.GetAwaiter().GetResult();
            if (string.IsNullOrWhiteSpace(json) || p.ExitCode != 0) return null;
            return Parse(json);
        }
        catch
        {
            // Honest failure: the caller renders "FlashCal did not answer", never fake data.
            return null;
        }
    }

    /// <summary>Parses the contract. Public so the unit tests can pin the schema.</summary>
    public static Agenda Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        string status = root.TryGetProperty("syncStatus", out var s) ? (s.GetString() ?? "unknown") : "unknown";
        string? lastSync = root.TryGetProperty("lastSyncIso", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() : null;
        string reason = root.TryGetProperty("staleReason", out var r) && r.ValueKind == JsonValueKind.String ? (r.GetString() ?? "") : "";
        string slots = root.TryGetProperty("freeSlotsText", out var f) && f.ValueKind == JsonValueKind.String ? (f.GetString() ?? "") : "";
        string refusal = root.TryGetProperty("freeSlotsRefusalReason", out var fr) && fr.ValueKind == JsonValueKind.String ? (fr.GetString() ?? "") : "";

        var state = new SyncState(status, lastSync, reason, status == "ok" && !string.IsNullOrWhiteSpace(slots));

        var meetings = new List<Meeting>();
        if (root.TryGetProperty("events", out var events) && events.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in events.EnumerateArray())
            {
                if (!e.TryGetProperty("id", out var idEl)) continue;
                string id = idEl.GetString() ?? "";
                if (string.IsNullOrWhiteSpace(id)) continue;

                meetings.Add(new Meeting(
                    id,
                    e.TryGetProperty("title", out var t) ? (t.GetString() ?? "") : "",
                    ReadTime(e, "startUtc"),
                    ReadTime(e, "endUtc"),
                    e.TryGetProperty("isAllDay", out var ad) && ad.ValueKind == JsonValueKind.True,
                    e.TryGetProperty("calendarId", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null,
                    e.TryGetProperty("location", out var loc) && loc.ValueKind == JsonValueKind.String ? loc.GetString() : null,
                    e.TryGetProperty("hasJoinLink", out var hl) && hl.ValueKind == JsonValueKind.True));
            }
        }

        meetings.Sort((a, b) => a.Start.CompareTo(b.Start));
        return new Agenda(state, meetings, slots, refusal);
    }

    private static DateTimeOffset ReadTime(JsonElement e, string name)
    {
        if (e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String &&
            DateTimeOffset.TryParse(v.GetString(), out var parsed))
            return parsed;
        return DateTimeOffset.MinValue;
    }

    /// <summary>
    /// Validates and hands off a join request by event id. FlashCal re-validates the id itself,
    /// so an unknown or tampered id is refused on both sides.
    /// </summary>
    public (bool Ok, string Detail) Join(string eventId)
    {
        var exe = ExecutablePath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return (false, "FlashCal is not installed.");
        if (string.IsNullOrWhiteSpace(eventId) || LooksLikeUrl(eventId)) return (false, "No meeting selected.");

        try
        {
            var psi = new ProcessStartInfo(exe, ["--cmdpal-join", eventId])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p is null) return (false, "FlashCal could not be started.");
            var outTask = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(5000))
            {
                try { p.Kill(entireProcessTree: true); } catch { /* already gone */ }
                return (false, "FlashCal did not answer.");
            }
            return DescribeJoin(p.ExitCode);
        }
        catch
        {
            return (false, "FlashCal did not answer.");
        }
    }

    /// <summary>
    /// What a --cmdpal-join exit code means (frozen contract): 0 opened, 2 unknown or refused id,
    /// 3 a known meeting without a join link. Public so the tests pin every code.
    /// </summary>
    public static (bool Ok, string Detail) DescribeJoin(int exitCode) => exitCode switch
    {
        0 => (true, "Opening in FlashCal."),
        3 => (false, "This meeting has no join link."),
        2 => (false, "FlashCal could not open this meeting. Refresh the agenda and try again."),
        _ => (false, "FlashCal could not join that meeting."),
    };

    /// <summary>Asks FlashCal to open its own flyout.</summary>
    public bool OpenFlashCal()
    {
        var exe = ExecutablePath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return false;
        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            return true;
        }
        catch { return false; }
    }

    public static bool LooksLikeUrl(string value)
        => value.Contains("://", StringComparison.Ordinal);
}
