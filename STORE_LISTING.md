# FlashCal for PowerToys Command Palette

**Requires PowerToys Command Palette.** FlashCal adds four keyboard-searchable commands: join the current or next meeting, view today's and upcoming agenda, copy free slots calculated by FlashCal, and open FlashCal.

FlashCal remains the only calendar engine. The extension does not parse calendar cache files or invitation bodies. It receives a minimal read-only agenda through FlashCal's local contract. Join actions use event IDs only; FlashCal validates every ID and link before opening a meeting.

No telemetry. No attendee lists in Command Palette data. No event creation, RSVP, Dock pin, Work IQ login, or duplicate reminders.

## Policy 10.3 tester instructions

1. Install PowerToys with Command Palette enabled.
2. Install FlashCal, or use the bundled FlashCal executable in the package.
3. Add a clean sample calendar or local ICS feed in FlashCal.
4. Open Command Palette with **Win+Alt+Space**.
5. Search each command:
   - **Join next meeting**
   - **Today and upcoming agenda**
   - **Copy free slots**
   - **Open FlashCal**
6. Test once with a fresh sync and once with a failed or stale sync. The extension must show the refusal reason and must not show free time when sync data is stale or failed.
7. Use sample meetings only. Do not submit private meeting data in screenshots or reports.
