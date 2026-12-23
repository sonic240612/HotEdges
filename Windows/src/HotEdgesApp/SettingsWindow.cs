using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HotEdgesApp
{
    public sealed class SettingsWindow : Window
    {
        private readonly AppState _appState;
        private readonly ZonesTabView _zonesTabView;
        private readonly GeneralTabView _generalTabView;
        private Button _zonesTabBtn;
        private Button _generalTabBtn;

        public bool AllowClose { get; set; }

        public SettingsWindow(AppState appState)
        {
            _appState = appState;

            Title = "HotEdges 설정";
            Width = 980;
            Height = 660;
            MinWidth = 880;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Theme.WindowBg;
            FontFamily = Theme.UiFont;

            Icon = IconHelper.ExtractBitmapSource(Process.GetCurrentProcess().MainModule?.FileName);
            SourceInitialized += (_, _) => Win32WindowHelper.ApplyModernChrome(this, Theme.IsDarkMode);

            var root = new DockPanel();
            root.Children.Add(BuildTopBar());

            var tabContentHost = new Grid();
            _zonesTabView = new ZonesTabView(_appState);
            _generalTabView = new GeneralTabView(_appState);
            tabContentHost.Children.Add(_zonesTabView);
            tabContentHost.Children.Add(_generalTabView);
            root.Children.Add(tabContentHost);

            Content = root;
            SwitchTab(0);
            RefreshAll();

            _appState.SettingsChanged += RefreshAll;
            _appState.SelectedZoneChanged += _zonesTabView.Refresh;
            _appState.ActiveHitChanged += _zonesTabView.RefreshZoneMap;
            _appState.StatusChanged += _zonesTabView.RefreshStatus;
            _appState.OverlayVisibilityChanged += RefreshOverlayToggles;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }

        private UIElement BuildTopBar()
        {
            var bar = new Border
            {
                Background = Theme.PanelBg,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(18, 10, 18, 10)
            };
            DockPanel.SetDock(bar, Dock.Top);

            var dock = new DockPanel();

            var brand = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            brand.Children.Add(new TextBlock
            {
                Text = "HotEdges",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            brand.Children.Add(new TextBlock
            {
                Text = "Windows",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.AccentBrush,
                Margin = new Thickness(6, 2, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            dock.Children.Add(brand);

            var tabs = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _zonesTabBtn = Theme.CreateStyledButton("영역 및 동작", isPrimary: true, onClick: () => SwitchTab(0));
            _zonesTabBtn.Margin = new Thickness(0, 0, 8, 0);
            _generalTabBtn = Theme.CreateStyledButton("감도 및 일반", isPrimary: false, onClick: () => SwitchTab(1));
            tabs.Children.Add(_zonesTabBtn);
            tabs.Children.Add(_generalTabBtn);

            dock.Children.Add(tabs);
            bar.Child = dock;
            return bar;
        }

        private void SwitchTab(int index)
        {
            _zonesTabView.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            _generalTabView.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;

            UpdateTabButtonStyle(_zonesTabBtn, index == 0);
            UpdateTabButtonStyle(_generalTabBtn, index == 1);

            if (index == 1) _generalTabView.RefreshPreview();
        }

        private static void UpdateTabButtonStyle(Button btn, bool active)
        {
            btn.Background = active ? Theme.AccentBrush : Theme.SubtleBg;
            btn.Foreground = active ? Brushes.White : Theme.TextPrimary;
            btn.BorderBrush = active ? Theme.AccentBrush : Theme.BorderBrush;
            btn.FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
        }

        private void RefreshAll()
        {
            _zonesTabView.Refresh();
            _generalTabView.Refresh();
            RefreshOverlayToggles();
            _zonesTabView.RefreshStatus();
        }

        private void RefreshOverlayToggles()
        {
            _zonesTabView.RefreshOverlayToggle();
            _generalTabView.RefreshPreview();
        }
    }
}
