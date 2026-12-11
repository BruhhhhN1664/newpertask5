# HubLink - Verification Checklist

Tester(s): ______________________  Date: ____________  API: local package, port ______

Status key: PASS / FAIL / NOT DONE. Fill in after actually running each step.
Setup for failure tests: `appsettings.json` -> `EndpointPath=/api/test/shipments`, `ExtraQuery=mode=...`.

| ID | How to check | Expected | Status | Notes |
|---|---|---|---|---|
| AC-01 | Defaults, BR-001, run app | 5 shipments shown; header shows `/api/shipments?branchCode=BR-001` | | |
| AC-02 | Pick Pending, InTransit, Delivered, Exception, then All | Only matching rows; All restores 5 | | |
| AC-03 | Read summary on BR-001 | Total 5, Pending 1, InTransit 2, Delivered 1, Exception 1; unchanged by filter | | |
| AC-04 | `mode=delay`, TimeoutSeconds 20, click Refresh; drag the window while loading | Progress bar, Refresh/Export disabled, window stays responsive, data shown on success | | |
| AC-05a | Stop the API, Refresh | "could not be reached" banner + Retry; old data (if any) labelled PREVIOUSLY LOADED | | |
| AC-05b | `mode=delay`, TimeoutSeconds 3 | Timeout message, not shown as success | | |
| AC-05c | `mode=bad-request`, then `mode=server-error` | Message with HTTP 400 / 500 | | |
| AC-05d | Start API again, click Retry | Recovers, banner disappears | | |
| AC-06a | `BranchCode=BR-999` or `mode=empty` | "successful, empty result" message, summary all 0, no error banner | | |
| AC-06b | `mode=invalid-json` | "could not be read as valid JSON" error banner | | |
| AC-07 | Filter = InTransit, Export, open CSV in Notepad | Header + exactly 2 rows; commas/quotes correctly quoted; 5 columns in order | | |
| AC-08 | Export into a read-only/locked location (or file open in Excel) | "Export failed" message, no success claim | | |
| Extra | Export with no rows (BR-999) | "Nothing to export" message | | |

Remaining incomplete items: ________________________________________________
