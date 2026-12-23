using System;

namespace HotEdgesCore
{
    /// <summary>
    /// Centralized domain default values, geometry constraints, and timing constants.
    /// Keeps magic numbers out of model, geometry, and UI logic.
    /// </summary>
    public static class AppDefaults
    {
        // Default AppSettings values
        public const bool IsEnabled = true;
        public const double CornerSize = 60.0;
        public const double EdgeThickness = 3.0;
        public const double EdgeLengthRatio = 0.45;
        public const int DwellTimeMs = 0;
        public const bool RequireEntryWithModifiers = true;
        public const bool IgnoreSharedMonitorEdges = true;
        public const bool ShowToastFeedback = false;
        public const bool LaunchAtLogin = false;

        // Default fallback shortcut (Ctrl+Space)
        public const int DefaultShortcutVirtualKey = VirtualKeyCodes.Space;
        public const ModifierSet DefaultShortcutModifiers = ModifierSet.Ctrl;
        public const string DefaultShortcutKeyDisplay = "Space";

        // Default shell/app/url templates for newly switched rule kinds
        public const string DefaultShellScript = "Start-Process wt";
        public const string DefaultAppPath = @"C:\Windows\System32\notepad.exe";
        public const string DefaultAppName = "메모장";
        public const string DefaultUrlTemplate = "https://";

        // Config storage
        public const string ConfigFolderName = "HotEdges";
        public const string ConfigFileName = "config.json";
        public const string ConfigIndentChars = "  ";
    }

    public static class GeometryConstants
    {
        public const double DefaultDpiScale = 1.0;
        public const double BaseDpi = 96.0;
        public const double FloatEpsilon = 1e-6;

        public const double MinCornerSize = 4.0;
        public const double MaxCornerScreenDivisor = 3.0;
        public const double MinEdgeThickness = 1.0;
        public const double MinEdgeLengthRatio = 0.10;
        public const double MaxEdgeLengthRatio = 0.95;

        public const double ScreenBoundaryTolerance = 0.5;
        public const double SharedBoundaryProbeOffset = 3.0;
        public const double SharedBoundaryClampMargin = 1.0;

        // Fallback logical display size when screen enumeration returns empty
        public const double FallbackScreenWidth = 1920.0;
        public const double FallbackScreenHeight = 1080.0;
    }

    public static class SettingsRanges
    {
        public const double EdgeLengthRatioMin = 0.15;
        public const double EdgeLengthRatioMax = 0.90;
        public const double EdgeLengthRatioStep = 0.05;

        public const double EdgeThicknessMin = 1.0;
        public const double EdgeThicknessMax = 20.0;
        public const double EdgeThicknessStep = 1.0;

        public const double CornerSizeMin = 12.0;
        public const double CornerSizeMax = 160.0;
        public const double CornerSizeStep = 4.0;

        public const double DwellTimeMsMin = 0.0;
        public const double DwellTimeMsMax = 1000.0;
        public const double DwellTimeMsStep = 20.0;
    }

    public static class PlatformConstants
    {
        public const string AppValueName = "HotEdges";
        public const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string PersonalizeRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        public const string AppsUseLightThemeValue = "AppsUseLightTheme";
        public const string SystemUsesLightThemeValue = "SystemUsesLightTheme";
        public const string ImmersiveColorSetMessage = "ImmersiveColorSet";

        public const string StickyNotesAppsFolderUri = @"shell:AppsFolder\Microsoft.MicrosoftStickyNotes_8wekyb3d8bbwe!App";
        public const string ScreenClipUri = "ms-screenclip:";
        public const string NotepadExecutable = "notepad.exe";
        public const string NotepadFallbackName = "메모장";
        public const string ExplorerExecutable = "explorer.exe";
        public const string PowerShellExecutable = "powershell.exe";

        public const int DisplaySleepDelayMs = 180;
        public const int DisplaySleepMonitorPowerOffParam = 2;
        public const uint SettingChangeBroadcastTimeoutMs = 250;

        public const int KeyStatePressedMask = 0x8000;
    }

    /// <summary>
    /// Shared hash code combination helper to avoid duplicated magic prime math across value objects.
    /// </summary>
    internal static class HashCodeHelper
    {
        private const int Prime = 397;

        public static int Combine(int hash, int value)
        {
            unchecked
            {
                return (hash * Prime) ^ value;
            }
        }

        public static int CombineObject(int hash, object value) =>
            Combine(hash, value?.GetHashCode() ?? 0);
    }
}
