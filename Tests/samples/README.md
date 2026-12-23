Captured output of FlashCal 2.0.11 (`FlashCal.exe --cmdpal-json` and `--cmdpal-join <id>`).

Each file was printed by the released engine run against a throwaway LOCALAPPDATA that held a
made-up cache (meetings such as "Design review" and "Product sync"). No real calendar data.

- cmdpal-json-ok-slots: sync ok, today covered, free time left.
- cmdpal-json-ok-noslots: sync ok, today covered, no free time (freeSlotsText "").
- cmdpal-json-ok-uncovered: sync ok but today not fetched completely (refusal reason given).
- cmdpal-json-stale, -failed, -empty: free time refused with a reason.
- cmdpal-join-no-link.exit3: known meeting without a join link (exit 3).
- cmdpal-join-unknown.exit2: unknown or refused id (exit 2).
