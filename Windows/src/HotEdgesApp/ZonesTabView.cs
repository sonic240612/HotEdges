using System;
using System.Windows;
using System.Windows.Controls;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class ZonesTabView : Grid
    {
        private readonly AppState _appState;
        private readonly CheckBox _enabledSwitch;
        private readonly ScreenZoneMapControl _zoneMap;
        private readonly Button _clearAllBtn;
        private readonly CheckBox _overlaySwitch;
        private readonly TextBlock _lastStatusText;
        private readonly TextBlock _selectedZoneGlyph;
        private readonly TextBlock _selectedZoneTitle;
        private readonly TextBlock _selectedZoneSubtitle;
        private readonly StackPanel _rulesStack;
        private readonly ScrollViewer _rulesScroll;
        private readonly UIElement _emptyPlaceholder;
        private readonly TextBlock _emptyPlaceholderTitle;
        private bool _suppressEvents;

        public ZonesTabView(AppState appState)
        {
            _appState = appState;

            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(365), MinWidth = 320, MaxWidth = 420 });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left panel
            var leftScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Theme.PanelBg
            };
            var leftStack = new StackPanel { Margin = new Thickness(18) };

            var enableRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            _enabledSwitch = Theme.CreateToggleSwitch(_appState.Settings.IsEnabled, val =>
            {
                if (!_suppressEvents) _appState.SetEnabled(val);
            });
            DockPanel.SetDock(_enabledSwitch, Dock.Right);
            enableRow.Children.Add(_enabledSwitch);
            enableRow.Children.Add(new TextBlock
            {
                Text = "HotEdges 활성화",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            leftStack.Children.Add(enableRow);

            _zoneMap = new ScreenZoneMapControl(_appState) { Margin = new Thickness(0, 0, 0, 14) };
            leftStack.Children.Add(_zoneMap);

            var quickRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var presetBtn = Theme.CreateStyledButton("✨ 추천 프리셋 적용", onClick: () => _appState.ApplyRecommendedPreset());
            presetBtn.Margin = new Thickness(0, 0, 8, 0);
            _clearAllBtn = Theme.CreateStyledButton("🗑 전체 비우기", isDanger: true, onClick: () => _appState.ClearAllRules());
            quickRow.Children.Add(presetBtn);
            quickRow.Children.Add(_clearAllBtn);
            leftStack.Children.Add(quickRow);

            var overlayRow = new DockPanel { Margin = new Thickness(0, 2, 0, 12) };
            _overlaySwitch = Theme.CreateToggleSwitch(_appState.ShowZoneOverlayOnScreen, val => _appState.SetShowZoneOverlay(val));
            DockPanel.SetDock(_overlaySwitch, Dock.Right);
            overlayRow.Children.Add(_overlaySwitch);
            overlayRow.Children.Add(new TextBlock
            {
                Text = "실제 화면에 꼭짓점/모서리 범위 표시",
                FontSize = 12,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            leftStack.Children.Add(overlayRow);

            leftStack.Children.Add(new Border { Height = 1, Background = Theme.SubtleBorderBrush, Margin = new Thickness(0, 4, 0, 12) });
            leftStack.Children.Add(BuildActiveStatusBanner());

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
            Children.Add(leftScroll);

            // Divider
            var sep = new Border { Background = Theme.BorderBrush };
            Grid.SetColumn(sep, 1);
            Children.Add(sep);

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

            _emptyPlaceholder = BuildEmptyPlaceholder(out _emptyPlaceholderTitle);
            contentContainer.Children.Add(_rulesScroll);
            contentContainer.Children.Add(_emptyPlaceholder);
            rightDock.Children.Add(contentContainer);

            Grid.SetColumn(rightDock, 2);
            Children.Add(rightDock);
        }

        public void Refresh()
        {
            _suppressEvents = true;
            try
            {
                if (_enabledSwitch.IsChecked != _appState.Settings.IsEnabled)
                    _enabledSwitch.IsChecked = _appState.Settings.IsEnabled;
            }
            finally
            {
                _suppressEvents = false;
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
                    bool hasDup = RuleQueries.HasDuplicateModifiers(rule, zoneRules);
                    _rulesStack.Children.Add(new RuleCardControl(_appState, rule, hasDup));
                }
            }
        }

        public void RefreshZoneMap() => _zoneMap.Refresh();

        public void RefreshOverlayToggle()
        {
            if (_overlaySwitch.IsChecked != _appState.ShowZoneOverlayOnScreen)
                _overlaySwitch.IsChecked = _appState.ShowZoneOverlayOnScreen;
        }

        public void RefreshStatus()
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

        private static Border BuildActiveStatusBanner()
        {
            var banner = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Background = Theme.GreenSoftBrush,
                Margin = new Thickness(0, 0, 0, 10)
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = "✓ 전역 마우스 · 키보드 감시 활성화됨",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.GreenBrush
            });
            stack.Children.Add(new TextBlock
            {
                Text = "단축키 전송, 가상 데스크톱 이동, 화면 잠금, PowerShell 실행 등 모든 동작을 바로 사용할 수 있습니다.",
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            banner.Child = stack;
            return banner;
        }

        private UIElement BuildEmptyPlaceholder(out TextBlock titleText)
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

            titleText = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            stack.Children.Add(titleText);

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
    }
}
