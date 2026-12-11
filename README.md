# HubLink - Regional Logistics Data Exchange (ITSD81 Performance Task 5)

Avalonia + MVVM desktop client (C# / .NET 8) that retrieves shipments for one branch from the
instructor-provided REST API, shows them with a status filter and summary, and exports the
displayed rows to CSV.

**Team:** Rosamia Abalos, _<partner name>_

## 1. Requirements
- Windows x64 (also runs on Linux/macOS), .NET 8 SDK (`dotnet --version`)
- Internet once, to restore NuGet packages (Avalonia, CommunityToolkit.Mvvm)

## 2. Start the API (local package)
1. Extract the **entire** `HubLink-PT5-Local-Server-Windows-x64.zip`.
2. Double-click `Start-HubLink.cmd` and keep the window open
   (use `Start-HubLink-5081.cmd` if port 5080 is busy, then set the port in the config below).
3. Check in a browser: `http://127.0.0.1:5080/api/shipments?branchCode=BR-001` (5 shipments).

## 3. Configure the app (no code edits)
Edit `HubLink/appsettings.json` (copied next to the .exe on build):

| Key | Default | Meaning |
|---|---|---|
| `BaseUrl` | `http://127.0.0.1:5080` | Service address (use the instructor's LAN address if hosted) |
| `BranchCode` | `BR-001` | Branch identifier (`BR-001`, `BR-002`, `BR-003`, `BR-999` = empty) |
| `EndpointPath` | `/api/shipments` | Normal endpoint |
| `ExtraQuery` | *(empty)* | Extra query string, e.g. `mode=server-error` |
| `TimeoutSeconds` | `8` | Client timeout (must be < 10 to test `mode=delay`) |

Environment variables override the file: `HUBLINK_BASE_URL`, `HUBLINK_BRANCH`,
`HUBLINK_ENDPOINT`, `HUBLINK_QUERY`, `HUBLINK_TIMEOUT`.

To test failure modes set `EndpointPath` to `/api/test/shipments` and `ExtraQuery` to one of
`mode=empty`, `mode=bad-request`, `mode=server-error`, `mode=invalid-json`, `mode=delay`.
**Restore** `/api/shipments` and an empty `ExtraQuery` afterwards. The window header always
shows the exact request URL in use.

## 4. Build and run
```
cd HubLink
dotnet restore
dotnet run
```

## 5. Using the app
- Data loads on start. **Refresh** reloads; **Retry** (in the red error banner) does the same.
- **Filter by status** changes only the visible list (no new HTTP request).
- The **summary** always covers all retrieved shipments for the branch.
- **Export to CSV...** writes exactly the displayed rows (columns: TrackingNumber, Origin,
  Destination, Status, LastUpdatedUtc) with RFC 4180 quoting, UTF-8 with BOM.

## 6. Structure
```
Models/      Shipment (app model), DTOs mirroring the JSON, status constants
Services/    HubLinkSettings, ShipmentService (HttpClient + JSON + validation),
             CsvExporter, exceptions/interfaces
ViewModels/  MainWindowViewModel (state, commands, filter, summary, export flow)
Views/       MainWindow.axaml (+ code-behind: initial load trigger and save dialog only)
```

## 7. Acknowledgment
This project was drafted with AI assistance (Claude, Anthropic). The team reviewed, built,
tested and is responsible for the submission.
