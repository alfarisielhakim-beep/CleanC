<div align="center">

<img src="CleanC_logo.png" alt="CleanC Logo" width="104" height="104" />

# CleanC

**Portable multi-disk safe cache cleaner for Windows.**  
Single ~115 KB executable. Zero dependencies. No installer. No registry edits.

[![Release](https://img.shields.io/github/v/release/alfarisielhakim-beep/CleanC?style=flat-square&color=10b981)](https://github.com/alfarisielhakim-beep/CleanC/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0f172a?style=flat-square)](https://github.com/alfarisielhakim-beep/CleanC/releases/latest)
[![Size](https://img.shields.io/badge/Portable%20EXE-~115%20KB-334155?style=flat-square)](https://github.com/alfarisielhakim-beep/CleanC/releases/latest/download/CleanC.exe)
[![License](https://img.shields.io/badge/License-MIT-475569?style=flat-square)](LICENSE)

<br />

<a href="https://github.com/alfarisielhakim-beep/CleanC/releases/latest/download/CleanC.exe">
  <img src="https://img.shields.io/badge/Download%20CleanC.exe%20(v1.2.1)-10b981?style=for-the-badge&logo=windows&logoColor=white" alt="Download CleanC.exe" />
</a>

[All Releases](https://github.com/alfarisielhakim-beep/CleanC/releases) · [Direct EXE Download](https://github.com/alfarisielhakim-beep/CleanC/releases/latest/download/CleanC.exe) · [Portable ZIP](https://github.com/alfarisielhakim-beep/CleanC/releases/latest/download/CleanC-portable.zip) · [Build from Source](#build-from-source)

> **Catatan Windows SmartScreen:** Karena aplikasi ini portable & belum memiliki sertifikat berbayar, jika muncul *"Windows protected your PC"*, klik **More info -> Run anyway**, atau klik kanan `CleanC.exe` -> **Properties** -> centang **Unblock**.

</div>

---

## Preview

| Dark Mode (System Drive `C:`) | Light Mode (Secondary Drive `D:`) |
| :---: | :---: |
| ![CleanC Dark Mode](assets/preview-dark.png) | ![CleanC Light Mode](assets/preview-light.png) |

---

## Highlights

- **Multi-Disk Support**: Automatically detects all ready local and removable drives (`C:`, `D:`, `E:`, external SSD/USB) with per-drive storage telemetry and tailored safe targets.
- **Safe by Design**: Only removes cache and temporary files. Browser logins, cookies, history, bookmarks, personal documents, and active locked files are never touched. Skips symlinks and junction reparse points.
- **Live Storage Telemetry**: Displays real free space, used percentage, and reclaimable cache size in a 3-segment drive meter.
- **Instant Refresh**: Press `F5`, `Ctrl+R`, or click **Refresh (F5)** to rescan drives, capacities, and cache totals.
- **Light & Dark Theme**: Instant toggle with Windows 11 native title bar dark/light sync.
- **Admin Mode On Demand**: Runs without elevation by default; click **Mode Admin** when you want deeper cleanup for `C:\Windows\Temp`, Windows Update cache, and Prefetch.

---

## What Gets Cleaned

### System Drive (`C:`)
| Category | Targets | Default |
| :--- | :--- | :---: |
| **User Temp** | `%TEMP%` | Checked |
| **Windows Temp** | `C:\Windows\Temp` | Checked |
| **Recycle Bin** | Drive `C:` Recycle Bin | Checked |
| **Browser Cache** | Chrome, Edge, Brave, Opera, Vivaldi, Firefox (cache only; logins & bookmarks untouched) | Checked |
| **DirectX & GPU Shader Cache** | `D3DSCache`, NVIDIA `DXCache`/`GLCache`, AMD `DxCache`/`GLCache` | Checked |
| **Thumbnail Cache** | Explorer `thumbcache_*.db` | Checked |
| **Crash Dumps & Error Reports** | `CrashDumps`, Windows Error Reporting (`WER`) | Checked |
| **Desktop App Cache** | VS Code, Discord, Spotify, and Steam `htmlcache` | Checked |
| **App Updater Pending** | Leftover pending installers inside `%LOCALAPPDATA%\*-updater\pending` | Checked |
| **Windows Update, Prefetch & Logs** | `SoftwareDistribution\Download`, `DeliveryOptimization`, `Prefetch`, `Windows\Logs` (Admin) | Checked |
| **Dev Package Cache** | Python (`pip`, `uv`), `npm-cache`, `Yarn\Cache` | Optional |

### Other Drives (`D:`, `E:`, Removable)
| Category | Targets | Default |
| :--- | :--- | :---: |
| **Recycle Bin** | Per-drive Recycle Bin | Checked |
| **Temp & Cache Folders** | `\Temp`, `\tmp`, `\Cache`, `\.cache` | Checked |
| **Media & Video Scratch Cache** | Adobe Media Cache, DaVinci `CacheClip`, CapCut Cache | Checked |
| **Game & Launcher Shader Cache** | Steam `shadercache`, `httpcache` | Checked |
| **Explorer Junk Files** | `Thumbs.db`, `.DS_Store`, `*.tmp` (shallow safe scan, max 3 levels) | Checked |

---

## Keyboard Shortcuts & CLI Mode

| Shortcut / Flag | Action |
| :--- | :--- |
| `F5` or `Ctrl+R` | Refresh drive list, storage telemetry, and cache scan |
| `Tab` / `Space` / `Enter` | Navigate and toggle categories without a mouse |
| `CleanC.exe --instant` | Clean all default-checked safe targets across all drives and show summary popup |
| `CleanC.exe --silent` | Clean all default-checked safe targets across all drives silently with no UI |

---

## Build from Source

No external SDK required. Works on any Windows 10/11 machine with built-in .NET Framework 4 (`csc.exe`):

```powershell
git clone https://github.com/alfarisielhakim-beep/CleanC.git
cd CleanC
.\build.ps1
```

This compiles a standalone `CleanC.exe` with the embedded multi-resolution `CleanC.ico`.

---

## License

MIT License. See [LICENSE](LICENSE) for details.
