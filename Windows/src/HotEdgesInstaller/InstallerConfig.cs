using System;
using System.IO;

namespace HotEdgesInstaller
{
    internal static class InstallerConfig
    {
        public const string AppName = "HotEdges";
        public const string Version = "1.1.1";
        public const string Publisher = "Sonic";
        public const string ExeName = "HotEdges.exe";
        public const string UninstallerName = "Uninstall.exe";
        public const string ProcessName = "HotEdges";
        public const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HotEdges";
        public const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string PersonalizeRegKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        public const string AppsUseLightThemeValue = "AppsUseLightTheme";

        public const int ProcessExitTimeoutMs = 3000;
        public const int PostProcessStopDelayMs = 200;
        public const int SelfDeleteDelaySeconds = 2;
        public const long BytesPerKilobyte = 1024;
    }

    internal sealed class InstallOptions
    {
        public string InstallDir { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            InstallerConfig.AppName);

        public bool CreateDesktopShortcut { get; set; } = true;
        public bool CreateStartMenuShortcut { get; set; } = true;
        public bool LaunchAtLogin { get; set; } = true;
        public bool LaunchAfterInstall { get; set; } = true;
    }
}
