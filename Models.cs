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
        "ok" => Strings.SyncOk,
        "empty" => string.IsNullOrWhiteSpace(StaleReason) ? Strings.SyncEmpty : StaleReason,
        "stale" => string.IsNullOrWhiteSpace(StaleReason) ? Strings.SyncStale : StaleReason,
        "failed" => string.IsNullOrWhiteSpace(StaleReason) ? Strings.SyncFailed : StaleReason,
        "unknown" => string.IsNullOrWhiteSpace(StaleReason) ? Strings.SyncUnknown : StaleReason,
        "missing" => string.IsNullOrWhiteSpace(StaleReason) ? Strings.FlashCalNotInstalled : StaleReason,
        _ => string.IsNullOrWhiteSpace(StaleReason) ? Strings.SyncOther(Status) : StaleReason,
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
    public static FreeSlotsAnswer Copy(string text) => new(FreeSlotsKind.Copy, text, Strings.FreeSlotsCopied);

    public static FreeSlotsAnswer NoFreeTime => new(FreeSlotsKind.NoFreeTime, "", Strings.NoFreeTimeToday);

    public static FreeSlotsAnswer CantTell(string reason)
        => new(FreeSlotsKind.CantTell, "", Strings.CantTellFreeTime(reason));
}

/// <summary>What the extension can honestly report when FlashCal itself is not installed.</summary>
public static class FlashCalStates
{
    public static SyncState Missing => new("missing", null, Strings.FlashCalNotInstalledLong, false);

    public static SyncState FailedToRead => new("failed", null, Strings.DidNotAnswerNoSlots, false);
}
