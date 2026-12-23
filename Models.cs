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

public sealed record Agenda(SyncState State, IReadOnlyList<Meeting> Meetings, string FreeSlotsText, string FreeSlotsRefusal);

/// <summary>What the extension can honestly report when FlashCal itself is not installed.</summary>
public static class FlashCalStates
{
    public static readonly SyncState Missing = new(
        "missing", null, "FlashCal is not installed on this PC. Install FlashCal to see your calendar.", false);

    public static readonly SyncState FailedToRead = new(
        "failed", null, "FlashCal did not answer. Free slots are hidden.", false);
}
