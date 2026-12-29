using FlashCalCmdPal;

using var _enScope = Strings.UseForTests(UiLang.En);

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
Assert(!FlashCalClient.LooksLikeUrl("ics:feed1::uid-42@calendar.example.com"), "ics id with @ is not a url");
Assert(!FlashCalClient.LooksLikeUrl("ics:feed1::2026/12/meeting-7@example.org"), "ics id with @ and / is not a url");

// Missing executable must be an honest absence, never a crash.
var absent = new FlashCalClient(() => null);
Assert(!absent.IsAvailable, "absent exe reported unavailable");
Assert(absent.TryGetAgenda() is null, "absent exe returns null agenda");
Assert(absent.Join("e1").Ok == false, "absent exe refuses join");

// ---- Captured FlashCal 2.0.11 output (Tests/samples, fictional data) ----
string Sample(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", name));

var okSlots = FlashCalClient.Parse(Sample("cmdpal-json-ok-slots.json"));
Assert(okSlots.State.IsHealthy && okSlots.Meetings.Count == 3, "sample ok-slots: healthy, 3 meetings");
Assert(okSlots.FreeSlots.Kind == FreeSlotsKind.Copy && okSlots.FreeSlots.TextToCopy == okSlots.FreeSlotsText && okSlots.FreeSlotsText.Length > 0, "sample ok-slots: copies FlashCal's own text");
Assert(okSlots.FreeSlots.Message == "Free slots copied.", "sample ok-slots: toast");
Assert(okSlots.Meetings.Single(m => m.Id == "sample-no-link").HasJoinLink == false, "sample ok-slots: meeting without link flagged");

var okNone = FlashCalClient.Parse(Sample("cmdpal-json-ok-noslots.json"));
Assert(okNone.State.IsHealthy && okNone.FreeSlotsText == "" && okNone.FreeSlotsRefusal == "", "sample ok-noslots: ok, empty text, no refusal");
Assert(okNone.FreeSlots.Kind == FreeSlotsKind.NoFreeTime, "sample ok-noslots: no free time");
Assert(okNone.FreeSlots.TextToCopy == "" && okNone.FreeSlots.Message.StartsWith("No free time"), "sample ok-noslots: nothing copied, says no free time");

var okUncovered = FlashCalClient.Parse(Sample("cmdpal-json-ok-uncovered.json"));
Assert(okUncovered.State.IsHealthy && okUncovered.FreeSlotsRefusal != "", "sample ok-uncovered: ok but refused");
Assert(okUncovered.FreeSlots.Kind == FreeSlotsKind.CantTell, "sample ok-uncovered: can't tell, not 'no free time'");
Assert(okUncovered.FreeSlots.TextToCopy == "", "sample ok-uncovered: nothing copied");
Assert(okUncovered.FreeSlots.Message.StartsWith("Can't tell your free time right now.") && okUncovered.FreeSlots.Message.Contains(okUncovered.FreeSlotsRefusal), "sample ok-uncovered: says why");

foreach (var name in new[] { "stale", "failed", "empty" })
{
    var a = FlashCalClient.Parse(Sample($"cmdpal-json-{name}.json"));
    Assert(a.State.Status == name, $"sample {name}: status");
    Assert(a.FreeSlots.Kind == FreeSlotsKind.CantTell && a.FreeSlots.TextToCopy == "", $"sample {name}: can't tell, nothing copied");
    Assert(a.FreeSlots.Message.Contains(a.FreeSlotsRefusal), $"sample {name}: FlashCal's reason shown");
}

// A refusal wins even if a text came with it, and a sick sync never copies.
Assert(new Agenda(new SyncState("ok", null, "", true), [], "09:00-10:00", "Not sure").FreeSlots.Kind == FreeSlotsKind.CantTell, "refusal beats text");
Assert(new Agenda(new SyncState("stale", null, "old", false), [], "09:00-10:00", "").FreeSlots.Kind == FreeSlotsKind.CantTell, "stale with text still can't tell");

// ---- --cmdpal-join exit codes (frozen contract) ----
Assert(FlashCalClient.DescribeJoin(0) == (true, "Opening in FlashCal."), "join exit 0 opens");
Assert(FlashCalClient.DescribeJoin(3) == (false, "This meeting has no join link."), "join exit 3: no join link");
Assert(!FlashCalClient.DescribeJoin(2).Ok && FlashCalClient.DescribeJoin(2).Detail.Contains("Refresh"), "join exit 2: refused, refresh");
Assert(!FlashCalClient.DescribeJoin(1).Ok && !FlashCalClient.DescribeJoin(-1).Ok, "join other codes fail");
Assert(Sample("cmdpal-join-no-link.exit3.json").Contains("no-join-link"), "sample exit 3 reply");
Assert(Sample("cmdpal-join-unknown.exit2.json").Contains("unknown-event-id"), "sample exit 2 reply");
Assert(new FlashCalClient(() => Environment.ProcessPath).Join("https://evil.example/x").Ok == false, "join refuses a raw url before running anything");

// ---- FlashCalLocator ----
var lad = @"C:\Users\Sample\AppData\Local";
var c1 = FlashCalLocator.InstalledCandidates(@"D:\Tools\FlashCal", lad);
Assert(c1.SequenceEqual([@"D:\Tools\FlashCal\FlashCal.exe", lad + @"\FlashCal-Rust\app\FlashCal.exe", lad + @"\FlashCal-Rust\FlashCal.exe"]), "locator order: registry, app, root");
Assert(FlashCalLocator.InstalledCandidates(@"D:\Tools\FlashCal\FlashCal.exe", lad)[0] == @"D:\Tools\FlashCal\FlashCal.exe", "locator accepts a full exe path");
Assert(FlashCalLocator.InstalledCandidates(null, lad).Count == 2, "locator without registry value");
Assert(FlashCalLocator.InstalledCandidates(lad + @"\FlashCal-Rust\app", lad).Count == 2, "locator drops a duplicate");

const string Reg = @"D:\Tools\FlashCal\FlashCal.exe", App = @"L\FlashCal-Rust\app\FlashCal.exe", Root = @"L\FlashCal-Rust\FlashCal.exe", Bundled = @"P\FlashCal.exe";
string[] order = [Reg, App, Root];
string? Pick(Dictionary<string, Version?> present, bool bundled = true)
    => FlashCalLocator.Choose(order, Bundled, p => p == Bundled ? bundled : present.ContainsKey(p), p => present.TryGetValue(p, out var v) ? v : null);
Assert(Pick(new() { [Reg] = new(2, 0, 11), [App] = new(2, 0, 11) }) == Reg, "registry copy first");
Assert(Pick(new() { [Reg] = new(2, 0, 9), [App] = new(2, 0, 10) }) == App, "old registry copy skipped, 2.0.10 accepted");
Assert(Pick(new() { [Root] = new(2, 0, 12) }) == Root, "root install used when it is the only one");
Assert(Pick(new() { [Reg] = new(2, 0, 9), [App] = new(1, 3, 0), [Root] = null }) == Bundled, "all installed too old or unversioned: bundled");
Assert(Pick(new()) == Bundled, "nothing installed: bundled");
Assert(Pick(new(), bundled: false) is null, "nothing at all: null");
Assert(Pick(new() { [App] = new(2, 0, 9) }, bundled: false) is null, "too old and no bundled: null, never an old engine");
Assert(FlashCalLocator.ReadVersion(Path.Combine(AppContext.BaseDirectory, "no-such.exe")) is null, "ReadVersion: missing file");
var notPe = Path.Combine(Path.GetTempPath(), $"flashcal-not-pe-{Guid.NewGuid():N}.exe");
File.WriteAllText(notPe, "not a program");
Assert(FlashCalLocator.ReadVersion(notPe) is null, "ReadVersion: not a PE file");
File.Delete(notPe);
Assert(FlashCalLocator.ReadVersion(typeof(FlashCalClient).Assembly.Location) is not null, "ReadVersion: reads a real FileVersion");

// ---- Simplified Chinese (beta) locale policy & glossary ----
foreach (var tag in new[] { "zh-CN", "zh-cn", "zh_CN", "zh-SG", "zh-Hans", "zh-Hans-CN", "zh-Hans-SG", "ZH-HANS-HK" })
    Assert(Strings.Resolve(tag) == UiLang.ZhHans, $"locale -> zh-Hans: {tag}");

foreach (var tag in new[] { "zh-TW", "zh-HK", "zh-MO", "zh-Hant", "zh-Hant-TW", "zh-Hant-HK", "zh-Hant-MO", "zh", "en-US", "fr-FR", "", null })
    Assert(Strings.Resolve(tag) == UiLang.En, $"locale -> en: {tag ?? "<null>"}");

using (Strings.UseForTests(UiLang.ZhHans))
{
    Assert(Strings.JoinNextTitle == "加入下一场会议", "zh JoinNextTitle");
    Assert(Strings.AgendaTitle == "今日及近期日程", "zh AgendaTitle");
    Assert(Strings.CopySlotsTitle == "复制空闲时段", "zh CopySlotsTitle");
    Assert(Strings.OpenFlashCalTitle == "打开 FlashCal", "zh OpenFlashCalTitle");
    Assert(Strings.VerbJoin == "加入" && Strings.VerbCopy == "复制" && Strings.VerbOpen == "打开", "zh verbs match glossary");
    Assert(Strings.PageNameAgenda == "日程", "zh page name Agenda");
    Assert(FlashCalClient.Parse(Contract("failed")).State.Describe() == "上次同步失败。", "zh sync failed fallback");
    Assert(FlashCalClient.DescribeJoin(0) == (true, "正在 FlashCal 中打开。"), "zh join exit 0");
    Assert(FlashCalClient.DescribeJoin(3) == (false, "此会议没有加入链接。"), "zh join exit 3");
    Assert(FlashCalClient.DescribeJoin(2) == (false, "FlashCal 无法打开此会议。请刷新日程后重试。"), "zh join exit 2");

    // Date formatting matches FlashCal ZH_DATES[2] ("12月23日 周三") and relative 今天 / 明天
    var today = new DateTime(2026, 12, 21);
    Assert(Strings.FormatWhen(new DateTime(2026, 12, 21, 10, 0, 0), today) == "今天 10:00", "zh format today");
    Assert(Strings.FormatWhen(new DateTime(2026, 12, 22, 9, 30, 0), today) == "明天 09:30", "zh format tomorrow");
    Assert(Strings.FormatWhen(new DateTime(2026, 12, 23, 14, 15, 0), today) == "12月23日 周三 14:15", "zh format CLDR date");

    // Copied free slots MUST remain verbatim from FlashCal (English) while the toast is zh-Hans
    var zhSlots = okSlots.FreeSlots;
    Assert(zhSlots.Kind == FreeSlotsKind.Copy && zhSlots.TextToCopy == okSlots.FreeSlotsText, "zh copied free slots stay verbatim (English)");
    Assert(zhSlots.Message == "已复制空闲时段。", "zh free slots copied toast");
    Assert(okNone.FreeSlots.Message == "今天没有剩余空闲时段，未复制内容。", "zh no free time toast");
    Assert(okUncovered.FreeSlots.Message.StartsWith("当前无法判断你的空闲时段。") && okUncovered.FreeSlots.Message.Contains(okUncovered.FreeSlotsRefusal), "zh cant tell uses 你 and keeps reason");
}

// ---- Optional: the real engine against the fictional profiles (local runs only) ----
// FLASHCAL_TEST_EXE = a FlashCal.exe (2.0.10+); FLASHCAL_TEST_DATA = a folder holding one
// LOCALAPPDATA-shaped profile per sample name (ok-slots, ok-noslots, ...). Never joins a real link.
var liveExe = Environment.GetEnvironmentVariable("FLASHCAL_TEST_EXE");
var liveData = Environment.GetEnvironmentVariable("FLASHCAL_TEST_DATA");
if (!string.IsNullOrWhiteSpace(liveExe) && !string.IsNullOrWhiteSpace(liveData))
{
    var engine = new FlashCalClient(() => liveExe);
    void Profile(string name) => Environment.SetEnvironmentVariable("LOCALAPPDATA", Path.Combine(liveData, name));
    Profile("ok-noslots");
    Assert(engine.TryGetAgenda(TimeSpan.FromSeconds(20))?.FreeSlots.Kind == FreeSlotsKind.NoFreeTime, "live engine ok-noslots: no free time");
    Profile("ok-uncovered");
    Assert(engine.TryGetAgenda(TimeSpan.FromSeconds(20))?.FreeSlots.Kind == FreeSlotsKind.CantTell, "live engine ok-uncovered: can't tell");
    Profile("ok-slots");
    Assert(engine.TryGetAgenda(TimeSpan.FromSeconds(20))?.FreeSlots.Kind == FreeSlotsKind.Copy, "live engine ok-slots: copy");
    Assert(engine.Join("sample-no-link") == (false, "This meeting has no join link."), "live engine join exit 3");
    Assert(engine.Join("not-a-real-event").Detail.Contains("Refresh"), "live engine join exit 2");
    Profile("empty");
    Assert(engine.TryGetAgenda(TimeSpan.FromSeconds(20))?.State.IsEmpty == true, "live engine empty");
}
else Console.WriteLine("SKIP live engine checks (set FLASHCAL_TEST_EXE and FLASHCAL_TEST_DATA)");

Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : $"{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;
