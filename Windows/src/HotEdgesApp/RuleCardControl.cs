using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HotEdgesCore;
using Microsoft.Win32;

namespace HotEdgesApp
{
    public sealed class RuleCardControl : Border
    {
        private readonly AppState _appState;
        private readonly ZoneRule _rule;

        public RuleCardControl(AppState appState, ZoneRule rule, bool hasDuplicateModifiers)
        {
            _appState = appState;
            _rule = rule;

            CornerRadius = new CornerRadius(12);
            Padding = new Thickness(14);
            Background = Theme.CardBg;
            BorderThickness = new Thickness(1);
            BorderBrush = rule.IsEnabled
                ? Theme.BorderBrush
                : Theme.SubtleBorderBrush;
            Opacity = rule.IsEnabled ? 1.0 : 0.72;
            Margin = new Thickness(0, 0, 0, 12);

            var stack = new StackPanel { Orientation = Orientation.Vertical };
            stack.Children.Add(BuildHeaderRow());
            stack.Children.Add(new Border { Height = 1, Background = Theme.SubtleBorderBrush, Margin = new Thickness(0, 10, 0, 10) });
            stack.Children.Add(BuildModifierRow(hasDuplicateModifiers));
            stack.Children.Add(BuildActionKindRow());
            stack.Children.Add(BuildActionDetailEditor());
            stack.Children.Add(BuildFooterRow());

            Child = stack;
        }

        private UIElement BuildHeaderRow()
        {
            var row = new DockPanel();

            var rightButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var testBtn = Theme.CreateStyledButton("▶ 테스트", onClick: () => _appState.TestRule(_rule));
            testBtn.Padding = new Thickness(10, 4, 10, 4);
            testBtn.FontSize = 11.5;
            testBtn.Margin = new Thickness(0, 0, 6, 0);

            var delBtn = Theme.CreateStyledButton("🗑", isDanger: true, onClick: () => _appState.DeleteRule(_rule.Id));
            delBtn.Padding = new Thickness(8, 4, 8, 4);
            delBtn.FontSize = 11.5;
            delBtn.ToolTip = "규칙 삭제";

            rightButtons.Children.Add(testBtn);
            rightButtons.Children.Add(delBtn);
            DockPanel.SetDock(rightButtons, Dock.Right);
            row.Children.Add(rightButtons);

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var toggle = Theme.CreateToggleSwitch(_rule.IsEnabled, val =>
            {
                var updated = _rule.Clone();
                updated.IsEnabled = val;
                _appState.UpsertRule(updated);
            });
            toggle.Margin = new Thickness(0, 0, 10, 0);

            var glyph = new TextBlock
            {
                Text = _rule.Action.Glyph,
                FontFamily = Theme.UiFont,
                FontSize = 14,
                Foreground = Theme.AccentBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };

            var title = new TextBlock
            {
                Text = _rule.DisplayLabel,
                FontFamily = Theme.UiFont,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            left.Children.Add(toggle);
            left.Children.Add(glyph);
            left.Children.Add(title);
            row.Children.Add(left);

            return row;
        }

        private UIElement BuildModifierRow(bool hasDuplicateModifiers)
        {
            var container = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };

            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(CreateFieldLabel("보조 키 조합"));

            foreach (var mod in ModifierSetExtensions.AllModifiers)
            {
                bool isOn = _rule.Modifiers.HasFlag(mod);
                var pill = Theme.CreateStyledButton(mod.ShortLabel(), isPrimary: isOn, onClick: () =>
                {
                    var updated = _rule.Clone();
                    if (isOn) updated.Modifiers &= ~mod;
                    else updated.Modifiers |= mod;
                    _appState.UpsertRule(updated);
                });
                pill.Padding = new Thickness(10, 4, 10, 4);
                pill.FontSize = 11.5;
                pill.Margin = new Thickness(0, 0, 6, 0);
                row.Children.Add(pill);
            }

            if (_rule.Modifiers != ModifierSet.None)
            {
                var resetBtn = Theme.CreateStyledButton("초기화", onClick: () =>
                {
                    var updated = _rule.Clone();
                    updated.Modifiers = ModifierSet.None;
                    _appState.UpsertRule(updated);
                });
                resetBtn.Padding = new Thickness(8, 4, 8, 4);
                resetBtn.FontSize = 11;
                row.Children.Add(resetBtn);
            }

            container.Children.Add(row);

            if (hasDuplicateModifiers)
            {
                container.Children.Add(new TextBlock
                {
                    Text = "⚠ 같은 영역에 동일한 키 조합 규칙이 이미 활성화되어 있습니다. 위쪽 규칙만 실행됩니다.",
                    FontFamily = Theme.UiFont,
                    FontSize = 11.5,
                    Foreground = Theme.OrangeBrush,
                    Margin = new Thickness(0, 6, 0, 0),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            return container;
        }

        private UIElement BuildActionKindRow()
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            row.Children.Add(CreateFieldLabel("동작 유형"));

            var combo = CreateComboBox();
            combo.Width = 260;
            foreach (var kind in ZoneActionKindExtensions.All)
            {
                combo.Items.Add(new ComboBoxItem
                {
                    Content = $"{kind.Glyph()}  {kind.DisplayName()}",
                    Tag = kind
                });
            }
            combo.SelectedIndex = Array.IndexOf(ZoneActionKindExtensions.All, _rule.Action.Kind);
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedItem is ComboBoxItem item && item.Tag is ZoneActionKind newKind)
                {
                    if (newKind == _rule.Action.Kind) return;
                    var updated = _rule.Clone();
                    updated.Action = newKind switch
                    {
                        ZoneActionKind.System => ZoneAction.System(SystemAction.TaskView),
                        ZoneActionKind.KeyShortcut => ZoneAction.KeyShortcutAction(new KeyShortcut(0x20, ModifierSet.Ctrl, "Space")),
                        ZoneActionKind.ShellScript => ZoneAction.ShellScript("Start-Process wt", runInBackground: true),
                        ZoneActionKind.OpenApp => ZoneAction.OpenApp(@"C:\Windows\System32\notepad.exe", "메모장"),
                        ZoneActionKind.OpenURL => ZoneAction.OpenURL("https://"),
                        _ => ZoneAction.System(SystemAction.TaskView)
                    };
                    _appState.UpsertRule(updated);
                }
            };

            row.Children.Add(combo);
            return row;
        }

