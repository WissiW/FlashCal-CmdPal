namespace FlashCalCmdPal;

/// <summary>
/// The one place the extension talks to FlashCal. FlashCal.exe (Rust) is the only calendar
/// engine: this reads its read-only contract and never parses cache.json, links.json or
/// settings.json itself. Join is by event id only; a raw URL never leaves this layer.
/// </summary>
public sealed record SyncState(string Status, string? LastSyncIso, string StaleReason, bool SlotsAllowed)
{
    // Mirrors FlashCal's SyncStatus::allows_free_slots(): only "ok" unlocks free time.
    public bool IsHealthy => Status is "ok";
    public bool IsStale => Status is "stale";
    public bool IsFailed => Status is "failed";
    public bool IsEmpty => Status is "empty";
    public bool IsUnknown => Status is "unknown";
    public bool IsMissing => Status is "missing";

    /// <summary>One honest line for the UI; never invents data for a refused state.</summary>
    public string Describe() => Status switch
    {
        "ok" => "Calendar is up to date.",
        "empty" => string.IsNullOrWhiteSpace(StaleReason) ? "No calendar data yet." : StaleReason,
        "stale" => string.IsNullOrWhiteSpace(StaleReason) ? "Calendar data is out of date." : StaleReason,
        "failed" => string.IsNullOrWhiteSpace(StaleReason) ? "The last sync failed." : StaleReason,
        "unknown" => string.IsNullOrWhiteSpace(StaleReason) ? "Sync state is unknown." : StaleReason,
        "missing" => string.IsNullOrWhiteSpace(StaleReason) ? "FlashCal is not installed." : StaleReason,
        _ => string.IsNullOrWhiteSpace(StaleReason) ? $"Sync state: {Status}." : StaleReason,
    };
}

public sealed record Meeting(
    string Id,
    string Title,
    DateTimeOffset Start,
    DateTimeOffset End,
    bool IsAllDay,
    string? CalendarId,
    string? Location,
    bool HasJoinLink);

public sealed record Agenda(SyncState State, IReadOnlyList<Meeting> Meetings, string FreeSlotsText, string FreeSlotsRefusal)
{
    /// <summary>
    /// What "Copy free slots" may say. A refusal reason always wins (FlashCal cannot tell, so
    /// nothing is copied); a healthy sync with an empty text means no free time; only a healthy
    /// sync with text yields something to copy.
    /// </summary>
    public FreeSlotsAnswer FreeSlots
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(FreeSlotsRefusal)) return FreeSlotsAnswer.CantTell(FreeSlotsRefusal);
            if (!State.IsHealthy) return FreeSlotsAnswer.CantTell(State.Describe());
            return string.IsNullOrWhiteSpace(FreeSlotsText) ? FreeSlotsAnswer.NoFreeTime : FreeSlotsAnswer.Copy(FreeSlotsText);
        }
    }
}

public enum FreeSlotsKind { Copy, NoFreeTime, CantTell }

/// <summary>One answer for "Copy free slots": the text to copy (Copy only) and the toast line.</summary>
public sealed record FreeSlotsAnswer(FreeSlotsKind Kind, string TextToCopy, string Message)
{
    public static FreeSlotsAnswer Copy(string text) => new(FreeSlotsKind.Copy, text, "Free slots copied.");

    public static readonly FreeSlotsAnswer NoFreeTime = new(FreeSlotsKind.NoFreeTime, "", "No free time left today. Nothing copied.");

    public static FreeSlotsAnswer CantTell(string reason)
        => new(FreeSlotsKind.CantTell, "", $"Can't tell your free time right now. {reason.Trim()}".Trim());
}

/// <summary>What the extension can honestly report when FlashCal itself is not installed.</summary>
public static class FlashCalStates
{
    public static readonly SyncState Missing = new(
        "missing", null, "FlashCal is not installed on this PC. Install FlashCal to see your calendar.", false);

    public static readonly SyncState FailedToRead = new(
        "failed", null, "FlashCal did not answer. Free slots are hidden.", false);
}
