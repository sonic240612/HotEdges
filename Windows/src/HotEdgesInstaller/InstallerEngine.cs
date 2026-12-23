using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

namespace HotEdgesInstaller
{
    internal static class InstallerEngine
    {
        public static void StopRunningHotEdges()
        {
            foreach (var proc in Process.GetProcessesByName(InstallerConfig.ProcessName))
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        proc.Kill();
                        proc.WaitForExit(InstallerConfig.ProcessExitTimeoutMs);
                    }
                }
                catch { }
                finally
                {
                    proc.Dispose();
                }
            }
            Thread.Sleep(InstallerConfig.PostProcessStopDelayMs);
        }

        public static void Install(InstallOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.InstallDir))
                throw new ArgumentException("설치 경로가 올바르지 않습니다.");

            StopRunningHotEdges();
            Directory.CreateDirectory(options.InstallDir);

            string targetExe = Path.Combine(options.InstallDir, InstallerConfig.ExeName);
            string targetUninstall = Path.Combine(options.InstallDir, InstallerConfig.UninstallerName);

            ExtractEmbeddedExecutable(targetExe);
            CopySelfAsUninstaller(targetUninstall);
            CreateShortcuts(options, targetExe, targetUninstall);
            RegisterLaunchAtLogin(options.LaunchAtLogin, targetExe);
            RegisterUninstallEntry(options.InstallDir, targetExe, targetUninstall);

            if (options.LaunchAfterInstall)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = targetExe,
                    WorkingDirectory = options.InstallDir,
                    UseShellExecute = true
                });
            }
        }

        public static void Uninstall(string installDirOverride = null)
        {
            StopRunningHotEdges();

            string installDir = ResolveInstallDir(installDirOverride);
            RemoveRegistryEntries();
            RemoveShortcuts();

            if (!string.IsNullOrWhiteSpace(installDir) && Directory.Exists(installDir))
            {
                string exePath = Path.Combine(installDir, InstallerConfig.ExeName);
                try { if (File.Exists(exePath)) File.Delete(exePath); } catch { }
                ScheduleDirectoryCleanup(installDir);
            }
        }

        private static void ExtractEmbeddedExecutable(string targetExe)
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(InstallerConfig.ExeName);
            if (stream == null)
                throw new InvalidOperationException("내장된 HotEdges.exe 리소스를 찾을 수 없습니다.");

            using var fs = new FileStream(targetExe, FileMode.Create, FileAccess.Write, FileShare.None);
            stream.CopyTo(fs);
        }

        private static void CopySelfAsUninstaller(string targetUninstall)
        {
            string selfPath = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(selfPath) && File.Exists(selfPath) &&
                !string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(targetUninstall), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, targetUninstall, overwrite: true);
            }
        }

        private static void CreateShortcuts(InstallOptions options, string targetExe, string targetUninstall)
        {
            string startMenuDir = GetStartMenuAppDir();

            if (options.CreateStartMenuShortcut)
            {
                Directory.CreateDirectory(startMenuDir);
                ShortcutService.CreateShortcut(
                    Path.Combine(startMenuDir, "HotEdges.lnk"),
                    targetExe,
                    "",
                    options.InstallDir,
                    "화면 꼭짓점과 모서리 핫존 유틸리티",
                    targetExe);
                ShortcutService.CreateShortcut(
                    Path.Combine(startMenuDir, "HotEdges 제거.lnk"),
                    targetUninstall,
                    "/uninstall",
                    options.InstallDir,
                    "HotEdges 제거",
                    targetExe);
            }

            if (options.CreateDesktopShortcut)
            {
                string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                ShortcutService.CreateShortcut(
                    Path.Combine(desktopDir, "HotEdges.lnk"),
                    targetExe,
                    "",
                    options.InstallDir,
                    "HotEdges",
                    targetExe);
            }
        }

        private static void RegisterLaunchAtLogin(bool enabled, string targetExe)
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(InstallerConfig.RunRegKey, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(InstallerConfig.RunRegKey, writable: true);
            if (runKey == null) return;

            if (enabled)
                runKey.SetValue(InstallerConfig.AppName, $"\"{targetExe}\"", RegistryValueKind.String);
            else
                runKey.DeleteValue(InstallerConfig.AppName, throwOnMissingValue: false);
        }

        private static void RegisterUninstallEntry(string installDir, string targetExe, string targetUninstall)
        {
            long sizeKb = Math.Max(1, new FileInfo(targetExe).Length / InstallerConfig.BytesPerKilobyte);
            using var uninstKey = Registry.CurrentUser.CreateSubKey(InstallerConfig.UninstallRegKey, writable: true);
            if (uninstKey == null) return;

            uninstKey.SetValue("DisplayName", $"{InstallerConfig.AppName} (Windows)", RegistryValueKind.String);
            uninstKey.SetValue("DisplayVersion", InstallerConfig.Version, RegistryValueKind.String);
            uninstKey.SetValue("Publisher", InstallerConfig.Publisher, RegistryValueKind.String);
            uninstKey.SetValue("DisplayIcon", targetExe, RegistryValueKind.String);
            uninstKey.SetValue("InstallLocation", installDir, RegistryValueKind.String);
            uninstKey.SetValue("UninstallString", $"\"{targetUninstall}\" /uninstall", RegistryValueKind.String);
            uninstKey.SetValue("QuietUninstallString", $"\"{targetUninstall}\" /uninstall /S", RegistryValueKind.String);
            uninstKey.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
            uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
            uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        private static string ResolveInstallDir(string installDirOverride)
        {
            if (!string.IsNullOrWhiteSpace(installDirOverride))
                return installDirOverride;

            using var uninstKey = Registry.CurrentUser.OpenSubKey(InstallerConfig.UninstallRegKey, writable: false);
            string fromRegistry = uninstKey?.GetValue("InstallLocation") as string;
            if (!string.IsNullOrWhiteSpace(fromRegistry))
                return fromRegistry;

            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        private static void RemoveRegistryEntries()
        {
            try
            {
                using var runKey = Registry.CurrentUser.OpenSubKey(InstallerConfig.RunRegKey, writable: true);
                runKey?.DeleteValue(InstallerConfig.AppName, throwOnMissingValue: false);
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(InstallerConfig.UninstallRegKey, throwOnMissingSubKey: false);
            }
            catch { }
        }

        private static void RemoveShortcuts()
        {
            try
            {
                string startMenuDir = GetStartMenuAppDir();
                if (Directory.Exists(startMenuDir))
                    Directory.Delete(startMenuDir, recursive: true);
            }
            catch { }

            try
            {
                string desktopShortcut = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "HotEdges.lnk");
                if (File.Exists(desktopShortcut))
                    File.Delete(desktopShortcut);
            }
            catch { }
        }

        private static void ScheduleDirectoryCleanup(string installDir)
        {
            string uninstPath = Path.Combine(installDir, InstallerConfig.UninstallerName);
            string cmd = $"/c timeout /t {InstallerConfig.SelfDeleteDelaySeconds} /nobreak >nul & del /f /q \"{uninstPath}\" >nul 2>&1 & rmdir \"{installDir}\" >nul 2>&1";
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = cmd,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch { }
        }

        private static string GetStartMenuAppDir() => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs",
            InstallerConfig.AppName);
    }
}