        private UIElement BuildActionDetailEditor()
        {
            var wrap = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };

            switch (_rule.Action.Kind)
            {
                case ZoneActionKind.System:
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal };
                    row.Children.Add(CreateFieldLabel("시스템 동작"));

                    var combo = CreateComboBox();
                    combo.Width = 300;
                    foreach (var sys in SystemActionExtensions.All)
                    {
                        combo.Items.Add(new ComboBoxItem
                        {
                            Content = $"{sys.Glyph()}  {sys.DisplayName()}",
                            Tag = sys
                        });
                    }
                    combo.SelectedIndex = Array.IndexOf(SystemActionExtensions.All, _rule.Action.SystemActionValue);
                    combo.SelectionChanged += (_, _) =>
                    {
                        if (combo.SelectedItem is ComboBoxItem item && item.Tag is SystemAction newSys)
                        {
                            var updated = _rule.Clone();
                            updated.Action = ZoneAction.System(newSys);
                            _appState.UpsertRule(updated);
                        }
                    };
                    row.Children.Add(combo);
                    wrap.Children.Add(row);
                    break;
                }

                case ZoneActionKind.KeyShortcut:
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal };
                    row.Children.Add(CreateFieldLabel("전송 단축키"));
                    var recorder = new KeyRecorderButton(_rule.Action.Shortcut, captured =>
                    {
                        var updated = _rule.Clone();
                        updated.Action = ZoneAction.KeyShortcutAction(captured);
                        _appState.UpsertRule(updated);
                    });
                    row.Children.Add(recorder);
                    wrap.Children.Add(row);
                    break;
                }

                case ZoneActionKind.ShellScript:
                {
                    var row = new DockPanel();
                    var lbl = CreateFieldLabel("PowerShell");
                    lbl.VerticalAlignment = VerticalAlignment.Top;
                    lbl.Margin = new Thickness(0, 6, 8, 0);
                    DockPanel.SetDock(lbl, Dock.Left);
                    row.Children.Add(lbl);

                    var box = new TextBox
                    {
                        Text = _rule.Action.Script ?? string.Empty,
                        AcceptsReturn = true,
                        TextWrapping = TextWrapping.Wrap,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        Height = 72,
                        FontFamily = Theme.MonoFont,
                        FontSize = 12,
                        Padding = new Thickness(8, 6, 8, 6),
                        Background = Theme.InputBg,
                        Foreground = Theme.TextPrimary,
                        BorderBrush = Theme.BorderBrush,
                        BorderThickness = new Thickness(1)
                    };
                    box.LostFocus += (_, _) =>
                    {
                        if (!string.Equals(box.Text, _rule.Action.Script ?? string.Empty, StringComparison.Ordinal))
                        {
                            var updated = _rule.Clone();
                            updated.Action.Script = box.Text;
                            _appState.UpsertRule(updated);
                        }
                    };
                    row.Children.Add(box);
                    wrap.Children.Add(row);

                    var bgRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(88, 6, 0, 0) };
                    var bgCb = new CheckBox
                    {
                        Content = "백그라운드 실행 (종료 대기 안 함)",
                        IsChecked = _rule.Action.RunInBackground,
                        FontFamily = Theme.UiFont,
                        FontSize = 11.5,
                        Foreground = Theme.TextSecondary
                    };
                    bgCb.Checked += (_, _) =>
                    {
                        var updated = _rule.Clone();
                        updated.Action.RunInBackground = true;
                        _appState.UpsertRule(updated);
                    };
                    bgCb.Unchecked += (_, _) =>
                    {
                        var updated = _rule.Clone();
                        updated.Action.RunInBackground = false;
                        _appState.UpsertRule(updated);
                    };
                    bgRow.Children.Add(bgCb);
                    wrap.Children.Add(bgRow);
                    break;
                }

                case ZoneActionKind.OpenApp:
                {
                    var row = new DockPanel();
                    var lbl = CreateFieldLabel("대상 앱");
                    DockPanel.SetDock(lbl, Dock.Left);
                    row.Children.Add(lbl);

                    var pickBtn = Theme.CreateStyledButton("앱 선택...", onClick: ChooseApplication);
                    pickBtn.Padding = new Thickness(10, 4, 10, 4);
                    pickBtn.FontSize = 11.5;
                    DockPanel.SetDock(pickBtn, Dock.Right);
                    row.Children.Add(pickBtn);

                    var infoPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    var appIconSource = TryExtractIcon(_rule.Action.AppPath);
                    if (appIconSource != null)
                    {
                        infoPanel.Children.Add(new Image
                        {
                            Source = appIconSource,
                            Width = 20,
                            Height = 20,
                            Margin = new Thickness(0, 0, 8, 0)
                        });
                    }

                    string display = !string.IsNullOrWhiteSpace(_rule.Action.AppName)
                        ? _rule.Action.AppName
                        : (string.IsNullOrWhiteSpace(_rule.Action.AppPath) ? "선택된 앱 없음" : _rule.Action.AppPath);

                    infoPanel.Children.Add(new TextBlock
                    {
                        Text = display,
                        FontFamily = Theme.UiFont,
                        FontSize = 12.5,
                        Foreground = string.IsNullOrWhiteSpace(_rule.Action.AppPath) ? Theme.TextSecondary : Theme.TextPrimary,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    row.Children.Add(infoPanel);
                    wrap.Children.Add(row);
                    break;
                }

                case ZoneActionKind.OpenURL:
                {
                    var row = new DockPanel();
                    var lbl = CreateFieldLabel("URL / 경로");
                    DockPanel.SetDock(lbl, Dock.Left);
                    row.Children.Add(lbl);

                    var btns = new StackPanel { Orientation = Orientation.Horizontal };
                    var fileBtn = Theme.CreateStyledButton("파일...", onClick: ChooseFile);
                    fileBtn.Padding = new Thickness(9, 4, 9, 4);
                    fileBtn.FontSize = 11.5;
                    fileBtn.Margin = new Thickness(6, 0, 4, 0);
                    var folderBtn = Theme.CreateStyledButton("폴더...", onClick: ChooseFolder);
                    folderBtn.Padding = new Thickness(9, 4, 9, 4);
                    folderBtn.FontSize = 11.5;
                    btns.Children.Add(fileBtn);
                    btns.Children.Add(folderBtn);
                    DockPanel.SetDock(btns, Dock.Right);
                    row.Children.Add(btns);

                    var urlBox = CreateTextBox(_rule.Action.UrlString ?? string.Empty, "https://... 또는 C:\\... 경로");
                    urlBox.LostFocus += (_, _) =>
                    {
                        if (!string.Equals(urlBox.Text, _rule.Action.UrlString ?? string.Empty, StringComparison.Ordinal))
                        {
                            var updated = _rule.Clone();
                            updated.Action.UrlString = urlBox.Text;
                            _appState.UpsertRule(updated);
                        }
                    };
                    row.Children.Add(urlBox);
                    wrap.Children.Add(row);
                    break;
                }
            }

            return wrap;
        }

        private UIElement BuildFooterRow()
        {
            var row = new DockPanel();
            var lbl = CreateFieldLabel("표시 이름");
            DockPanel.SetDock(lbl, Dock.Left);
            row.Children.Add(lbl);

            var box = CreateTextBox(_rule.CustomLabel ?? string.Empty, "선택 사항 (예: 창 왼쪽 정렬)");
            box.FontSize = 11.5;
            box.LostFocus += (_, _) =>
            {
                string next = string.IsNullOrWhiteSpace(box.Text) ? null : box.Text;
                if (!string.Equals(next, _rule.CustomLabel, StringComparison.Ordinal))
                {
                    var updated = _rule.Clone();
                    updated.CustomLabel = next;
                    _appState.UpsertRule(updated);
                }
            };
            row.Children.Add(box);
            return row;
        }

        private void ChooseApplication()
        {
            var dlg = new OpenFileDialog
            {
                Title = "실행할 프로그램 선택",
                Filter = "실행 파일 (*.exe;*.lnk;*.bat;*.cmd)|*.exe;*.lnk;*.bat;*.cmd|모든 파일 (*.*)|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            };
            if (dlg.ShowDialog() == true)
            {
                var updated = _rule.Clone();
                updated.Action = ZoneAction.OpenApp(dlg.FileName, Path.GetFileNameWithoutExtension(dlg.FileName));
                _appState.UpsertRule(updated);
            }
        }

        private void ChooseFile()
        {
            var dlg = new OpenFileDialog
            {
                Title = "열 파일 선택",
                Filter = "모든 파일 (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                var updated = _rule.Clone();
                updated.Action = ZoneAction.OpenURL(dlg.FileName);
                _appState.UpsertRule(updated);
            }
        }

        private void ChooseFolder()
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "열 폴더를 선택하세요",
                ShowNewFolderButton = true
            };
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
            {
                var updated = _rule.Clone();
                updated.Action = ZoneAction.OpenURL(dlg.SelectedPath);
                _appState.UpsertRule(updated);
            }
        }

        private static TextBlock CreateFieldLabel(string text) => new TextBlock
        {
            Text = text,
            FontFamily = Theme.UiFont,
            FontSize = 11.5,
            Foreground = Theme.TextSecondary,
            Width = 80,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };

        private static ComboBox CreateComboBox() => new ComboBox
        {
            FontFamily = Theme.UiFont,
            FontSize = 12,
            Padding = new Thickness(8, 5, 8, 5),
            Foreground = Theme.BrushFrom("#111827"),
            VerticalAlignment = VerticalAlignment.Center
        };

        private static TextBox CreateTextBox(string text, string placeholder)
        {
            var box = new TextBox
            {
                Text = text,
                FontFamily = Theme.UiFont,
                FontSize = 12,
                Padding = new Thickness(8, 5, 8, 5),
                Background = Theme.InputBg,
                Foreground = Theme.TextPrimary,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1),
                ToolTip = placeholder
            };
            return box;
        }

        private static BitmapSource TryExtractIcon(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
                using var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (ico == null) return null;
                var bmp = Imaging.CreateBitmapSourceFromHIcon(
                    ico.Handle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromWidthAndHeight(24, 24));
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }
    }
}
