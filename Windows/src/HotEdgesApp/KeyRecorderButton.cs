using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
            _shortcut = shortcut?.Clone() ?? new KeyShortcut(0x20, ModifierSet.Ctrl, "Space");
            _onChanged = onChanged;

            Cursor = Cursors.Hand;
            MinWidth = 200;
            Focusable = true;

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

            var template = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border), "RecBorder");
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            border.SetValue(Border.PaddingProperty, new Thickness(12, 6, 12, 6));

            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);
            template.VisualTree = border;
            Template = template;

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

            var mods = ModifierSet.None;
            var kbMods = Keyboard.Modifiers;
            if (kbMods.HasFlag(ModifierKeys.Control)) mods |= ModifierSet.Ctrl;
            if (kbMods.HasFlag(ModifierKeys.Alt)) mods |= ModifierSet.Alt;
            if (kbMods.HasFlag(ModifierKeys.Shift)) mods |= ModifierSet.Shift;
            if (kbMods.HasFlag(ModifierKeys.Windows) ||
                (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LWIN) & 0x8000) != 0 ||
                (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RWIN) & 0x8000) != 0)
            {
                mods |= ModifierSet.Win;
            }

            if (vk == NativeMethods.VK_ESCAPE && mods == ModifierSet.None)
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
