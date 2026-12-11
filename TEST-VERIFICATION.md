# RouteWatch test and verification record

Verified December 11, 2026 on Windows x64 using .NET SDK 10.0.401 and the instructor's local HubLink service.

## Automated checks

Command used from the solution directory:

```powershell
dotnet test .\RouteWatch.sln -c Release --logger 'trx;LogFileName=routewatch.trx' --logger 'console;verbosity=normal'
```

The Release build succeeded. xUnit reported **9 passed, 0 failed, 0 skipped**, including all eight assessed cases and one starter example. The assessed cases use fake HTTP responses and separate file-backed SQLite databases.

| Case | Result | What was verified |
| --- | --- | --- |
| TC-01 | Pass | The request used BR-001. Both shipments retained all fields and UTC timestamps. A foreign-branch payload was rejected and saved data stayed unchanged. |
| TC-02 | Pass | HTTP 503 reported failure despite a valid empty body. The saved rows and their values stayed unchanged. |
| TC-03 | Pass | A malformed JSON body reported invalid data. Previously saved rows and their values stayed unchanged. |
| TC-04 | Pass | Repeated sync retained row IDs without duplicates. The update changed an existing row, added a new row, and retained the omitted row. An empty response preserved the resulting set. |
| TC-05 | Pass | BR-001 and BR-002 retained their own TRACK-01 records. Branch-specific filters and summaries agreed with the selected branch. |
| TC-06 | Pass | InTransit displayed one row while the summary still counted both shipments. All restored both rows. |
| TC-07 | Pass | Exported the displayed subset through the app's export command. A CSV parser verified the exact headers, single exported row, comma, quotation marks, embedded newline, and UTC timestamp. |
| TC-08 | Pass | A new service using the same SQLite file read both saved shipments with their original field values. |

## Manual acceptance

| Case | Result | Observations |
| --- | --- | --- |
| MA-01 | Pass | Started HubLink on port 5080 and ran the delayed BR-001 refresh in the published app. The loading message and working indicator appeared. Refresh was disabled while the status filter could still be opened and closed. The delay completed successfully with five rows. After clearing the delay option and stopping HubLink, a normal refresh reported a connection failure and kept all five saved rows visible. |
| MA-02 | Pass | Published for `win-x64` with `--self-contained true` and launched the executable directly outside Visual Studio. The app read the packaged service address and branch defaults. Restarting the app while HubLink was stopped loaded all five saved rows from SQLite. InTransit showed two rows while the branch total stayed at five. The CSV save dialog opened and was cancelled. TC-07 verified saving and parsing the exported file. |

The archive includes all 243 files from the publish output. The running process loaded `hostfxr.dll`, `hostpolicy.dll`, `coreclr.dll`, and `e_sqlite3.dll` from the release folder. The package also includes `appsettings.json` and the Skia native library. A separate Windows machine without .NET was unavailable for the optional additional check.

Release file: `RouteWatch-win-x64.zip`

SHA-256: `4B7DC3FB30E31E468A01CE793CAAE36854C5F65CF61F5E9BE0FA3CDCF538606E`
