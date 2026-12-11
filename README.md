# RouteWatch | ITSD81 Performance Task 6

RouteWatch is a Windows desktop app for browsing shipments by branch, refreshing from HubLink, and exporting the displayed rows as CSV. A local SQLite database keeps saved records available across sessions and when the service is unreachable. Branch totals include all saved records for the loaded branch and stay constant as you change the status filter.

## Build and test

Use Windows x64 with the .NET 10 SDK. Open `RouteWatch.sln` in Visual Studio, or run these commands from the solution directory in PowerShell.

```powershell
dotnet restore .\RouteWatch.sln
dotnet build .\RouteWatch.sln -c Release --no-restore
dotnet test .\RouteWatch.sln -c Release --no-build
dotnet run --project .\RouteWatch.Desktop
```

The tests use fake HTTP responses and independent temporary SQLite databases. See [Test and verification record](TEST-VERIFICATION.md) for the results.

## Configure and use

1. In the instructor's extracted student package, open `HubLink-Local-Server` and double-click `Start-HubLink.cmd`. Keep its window open while refreshing. If port 5080 is occupied, use `Start-HubLink-5081.cmd`.
2. Open RouteWatch. Use `http://127.0.0.1:5080` as **Service address** and `BR-001` as **Branch code**. If you used the alternate launcher, use port 5081. To set startup defaults, edit `ApiBaseAddress` and `DefaultBranch` in the `appsettings.json` beside the executable.
3. Select **Refresh from service** to synchronize, or **Load saved** to browse locally. To switch branches, enter the new code and select either action. The app labels the loaded branch above the table.
4. Choose a status to filter the table. Use **Export CSV** to save the rows currently shown.

The database is stored in `%LOCALAPPDATA%\RouteWatch-Student\shipments.db`. The HubLink service is provided in the instructor's package.

## Publish and launch

```powershell
dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj `
    -c Release -r win-x64 --self-contained true -o .\publish\win-x64
```

Extract the entire Windows x64 release ZIP into one folder and double-click `RouteWatch.Desktop.exe`. The published app includes the required .NET runtime and native dependencies. Keep the files together, including `appsettings.json`.

## Pair and acknowledgments

- Pair members — **[Enter both students' full names before submitting]**
- The instructor supplied the RouteWatch starter, HubLink local service, fixtures, and test specifications. OpenAI Codex assisted with the repairs, xUnit tests, verification, publishing, and documentation.
