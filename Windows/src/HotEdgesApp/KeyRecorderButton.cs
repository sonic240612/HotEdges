using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class KeyRecorderButton : Button
    {
        private bool _isRecording;
        private KeyShortcut _shortcut;
        private readonly Action<KeyShortcut> _onChanged;
        private readonly TextBlock _label;
        private readonly TextBlock _icon;

        public KeyRecorderButton(KeyShortcut shortcut, Action<KeyShortcut> onChanged)
        {
            _shortcut = shortcut?.Clone() ?? KeyShortcut.CreateDefault();
            _onChanged = onChanged;

            Cursor = Cursors.Hand;
            MinWidth = 200;
            Focusable = true;
            BorderThickness = new Thickness(1);

            _icon = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };

            _label = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };

            var stack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            stack.Children.Add(_icon);
            stack.Children.Add(_label);
            Content = stack;

            Template = Theme.CreateRoundedButtonTemplate(
                cornerRadius: 7,
                padding: new Thickness(12, 6, 12, 6),
                useBoundPadding: false);

            Click += (_, _) =>
            {
                _isRecording = !_isRecording;
                if (_isRecording) Focus();
                UpdateVisuals();
            };

            LostFocus += (_, _) =>
            {
                if (_isRecording)
                {
                    _isRecording = false;
                    UpdateVisuals();
                }
            };

            PreviewKeyDown += OnPreviewKeyDown;
            UpdateVisuals();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!_isRecording) return;

            e.Handled = true;
            var key = (e.Key == Key.System) ? e.SystemKey : e.Key;
            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk == 0 || KeyCodeMapper.IsModifierVirtualKey(vk))
            {
                return;
            }

            var mods = ReadActiveModifiers();

            if (vk == VirtualKeyCodes.Escape && mods == ModifierSet.None)
            {
                _isRecording = false;
                UpdateVisuals();
                return;
            }

            string keyName = KeyCodeMapper.DisplayName(vk);
            _shortcut = new KeyShortcut(vk, mods, keyName);
            _isRecording = false;
            UpdateVisuals();
            _onChanged?.Invoke(_shortcut.Clone());
        }

        private static ModifierSet ReadActiveModifiers()
        {
            var mods = ModifierSet.None;
            var kbMods = Keyboard.Modifiers;
            if (kbMods.HasFlag(ModifierKeys.Control)) mods |= ModifierSet.Ctrl;
            if (kbMods.HasFlag(ModifierKeys.Alt)) mods |= ModifierSet.Alt;
            if (kbMods.HasFlag(ModifierKeys.Shift)) mods |= ModifierSet.Shift;
            if (kbMods.HasFlag(ModifierKeys.Windows) ||
                NativeMethods.IsKeyDown(NativeMethods.VK_LWIN) ||
                NativeMethods.IsKeyDown(NativeMethods.VK_RWIN))
            {
                mods |= ModifierSet.Win;
            }
            return mods;
        }

        private void UpdateVisuals()
        {
            if (_isRecording)
            {
                Background = Theme.RedSoftBrush;
                BorderBrush = Theme.RedBrush;
                _icon.Text = "●";
                _icon.Foreground = Theme.RedBrush;
                _label.Text = "원하는 단축키를 누르세요 (ESC 취소)";
                _label.FontWeight = FontWeights.Medium;
                _label.Foreground = Theme.TextPrimary;
            }
            else
            {
                Background = Theme.InputBg;
                BorderBrush = Theme.BorderBrush;
                _icon.Text = "⌨";
                _icon.Foreground = Theme.TextSecondary;
                _label.Text = _shortcut.DisplayString;
                _label.FontWeight = FontWeights.SemiBold;
                _label.Foreground = Theme.TextPrimary;
            }
        }
    }
}
