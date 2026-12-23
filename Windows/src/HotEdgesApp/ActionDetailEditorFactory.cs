using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using HotEdgesCore;
using Microsoft.Win32;

namespace HotEdgesApp
{
    /// <summary>
    /// Builds the action-specific detail editor UI for a ZoneRule card.
    /// Extracted from RuleCardControl to keep card layout and action-editor concerns separate.
    /// </summary>
    internal static class ActionDetailEditorFactory
    {
        public static UIElement Build(ZoneRule rule, Action<Action<ZoneRule>> updateRule)
        {
            var wrap = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };

            switch (rule.Action.Kind)
            {
                case ZoneActionKind.System:
                    wrap.Children.Add(BuildSystemActionEditor(rule, updateRule));
                    break;

                case ZoneActionKind.KeyShortcut:
                    wrap.Children.Add(BuildKeyShortcutEditor(rule, updateRule));
                    break;

                case ZoneActionKind.ShellScript:
                    BuildShellScriptEditor(wrap, rule, updateRule);
                    break;

                case ZoneActionKind.OpenApp:
                    wrap.Children.Add(BuildOpenAppEditor(rule, updateRule));
                    break;

                case ZoneActionKind.OpenURL:
                    wrap.Children.Add(BuildOpenUrlEditor(rule, updateRule));
                    break;
            }

            return wrap;
        }

        private static UIElement BuildSystemActionEditor(ZoneRule rule, Action<Action<ZoneRule>> updateRule)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(CreateFieldLabel("시스템 동작"));

