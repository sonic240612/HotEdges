using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace HotEdgesInstaller
{
    internal static class Native
    {
        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }

    internal static class InstallerConfig
    {
        public const string AppName = "HotEdges";
        public const string Version = "1.1.0";
        public const string Publisher = "Sonic";
        public const string ExeName = "HotEdges.exe";
        public const string UninstallerName = "Uninstall.exe";
        public const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HotEdges";
        public const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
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

    internal static class InstallerEngine
    {
        public static void StopRunningHotEdges()
        {
            foreach (var proc in Process.GetProcessesByName("HotEdges"))
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        proc.Kill();
                        proc.WaitForExit(3000);
                    }
                }
                catch { }
                finally
                {
                    proc.Dispose();
                }
            }
            Thread.Sleep(200);
        }

        public static void Install(InstallOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.InstallDir))
                throw new ArgumentException("설치 경로가 올바르지 않습니다.");

            StopRunningHotEdges();

            Directory.CreateDirectory(options.InstallDir);

            string targetExe = Path.Combine(options.InstallDir, InstallerConfig.ExeName);
            string targetUninstall = Path.Combine(options.InstallDir, InstallerConfig.UninstallerName);

            // Extract embedded HotEdges.exe
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(InstallerConfig.ExeName))
            {
                if (stream == null)
                    throw new InvalidOperationException("내장된 HotEdges.exe 리소스를 찾을 수 없습니다.");

                using var fs = new FileStream(targetExe, FileMode.Create, FileAccess.Write, FileShare.None);
                stream.CopyTo(fs);
            }

            // Copy setup executable as Uninstall.exe
            string selfPath = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(selfPath) && File.Exists(selfPath) &&
                !string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(targetUninstall), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, targetUninstall, overwrite: true);
            }

            // Start Menu shortcuts
            string startMenuDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                "Programs",
                InstallerConfig.AppName);

            if (options.CreateStartMenuShortcut)
            {
                Directory.CreateDirectory(startMenuDir);
                CreateShortcut(
                    Path.Combine(startMenuDir, "HotEdges.lnk"),
                    targetExe,
                    "",
                    options.InstallDir,
                    "화면 꼭짓점과 모서리 핫존 유틸리티",
                    targetExe);
                CreateShortcut(
                    Path.Combine(startMenuDir, "HotEdges 제거.lnk"),
                    targetUninstall,
                    "/uninstall",
                    options.InstallDir,
                    "HotEdges 제거",
                    targetExe);
            }

            // Desktop shortcut
            if (options.CreateDesktopShortcut)
            {
                string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(
                    Path.Combine(desktopDir, "HotEdges.lnk"),
                    targetExe,
                    "",
                    options.InstallDir,
                    "HotEdges",
                    targetExe);
            }

            // Launch at login registry
            using (var runKey = Registry.CurrentUser.OpenSubKey(InstallerConfig.RunRegKey, writable: true)
                                ?? Registry.CurrentUser.CreateSubKey(InstallerConfig.RunRegKey, writable: true))
            {
                if (runKey != null)
                {
                    if (options.LaunchAtLogin)
                        runKey.SetValue(InstallerConfig.AppName, $"\"{targetExe}\"", RegistryValueKind.String);
                    else
                        runKey.DeleteValue(InstallerConfig.AppName, throwOnMissingValue: false);
                }
            }

            // Add/Remove Programs registration (per-user, no admin required)
            long sizeKb = Math.Max(1, new FileInfo(targetExe).Length / 1024);
            using (var uninstKey = Registry.CurrentUser.CreateSubKey(InstallerConfig.UninstallRegKey, writable: true))
            {
                if (uninstKey != null)
                {
                    uninstKey.SetValue("DisplayName", $"{InstallerConfig.AppName} (Windows)", RegistryValueKind.String);
                    uninstKey.SetValue("DisplayVersion", InstallerConfig.Version, RegistryValueKind.String);
                    uninstKey.SetValue("Publisher", InstallerConfig.Publisher, RegistryValueKind.String);
                    uninstKey.SetValue("DisplayIcon", targetExe, RegistryValueKind.String);
                    uninstKey.SetValue("InstallLocation", options.InstallDir, RegistryValueKind.String);
                    uninstKey.SetValue("UninstallString", $"\"{targetUninstall}\" /uninstall", RegistryValueKind.String);
                    uninstKey.SetValue("QuietUninstallString", $"\"{targetUninstall}\" /uninstall /S", RegistryValueKind.String);
                    uninstKey.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
                    uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }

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

            string installDir = installDirOverride;
            if (string.IsNullOrWhiteSpace(installDir))
            {
                using var uninstKey = Registry.CurrentUser.OpenSubKey(InstallerConfig.UninstallRegKey, writable: false);
                installDir = uninstKey?.GetValue("InstallLocation") as string;
            }
            if (string.IsNullOrWhiteSpace(installDir))
            {
                string selfDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                installDir = selfDir;
            }

            // Remove Run entry & Uninstall entry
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

            // Remove Start Menu & Desktop shortcuts
            try
            {
                string startMenuDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                    "Programs",
                    InstallerConfig.AppName);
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

            if (!string.IsNullOrWhiteSpace(installDir) && Directory.Exists(installDir))
            {
                string exePath = Path.Combine(installDir, InstallerConfig.ExeName);
                try { if (File.Exists(exePath)) File.Delete(exePath); } catch { }

                // Schedule cleanup of Uninstall.exe and installDir after process exits
                string uninstPath = Path.Combine(installDir, InstallerConfig.UninstallerName);
                string cmd = $"/c timeout /t 2 /nobreak >nul & del /f /q \"{uninstPath}\" >nul 2>&1 & rmdir \"{installDir}\" >nul 2>&1";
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
        }

        private static void CreateShortcut(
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
                shortcut.Arguments = arguments ?? "";
                shortcut.WorkingDirectory = workingDir;
                shortcut.Description = description ?? "";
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

    internal sealed class SetupWindow : Window
    {
        private readonly InstallOptions _options = new InstallOptions();
        private readonly TextBox _pathBox;
        private readonly CheckBox _desktopCb;
        private readonly CheckBox _startMenuCb;
        private readonly CheckBox _autostartCb;
        private readonly CheckBox _launchCb;
        private readonly Button _installBtn;
        private readonly Button _cancelBtn;
        private readonly TextBlock _statusText;
        private readonly ProgressBar _progress;
        private bool _completed;

        private static bool IsDarkMode
        {
            get
            {
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                    var val = key?.GetValue("AppsUseLightTheme");
                    if (val is int v) return v == 0;
                }
                catch { }
                return false;
            }
        }

        private static SolidColorBrush B(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public SetupWindow()
        {
            bool dark = IsDarkMode;
            var uiFont = new FontFamily("Malgun Gothic, Segoe UI Variable Text, Segoe UI");
            var bg = B(dark ? "#181A20" : "#F4F6FA");
            var cardBg = B(dark ? "#22252E" : "#FFFFFF");
            var border = B(dark ? "#343A46" : "#DCE1EA");
            var textPrimary = B(dark ? "#F3F4F6" : "#111827");
            var textSecondary = B(dark ? "#9CA3AF" : "#6B7280");
            var accent = B("#2563EB");

            Title = $"HotEdges {InstallerConfig.Version} 설치";
            Width = 500;
            Height = 520;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = bg;
            FontFamily = uiFont;

            try
            {
                string self = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(self))
                {
                    using var ico = System.Drawing.Icon.ExtractAssociatedIcon(self);
                    if (ico != null)
                        Icon = Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                }
            }
            catch { }

            SourceInitialized += (_, _) =>
            {
                try
                {
                    var hwnd = new WindowInteropHelper(this).Handle;
                    int d = dark ? 1 : 0;
                    Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref d, sizeof(int));
                    int r = Native.DWMWCP_ROUND;
                    Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref r, sizeof(int));
                }
                catch { }
            };

            var root = new DockPanel { Margin = new Thickness(24) };

            // Header
            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
            DockPanel.SetDock(header, Dock.Top);

            if (Icon != null)
            {
                header.Children.Add(new Image
                {
                    Source = Icon,
                    Width = 48,
                    Height = 48,
                    Margin = new Thickness(0, 0, 14, 0)
                });
            }

            var headerText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            headerText.Children.Add(new TextBlock
            {
                Text = "HotEdges for Windows",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = textPrimary
            });
            headerText.Children.Add(new TextBlock
            {
                Text = $"버전 {InstallerConfig.Version} · 화면 8개 영역(꼭짓점+모서리) 단축 동작 유틸리티",
                FontSize = 12,
                Foreground = textSecondary,
                Margin = new Thickness(0, 3, 0, 0)
            });
            header.Children.Add(headerText);
            root.Children.Add(header);

            // Bottom buttons
            var footer = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
            DockPanel.SetDock(footer, Dock.Bottom);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(btnRow, Dock.Right);

            _cancelBtn = CreateButton("취소", false, dark, border, textPrimary, accent);
            _cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            _cancelBtn.Click += (_, _) => Close();

            _installBtn = CreateButton("설치", true, dark, border, textPrimary, accent);
            _installBtn.Click += async (_, _) => await RunInstallAsync();

            btnRow.Children.Add(_cancelBtn);
            btnRow.Children.Add(_installBtn);
            footer.Children.Add(btnRow);

            _statusText = new TextBlock
            {
                Text = "설치할 위치와 옵션을 선택한 후 '설치'를 누르세요.",
                FontSize = 11.5,
                Foreground = textSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            footer.Children.Add(_statusText);
            root.Children.Add(footer);

            // Main card
            var card = new Border
            {
                Background = cardBg,
                BorderBrush = border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18)
            };

            var cardStack = new StackPanel();

            cardStack.Children.Add(new TextBlock
            {
                Text = "설치 폴더",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = textPrimary,
                Margin = new Thickness(0, 0, 0, 6)
            });

            var pathRow = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
            var browseBtn = CreateButton("변경...", false, dark, border, textPrimary, accent);
            browseBtn.Padding = new Thickness(10, 5, 10, 5);
            browseBtn.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(browseBtn, Dock.Right);
            browseBtn.Click += (_, _) =>
            {
                using var dlg = new System.Windows.Forms.FolderBrowserDialog
                {
                    Description = "HotEdges를 설치할 폴더를 선택하세요",
                    SelectedPath = _pathBox.Text,
                    ShowNewFolderButton = true
                };
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    _pathBox.Text = Path.Combine(dlg.SelectedPath, InstallerConfig.AppName);
                }
            };
            pathRow.Children.Add(browseBtn);

            _pathBox = new TextBox
            {
                Text = _options.InstallDir,
                FontSize = 12,
                Padding = new Thickness(8, 6, 8, 6),
                Background = B(dark ? "#181B22" : "#FFFFFF"),
                Foreground = textPrimary,
                BorderBrush = border,
                BorderThickness = new Thickness(1)
            };
            pathRow.Children.Add(_pathBox);
            cardStack.Children.Add(pathRow);

            cardStack.Children.Add(new Border { Height = 1, Background = border, Opacity = 0.6, Margin = new Thickness(0, 0, 0, 14) });

            cardStack.Children.Add(new TextBlock
            {
                Text = "설치 옵션",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = textPrimary,
                Margin = new Thickness(0, 0, 0, 10)
            });

            _desktopCb = CreateOption("바탕 화면에 바로 가기 만들기", _options.CreateDesktopShortcut, textPrimary);
            _startMenuCb = CreateOption("시작 메뉴에 등록하기 (제거 프로그램 포함)", _options.CreateStartMenuShortcut, textPrimary);
            _autostartCb = CreateOption("Windows 시작 시 자동 실행", _options.LaunchAtLogin, textPrimary);
            _launchCb = CreateOption("설치 완료 후 HotEdges 바로 실행", _options.LaunchAfterInstall, textPrimary);

            cardStack.Children.Add(_desktopCb);
            cardStack.Children.Add(_startMenuCb);
            cardStack.Children.Add(_autostartCb);
            cardStack.Children.Add(_launchCb);

            _progress = new ProgressBar
            {
                Height = 6,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 18, 0, 0)
            };
            cardStack.Children.Add(_progress);

            card.Child = cardStack;
            root.Children.Add(card);

            Content = root;
        }

        private async Task RunInstallAsync()
        {
            if (_completed)
            {
                Close();
                return;
            }

            _options.InstallDir = _pathBox.Text.Trim();
            _options.CreateDesktopShortcut = _desktopCb.IsChecked == true;
            _options.CreateStartMenuShortcut = _startMenuCb.IsChecked == true;
            _options.LaunchAtLogin = _autostartCb.IsChecked == true;
            _options.LaunchAfterInstall = _launchCb.IsChecked == true;

            _installBtn.IsEnabled = false;
            _cancelBtn.IsEnabled = false;
            _progress.Visibility = Visibility.Visible;
            _progress.IsIndeterminate = true;
            _statusText.Text = "HotEdges를 설치하는 중...";

            try
            {
                await Task.Run(() => InstallerEngine.Install(_options));
                _progress.IsIndeterminate = false;
                _progress.Value = 100;
                _statusText.Text = "설치가 완료되었습니다! 트레이 아이콘에서 설정을 열 수 있습니다.";
                _installBtn.Content = "완료";
                _installBtn.IsEnabled = true;
                _completed = true;
            }
            catch (Exception ex)
            {
                _progress.IsIndeterminate = false;
                _progress.Visibility = Visibility.Collapsed;
                _statusText.Text = $"설치 오류: {ex.Message}";
                _installBtn.IsEnabled = true;
                _cancelBtn.IsEnabled = true;
            }
        }

        private static CheckBox CreateOption(string label, bool checkedByDefault, Brush fg) => new CheckBox
        {
            Content = label,
            IsChecked = checkedByDefault,
            FontSize = 12.5,
            Foreground = fg,
            Margin = new Thickness(0, 0, 0, 10),
            Cursor = System.Windows.Input.Cursors.Hand
        };

        private static Button CreateButton(string text, bool primary, bool dark, Brush border, Brush textPrimary, Brush accent)
        {
            var btn = new Button
            {
                Content = text,
                FontSize = 12.5,
                FontWeight = primary ? FontWeights.SemiBold : FontWeights.Medium,
                Padding = new Thickness(18, 7, 18, 7),
                MinWidth = 84,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = primary ? accent : B(dark ? "#2C313C" : "#EEF1F6"),
                Foreground = primary ? Brushes.White : textPrimary,
                BorderBrush = primary ? accent : border,
                BorderThickness = new Thickness(1)
            };

            var template = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border), "B");
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            var p = new FrameworkElementFactory(typeof(ContentPresenter));
            p.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            p.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(p);
            template.VisualTree = b;
            btn.Template = template;
            return btn;
        }
    }

    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                Native.SetProcessDpiAwarenessContext(Native.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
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
