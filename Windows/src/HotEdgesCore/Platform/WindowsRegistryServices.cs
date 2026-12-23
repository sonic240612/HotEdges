using Microsoft.Win32;

namespace HotEdgesCore
{
    public sealed class WindowsLaunchAtLoginService : ILaunchAtLoginService
    {
        public static readonly WindowsLaunchAtLoginService Instance = new WindowsLaunchAtLoginService();

        public bool IsEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(PlatformConstants.RunRegistryKey, writable: false);
                return key?.GetValue(PlatformConstants.AppValueName) != null;
            }
            catch
            {
                return false;
            }
        }

        public void SetEnabled(bool enabled, string executablePath)
        {
            using var key = Registry.CurrentUser.OpenSubKey(PlatformConstants.RunRegistryKey, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(PlatformConstants.RunRegistryKey, writable: true);
            if (key == null) return;

            if (enabled)
            {
                key.SetValue(PlatformConstants.AppValueName, $"\"{executablePath}\"", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(PlatformConstants.AppValueName, throwOnMissingValue: false);
            }
        }
    }

    public sealed class WindowsThemePreferenceReader : IThemePreferenceReader
    {
        public static readonly WindowsThemePreferenceReader Instance = new WindowsThemePreferenceReader();

        public bool IsDarkMode()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(PlatformConstants.PersonalizeRegistryKey);
                var val = key?.GetValue(PlatformConstants.AppsUseLightThemeValue);
                if (val is int intVal) return intVal == 0;
            }
            catch
            {
                // Default to light theme if registry access fails.
            }
            return false;
        }
    }
}
