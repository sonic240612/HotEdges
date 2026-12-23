using System;
using System.Windows;

namespace HotEdgesInstaller
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                InstallerNative.SetProcessDpiAwarenessContext(InstallerNative.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            }
            catch { }

            bool silent = false;
            bool uninstall = false;

            foreach (var arg in args)
            {
                if (string.Equals(arg, "/S", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase))
                {
                    silent = true;
                }
                else if (string.Equals(arg, "/uninstall", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--uninstall", StringComparison.OrdinalIgnoreCase))
                {
                    uninstall = true;
                }
            }

            if (uninstall)
            {
                if (!silent)
                {
                    var res = MessageBox.Show(
                        "HotEdges를 컴퓨터에서 제거하시겠습니까?\n(사용자 설정 파일은 %APPDATA%\\HotEdges에 유지됩니다.)",
                        "HotEdges 제거",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (res != MessageBoxResult.Yes) return 0;
                }

                InstallerEngine.Uninstall();

                if (!silent)
                {
                    MessageBox.Show(
                        "HotEdges가 성공적으로 제거되었습니다.",
                        "HotEdges 제거",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                return 0;
            }

            if (silent)
            {
                InstallerEngine.Install(new InstallOptions { LaunchAfterInstall = false });
                return 0;
            }

            var app = new Application();
            app.Run(new SetupWindow());
            return 0;
        }
    }
}
