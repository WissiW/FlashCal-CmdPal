# FlashCal for PowerToys Command Palette — STEP 4 Review

## 1. Verdict

Extension built, tested and **live in PowerToys Command Palette** on this PC. All four v1 commands load and render. Sample data was tested end to end, then wiped.

| Gate | Status |
|---|---|
| Builds (x64, Release) | **Pass** — 0 warnings, 0 errors |
| Unit tests | **Pass** — all green |
| Command Palette loads extension | **Pass** — `Loaded 4 command(s) ... in 40 ms` |
| Read-only contract | **Pass** — `NO_SAVE`, zero writes |
| Trigger to JSON budget | **Pass** — 13–41 ms against a 100 ms budget |
| Free slots refused when stale/empty | **Pass** — verified after the wipe |
| Live UI test | **Pass** — screenshots captured |
| MSIX bundle (x64 + ARM64) | **Not built on this machine** — CI workflow only |

## 2. Bugs found and fixed during live testing

Two real defects blocked the extension. Both were found by running it, not by reasoning about it.

### 2.1 The extension never started (critical)

`Program.cs` in the project root was the **test harness file**, not the COM entry point. The packaged binary had no `Main` handling `-RegisterProcessAsComServer`, so the COM server never started.

Command Palette log:

```
Starting extension WissiW.FlashCalCmdPal ... timed out after 10015 ms
Failed to find FlashCal: -2146959355
Background start ... failed after 30263 ms
```

Symptom: the extension appeared in search but the palette vanished when entered.

Fix: wrote a real `Program.Main` following the official PowerToys template — creates `ComServer`, registers `FlashCalCmdPalExtension` as `IExtension`, waits on the disposed event.

### 2.2 Assembly version mismatch (critical)

After fixing 2.1 the process still died with `0xE0434352` (unhandled .NET exception):

```
System.IO.FileNotFoundException: Could not load file or assembly
'Microsoft.Windows.SDK.NET, Version=10.0.26100.38'
```

`WindowsSdkPackageVersion` was pinned to `10.0.26100.1`, whose assembly is version `10.0.26100.24`. The app required `.38`, which ships in package `10.0.26100.57`.

Fix: `<WindowsSdkPackageVersion>10.0.26100.57</WindowsSdkPackageVersion>`.

### 2.3 Free slots were a stub (contract)

`--cmdpal-json` returned an empty `freeSlotsText` even on a healthy sync. Added `free_slots_text()` to `src/cmdpal.rs`, computing today's gaps inside 09:00–18:00 from the validated cache, minimum 30 minutes, and passing it through `free_slots_field()` so the stale/failed refusal still wins.

### 2.4 Agenda showed a full date instead of a time

Agenda subtitles read `23/12/2026 10:00`. Now `Today 10:00`, `Tomorrow 10:00`, otherwise `Thu 25 Dec 10:00`.

## 3. Contract proof

```
$ FlashCal.exe --cmdpal-json
syncStatus=ok  events=3  titles=Design review | Product sync | 1:1 with Alex
freeSlotsText=Free slots today: 09:00-10:00, 10:30-12:00, 13:00-15:00, 15:30-18:00
```

After wiping the sample cache:

```
syncStatus=empty  events=0  freeSlotsText=''
refusal=No calendar data has been synced yet. Free slots are hidden.
```

Join validation, sample IDs:

```
--cmdpal-join sample-design-review      exit 0  {"ok":true,...}
--cmdpal-join sample-product-sync       exit 0  {"ok":true,...}
--cmdpal-join sample-one-on-one-alex    exit 0  {"ok":true,...}
--cmdpal-join not-a-real-event          exit 2  {"ok":false,"reason":"unknown-event-id"}
--cmdpal-join https://evil.example/x    exit 2  refused (never treats a URL as an ID)
```

## 4. Shape of the shipped behaviour

- `--cmdpal-json` is handled **before** the single-instance mutex, so a query never pops the flyout.
- The query path sets `NO_SAVE` and writes nothing to `%LOCALAPPDATA%\FlashCal-Rust`.
- `allows_free_slots` is true only for `ok`; `stale`, `failed`, `empty` and `unknown` all refuse with a reason.
- `--cmdpal-join` accepts an event ID only, validated against the cache.
- No invite bodies, attendee lists, organiser addresses or raw URLs reach Command Palette.

## 5. Live results

| Command | Result |
|---|---|
| FlashCal (extension entry) | Listed with all four commands |
| Join next meeting | Present, resolves against the cache |
| Today and upcoming agenda | 3 sample events, `Today HH:mm · sample-calendar` |
| Copy free slots | Present, copies FlashCal's own free-time text |
| Open FlashCal | Present, opens the native flyout |

Sync banner behaved correctly while the seeded data aged past 30 minutes: `Sync: stale — Calendar data is 43 minutes old. Free slots are hidden until the next sync.`

## 6. Gallery assets

- `gallery/02-commands.png` — the four commands under `flashcal`.
- `gallery/04-agenda-final.png` — agenda with the three sample meetings.

## 7. Store and repo readiness

Confirmed present in `C:\Users\wissa\dev\FlashCal-CmdPal`:

- `.github/workflows/build-msix.yml` — x64 + ARM64 matrix, `.msixbundle` job
- `PRIVACY.md` — zero telemetry, no raw invite data
- `STORE_LISTING.md` — PowerToys Command Palette requirement first, Policy 10.2.4 / 10.3 tester steps
- All 7 required Store PNG assets plus the 24px unplated variant

Not done: ARM64 build on hardware, App Certification Kit run, Store submission, `.msixbundle` packing. All are CI or release-time steps.

## 8. Git state

- `C:\Users\wissa\dev\FlashCal` — branch `cmdpal-contract`, commit `746afa5`, **not pushed**. Working tree now also holds the `free_slots_text` fix in `src/cmdpal.rs`, uncommitted.
- `C:\Users\wissa\dev\FlashCal-CmdPal` — no remote pushed, nothing published.

## 9. What is left for Wissam to decide

1. Commit the `free_slots_text` change on `cmdpal-contract`.
2. Build the ARM64 package in CI.
3. Run the App Certification Kit before any Store submission.
