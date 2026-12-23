using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HotEdgesInstaller
{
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

        private static SolidColorBrush B(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public SetupWindow()
        {
            bool dark = InstallerNative.IsDarkMode();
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

            TryLoadSelfIcon();
            SourceInitialized += (_, _) => InstallerNative.ApplyModernChrome(this, dark);

            var root = new DockPanel { Margin = new Thickness(24) };
            root.Children.Add(BuildHeader(textPrimary, textSecondary));
            root.Children.Add(BuildFooter(dark, border, textPrimary, textSecondary, accent, out _cancelBtn, out _installBtn, out _statusText));
            root.Children.Add(BuildMainCard(
                dark, cardBg, border, textPrimary, accent,
                out _pathBox, out _desktopCb, out _startMenuCb, out _autostartCb, out _launchCb, out _progress));

            Content = root;
        }

        private void TryLoadSelfIcon()
        {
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
        }

        private UIElement BuildHeader(Brush textPrimary, Brush textSecondary)
        {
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
            return header;
        }

        private UIElement BuildFooter(
            bool dark, Brush border, Brush textPrimary, Brush textSecondary, Brush accent,
            out Button cancelBtn, out Button installBtn, out TextBlock statusText)
        {
            var footer = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
            DockPanel.SetDock(footer, Dock.Bottom);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(btnRow, Dock.Right);

            cancelBtn = CreateButton("취소", false, dark, border, textPrimary, accent);
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (_, _) => Close();

            installBtn = CreateButton("설치", true, dark, border, textPrimary, accent);
            installBtn.Click += async (_, _) => await RunInstallAsync();

            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(installBtn);
            footer.Children.Add(btnRow);

            statusText = new TextBlock
            {
                Text = "설치할 위치와 옵션을 선택한 후 '설치'를 누르세요.",
                FontSize = 11.5,
                Foreground = textSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            footer.Children.Add(statusText);
            return footer;
        }

        private UIElement BuildMainCard(
            bool dark, Brush cardBg, Brush border, Brush textPrimary, Brush accent,
            out TextBox pathBox, out CheckBox desktopCb, out CheckBox startMenuCb,
            out CheckBox autostartCb, out CheckBox launchCb, out ProgressBar progress)
        {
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
            pathRow.Children.Add(browseBtn);

            pathBox = new TextBox
            {
                Text = _options.InstallDir,
                FontSize = 12,
                Padding = new Thickness(8, 6, 8, 6),
                Background = B(dark ? "#181B22" : "#FFFFFF"),
                Foreground = textPrimary,
                BorderBrush = border,
                BorderThickness = new Thickness(1)
            };
            var capturedPathBox = pathBox;
            browseBtn.Click += (_, _) =>
            {
                using var dlg = new System.Windows.Forms.FolderBrowserDialog
                {
                    Description = "HotEdges를 설치할 폴더를 선택하세요",
                    SelectedPath = capturedPathBox.Text,
                    ShowNewFolderButton = true
                };
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    capturedPathBox.Text = Path.Combine(dlg.SelectedPath, InstallerConfig.AppName);
                }
            };
            pathRow.Children.Add(pathBox);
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

            desktopCb = CreateOption("바탕 화면에 바로 가기 만들기", _options.CreateDesktopShortcut, textPrimary);
            startMenuCb = CreateOption("시작 메뉴에 등록하기 (제거 프로그램 포함)", _options.CreateStartMenuShortcut, textPrimary);
            autostartCb = CreateOption("Windows 시작 시 자동 실행", _options.LaunchAtLogin, textPrimary);
            launchCb = CreateOption("설치 완료 후 HotEdges 바로 실행", _options.LaunchAfterInstall, textPrimary);

            cardStack.Children.Add(desktopCb);
            cardStack.Children.Add(startMenuCb);
            cardStack.Children.Add(autostartCb);
            cardStack.Children.Add(launchCb);

            progress = new ProgressBar
            {
                Height = 6,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 18, 0, 0)
            };
            cardStack.Children.Add(progress);

            card.Child = cardStack;
            return card;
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
            Cursor = Cursors.Hand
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
                Cursor = Cursors.Hand,
                Background = primary ? accent : B(dark ? "#2C313C" : "#EEF1F6"),
                Foreground = primary ? Brushes.White : textPrimary,
                BorderBrush = primary ? accent : border,
                BorderThickness = new Thickness(1)
            };

            var template = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border), "B");
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
            var p = new FrameworkElementFactory(typeof(ContentPresenter));
            p.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            p.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(p);
            template.VisualTree = b;
            btn.Template = template;
            return btn;
        }
    }
}
