using System;
using System.Windows;
using System.Windows.Controls;
using HotEdgesCore;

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
            BorderBrush = rule.IsEnabled ? Theme.BorderBrush : Theme.SubtleBorderBrush;
            Opacity = rule.IsEnabled ? 1.0 : 0.72;
            Margin = new Thickness(0, 0, 0, 12);

            var stack = new StackPanel { Orientation = Orientation.Vertical };
            stack.Children.Add(BuildHeaderRow());
            stack.Children.Add(new Border { Height = 1, Background = Theme.SubtleBorderBrush, Margin = new Thickness(0, 10, 0, 10) });
            stack.Children.Add(BuildModifierRow(hasDuplicateModifiers));
            stack.Children.Add(BuildActionKindRow());
            stack.Children.Add(ActionDetailEditorFactory.Build(_rule, UpdateRule));
            stack.Children.Add(BuildFooterRow());

            Child = stack;
        }

        private void UpdateRule(Action<ZoneRule> mutate)
        {
            var updated = _rule.Clone();
            mutate(updated);
            _appState.UpsertRule(updated);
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
            var toggle = Theme.CreateToggleSwitch(_rule.IsEnabled, val => UpdateRule(r => r.IsEnabled = val));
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
            row.Children.Add(ActionDetailEditorFactory.CreateFieldLabel("보조 키 조합"));

            foreach (var mod in ModifierSetExtensions.AllModifiers)
            {
                bool isOn = _rule.Modifiers.HasFlag(mod);
                var pill = Theme.CreateStyledButton(mod.ShortLabel(), isPrimary: isOn, onClick: () =>
                {
                    UpdateRule(r =>
                    {
                        if (isOn) r.Modifiers &= ~mod;
                        else r.Modifiers |= mod;
                    });
                });
                pill.Padding = new Thickness(10, 4, 10, 4);
                pill.FontSize = 11.5;
                pill.Margin = new Thickness(0, 0, 6, 0);
                row.Children.Add(pill);
            }

            if (_rule.Modifiers != ModifierSet.None)
            {
                var resetBtn = Theme.CreateStyledButton("초기화", onClick: () => UpdateRule(r => r.Modifiers = ModifierSet.None));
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
            row.Children.Add(ActionDetailEditorFactory.CreateFieldLabel("동작 유형"));

            var combo = ActionDetailEditorFactory.CreateComboBox(width: 260);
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
                    UpdateRule(r => r.Action = ZoneAction.CreateDefault(newKind));
                }
            };

            row.Children.Add(combo);
            return row;
        }

        private UIElement BuildFooterRow()
        {
            var row = new DockPanel();
            var lbl = ActionDetailEditorFactory.CreateFieldLabel("표시 이름");
            DockPanel.SetDock(lbl, Dock.Left);
            row.Children.Add(lbl);

            var box = ActionDetailEditorFactory.CreateTextBox(_rule.CustomLabel ?? string.Empty, "선택 사항 (예: 창 왼쪽 정렬)");
            box.FontSize = 11.5;
            box.LostFocus += (_, _) =>
            {
                string next = string.IsNullOrWhiteSpace(box.Text) ? null : box.Text;
                if (!string.Equals(next, _rule.CustomLabel, StringComparison.Ordinal))
                {
                    UpdateRule(r => r.CustomLabel = next);
                }
            };
            row.Children.Add(box);
            return row;
        }
    }
}
