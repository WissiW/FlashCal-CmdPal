# Privacy

FlashCal for Command Palette collects no telemetry and has no account or server of its own. Nothing is sold or shared.

## What the extension does

When you run a command, the extension starts FlashCal.exe on your PC in its Command Palette mode (`--cmdpal-json` or `--cmdpal-join <id>`). In that mode FlashCal only reads its own local calendar cache in `%LocalAppData%\FlashCal-Rust`, prints a short answer, and exits. It writes nothing and sends nothing over the network.

The answer holds meeting titles, times, calendar ids, locations and whether a meeting is online or has a join link, for the next seven days, plus today's free time. It never holds invitation text, attendee lists, organiser addresses or the join links themselves. The extension keeps the answer in memory only while it shows it, and logs nothing.

To join a meeting, the extension passes only the meeting's id. FlashCal checks the id against its cache and hands that meeting's link to Windows, which opens it in Teams or your browser.

"Copy free slots" puts the free-time text on your clipboard only when you run it.

## FlashCal itself

FlashCal is included in this package. When you open it and connect a calendar, FlashCal syncs it: Microsoft 365 through the Work IQ CLI, which signs in with your own Microsoft 365 account, or the ICS links you add, fetched over https. Calendar data stays on your PC. ICS links are encrypted with Windows DPAPI. FlashCal checks for updates only when you click Check. It has no telemetry either.

If FlashCal 2.0.10 or newer is also installed on its own, the extension uses that copy, with the same rules.

## Contact

Questions: open an issue at https://github.com/WissiW/FlashCal-CmdPal/issues.
