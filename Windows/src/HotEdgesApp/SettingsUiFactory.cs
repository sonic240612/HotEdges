using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HotEdgesApp
{
    /// <summary>
    /// Shared layout builders for Settings tabs (section cards, labeled toggle/action rows, slider rows).
    /// </summary>
    internal static class SettingsUiFactory
    {
        public static StackPanel CreateSectionBody() => new StackPanel { Orientation = Orientation.Vertical };

        public static Border WrapSectionCard(string title, StackPanel inner)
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

        public static UIElement CreateSettingRow(string title, string subtitle, UIElement rightControl, bool isLast = false)
        {
            var wrap = new StackPanel { Orientation = Orientation.Vertical };
            var dock = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            DockPanel.SetDock(rightControl, Dock.Right);
            dock.Children.Add(rightControl);

            var texts = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 16, 0)
            };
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
                wrap.Children.Add(new Border
                {
                    Height = 1,
                    Background = Theme.SubtleBorderBrush,
                    Margin = new Thickness(0, 8, 0, 8)
                });
            }
            return wrap;
        }

        public static (Slider Slider, TextBlock ValueText, UIElement Block) CreateSliderRow(
            string title,
            double min,
            double max,
            double step,
            string caption,
            Action<double> onChanged,
            bool isLast = false)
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
                Cursor = Cursors.Hand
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
                stack.Children.Add(new Border
                {
                    Height = 1,
                    Background = Theme.SubtleBorderBrush,
                    Margin = new Thickness(0, 10, 0, 10)
                });
            }

            return (slider, valueText, stack);
        }
    }
}
