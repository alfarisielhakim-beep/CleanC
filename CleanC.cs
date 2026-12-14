using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CleanC
{
    static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern uint SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        public struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        public const uint SHERB_NOCONFIRMATION = 0x00000001;
        public const uint SHERB_NOPROGRESSUI = 0x00000002;
        public const uint SHERB_NOSOUND = 0x00000004;

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }

    public sealed class ThemePalette
    {
        public bool IsDark;
        public Color Canvas;
        public Color Surface;
        public Color SurfaceHover;
        public Color BarBg;
        public Color Border;
        public Color TextPrimary;
        public Color TextSecondary;
        public Color Accent;
        public Color AccentHover;
        public Color AccentText;
        public Color UsedBar;
        public Color WarnBar;
        public Color DangerBar;
        public Color TrackBg;
        public Color FocusRing;

        public static ThemePalette Dark()
        {
            return new ThemePalette
            {
                IsDark = true,
                Canvas = Color.FromArgb(12, 16, 22),
                Surface = Color.FromArgb(20, 27, 36),
                SurfaceHover = Color.FromArgb(27, 36, 48),
                BarBg = Color.FromArgb(15, 20, 28),
                Border = Color.FromArgb(38, 49, 64),
                TextPrimary = Color.FromArgb(241, 245, 249),
                TextSecondary = Color.FromArgb(148, 163, 184),
                Accent = Color.FromArgb(16, 185, 129),
                AccentHover = Color.FromArgb(5, 150, 105),
                AccentText = Color.FromArgb(6, 24, 18),
                UsedBar = Color.FromArgb(71, 85, 105),
                WarnBar = Color.FromArgb(217, 119, 6),
                DangerBar = Color.FromArgb(220, 38, 38),
                TrackBg = Color.FromArgb(30, 41, 56),
                FocusRing = Color.FromArgb(52, 211, 153)
            };
        }

        public static ThemePalette Light()
        {
            return new ThemePalette
            {
                IsDark = false,
                Canvas = Color.FromArgb(244, 246, 249),
                Surface = Color.FromArgb(255, 255, 255),
                SurfaceHover = Color.FromArgb(241, 245, 249),
                BarBg = Color.FromArgb(250, 251, 253),
                Border = Color.FromArgb(214, 222, 232),
                TextPrimary = Color.FromArgb(15, 23, 42),
                TextSecondary = Color.FromArgb(71, 85, 105),
                Accent = Color.FromArgb(5, 150, 105),
                AccentHover = Color.FromArgb(4, 120, 87),
                AccentText = Color.FromArgb(255, 255, 255),
                UsedBar = Color.FromArgb(148, 163, 184),
                WarnBar = Color.FromArgb(217, 119, 6),
                DangerBar = Color.FromArgb(220, 38, 38),
                TrackBg = Color.FromArgb(226, 232, 240),
                FocusRing = Color.FromArgb(5, 150, 105)
            };
        }
    }

    public class CleanTarget
    {
        public string Name;
        public string Description;
        public bool DefaultChecked;
        public bool IsRecycleBin;
        public string RecycleRoot;
        public bool NeedsAdmin;
        public bool ShallowPatternScan;
        public List<string> Directories = new List<string>();
        public List<string> FilePatterns = new List<string>();
        public long ScannedBytes;
        public int ScannedFiles;
    }

    public class CleanResult
    {
        public long BytesFreed;
        public int FilesDeleted;
        public int FilesSkipped;
    }

    public static class CleanerEngine
    {
        public static bool IsAdmin()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                {
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        public static List<DriveInfo> GetAvailableDrives()
        {
            var list = new List<DriveInfo>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    if (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable)
                    {
                        list.Add(d);
                    }
                }
            }
            catch { }
            return list;
        }

        public static string GetSystemDriveRoot()
        {
            try { return Path.GetPathRoot(Environment.SystemDirectory); }
            catch { return "C:\\"; }
        }

        public static List<CleanTarget> BuildTargetsForDrive(string driveRoot)
        {
            string sysRoot = GetSystemDriveRoot();
            if (string.Equals(driveRoot, sysRoot, StringComparison.OrdinalIgnoreCase))
            {
                return BuildSystemDriveTargets(driveRoot);
            }
            return BuildSecondaryDriveTargets(driveRoot);
        }

        private static List<CleanTarget> BuildSystemDriveTargets(string driveRoot)
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string userTemp = Path.GetTempPath();
            string letter = driveRoot.TrimEnd('\\');

            var targets = new List<CleanTarget>();

            var tUserTemp = new CleanTarget
            {
                Name = "User Temp (%TEMP%)",
                Description = "File sementara aplikasi dan sisa installer",
                DefaultChecked = true
            };
            tUserTemp.Directories.Add(userTemp);
            targets.Add(tUserTemp);

            var tWinTemp = new CleanTarget
            {
                Name = "Windows Temp",
                Description = Path.Combine(winDir, "Temp") + " (butuh Admin untuk akses penuh)",
                DefaultChecked = true,
                NeedsAdmin = true
            };
            tWinTemp.Directories.Add(Path.Combine(winDir, "Temp"));
            targets.Add(tWinTemp);

            targets.Add(new CleanTarget
            {
                Name = "Recycle Bin (" + letter + ")",
                Description = "Kosongkan tempat sampah di drive " + letter,
                DefaultChecked = true,
                IsRecycleBin = true,
                RecycleRoot = driveRoot
            });

            // Browser targets are restricted to cache directories so cookies, logins, and bookmarks stay intact.
            var tBrowser = new CleanTarget
            {
                Name = "Cache Browser",
                Description = "Chrome, Edge, Brave, Opera, Firefox (login dan bookmark aman)",
                DefaultChecked = true
            };
            string[] chromiumRoots = new[]
            {
                Path.Combine(localApp, @"Google\Chrome\User Data"),
                Path.Combine(localApp, @"Microsoft\Edge\User Data"),
                Path.Combine(localApp, @"BraveSoftware\Brave-Browser\User Data"),
                Path.Combine(localApp, @"Vivaldi\User Data"),
                Path.Combine(appData, @"Opera Software\Opera Stable"),
                Path.Combine(appData, @"Opera Software\Opera GX Stable")
            };
            string[] chromiumCacheSubs = new[]
            {
                @"Cache\Cache_Data", "Cache", "Code Cache", "GPUCache",
                "DawnCache", "GrShaderCache", "ShaderCache", @"Service Worker\CacheStorage"
            };
            foreach (var root in chromiumRoots)
            {
                if (!Directory.Exists(root)) continue;
                var profileDirs = new List<string> { root };
                try
                {
                    foreach (var d in Directory.GetDirectories(root))
                    {
                        string bn = Path.GetFileName(d);
                        if (bn.Equals("Default", StringComparison.OrdinalIgnoreCase) ||
                            bn.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
                        {
                            profileDirs.Add(d);
                        }
                    }
                }
                catch { }

                foreach (var p in profileDirs)
                {
                    foreach (var sub in chromiumCacheSubs)
                    {
                        string full = Path.Combine(p, sub);
                        if (Directory.Exists(full)) tBrowser.Directories.Add(full);
                    }
                }
            }
            string ffProfiles = Path.Combine(localApp, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(ffProfiles))
            {
                try
                {
                    foreach (var p in Directory.GetDirectories(ffProfiles))
                    {
                        string c2 = Path.Combine(p, "cache2");
                        if (Directory.Exists(c2)) tBrowser.Directories.Add(c2);
                    }
                }
                catch { }
            }
            targets.Add(tBrowser);

            var tShader = new CleanTarget
            {
                Name = "DirectX & GPU Shader Cache",
                Description = "Cache kompilasi shader DirectX, NVIDIA, dan AMD",
                DefaultChecked = true
            };
            tShader.Directories.Add(Path.Combine(localApp, "D3DSCache"));
            tShader.Directories.Add(Path.Combine(localApp, @"NVIDIA\DXCache"));
            tShader.Directories.Add(Path.Combine(localApp, @"NVIDIA\GLCache"));
            tShader.Directories.Add(Path.Combine(localApp, @"AMD\DxCache"));
            tShader.Directories.Add(Path.Combine(localApp, @"AMD\GLCache"));
            targets.Add(tShader);

            var tThumb = new CleanTarget
            {
                Name = "Windows Thumbnail Cache",
                Description = "Cache pratinjau gambar di File Explorer",
                DefaultChecked = true
            };
            tThumb.FilePatterns.Add(Path.Combine(localApp, @"Microsoft\Windows\Explorer") + "|thumbcache_*.db");
            targets.Add(tThumb);

            var tCrash = new CleanTarget
            {
                Name = "Crash Dumps & Error Reports",
                Description = "Log error Windows dan dump aplikasi crash",
                DefaultChecked = true
            };
            tCrash.Directories.Add(Path.Combine(localApp, "CrashDumps"));
            tCrash.Directories.Add(Path.Combine(progData, @"Microsoft\Windows\WER\ReportArchive"));
            tCrash.Directories.Add(Path.Combine(progData, @"Microsoft\Windows\WER\ReportQueue"));
            tCrash.Directories.Add(Path.Combine(progData, @"Microsoft\Windows\WER\Temp"));
            tCrash.Directories.Add(Path.Combine(localApp, @"Microsoft\Windows\WER\ReportArchive"));
            tCrash.Directories.Add(Path.Combine(localApp, @"Microsoft\Windows\WER\ReportQueue"));
            targets.Add(tCrash);

            var tApps = new CleanTarget
            {
                Name = "Cache Aplikasi Desktop",
                Description = "Cache internal VS Code, Discord, Spotify, dan Steam",
                DefaultChecked = true
            };
            tApps.Directories.Add(Path.Combine(appData, @"Code\Cache"));
            tApps.Directories.Add(Path.Combine(appData, @"Code\CachedData"));
            tApps.Directories.Add(Path.Combine(appData, @"Code\GPUCache"));
            tApps.Directories.Add(Path.Combine(appData, @"discord\Cache\Cache_Data"));
            tApps.Directories.Add(Path.Combine(appData, @"discord\Code Cache"));
            tApps.Directories.Add(Path.Combine(appData, @"discord\GPUCache"));
            tApps.Directories.Add(Path.Combine(localApp, @"Spotify\Data"));
            tApps.Directories.Add(Path.Combine(localApp, @"Spotify\Storage"));
            tApps.Directories.Add(Path.Combine(localApp, @"Steam\htmlcache"));
            targets.Add(tApps);

            var tUpdaters = new CleanTarget
            {
                Name = "Sisa Installer Updater Aplikasi",
                Description = "File setup pending di folder *-updater (Electron apps)",
                DefaultChecked = true
            };
            try
            {
                foreach (var dir in Directory.GetDirectories(localApp, "*-updater"))
                {
                    string pending = Path.Combine(dir, "pending");
                    if (Directory.Exists(pending)) tUpdaters.Directories.Add(pending);
                }
            }
            catch { }
            targets.Add(tUpdaters);

            var tWinUpd = new CleanTarget
            {
                Name = "Windows Update, Prefetch & Logs",
                Description = "Sisa Windows Update, Prefetch, dan Windows\\Logs (butuh Admin)",
                DefaultChecked = true,
                NeedsAdmin = true
            };
            tWinUpd.Directories.Add(Path.Combine(winDir, @"SoftwareDistribution\Download"));
            tWinUpd.Directories.Add(Path.Combine(winDir, @"SoftwareDistribution\DeliveryOptimization"));
            tWinUpd.Directories.Add(Path.Combine(winDir, "Prefetch"));
            tWinUpd.Directories.Add(Path.Combine(winDir, "Logs"));
            targets.Add(tWinUpd);

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var tDev = new CleanTarget
            {
                Name = "Dev Package Cache (Opsional)",
                Description = "Cache paket Python (pip, uv), npm, dan Yarn",
                DefaultChecked = false
            };
            tDev.Directories.Add(Path.Combine(localApp, @"pip\cache"));
            tDev.Directories.Add(Path.Combine(userProfile, @".cache\pip"));
            tDev.Directories.Add(Path.Combine(localApp, @"uv\cache"));
            tDev.Directories.Add(Path.Combine(userProfile, @".cache\uv"));
            tDev.Directories.Add(Path.Combine(localApp, "npm-cache"));
            tDev.Directories.Add(Path.Combine(appData, "npm-cache"));
            tDev.Directories.Add(Path.Combine(localApp, @"Yarn\Cache"));
            targets.Add(tDev);

            return targets;
        }

        private static List<CleanTarget> BuildSecondaryDriveTargets(string driveRoot)
        {
            string letter = driveRoot.TrimEnd('\\');
            var targets = new List<CleanTarget>();

            targets.Add(new CleanTarget
            {
                Name = "Recycle Bin (" + letter + ")",
                Description = "Kosongkan tempat sampah khusus di drive " + letter,
                DefaultChecked = true,
                IsRecycleBin = true,
                RecycleRoot = driveRoot
            });

            var tTemp = new CleanTarget
            {
                Name = "Folder Temp & Cache (" + letter + ")",
                Description = letter + "\\Temp, " + letter + "\\tmp, " + letter + "\\Cache, " + letter + "\\.cache",
                DefaultChecked = true
            };
            tTemp.Directories.Add(Path.Combine(driveRoot, "Temp"));
            tTemp.Directories.Add(Path.Combine(driveRoot, "tmp"));
            tTemp.Directories.Add(Path.Combine(driveRoot, "Cache"));
            tTemp.Directories.Add(Path.Combine(driveRoot, ".cache"));
            targets.Add(tTemp);

            var tMedia = new CleanTarget
            {
                Name = "Media & Video Scratch Cache",
                Description = "Adobe Media Cache, DaVinci CacheClip, dan CapCut Cache di " + letter,
                DefaultChecked = true
            };
            tMedia.Directories.Add(Path.Combine(driveRoot, "Media Cache"));
            tMedia.Directories.Add(Path.Combine(driveRoot, "Media Cache Files"));
            tMedia.Directories.Add(Path.Combine(driveRoot, @"Adobe\Common\Media Cache Files"));
            tMedia.Directories.Add(Path.Combine(driveRoot, @"Adobe\Common\Media Cache"));
            tMedia.Directories.Add(Path.Combine(driveRoot, "CacheClip"));
            tMedia.Directories.Add(Path.Combine(driveRoot, @"CapCut\Cache"));
            targets.Add(tMedia);

            var tGame = new CleanTarget
            {
                Name = "Game & Launcher Shader Cache",
                Description = "Steam shadercache, httpcache, dan log launcher di " + letter,
                DefaultChecked = true
            };
            tGame.Directories.Add(Path.Combine(driveRoot, @"SteamLibrary\steamapps\shadercache"));
            tGame.Directories.Add(Path.Combine(driveRoot, @"Steam\steamapps\shadercache"));
            tGame.Directories.Add(Path.Combine(driveRoot, @"Steam\appcache\httpcache"));
            tGame.Directories.Add(Path.Combine(driveRoot, @"Games\Steam\steamapps\shadercache"));
            targets.Add(tGame);

            var tJunk = new CleanTarget
            {
                Name = "File Sampah Explorer (Thumbs.db, .DS_Store, *.tmp)",
                Description = "File thumbnail tersembunyi dan sisa .tmp di folder " + letter + " (maks 3 tingkat)",
                DefaultChecked = true,
                ShallowPatternScan = true
            };
            tJunk.FilePatterns.Add(driveRoot + "|Thumbs.db");
            tJunk.FilePatterns.Add(driveRoot + "|.DS_Store");
            tJunk.FilePatterns.Add(driveRoot + "|*.tmp");
            targets.Add(tJunk);

            return targets;
        }

        // Skip symlinks and junctions so traversal never escapes into user or system directories.
        private static bool IsReparsePoint(string path)
        {
            try
            {
                return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
            }
            catch { return true; }
        }

        private static bool IsSystemSkipFolder(string dirPath)
        {
            string name = Path.GetFileName(dirPath);
            if (string.IsNullOrEmpty(name)) return false;
            return name.Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Windows", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Program Files", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Program Files (x86)", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("WindowsApps", StringComparison.OrdinalIgnoreCase);
        }

        public static void ScanTarget(CleanTarget target)
        {
            long bytes = 0;
            int files = 0;

            if (target.IsRecycleBin)
            {
                try
                {
                    var info = new NativeMethods.SHQUERYRBINFO();
                    info.cbSize = Marshal.SizeOf(typeof(NativeMethods.SHQUERYRBINFO));
                    string root = string.IsNullOrEmpty(target.RecycleRoot) ? "C:\\" : target.RecycleRoot;
                    if (NativeMethods.SHQueryRecycleBin(root, ref info) == 0)
                    {
                        bytes = info.i64Size;
                        files = (int)Math.Min(int.MaxValue, info.i64NumItems);
                    }
                }
                catch { }
                target.ScannedBytes = bytes;
                target.ScannedFiles = files;
                return;
            }

            foreach (var dir in target.Directories.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!Directory.Exists(dir) || IsReparsePoint(dir)) continue;
                ScanDirRecursive(dir, ref bytes, ref files);
            }

            foreach (var pat in target.FilePatterns)
            {
                var parts = pat.Split('|');
                if (parts.Length != 2 || !Directory.Exists(parts[0])) continue;
                if (target.ShallowPatternScan)
                {
                    ScanPatternShallow(parts[0], parts[1], 0, 3, ref bytes, ref files);
                }
                else
                {
                    try
                    {
                        foreach (var f in Directory.GetFiles(parts[0], parts[1]))
                        {
                            try
                            {
                                bytes += new FileInfo(f).Length;
                                files++;
                            }
                            catch { }
                        }
                    }
                    catch { }
                }
            }

            target.ScannedBytes = bytes;
            target.ScannedFiles = files;
        }

        private static void ScanPatternShallow(string dir, string pattern, int depth, int maxDepth, ref long bytes, ref int files)
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir, pattern))
                {
                    try
                    {
                        bytes += new FileInfo(f).Length;
                        files++;
                    }
                    catch { }
                }
            }
            catch { }

            if (depth >= maxDepth) return;
            try
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    if (IsReparsePoint(sub) || IsSystemSkipFolder(sub)) continue;
                    ScanPatternShallow(sub, pattern, depth + 1, maxDepth, ref bytes, ref files);
                }
            }
            catch { }
        }

        private static void ScanDirRecursive(string dir, ref long bytes, ref int files)
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir))
                {
                    try
                    {
                        bytes += new FileInfo(f).Length;
                        files++;
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    if (IsReparsePoint(sub)) continue;
                    ScanDirRecursive(sub, ref bytes, ref files);
                }
            }
            catch { }
        }

        public static CleanResult CleanTargetItem(CleanTarget target)
        {
            var res = new CleanResult();

            if (target.IsRecycleBin)
            {
                long before = target.ScannedBytes;
                int beforeFiles = target.ScannedFiles;
                try
                {
                    string root = string.IsNullOrEmpty(target.RecycleRoot) ? "C:\\" : target.RecycleRoot;
                    uint hr = NativeMethods.SHEmptyRecycleBin(
                        IntPtr.Zero,
                        root,
                        NativeMethods.SHERB_NOCONFIRMATION |
                        NativeMethods.SHERB_NOPROGRESSUI |
                        NativeMethods.SHERB_NOSOUND);
                    if (hr == 0)
                    {
                        res.BytesFreed += before;
                        res.FilesDeleted += beforeFiles;
                    }
                }
                catch { }
                return res;
            }

            foreach (var dir in target.Directories.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!Directory.Exists(dir) || IsReparsePoint(dir)) continue;
                CleanDirContents(dir, false, res);
            }

            foreach (var pat in target.FilePatterns)
            {
                var parts = pat.Split('|');
                if (parts.Length != 2 || !Directory.Exists(parts[0])) continue;
                if (target.ShallowPatternScan)
                {
                    CleanPatternShallow(parts[0], parts[1], 0, 3, res);
                }
                else
                {
                    try
                    {
                        foreach (var f in Directory.GetFiles(parts[0], parts[1]))
                        {
                            TryDeleteFile(f, res);
                        }
                    }
                    catch { }
                }
            }

            return res;
        }

        private static void CleanPatternShallow(string dir, string pattern, int depth, int maxDepth, CleanResult res)
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir, pattern))
                {
                    TryDeleteFile(f, res);
                }
            }
            catch { }

            if (depth >= maxDepth) return;
            try
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    if (IsReparsePoint(sub) || IsSystemSkipFolder(sub)) continue;
                    CleanPatternShallow(sub, pattern, depth + 1, maxDepth, res);
                }
            }
            catch { }
        }

        private static void CleanDirContents(string dir, bool removeSelf, CleanResult res)
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir))
                {
                    TryDeleteFile(f, res);
                }
            }
            catch { }

            try
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    if (IsReparsePoint(sub)) continue;
                    CleanDirContents(sub, true, res);
                }
            }
            catch { }

            if (removeSelf)
            {
                try { Directory.Delete(dir, false); } catch { }
            }
        }

        private static void TryDeleteFile(string path, CleanResult res)
        {
            try
            {
                var fi = new FileInfo(path);
                if (!fi.Exists) return;
                long len = fi.Length;
                if ((fi.Attributes & FileAttributes.ReadOnly) != 0)
                {
                    fi.Attributes &= ~FileAttributes.ReadOnly;
                }
                fi.Delete();
                res.BytesFreed += len;
                res.FilesDeleted++;
            }
            catch
            {
                res.FilesSkipped++;
            }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double val = bytes;
            int idx = 0;
            while (val >= 1024 && idx < units.Length - 1)
            {
                val /= 1024;
                idx++;
            }
            return string.Format("{0:0.##} {1}", val, units[idx]);
        }
    }

    public class StorageMeterControl : Control
    {
        public long TotalBytes;
        public long UsedBytes;
        public long ReclaimableBytes;
        public ThemePalette Theme;

        public StorageMeterControl()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Theme == null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int barH = 12;
            var trackRect = new Rectangle(0, 0, Math.Max(1, Width - 1), barH);

            using (var trackPath = RoundedRect(trackRect, 6))
            using (var trackBrush = new SolidBrush(Theme.TrackBg))
            {
                g.FillPath(trackBrush, trackPath);

                if (TotalBytes > 0)
                {
                    double usedFrac = Math.Min(1.0, (double)UsedBytes / TotalBytes);
                    double reclaimFrac = Math.Min(usedFrac, (double)ReclaimableBytes / TotalBytes);
                    double solidUsedFrac = Math.Max(0, usedFrac - reclaimFrac);

                    int usedPx = Math.Max(4, (int)Math.Round(trackRect.Width * usedFrac));
                    int solidPx = Math.Max(0, (int)Math.Round(trackRect.Width * solidUsedFrac));

                    Color usedColor = usedFrac > 0.90 ? Theme.DangerBar :
                                      usedFrac > 0.80 ? Theme.WarnBar : Theme.UsedBar;

                    g.SetClip(trackPath);
                    if (solidPx > 0)
                    {
                        using (var b = new SolidBrush(usedColor))
                            g.FillRectangle(b, 0, 0, solidPx, barH);
                    }
                    if (usedPx > solidPx)
                    {
                        int recW = Math.Max(3, usedPx - solidPx);
                        using (var b = new SolidBrush(Theme.Accent))
                            g.FillRectangle(b, solidPx, 0, recW, barH);
                    }
                    g.ResetClip();
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class ThinProgressControl : Control
    {
        private int _maximum = 100;
        private int _value;
        public ThemePalette Theme;

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = Math.Max(1, value); Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(_maximum, value)); Invalidate(); }
        }

        public ThinProgressControl()
        {
            DoubleBuffered = true;
            Height = 4;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Theme == null) return;
            using (var tb = new SolidBrush(Theme.TrackBg))
                e.Graphics.FillRectangle(tb, ClientRectangle);
            if (_value > 0 && _maximum > 0)
            {
                int w = (int)Math.Round(Width * ((double)_value / _maximum));
                using (var fb = new SolidBrush(Theme.Accent))
                    e.Graphics.FillRectangle(fb, 0, 0, Math.Max(2, w), Height);
            }
        }
    }

    public class TargetRowControl : Control
    {
        public CleanTarget Target;
        public ThemePalette Theme;
        public bool IsChecked;
        public bool IsScanning;
        public double RelativeWeight;
        public event EventHandler CheckedChanged;

        private bool _hovered;
        private bool _pressed;

        private static readonly Font TitleFont = new Font("Segoe UI Semibold", 9.5f);
        private static readonly Font DescFont = new Font("Segoe UI", 8.2f);
        private static readonly Font SizeFont = new Font("Consolas", 9.5f, FontStyle.Bold);

        public TargetRowControl(CleanTarget target, ThemePalette theme)
        {
            Target = target;
            Theme = theme;
            IsChecked = target.DefaultChecked;
            Height = 52;
            TabStop = true;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleName = target.Name;
            SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        public void SetChecked(bool value, bool fireEvent)
        {
            if (IsChecked == value) return;
            IsChecked = value;
            Invalidate();
            if (fireEvent && CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { _pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_pressed && Enabled)
            {
                _pressed = false;
                if (ClientRectangle.Contains(e.Location)) SetChecked(!IsChecked, true);
                else Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Space || keyData == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                SetChecked(!IsChecked, true);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Theme == null || Target == null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color bg = _pressed ? Theme.SurfaceHover : (_hovered ? Theme.SurfaceHover : Theme.Surface);
            using (var b = new SolidBrush(bg))
                g.FillRectangle(b, ClientRectangle);

            using (var p = new Pen(Theme.Border))
                g.DrawLine(p, 16, Height - 1, Width - 16, Height - 1);

            if (Focused)
            {
                using (var fp = new Pen(Theme.FocusRing, 1.5f))
                    g.DrawRectangle(fp, 2, 2, Width - 5, Height - 5);
            }

            int boxSize = 18;
            int boxX = 18;
            int boxY = (Height - boxSize) / 2;
            var boxRect = new Rectangle(boxX, boxY, boxSize, boxSize);

            if (IsChecked)
            {
                using (var b = new SolidBrush(Enabled ? Theme.Accent : Theme.UsedBar))
                    FillRoundRect(g, b, boxRect, 4);
                using (var pen = new Pen(Theme.AccentText, 2.2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new[]
                    {
                        new PointF(boxX + 4.2f, boxY + 9.2f),
                        new PointF(boxX + 7.6f, boxY + 12.6f),
                        new PointF(boxX + 13.8f, boxY + 5.6f)
                    });
                }
            }
            else
            {
                using (var pen = new Pen(Theme.TextSecondary, 1.5f))
                    DrawRoundRect(g, pen, boxRect, 4);
            }

            int textX = boxX + boxSize + 14;
            int rightColW = 132;
            int textW = Math.Max(80, Width - textX - rightColW - 18);

            Color titleColor = Enabled ? Theme.TextPrimary : Theme.TextSecondary;
            TextRenderer.DrawText(g, Target.Name, TitleFont,
                new Rectangle(textX, 8, textW, 20), titleColor,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, Target.Description, DescFont,
                new Rectangle(textX, 28, textW, 18), Theme.TextSecondary,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            string sizeStr = IsScanning ? "..." : CleanerEngine.FormatBytes(Target.ScannedBytes);
            Color sizeColor = (!IsScanning && IsChecked && Target.ScannedBytes > 0)
                ? Theme.TextPrimary
                : Theme.TextSecondary;

            var sizeRect = new Rectangle(Width - rightColW - 18, 9, rightColW, 20);
            TextRenderer.DrawText(g, sizeStr, SizeFont, sizeRect, sizeColor,
                TextFormatFlags.Right | TextFormatFlags.NoPadding);

            int miniW = 92;
            int miniX = Width - miniW - 18;
            int miniY = 33;
            using (var tb = new SolidBrush(Theme.TrackBg))
                g.FillRectangle(tb, miniX, miniY, miniW, 4);

            if (!IsScanning && Target.ScannedBytes > 0 && RelativeWeight > 0)
            {
                int fillW = Math.Max(3, (int)Math.Round(miniW * Math.Min(1.0, RelativeWeight)));
                using (var fb = new SolidBrush(IsChecked ? Theme.Accent : Theme.UsedBar))
                    g.FillRectangle(fb, miniX + (miniW - fillW), miniY, fillW, 4);
            }
        }

        private static void FillRoundRect(Graphics g, Brush brush, Rectangle r, int radius)
        {
            using (var p = MakeRoundRect(r, radius)) g.FillPath(brush, p);
        }

        private static void DrawRoundRect(Graphics g, Pen pen, Rectangle r, int radius)
        {
            using (var p = MakeRoundRect(r, radius)) g.DrawPath(pen, p);
        }

        private static GraphicsPath MakeRoundRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class MainForm : Form
    {
        private ThemePalette _theme = ThemePalette.Dark();
        private List<DriveInfo> _drives = new List<DriveInfo>();
        private string _activeDriveRoot;
        private List<Button> _driveButtons = new List<Button>();
        private List<CleanTarget> _targets = new List<CleanTarget>();
        private List<TargetRowControl> _rows = new List<TargetRowControl>();

        private Panel _topBar;
        private Label _lblBrand;
        private Label _lblSub;
        private Button _btnRefresh;
        private Button _btnTheme;
        private Button _btnAdmin;

        private Panel _driveBar;
        private FlowLayoutPanel _driveFlow;

        private Panel _heroPanel;
        private Label _lblFreeHero;
        private Label _lblDriveMeta;
        private Label _lblReclaimTitle;
        private Label _lblReclaimValue;
        private StorageMeterControl _meter;
        private Label _lblLegend;

        private Panel _listHeader;
        private Label _lblSectionTitle;
        private Button _btnSelectAll;
        private Button _btnSelectDefault;
        private Panel _listScroll;
        private Panel _rowHost;
        private Label _lblStateBanner;

        private Panel _footer;
        private ThinProgressControl _progress;
        private Button _btnClean;
        private TextBox _logBox;

        private ToolTip _tip = new ToolTip();
        private bool _busy;
        private bool _driveError;

        public MainForm()
        {
            Text = "CleanC | Portable Disk Cache Cleaner";
            Size = new Size(690, 810);
            MinimumSize = new Size(620, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(typeof(MainForm).Assembly.Location); } catch { }

            _drives = CleanerEngine.GetAvailableDrives();
            _activeDriveRoot = _drives.Count > 0 ? _drives[0].Name : CleanerEngine.GetSystemDriveRoot();

            BuildUI();
            RebuildDriveButtons();
            RebuildTargetRows();
            ApplyTheme();
            UpdateDriveTelemetry();

            KeyDown += OnFormKeyDown;
            Shown += async (s, e) => await RunScanAsync();
        }

        private async void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5 || (e.Control && e.KeyCode == Keys.R))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                await RunScanAsync();
            }
        }

        private void BuildUI()
        {
            _topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(20, 0, 20, 0)
            };
            _topBar.Paint += (s, e) =>
            {
                using (var p = new Pen(_theme.Border))
                    e.Graphics.DrawLine(p, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
            };

            var pic = new PictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(20, 14),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            if (Icon != null) pic.Image = Icon.ToBitmap();

            _lblBrand = new Label
            {
                Text = "CleanC",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(62, 10)
            };
            _lblSub = new Label
            {
                Text = "Portable Multi-Disk Safe Cleaner",
                Font = new Font("Segoe UI", 8.2f),
                AutoSize = true,
                Location = new Point(63, 34)
            };

            _btnRefresh = MakeToolbarButton("Refresh (F5)", 108);
            _btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRefresh.Location = new Point(_topBar.Width - 368, 15);
            _btnRefresh.Click += async (s, e) => await RefreshAllAsync();
            _tip.SetToolTip(_btnRefresh, "Scan ulang drive, cache, dan kapasitas disk (F5 atau Ctrl+R)");

            _btnTheme = MakeToolbarButton("Tema: Terang", 104);
            _btnTheme.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnTheme.Location = new Point(_topBar.Width - 252, 15);
            _btnTheme.Click += (s, e) => ToggleTheme();
            _tip.SetToolTip(_btnTheme, "Ubah tampilan antara mode Gelap dan Terang");

            bool isAdmin = CleanerEngine.IsAdmin();
            _btnAdmin = MakeToolbarButton(isAdmin ? "Admin Aktif" : "Mode Admin", 120);
            _btnAdmin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAdmin.Location = new Point(_topBar.Width - 140, 15);
            _btnAdmin.Enabled = !isAdmin;
            _btnAdmin.Cursor = isAdmin ? Cursors.Default : Cursors.Hand;
            _btnAdmin.Click += (s, e) => RestartAsAdmin();
            _tip.SetToolTip(_btnAdmin, isAdmin
                ? "Berjalan dengan hak Administrator"
                : "Jalankan ulang sebagai Administrator untuk membersihkan Windows Temp dan Update cache");

            _topBar.Controls.Add(pic);
            _topBar.Controls.Add(_lblBrand);
            _topBar.Controls.Add(_lblSub);
            _topBar.Controls.Add(_btnRefresh);
            _topBar.Controls.Add(_btnTheme);
            _topBar.Controls.Add(_btnAdmin);
            Controls.Add(_topBar);

            _driveBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(18, 6, 18, 6)
            };
            _driveBar.Paint += (s, e) =>
            {
                using (var p = new Pen(_theme.Border))
                    e.Graphics.DrawLine(p, 0, _driveBar.Height - 1, _driveBar.Width, _driveBar.Height - 1);
            };

            _driveFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = false
            };
            _driveBar.Controls.Add(_driveFlow);
            Controls.Add(_driveBar);
            Controls.SetChildIndex(_driveBar, 0);

            _heroPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 128,
                Padding = new Padding(20, 14, 20, 12)
            };
            _heroPanel.Paint += (s, e) =>
            {
                using (var p = new Pen(_theme.Border))
                    e.Graphics.DrawLine(p, 0, _heroPanel.Height - 1, _heroPanel.Width, _heroPanel.Height - 1);
            };

            _lblFreeHero = new Label
            {
                Text = "Memuat...",
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 12)
            };

            _lblDriveMeta = new Label
            {
                Text = "Menghitung kapasitas drive...",
                Font = new Font("Segoe UI", 8.8f),
                AutoSize = true,
                Location = new Point(21, 44)
            };

            _lblReclaimTitle = new Label
            {
                Text = "Siap dibersihkan",
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(180, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(_heroPanel.Width - 200, 14)
            };

            _lblReclaimValue = new Label
            {
                Text = "...",
                Font = new Font("Consolas", 16f, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(180, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(_heroPanel.Width - 200, 33)
            };

            _meter = new StorageMeterControl
            {
                Location = new Point(20, 76),
                Size = new Size(_heroPanel.Width - 40, 14),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _lblLegend = new Label
            {
                Text = "Abu: Terpakai   |   Hijau: Cache terpilih   |   Kosong: Ruang tersedia",
                Font = new Font("Segoe UI", 8f),
                AutoSize = true,
                Location = new Point(20, 97)
            };

            _heroPanel.Controls.Add(_lblFreeHero);
            _heroPanel.Controls.Add(_lblDriveMeta);
            _heroPanel.Controls.Add(_lblReclaimTitle);
            _heroPanel.Controls.Add(_lblReclaimValue);
            _heroPanel.Controls.Add(_meter);
            _heroPanel.Controls.Add(_lblLegend);
            Controls.Add(_heroPanel);
            Controls.SetChildIndex(_heroPanel, 0);

            _listHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38
            };
            _listHeader.Paint += (s, e) =>
            {
                using (var p = new Pen(_theme.Border))
                    e.Graphics.DrawLine(p, 0, _listHeader.Height - 1, _listHeader.Width, _listHeader.Height - 1);
            };

            _lblSectionTitle = new Label
            {
                Text = "Kategori Cache Aman",
                Font = new Font("Segoe UI Semibold", 9f),
                AutoSize = true,
                Location = new Point(20, 10)
            };

            _btnSelectAll = MakeQuietLinkButton("Pilih Semua", 84);
            _btnSelectAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSelectAll.Location = new Point(_listHeader.Width - 204, 6);
            _btnSelectAll.Click += (s, e) => SetAllChecked(true);

            _btnSelectDefault = MakeQuietLinkButton("Default Aman", 96);
            _btnSelectDefault.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSelectDefault.Location = new Point(_listHeader.Width - 114, 6);
            _btnSelectDefault.Click += (s, e) => ResetDefaultChecked();

            _listHeader.Controls.Add(_lblSectionTitle);
            _listHeader.Controls.Add(_btnSelectAll);
            _listHeader.Controls.Add(_btnSelectDefault);
            Controls.Add(_listHeader);
            Controls.SetChildIndex(_listHeader, 0);

            _footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 164
            };
            _footer.Paint += (s, e) =>
            {
                using (var p = new Pen(_theme.Border))
                    e.Graphics.DrawLine(p, 0, 0, _footer.Width, 0);
            };

            _progress = new ThinProgressControl
            {
                Location = new Point(20, 12),
                Size = new Size(_footer.Width - 40, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnClean = new Button
            {
                Text = "Bersihkan Terpilih",
                Location = new Point(20, 24),
                Size = new Size(_footer.Width - 40, 44),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10.5f),
                Cursor = Cursors.Hand
            };
            _btnClean.FlatAppearance.BorderSize = 0;
            _btnClean.Click += async (s, e) => await RunCleanAsync();

            _logBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(20, 78),
                Size = new Size(_footer.Width - 40, 72),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.5f),
                TabStop = false
            };

            _footer.Controls.Add(_progress);
            _footer.Controls.Add(_btnClean);
            _footer.Controls.Add(_logBox);
            Controls.Add(_footer);

            _listScroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };

            _lblStateBanner = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 0, 20, 0),
                Font = new Font("Segoe UI", 8.8f),
                Visible = false
            };

            _rowHost = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true
            };

            _listScroll.Controls.Add(_rowHost);
            _listScroll.Controls.Add(_lblStateBanner);
            Controls.Add(_listScroll);
            Controls.SetChildIndex(_listScroll, 0);
        }

        private void RebuildDriveButtons()
        {
            _driveFlow.Controls.Clear();
            _driveButtons.Clear();

            string sysRoot = CleanerEngine.GetSystemDriveRoot();
            foreach (var d in _drives)
            {
                string root = d.Name;
                string letter = root.TrimEnd('\\');
                string label = string.Equals(root, sysRoot, StringComparison.OrdinalIgnoreCase)
                    ? "Disk " + letter + " (OS)"
                    : "Disk " + letter;

                var btn = new Button
                {
                    Text = label,
                    Tag = root,
                    AutoSize = true,
                    MinimumSize = new Size(86, 30),
                    Height = 30,
                    Padding = new Padding(8, 0, 8, 0),
                    Margin = new Padding(0, 0, 8, 0),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 8.5f),
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 1;
                btn.Click += async (s, e) => await SelectDriveAsync(root);
                _driveFlow.Controls.Add(btn);
                _driveButtons.Add(btn);
            }
            StyleDriveButtons();
        }

        private void StyleDriveButtons()
        {
            foreach (var btn in _driveButtons)
            {
                bool active = string.Equals(btn.Tag as string, _activeDriveRoot, StringComparison.OrdinalIgnoreCase);
                btn.BackColor = active ? _theme.Accent : _theme.Surface;
                btn.ForeColor = active ? _theme.AccentText : _theme.TextPrimary;
                btn.FlatAppearance.BorderColor = active ? _theme.Accent : _theme.Border;
                btn.FlatAppearance.MouseOverBackColor = active ? _theme.AccentHover : _theme.SurfaceHover;
            }
        }

        private void RebuildTargetRows()
        {
            _targets = CleanerEngine.BuildTargetsForDrive(_activeDriveRoot);
            _rowHost.SuspendLayout();
            _rowHost.Controls.Clear();
            _rows.Clear();

            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                var row = new TargetRowControl(_targets[i], _theme)
                {
                    Dock = DockStyle.Top
                };
                row.CheckedChanged += (s, e) => UpdateSelectionSummary();
                _rowHost.Controls.Add(row);
                _rows.Insert(0, row);
            }
            _rowHost.ResumeLayout(true);

            string letter = _activeDriveRoot.TrimEnd('\\');
            _lblSectionTitle.Text = "Kategori Cache Aman (" + letter + ")";
        }

        private async Task SelectDriveAsync(string driveRoot)
        {
            if (_busy) return;
            if (string.Equals(_activeDriveRoot, driveRoot, StringComparison.OrdinalIgnoreCase)) return;

            _activeDriveRoot = driveRoot;
            StyleDriveButtons();
            RebuildTargetRows();
            UpdateDriveTelemetry();
            await RunScanAsync();
        }

        private async Task RefreshAllAsync()
        {
            if (_busy) return;
            _drives = CleanerEngine.GetAvailableDrives();
            if (!_drives.Any(d => string.Equals(d.Name, _activeDriveRoot, StringComparison.OrdinalIgnoreCase)) && _drives.Count > 0)
            {
                _activeDriveRoot = _drives[0].Name;
            }
            RebuildDriveButtons();
            RebuildTargetRows();
            await RunScanAsync();
        }

        private Button MakeToolbarButton(string text, int width)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(width, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.5f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private Button MakeQuietLinkButton(string text, int width)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(width, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.3f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void ToggleTheme()
        {
            _theme = _theme.IsDark ? ThemePalette.Light() : ThemePalette.Dark();
            ApplyTheme();
            Log(_theme.IsDark ? "Tema diubah ke mode Gelap." : "Tema diubah ke mode Terang.");
        }

        private void ApplyTheme()
        {
            // DWMWA_USE_IMMERSIVE_DARK_MODE = 20 syncs the native Windows 11 title bar with the active theme.
            try
            {
                int dark = _theme.IsDark ? 1 : 0;
                NativeMethods.DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
            }
            catch { }

            BackColor = _theme.Canvas;
            ForeColor = _theme.TextPrimary;

            _topBar.BackColor = _theme.BarBg;
            _lblBrand.ForeColor = _theme.TextPrimary;
            _lblSub.ForeColor = _theme.TextSecondary;

            StyleToolbarButton(_btnRefresh, false);
            _btnTheme.Text = _theme.IsDark ? "Tema: Terang" : "Tema: Gelap";
            StyleToolbarButton(_btnTheme, false);
            StyleToolbarButton(_btnAdmin, CleanerEngine.IsAdmin());

            _driveBar.BackColor = _theme.Canvas;
            _driveFlow.BackColor = _theme.Canvas;
            StyleDriveButtons();

            _heroPanel.BackColor = _theme.Surface;
            _lblFreeHero.ForeColor = _theme.TextPrimary;
            _lblDriveMeta.ForeColor = _theme.TextSecondary;
            _lblReclaimTitle.ForeColor = _theme.TextSecondary;
            _lblReclaimValue.ForeColor = _theme.Accent;
            _meter.Theme = _theme;
            _meter.Invalidate();
            _lblLegend.ForeColor = _theme.TextSecondary;

            _listHeader.BackColor = _theme.Canvas;
            _lblSectionTitle.ForeColor = _theme.TextSecondary;
            StyleQuietButton(_btnSelectAll);
            StyleQuietButton(_btnSelectDefault);

            _listScroll.BackColor = _theme.Surface;
            _lblStateBanner.BackColor = _theme.BarBg;
            _lblStateBanner.ForeColor = _theme.TextSecondary;

            foreach (var row in _rows)
            {
                row.Theme = _theme;
                row.Invalidate();
            }

            _footer.BackColor = _theme.BarBg;
            _progress.Theme = _theme;
            _progress.Invalidate();
            _btnClean.BackColor = _theme.Accent;
            _btnClean.ForeColor = _theme.AccentText;
            _btnClean.FlatAppearance.MouseOverBackColor = _theme.AccentHover;
            _logBox.BackColor = _theme.Canvas;
            _logBox.ForeColor = _theme.TextSecondary;

            Invalidate(true);
        }

        private void StyleToolbarButton(Button btn, bool activeState)
        {
            btn.BackColor = activeState ? _theme.SurfaceHover : _theme.Surface;
            btn.ForeColor = activeState ? _theme.Accent : _theme.TextPrimary;
            btn.FlatAppearance.BorderColor = activeState ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.MouseOverBackColor = _theme.SurfaceHover;
        }

        private void StyleQuietButton(Button btn)
        {
            btn.BackColor = _theme.Canvas;
            btn.ForeColor = _theme.TextSecondary;
            btn.FlatAppearance.MouseOverBackColor = _theme.SurfaceHover;
        }

        private void SetAllChecked(bool state)
        {
            if (_busy) return;
            foreach (var r in _rows) r.SetChecked(state, false);
            UpdateSelectionSummary();
        }

        private void ResetDefaultChecked()
        {
            if (_busy) return;
            foreach (var r in _rows) r.SetChecked(r.Target.DefaultChecked, false);
            UpdateSelectionSummary();
        }

        private void Log(string msg)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(Log), msg);
                return;
            }
            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + Environment.NewLine);
        }

        private void UpdateDriveTelemetry()
        {
            string letter = _activeDriveRoot.TrimEnd('\\');
            try
            {
                var di = new DriveInfo(_activeDriveRoot);
                long total = di.TotalSize;
                long free = di.AvailableFreeSpace;
                long used = total - free;
                double pct = total > 0 ? (double)used / total * 100.0 : 0;

                _driveError = false;
                _lblFreeHero.Text = CleanerEngine.FormatBytes(free) + " Bebas";
                string vol = string.IsNullOrWhiteSpace(di.VolumeLabel) ? "" : " (" + di.VolumeLabel + ")";
                _lblDriveMeta.Text = string.Format(
                    "Disk {0}{1}: {2} terpakai dari {3} ({4:0.0}%)",
                    letter, vol,
                    CleanerEngine.FormatBytes(used),
                    CleanerEngine.FormatBytes(total),
                    pct);

                _meter.TotalBytes = total;
                _meter.UsedBytes = used;
                _meter.Invalidate();
            }
            catch
            {
                _driveError = true;
                _lblFreeHero.Text = "Disk " + letter + " tidak terbaca";
                _lblDriveMeta.Text = "Tekan Refresh (F5) untuk mencoba membaca kapasitas lagi.";
            }
        }

        private void UpdateSelectionSummary()
        {
            long selectedBytes = 0;
            int selectedCount = 0;
            long maxBytes = 0;

            foreach (var r in _rows)
            {
                if (r.Target.ScannedBytes > maxBytes) maxBytes = r.Target.ScannedBytes;
                if (r.IsChecked)
                {
                    selectedBytes += r.Target.ScannedBytes;
                    selectedCount++;
                }
            }

            foreach (var r in _rows)
            {
                r.RelativeWeight = maxBytes > 0 ? (double)r.Target.ScannedBytes / maxBytes : 0;
                r.Invalidate();
            }

            _lblReclaimValue.Text = CleanerEngine.FormatBytes(selectedBytes);
            _meter.ReclaimableBytes = selectedBytes;
            _meter.Invalidate();

            if (!_busy)
            {
                string letter = _activeDriveRoot.TrimEnd('\\');
                _btnClean.Text = selectedCount == 0
                    ? "Pilih kategori untuk dibersihkan"
                    : "Bersihkan " + letter + " (" + CleanerEngine.FormatBytes(selectedBytes) + ")";
                _btnClean.Enabled = selectedCount > 0;
                _btnClean.Cursor = selectedCount > 0 ? Cursors.Hand : Cursors.Default;
            }
        }

        private void SetBusy(bool busy, string statusText)
        {
            _busy = busy;
            _btnRefresh.Enabled = !busy;
            _btnRefresh.Cursor = busy ? Cursors.Default : Cursors.Hand;
            _btnClean.Enabled = !busy;
            _btnClean.Cursor = busy ? Cursors.Default : Cursors.Hand;
            _btnSelectAll.Enabled = !busy;
            _btnSelectDefault.Enabled = !busy;
            foreach (var db in _driveButtons)
            {
                db.Enabled = !busy;
                db.Cursor = busy ? Cursors.Default : Cursors.Hand;
            }
            foreach (var r in _rows) r.Enabled = !busy;

            if (!string.IsNullOrEmpty(statusText))
            {
                _lblStateBanner.Text = statusText;
                _lblStateBanner.Visible = true;
            }
            else
            {
                _lblStateBanner.Visible = false;
            }
        }

        private async Task RunScanAsync()
        {
            if (_busy) return;
            string letter = _activeDriveRoot.TrimEnd('\\');
            SetBusy(true, "Memindai folder cache aman di Disk " + letter + "...");
            _progress.Value = 0;
            _progress.Maximum = Math.Max(1, _targets.Count);
            _lblReclaimValue.Text = "...";

            foreach (var r in _rows)
            {
                r.IsScanning = true;
                r.Invalidate();
            }

            UpdateDriveTelemetry();
            Log("Refresh Disk " + letter + ": memindai " + _targets.Count + " kategori...");

            await Task.Run(() =>
            {
                for (int i = 0; i < _targets.Count; i++)
                {
                    int idx = i;
                    CleanerEngine.ScanTarget(_targets[idx]);
                    Invoke(new Action(() =>
                    {
                        if (idx < _rows.Count)
                        {
                            _rows[idx].IsScanning = false;
                            _rows[idx].Invalidate();
                        }
                        _progress.Value = idx + 1;
                    }));
                }
            });

            UpdateDriveTelemetry();
            long totalFound = _targets.Sum(t => t.ScannedBytes);

            string banner = null;
            if (_driveError)
                banner = "Gagal membaca info Disk " + letter + ". Tekan Refresh (F5) untuk mencoba lagi.";
            else if (totalFound == 0)
                banner = "Disk " + letter + " bersih. Tidak ada cache tersisa untuk dihapus.";

            SetBusy(false, banner);
            UpdateSelectionSummary();
            Log("Scan Disk " + letter + " selesai. Total terdeteksi: " + CleanerEngine.FormatBytes(totalFound));
        }

        private async Task RunCleanAsync()
        {
            if (_busy) return;
            var selected = _rows.Where(r => r.IsChecked).ToList();
            if (selected.Count == 0) return;

            string letter = _activeDriveRoot.TrimEnd('\\');
            SetBusy(true, "Membersihkan " + selected.Count + " kategori di Disk " + letter + "...");
            _progress.Value = 0;
            _progress.Maximum = selected.Count;

            long totalFreed = 0;
            int totalDeleted = 0;
            int totalSkipped = 0;

            Log("Mulai pembersihan Disk " + letter + " (" + selected.Count + " kategori)...");

            await Task.Run(() =>
            {
                int step = 0;
                foreach (var row in selected)
                {
                    var res = CleanerEngine.CleanTargetItem(row.Target);
                    totalFreed += res.BytesFreed;
                    totalDeleted += res.FilesDeleted;
                    totalSkipped += res.FilesSkipped;

                    CleanerEngine.ScanTarget(row.Target);
                    step++;
                    int curStep = step;
                    Invoke(new Action(() =>
                    {
                        row.Invalidate();
                        _progress.Value = curStep;
                        if (res.BytesFreed > 0)
                        {
                            Log("  " + row.Target.Name + ": bebas " +
                                CleanerEngine.FormatBytes(res.BytesFreed) +
                                " (" + res.FilesDeleted + " file)");
                        }
                    }));
                }
            });

            UpdateDriveTelemetry();
            string doneMsg = string.Format(
                "Disk {0} selesai: {1} dibebaskan ({2} file dihapus, {3} file aktif dilewati aman).",
                letter, CleanerEngine.FormatBytes(totalFreed), totalDeleted, totalSkipped);

            SetBusy(false, doneMsg);
            UpdateSelectionSummary();
            Log(doneMsg);
        }

        private void RestartAsAdmin()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    UseShellExecute = true,
                    Verb = "runas"
                });
                Application.Exit();
            }
            catch
            {
                Log("Elevasi Mode Admin dibatalkan pengguna.");
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            try { NativeMethods.SetProcessDPIAware(); } catch { }

            if (args.Any(a => a.Equals("--instant", StringComparison.OrdinalIgnoreCase) ||
                              a.Equals("--silent", StringComparison.OrdinalIgnoreCase)))
            {
                bool silent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
                long freed = 0;
                int deleted = 0;
                foreach (var d in CleanerEngine.GetAvailableDrives())
                {
                    var targets = CleanerEngine.BuildTargetsForDrive(d.Name);
                    foreach (var t in targets.Where(x => x.DefaultChecked))
                    {
                        CleanerEngine.ScanTarget(t);
                        var r = CleanerEngine.CleanTargetItem(t);
                        freed += r.BytesFreed;
                        deleted += r.FilesDeleted;
                    }
                }
                if (!silent)
                {
                    MessageBox.Show(
                        string.Format("CleanC selesai membersihkan semua drive.\n\nRuang dibebaskan: {0}\nFile dihapus: {1}",
                            CleanerEngine.FormatBytes(freed), deleted),
                        "CleanC Instant Clean",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ShowFatalError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowFatalError(e.ExceptionObject as Exception);
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                ShowFatalError(ex);
            }
        }

        private static void ShowFatalError(Exception ex)
        {
            string msg = ex != null ? ex.ToString() : "Unknown error";
            MessageBox.Show(
                "CleanC mengalami error saat dijalankan:\n\n" + msg,
                "CleanC Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
