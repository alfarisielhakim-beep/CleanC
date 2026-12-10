# CleanC

Portable Disk C safe cache cleaner for Windows. Single executable (~108 KB), zero dependencies, built with .NET Framework 4 WinForms.

![CleanC Logo](CleanC_logo.png)

## Features

- **Safe Cache Only**: Cleans `%TEMP%`, `C:\Windows\Temp`, Recycle Bin, browser caches (Chrome, Edge, Brave, Opera, Vivaldi, Firefox without touching logins/cookies/bookmarks), DirectX/GPU shader caches, Thumbnail cache, Crash Dumps/WER, desktop app caches (VS Code, Discord, Spotify), Windows Update/Prefetch, and optional dev caches (`npm`, `pip`, `Yarn`).
- **Storage Telemetry**: Live Disk C free space, used percentage, and reclaimable cache meter.
- **Refresh (`F5` / `Ctrl+R`)**: Rescan all categories and drive capacity on demand.
- **Light & Dark Theme**: Instant theme toggle with native Windows 11 title bar sync.
- **Instant CLI Mode**: Run `CleanC.exe --instant` or `CleanC.exe --silent` for headless cleanup.

## Build from Source

Requires Windows with .NET Framework 4 (`csc.exe`):

```powershell
.\build.ps1
```