            var combo = CreateComboBox(width: 300);
            foreach (var sys in SystemActionExtensions.All)
            {
                combo.Items.Add(new ComboBoxItem
                {
                    Content = $"{sys.Glyph()}  {sys.DisplayName()}",
                    Tag = sys
                });
            }
            combo.SelectedIndex = Array.IndexOf(SystemActionExtensions.All, rule.Action.SystemActionValue);
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedItem is ComboBoxItem item && item.Tag is SystemAction newSys)
                {
                    updateRule(r => r.Action = ZoneAction.System(newSys));
                }
            };
            row.Children.Add(combo);
            return row;
        }

        private static UIElement BuildKeyShortcutEditor(ZoneRule rule, Action<Action<ZoneRule>> updateRule)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(CreateFieldLabel("전송 단축키"));
            var recorder = new KeyRecorderButton(
                rule.Action.Shortcut,
                captured => updateRule(r => r.Action = ZoneAction.KeyShortcutAction(captured)));
            row.Children.Add(recorder);
            return row;
        }

        private static void BuildShellScriptEditor(StackPanel wrap, ZoneRule rule, Action<Action<ZoneRule>> updateRule)
        {
            var row = new DockPanel();
            var lbl = CreateFieldLabel("PowerShell");
            lbl.VerticalAlignment = VerticalAlignment.Top;
            lbl.Margin = new Thickness(0, 6, 8, 0);
            DockPanel.SetDock(lbl, Dock.Left);
            row.Children.Add(lbl);

            var box = new TextBox
            {
                Text = rule.Action.Script ?? string.Empty,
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
                if (!string.Equals(box.Text, rule.Action.Script ?? string.Empty, StringComparison.Ordinal))
                {
                    updateRule(r => r.Action.Script = box.Text);
                }
            };
            row.Children.Add(box);
            wrap.Children.Add(row);

            var bgRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(UiConstants.RuleFieldLabelWidth + 8, 6, 0, 0)
            };
            var bgCb = new CheckBox
            {
                Content = "백그라운드 실행 (종료 대기 안 함)",
                IsChecked = rule.Action.RunInBackground,
                FontFamily = Theme.UiFont,
                FontSize = 11.5,
                Foreground = Theme.TextSecondary
            };
            bgCb.Checked += (_, _) => updateRule(r => r.Action.RunInBackground = true);
            bgCb.Unchecked += (_, _) => updateRule(r => r.Action.RunInBackground = false);
            bgRow.Children.Add(bgCb);
            wrap.Children.Add(bgRow);
        }

        private static UIElement BuildOpenAppEditor(ZoneRule rule, Action<Action<ZoneRule>> updateRule)
        {
            var row = new DockPanel();
            var lbl = CreateFieldLabel("대상 앱");
            DockPanel.SetDock(lbl, Dock.Left);
            row.Children.Add(lbl);

            var pickBtn = Theme.CreateStyledButton("앱 선택...", onClick: () => ChooseApplication(updateRule));
            pickBtn.Padding = new Thickness(10, 4, 10, 4);
            pickBtn.FontSize = 11.5;
            DockPanel.SetDock(pickBtn, Dock.Right);
            row.Children.Add(pickBtn);

            var infoPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var appIconSource = IconHelper.ExtractBitmapSource(rule.Action.AppPath, UiConstants.RuleCardIconSizePx);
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

            string display = !string.IsNullOrWhiteSpace(rule.Action.AppName)
                ? rule.Action.AppName
                : (string.IsNullOrWhiteSpace(rule.Action.AppPath) ? "선택된 앱 없음" : rule.Action.AppPath);

            infoPanel.Children.Add(new TextBlock
            {
                Text = display,
                FontFamily = Theme.UiFont,
                FontSize = 12.5,
                Foreground = string.IsNullOrWhiteSpace(rule.Action.AppPath) ? Theme.TextSecondary : Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            row.Children.Add(infoPanel);
            return row;
        }

        private static UIElement BuildOpenUrlEditor(ZoneRule rule, Action<Action<ZoneRule>> updateRule)
        {
            var row = new DockPanel();
            var lbl = CreateFieldLabel("URL / 경로");
            DockPanel.SetDock(lbl, Dock.Left);
            row.Children.Add(lbl);

            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            var fileBtn = Theme.CreateStyledButton("파일...", onClick: () => ChooseFile(updateRule));
            fileBtn.Padding = new Thickness(9, 4, 9, 4);
            fileBtn.FontSize = 11.5;
            fileBtn.Margin = new Thickness(6, 0, 4, 0);
            var folderBtn = Theme.CreateStyledButton("폴더...", onClick: () => ChooseFolder(updateRule));
            folderBtn.Padding = new Thickness(9, 4, 9, 4);
            folderBtn.FontSize = 11.5;
            btns.Children.Add(fileBtn);
            btns.Children.Add(folderBtn);
            DockPanel.SetDock(btns, Dock.Right);
            row.Children.Add(btns);

            var urlBox = CreateTextBox(rule.Action.UrlString ?? string.Empty, "https://... 또는 C:\\... 경로");
            urlBox.LostFocus += (_, _) =>
            {
                if (!string.Equals(urlBox.Text, rule.Action.UrlString ?? string.Empty, StringComparison.Ordinal))
                {
                    updateRule(r => r.Action.UrlString = urlBox.Text);
                }
            };
            row.Children.Add(urlBox);
            return row;
        }

        private static void ChooseApplication(Action<Action<ZoneRule>> updateRule)
        {
            var dlg = new OpenFileDialog
            {
                Title = "실행할 프로그램 선택",
                Filter = "실행 파일 (*.exe;*.lnk;*.bat;*.cmd)|*.exe;*.lnk;*.bat;*.cmd|모든 파일 (*.*)|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            };
            if (dlg.ShowDialog() == true)
            {
                updateRule(r => r.Action = ZoneAction.OpenApp(dlg.FileName, Path.GetFileNameWithoutExtension(dlg.FileName)));
            }
        }

        private static void ChooseFile(Action<Action<ZoneRule>> updateRule)
        {
            var dlg = new OpenFileDialog
            {
                Title = "열 파일 선택",
                Filter = "모든 파일 (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                updateRule(r => r.Action = ZoneAction.OpenURL(dlg.FileName));
            }
        }

        private static void ChooseFolder(Action<Action<ZoneRule>> updateRule)
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "열 폴더를 선택하세요",
                ShowNewFolderButton = true
            };
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
            {
                updateRule(r => r.Action = ZoneAction.OpenURL(dlg.SelectedPath));
            }
        }

        public static TextBlock CreateFieldLabel(string text) => new TextBlock
        {
            Text = text,
            FontFamily = Theme.UiFont,
            FontSize = 11.5,
            Foreground = Theme.TextSecondary,
            Width = UiConstants.RuleFieldLabelWidth,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };

        public static ComboBox CreateComboBox(double width) => new ComboBox
        {
            Width = width,
            FontFamily = Theme.UiFont,
            FontSize = 12,
            Padding = new Thickness(8, 5, 8, 5),
            Foreground = Theme.BrushFrom("#111827"),
            VerticalAlignment = VerticalAlignment.Center
        };

        public static TextBox CreateTextBox(string text, string placeholder) => new TextBox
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
    }
}
