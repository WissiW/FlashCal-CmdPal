# FlashCal for Command Palette

Requires PowerToys with Command Palette turned on. The commands live in Command Palette.

FlashCal is included. Connect your calendar once in FlashCal: Microsoft 365 through the Work IQ CLI (installed separately), or one or more ICS links.

## Description

See your next meetings and free time without leaving the keyboard. Open Command Palette, type "flashcal", and pick a command:

- Join next meeting: opens the current or next meeting that has a join link.
- Today and upcoming agenda: your meetings for the next seven days.
- Copy free slots: copies today's free time, as FlashCal works it out.
- Open FlashCal: opens the FlashCal flyout.

When the calendar is out of date or the last sync failed, the extension says so and does not guess your free time.

No account of its own, no telemetry. See PRIVACY.md.

## Notes for certification (Policy 10.3)

1. Install PowerToys and turn on Command Palette.
2. Install this package, then open Command Palette (Win+Alt+Space by default) and type "flashcal".
3. Run "Open FlashCal", go to Calendars > Add ICS feed and paste any public https or webcal ICS link. Wait for the first sync.
4. Run each command. "Copy free slots" copies text only when the sync is fresh; otherwise it shows the reason.
5. Please use sample calendars only in screenshots or reports.
