# Privacy

FlashCal for PowerToys Command Palette collects, transmits, sells, or shares no telemetry or personal data.

The extension runs locally and asks the locally installed FlashCal application for calendar data through its versioned, read-only command-line contract. It does not read calendar cache files, invitation bodies, attendee lists, or settings files directly.

Join actions pass an event identifier only. FlashCal validates that identifier and the associated meeting link before opening it. The extension does not receive or store raw invitation URLs.

Calendar data remains under the user's existing FlashCal account and local storage. The extension does not require a separate account or service.

## Requirements

- Windows 11
- PowerToys Command Palette
- FlashCal installed separately or bundled by the package
