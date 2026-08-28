# LEVEL

Personal two-year development planner for a teenager. Open `LevelUp.sln` in Visual Studio 2022 (not the Windows `.lnk` shortcut) or run `dotnet build` from this folder.

Requires **.NET 9 SDK** (`global.json` pins `9.0.304`, roll-forward latest feature). The WPF UI (`LevelUp.UI`) is Windows-only.

The application uses JSON locally by default:

`%LOCALAPPDATA%\LevelUp\Data\levelup.json`

See `docs/SQL_SERVER_SETUP.md` for the compatible SQL Server Express schema and migration path.

## Second PC / restore

The GitHub copy is the source tree from `H:\ProjectNEO\LevelUp-icon-settings-update`. Runtime state does **not** live in the repo:

1. Open `LevelUp.sln` (the old `.lnk` pointed at `desktop-rleblmk` and will not work on another machine).
2. To keep progress from the first PC, copy `%LOCALAPPDATA%\LevelUp\Data\levelup.json` (and `.bak` if present).
3. Optional AI key: Visual Studio User Secrets id `8d9d4aa0-92ef-4c43-a874-1df8560dfd3b`.
4. On first launch after this restore, missing icon catalog rows (Ukrainian / German / Gaming) are added from `icons.png`.
