using System;
using System.Runtime.InteropServices;

namespace HotEdgesInstaller
{
    internal static class ShortcutService
    {
        public static void CreateShortcut(
            string shortcutPath,
            string targetPath,
            string arguments,
            string workingDir,
            string description,
            string iconPath)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            dynamic shell = Activator.CreateInstance(shellType);
            try
            {
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetPath;
                shortcut.Arguments = arguments ?? string.Empty;
                shortcut.WorkingDirectory = workingDir;
                shortcut.Description = description ?? string.Empty;
                shortcut.IconLocation = $"{iconPath},0";
                shortcut.Save();
            }
            finally
            {
                if (Marshal.IsComObject(shell))
                    Marshal.ReleaseComObject(shell);
            }
        }
    }
}
