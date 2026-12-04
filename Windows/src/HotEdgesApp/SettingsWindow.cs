using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class SettingsWindow : Window
    {
        private readonly AppState _appState;
        private int _activeTab; // 0 = Zones, 1 = General

        private Button _zonesTabBtn;
        private Button _generalTabBtn;
        private Grid _tabContentHost;
        private UIElement _zonesTabView;
        private UIElement _generalTabView;

        // Zones Tab dynamic elements
        private CheckBox _zonesEnabledSwitch;
        private ScreenZoneMapControl _zoneMap;
        private Button _clearAllBtn;
        private CheckBox _zonesOverlaySwitch;
        private TextBlock _lastStatusText;
        private TextBlock _selectedZoneGlyph;
        private TextBlock _selectedZoneTitle;
        private TextBlock _selectedZoneSubtitle;
        private StackPanel _rulesStack;
        private ScrollViewer _rulesScroll;
        private UIElement _emptyPlaceholder;
        private TextBlock _emptyPlaceholderTitle;

        // General Tab dynamic elements
        private CheckBox _generalEnabledSwitch;
        private CheckBox _launchAtLoginSwitch;
        private CheckBox _toastSwitch;
        private ZoneGeometryPreviewControl _geometryPreview;
        private Slider _edgeRatioSlider;
        private TextBlock _edgeRatioValue;
        private Slider _edgeThicknessSlider;
        private TextBlock _edgeThicknessValue;
        private Slider _cornerSizeSlider;
        private TextBlock _cornerSizeValue;
        private Slider _dwellSlider;
        private TextBlock _dwellValue;
        private CheckBox _requireEntrySwitch;
        private CheckBox _ignoreSharedSwitch;
        private bool _suppressGeneralEvents;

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

            TryLoadWindowIcon();

            SourceInitialized += (_, _) => ApplyWindowTheme();

            var root = new DockPanel();
            root.Children.Add(BuildTopBar());

            _tabContentHost = new Grid();
            _zonesTabView = BuildZonesTab();
            _generalTabView = BuildGeneralTab();
            _tabContentHost.Children.Add(_zonesTabView);
            _tabContentHost.Children.Add(_generalTabView);
            root.Children.Add(_tabContentHost);

            Content = root;
            SwitchTab(0);
            RefreshAll();

            _appState.SettingsChanged += RefreshAll;
            _appState.SelectedZoneChanged += RefreshZonesTab;
            _appState.ActiveHitChanged += () => _zoneMap?.Refresh();
            _appState.StatusChanged += RefreshStatus;
            _appState.OverlayVisibilityChanged += RefreshOverlayToggles;
        }

        private void TryLoadWindowIcon()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                {
                    using var ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                    if (ico != null)
                    {
                        Icon = Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    }
                }
            }
            catch { }
        }

        private void ApplyWindowTheme()
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                int dark = Theme.IsDarkMode ? 1 : 0;
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = NativeMethods.DWMWCP_ROUND;
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
            }
            catch { }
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
            _activeTab = index;
            _zonesTabView.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            _generalTabView.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;

            UpdateTabButtonStyle(_zonesTabBtn, index == 0);
            UpdateTabButtonStyle(_generalTabBtn, index == 1);

            if (index == 1) _geometryPreview?.Refresh();
        }

        private static void UpdateTabButtonStyle(Button btn, bool active)
        {
            btn.Background = active ? Theme.AccentBrush : Theme.SubtleBg;
            btn.Foreground = active ? Brushes.White : Theme.TextPrimary;
            btn.BorderBrush = active ? Theme.AccentBrush : Theme.BorderBrush;
            btn.FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
        }

        private UIElement BuildZonesTab()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(365), MinWidth = 320, MaxWidth = 420 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left panel
            var leftScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Theme.PanelBg
            };
            var leftStack = new StackPanel { Margin = new Thickness(18) };

            var enableRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            _zonesEnabledSwitch = Theme.CreateToggleSwitch(_appState.Settings.IsEnabled, val => _appState.SetEnabled(val));
            DockPanel.SetDock(_zonesEnabledSwitch, Dock.Right);
            enableRow.Children.Add(_zonesEnabledSwitch);
            enableRow.Children.Add(new TextBlock
            {
                Text = "HotEdges 활성화",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            leftStack.Children.Add(enableRow);

            _zoneMap = new ScreenZoneMapControl(_appState);
            _zoneMap.Margin = new Thickness(0, 0, 0, 14);
            leftStack.Children.Add(_zoneMap);

            var quickRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var presetBtn = Theme.CreateStyledButton("✨ 추천 프리셋 적용", onClick: () => _appState.ApplyRecommendedPreset());
            presetBtn.Margin = new Thickness(0, 0, 8, 0);
            _clearAllBtn = Theme.CreateStyledButton("🗑 전체 비우기", isDanger: true, onClick: () => _appState.ClearAllRules());
            quickRow.Children.Add(presetBtn);
            quickRow.Children.Add(_clearAllBtn);
            leftStack.Children.Add(quickRow);

            var overlayRow = new DockPanel { Margin = new Thickness(0, 2, 0, 12) };
            _zonesOverlaySwitch = Theme.CreateToggleSwitch(_appState.ShowZoneOverlayOnScreen, val => _appState.SetShowZoneOverlay(val));
            DockPanel.SetDock(_zonesOverlaySwitch, Dock.Right);
            overlayRow.Children.Add(_zonesOverlaySwitch);
            overlayRow.Children.Add(new TextBlock
            {
                Text = "실제 화면에 꼭짓점/모서리 범위 표시",
                FontSize = 12,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            leftStack.Children.Add(overlayRow);

            leftStack.Children.Add(new Border { Height = 1, Background = Theme.SubtleBorderBrush, Margin = new Thickness(0, 4, 0, 12) });

            // Windows active status banner
            var statusBanner = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Background = Theme.GreenSoftBrush,
                Margin = new Thickness(0, 0, 0, 10)
            };
            var bannerStack = new StackPanel();
            bannerStack.Children.Add(new TextBlock
            {
                Text = "✓ 전역 마우스 · 키보드 감시 활성화됨",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.GreenBrush
            });
            bannerStack.Children.Add(new TextBlock
            {
                Text = "단축키 전송, 가상 데스크톱 이동, 화면 잠금, PowerShell 실행 등 모든 동작을 바로 사용할 수 있습니다.",
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            statusBanner.Child = bannerStack;
            leftStack.Children.Add(statusBanner);

            _lastStatusText = new TextBlock
            {
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 2, 2, 0)
            };
            leftStack.Children.Add(_lastStatusText);

            leftScroll.Content = leftStack;
            Grid.SetColumn(leftScroll, 0);
            grid.Children.Add(leftScroll);

            // Divider
            var sep = new Border { Background = Theme.BorderBrush };
            Grid.SetColumn(sep, 1);
            grid.Children.Add(sep);

            // Right panel
            var rightDock = new DockPanel { Margin = new Thickness(20, 18, 20, 18) };

            var rightHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            DockPanel.SetDock(rightHeader, Dock.Top);

            var addBtn = Theme.CreateStyledButton("+ 규칙 추가", isPrimary: true, onClick: AddRuleForSelectedZone);
            DockPanel.SetDock(addBtn, Dock.Right);
            rightHeader.Children.Add(addBtn);

            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _selectedZoneGlyph = new TextBlock
            {
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.AccentBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            var titleTexts = new StackPanel { Orientation = Orientation.Vertical };
            _selectedZoneTitle = new TextBlock
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextPrimary
            };
            _selectedZoneSubtitle = new TextBlock
            {
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                Margin = new Thickness(0, 2, 0, 0)
            };
            titleTexts.Children.Add(_selectedZoneTitle);
            titleTexts.Children.Add(_selectedZoneSubtitle);
            titleRow.Children.Add(_selectedZoneGlyph);
            titleRow.Children.Add(titleTexts);
            rightHeader.Children.Add(titleRow);

            rightDock.Children.Add(rightHeader);

            var rightDivider = new Border
            {
                Height = 1,
                Background = Theme.SubtleBorderBrush,
                Margin = new Thickness(0, 0, 0, 14)
            };
            DockPanel.SetDock(rightDivider, Dock.Top);
            rightDock.Children.Add(rightDivider);

            var contentContainer = new Grid();
            _rulesStack = new StackPanel { Orientation = Orientation.Vertical };
            _rulesScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _rulesStack
            };

            _emptyPlaceholder = BuildEmptyPlaceholder();
            contentContainer.Children.Add(_rulesScroll);
            contentContainer.Children.Add(_emptyPlaceholder);
            rightDock.Children.Add(contentContainer);

            Grid.SetColumn(rightDock, 2);
            grid.Children.Add(rightDock);

            return grid;
        }

        private UIElement BuildEmptyPlaceholder()
        {
            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MaxWidth = 360
            };

            stack.Children.Add(new TextBlock
            {
                Text = "⌖",
                FontSize = 38,
                Foreground = Theme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });

            _emptyPlaceholderTitle = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            stack.Children.Add(_emptyPlaceholderTitle);

            stack.Children.Add(new TextBlock
            {
                Text = "같은 모서리에도 Ctrl, Alt, Shift, Win 등 서로 다른 키 조합으로 여러 동작을 등록할 수 있습니다.",
                FontSize = 12,
                Foreground = Theme.TextSecondary,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 14)
            });

            var addEmptyBtn = Theme.CreateStyledButton("+ 이 영역에 동작 추가", isPrimary: true, onClick: AddRuleForSelectedZone);
            addEmptyBtn.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(addEmptyBtn);

            return stack;
        }

        private UIElement BuildGeneralTab()
        {
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            var container = new StackPanel
            {
                MaxWidth = 780,
                Margin = new Thickness(24, 20, 24, 28)
            };

            // 1. General section
            var genCard = CreateSectionCard("일반");
            _generalEnabledSwitch = Theme.CreateToggleSwitch(_appState.Settings.IsEnabled, val =>
            {
                if (!_suppressGeneralEvents) _appState.SetEnabled(val);
            });
            genCard.Children.Add(CreateSettingRow("HotEdges 동작 활성화", null, _generalEnabledSwitch));

            _launchAtLoginSwitch = Theme.CreateToggleSwitch(_appState.Settings.LaunchAtLogin, val =>
            {
                if (!_suppressGeneralEvents) _appState.SetLaunchAtLogin(val);
            });
            genCard.Children.Add(CreateSettingRow("Windows 로그인 시 자동 실행", "HKCU 시작프로그램 레지스트리에 등록합니다.", _launchAtLoginSwitch));

            _toastSwitch = Theme.CreateToggleSwitch(_appState.Settings.ShowToastFeedback, val =>
            {
                if (!_suppressGeneralEvents) _appState.UpdateGeneralSettings(s => s.ShowToastFeedback = val);
            });
            genCard.Children.Add(CreateSettingRow("동작 실행 시 화면 상단 알림(HUD) 표시", null, _toastSwitch, isLast: true));
            container.Children.Add(WrapSectionCard("일반", genCard));

            // 2. Geometry & Sensitivity section
            var geoCard = CreateSectionCard("영역 크기 및 반응 감도");
            _geometryPreview = new ZoneGeometryPreviewControl(_appState);
            _geometryPreview.Margin = new Thickness(0, 0, 0, 14);
            geoCard.Children.Add(_geometryPreview);

            (_edgeRatioSlider, _edgeRatioValue, var ratioBlock) = CreateSliderRow(
                "모서리(Edge) 인식 길이", 0.15, 0.90, 0.05,
                "각 모서리 중앙에서 인식할 길이 비율입니다. 비율을 줄이면 꼭짓점으로 이동할 때 모서리가 먼저 작동하는 현상을 방지합니다.",
                val =>
                {
                    if (_suppressGeneralEvents) return;
                    _appState.UpdateGeneralSettings(s => s.EdgeLengthRatio = Math.Round(val, 2));
                });
            geoCard.Children.Add(ratioBlock);

            (_edgeThicknessSlider, _edgeThicknessValue, var thickBlock) = CreateSliderRow(
                "모서리(Edge) 감지 두께", 1, 20, 1, null,
                val =>
                {
                    if (_suppressGeneralEvents) return;
                    _appState.UpdateGeneralSettings(s => s.EdgeThickness = Math.Round(val));
                });
            geoCard.Children.Add(thickBlock);

            (_cornerSizeSlider, _cornerSizeValue, var cornerBlock) = CreateSliderRow(
                "꼭짓점(Corner) 영역 크기", 12, 160, 4,
                "각 꼭짓점의 정사각형 감지 크기입니다. 기본 권장값은 60 pt입니다.",
                val =>
                {
                    if (_suppressGeneralEvents) return;
                    _appState.UpdateGeneralSettings(s => s.CornerSize = Math.Round(val));
                });
            geoCard.Children.Add(cornerBlock);

            (_dwellSlider, _dwellValue, var dwellBlock) = CreateSliderRow(
                "반응 지연 시간 (실수 방지)", 0, 1000, 20,
                "0 ms는 모서리에 닿자마자 즉시 실행됩니다. (기본값: 0 ms)",
                val =>
                {
                    if (_suppressGeneralEvents) return;
                    _appState.UpdateGeneralSettings(s => s.DwellTimeMs = (int)Math.Round(val));
                }, isLast: true);
            geoCard.Children.Add(dwellBlock);
            container.Children.Add(WrapSectionCard("영역 크기 및 반응 감도", geoCard));

            // 3. Behavior & Multi-monitor section
            var behCard = CreateSectionCard("동작 방식 및 다중 모니터");
            _requireEntrySwitch = Theme.CreateToggleSwitch(_appState.Settings.RequireEntryWithModifiers, val =>
            {
                if (!_suppressGeneralEvents) _appState.UpdateGeneralSettings(s => s.RequireEntryWithModifiers = val);
            });
            behCard.Children.Add(CreateSettingRow(
                "모서리 진입 시점부터 키 조합이 눌려 있어야 작동",
                "켜두면 커서가 이미 모서리에 있을 때 단축키(예: Ctrl+W)를 눌러도 오작동하지 않습니다.",
                _requireEntrySwitch));

            _ignoreSharedSwitch = Theme.CreateToggleSwitch(_appState.Settings.IgnoreSharedMonitorEdges, val =>
            {
                if (!_suppressGeneralEvents) _appState.UpdateGeneralSettings(s => s.IgnoreSharedMonitorEdges = val);
            });
            behCard.Children.Add(CreateSettingRow(
                "다중 모니터 공유 경계 무시",
                "켜두면 연결된 다른 모니터로 커서를 넘길 때 경계선에서 오작동하지 않습니다.",
                _ignoreSharedSwitch, isLast: true));
            container.Children.Add(WrapSectionCard("동작 방식 및 다중 모니터", behCard));

            // 4. Config file section
            var cfgCard = CreateSectionCard("설정 파일");
            var openBtn = Theme.CreateStyledButton("탐색기에서 보기", onClick: () => _appState.OpenConfigInExplorer());
            cfgCard.Children.Add(CreateSettingRow("설정 파일 위치", _appState.ConfigFilePath, openBtn, isLast: true));
            container.Children.Add(WrapSectionCard("설정 파일", cfgCard));

            scroll.Content = container;
            return scroll;
        }

        private static Border WrapSectionCard(string title, StackPanel inner)
        {
            var outer = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 16) };
            outer.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextPrimary,
                Margin = new Thickness(4, 0, 0, 8)
            });
            var card = new Border
            {
                Background = Theme.CardBg,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 12, 16, 12),
                Child = inner
            };
            outer.Children.Add(card);
            return new Border { Child = outer };
        }

        private static StackPanel CreateSectionCard(string _) => new StackPanel { Orientation = Orientation.Vertical };

        private static UIElement CreateSettingRow(string title, string subtitle, UIElement rightControl, bool isLast = false)
        {
            var wrap = new StackPanel { Orientation = Orientation.Vertical };
            var dock = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            DockPanel.SetDock(rightControl, Dock.Right);
            dock.Children.Add(rightControl);

            var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            texts.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary
            });
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                texts.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    FontSize = 11,
                    Foreground = Theme.TextSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }
            dock.Children.Add(texts);
            wrap.Children.Add(dock);

            if (!isLast)
            {
                wrap.Children.Add(new Border { Height = 1, Background = Theme.SubtleBorderBrush, Margin = new Thickness(0, 8, 0, 8) });
            }
            return wrap;
        }

        private static (Slider slider, TextBlock valueText, UIElement block) CreateSliderRow(
            string title, double min, double max, double step, string caption, Action<double> onChanged, bool isLast = false)
        {
            var stack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 2, 0, 2) };
            var top = new DockPanel();
            var valueText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(valueText, Dock.Right);
            top.Children.Add(valueText);
            top.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary
            });
            stack.Children.Add(top);

            var slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                TickFrequency = step,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 6, 0, 2),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            slider.ValueChanged += (_, e) => onChanged(e.NewValue);
            stack.Children.Add(slider);

            if (!string.IsNullOrWhiteSpace(caption))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = caption,
                    FontSize = 11,
                    Foreground = Theme.TextSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }

            if (!isLast)
            {
                stack.Children.Add(new Border { Height = 1, Background = Theme.SubtleBorderBrush, Margin = new Thickness(0, 10, 0, 10) });
            }

            return (slider, valueText, stack);
        }

        private void AddRuleForSelectedZone()
        {
            var existing = _appState.RulesFor(_appState.SelectedZone);
            var defaultMod = existing.Count == 0 ? ModifierSet.Ctrl : (ModifierSet.Ctrl | ModifierSet.Shift);
            var newRule = new ZoneRule(
                _appState.SelectedZone,
                defaultMod,
                ZoneAction.System(SystemAction.TaskView));
            _appState.UpsertRule(newRule);
        }

        private void RefreshAll()
        {
            RefreshZonesTab();
            RefreshGeneralTab();
            RefreshOverlayToggles();
            RefreshStatus();
        }

        private void RefreshZonesTab()
        {
            _suppressGeneralEvents = true;
            try
            {
                if (_zonesEnabledSwitch.IsChecked != _appState.Settings.IsEnabled)
                    _zonesEnabledSwitch.IsChecked = _appState.Settings.IsEnabled;
            }
            finally
            {
                _suppressGeneralEvents = false;
            }

            _clearAllBtn.IsEnabled = _appState.Settings.Rules.Count > 0;
            _zoneMap.Refresh();

            var zone = _appState.SelectedZone;
            _selectedZoneGlyph.Text = zone.ArrowGlyph();
            _selectedZoneTitle.Text = zone.DisplayName();
            _selectedZoneSubtitle.Text = zone.IsCorner() ? "화면 꼭짓점 영역" : "꼭짓점을 제외한 화면 모서리 끝 영역";

            var zoneRules = _appState.RulesFor(zone);
            _rulesStack.Children.Clear();

            if (zoneRules.Count == 0)
            {
                _rulesScroll.Visibility = Visibility.Collapsed;
                _emptyPlaceholder.Visibility = Visibility.Visible;
                _emptyPlaceholderTitle.Text = $"'{zone.DisplayName()}'에 설정된 동작이 없습니다.";
            }
            else
            {
                _rulesScroll.Visibility = Visibility.Visible;
                _emptyPlaceholder.Visibility = Visibility.Collapsed;

                foreach (var rule in zoneRules)
                {
                    bool hasDup = HasDuplicateModifiers(rule, zoneRules);
                    _rulesStack.Children.Add(new RuleCardControl(_appState, rule, hasDup));
                }
            }
        }

        private void RefreshGeneralTab()
        {
            _suppressGeneralEvents = true;
            try
            {
                var s = _appState.Settings;
                _generalEnabledSwitch.IsChecked = s.IsEnabled;
                _launchAtLoginSwitch.IsChecked = s.LaunchAtLogin;
                _toastSwitch.IsChecked = s.ShowToastFeedback;

                _edgeRatioSlider.Value = s.EdgeLengthRatio;
                _edgeRatioValue.Text = $"{(int)Math.Round(s.EdgeLengthRatio * 100)}%";

                _edgeThicknessSlider.Value = s.EdgeThickness;
                _edgeThicknessValue.Text = $"{(int)Math.Round(s.EdgeThickness)} pt";

                _cornerSizeSlider.Value = s.CornerSize;
                _cornerSizeValue.Text = $"{(int)Math.Round(s.CornerSize)} pt";

                _dwellSlider.Value = s.DwellTimeMs;
                _dwellValue.Text = $"{s.DwellTimeMs} ms";

                _requireEntrySwitch.IsChecked = s.RequireEntryWithModifiers;
                _ignoreSharedSwitch.IsChecked = s.IgnoreSharedMonitorEdges;
            }
            finally
            {
                _suppressGeneralEvents = false;
            }

            _geometryPreview.Refresh();
        }

        private void RefreshOverlayToggles()
        {
            if (_zonesOverlaySwitch.IsChecked != _appState.ShowZoneOverlayOnScreen)
                _zonesOverlaySwitch.IsChecked = _appState.ShowZoneOverlayOnScreen;
            _geometryPreview.Refresh();
        }

        private void RefreshStatus()
        {
            string status = _appState.LastActionStatus;
            if (string.IsNullOrWhiteSpace(status))
            {
                _lastStatusText.Visibility = Visibility.Collapsed;
            }
            else
            {
                _lastStatusText.Visibility = Visibility.Visible;
                _lastStatusText.Text = $"⚡ {status}";
            }
        }

        private static bool HasDuplicateModifiers(ZoneRule rule, List<ZoneRule> zoneRules)
        {
            if (!rule.IsEnabled) return false;
            var sameMod = zoneRules.Where(r => r.IsEnabled && r.Modifiers == rule.Modifiers).ToList();
            if (sameMod.Count <= 1) return false;
            return !string.Equals(sameMod[0].Id, rule.Id, StringComparison.Ordinal);
        }
    }
}
