using FlashCalCmdPal;

int failures = 0;
void Assert(bool ok, string name)
{
    if (ok) { Console.WriteLine($"PASS {name}"); return; }
    Console.WriteLine($"FAIL {name}");
    failures++;
}

string Contract(string status, string reason = "", string slots = "", string events = "[]") =>
    $"{{\"schemaVersion\":1,\"syncStatus\":\"{status}\",\"lastSyncIso\":null,\"staleReason\":\"{reason}\",\"nextMeeting\":null,\"events\":{events},\"freeSlotsText\":\"{slots}\",\"freeSlotsRefusalReason\":\"{reason}\"}}";

// Every status FlashCal can emit (see src/cmdpal.rs SyncStatus).
foreach (var s in new[] { "ok", "stale", "failed", "empty", "unknown", "missing" })
{
    var a = FlashCalClient.Parse(Contract(s, "why", "14:00-15:00"));
    Assert(a.State.Status == s, $"status parsed: {s}");
    Assert(!string.IsNullOrWhiteSpace(a.State.Describe()), $"describe non-empty: {s}");
    Assert(a.State.IsHealthy == (s == "ok"), $"healthy only when ok: {s}");
    if (s != "ok") Assert(a.State.Describe() == "why", $"carries FlashCal's own reason: {s}");
}
Assert(FlashCalClient.Parse(Contract("ok")).State.Describe() == "Calendar is up to date.", "ok describe");
Assert(FlashCalClient.Parse(Contract("empty")).State.Describe() == "No calendar data yet.", "empty describe fallback");

// Real captured output from FlashCalRs.exe --cmdpal-json on an unsynced install.
var live = FlashCalClient.Parse("{\"events\":[],\"freeSlotsRefusalReason\":\"No calendar data has been synced yet. Free slots are hidden.\",\"freeSlotsText\":\"\",\"lastSyncIso\":null,\"nextMeeting\":null,\"schemaVersion\":1,\"staleReason\":\"No calendar data has been synced yet. Free slots are hidden.\",\"syncStatus\":\"empty\"}");
Assert(live.State.IsEmpty, "live empty status");
Assert(!live.State.IsHealthy, "live empty refuses slots");
Assert(live.FreeSlotsText == "", "live empty has no slots");
Assert(live.State.Describe() == "No calendar data has been synced yet. Free slots are hidden.", "live empty reason surfaced");

// Stale and failed must never unlock free time.
Assert(!FlashCalClient.Parse(Contract("stale", "old", "09:00-10:00")).State.SlotsAllowed, "stale refuses slots");
Assert(!FlashCalClient.Parse(Contract("failed", "boom", "09:00-10:00")).State.SlotsAllowed, "failed refuses slots");

// Events.
var one = FlashCalClient.Parse(Contract("ok", "", "14:00-15:00",
    "[{\"id\":\"e1\",\"title\":\"Sample\",\"startUtc\":\"2026-12-22T11:00:00Z\",\"endUtc\":\"2026-12-22T11:30:00Z\",\"isAllDay\":false,\"calendarId\":\"sample\",\"location\":null,\"hasJoinLink\":true}]"));
Assert(one.Meetings.Count == 1, "one meeting parsed");
Assert(one.Meetings[0].Id == "e1" && one.Meetings[0].HasJoinLink, "meeting id + join flag");
Assert(one.Meetings[0].Start == DateTimeOffset.Parse("2026-12-22T11:00:00Z"), "start utc parsed");
Assert(FlashCalClient.Parse(Contract("ok", "", "", "[{\"title\":\"no id\"}]")).Meetings.Count == 0, "event without id dropped");
Assert(FlashCalClient.Parse(Contract("ok", "", "", "[{\"id\":\"\"}]")).Meetings.Count == 0, "empty id dropped");

// Ordering.
var two = FlashCalClient.Parse(Contract("ok", "", "",
    "[{\"id\":\"b\",\"title\":\"B\",\"startUtc\":\"2026-12-22T15:00:00Z\",\"endUtc\":\"2026-12-22T16:00:00Z\",\"hasJoinLink\":false},{\"id\":\"a\",\"title\":\"A\",\"startUtc\":\"2026-12-22T09:00:00Z\",\"endUtc\":\"2026-12-22T10:00:00Z\",\"hasJoinLink\":false}]"));
Assert(two.Meetings[0].Id == "a" && two.Meetings[1].Id == "b", "meetings sorted by start");

// Malformed input must throw, not silently invent an agenda.
try { _ = FlashCalClient.Parse("not json"); Assert(false, "malformed json rejected"); }
catch (System.Text.Json.JsonException) { Assert(true, "malformed json rejected"); }

// URL guard used to refuse raw links before any join call.
Assert(FlashCalClient.LooksLikeUrl("https://teams.microsoft.com/l/meetup-join/x"), "url detected");
Assert(FlashCalClient.LooksLikeUrl("zoommtg://zoom.us/join"), "custom scheme detected");
Assert(!FlashCalClient.LooksLikeUrl("e1"), "plain id is not a url");

// Missing executable must be an honest absence, never a crash.
var absent = new FlashCalClient(() => null);
Assert(!absent.IsAvailable, "absent exe reported unavailable");
Assert(absent.TryGetAgenda() is null, "absent exe returns null agenda");
Assert(absent.Join("e1").Ok == false, "absent exe refuses join");

Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : $"{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;
