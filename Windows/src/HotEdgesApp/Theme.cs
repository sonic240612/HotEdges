using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using HotEdgesCore;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;
using WpfFontFamily = System.Windows.Media.FontFamily;

namespace HotEdgesApp
{
    public static class Theme
    {
        public static readonly WpfFontFamily UiFont = new WpfFontFamily("Malgun Gothic, Segoe UI Variable Text, Segoe UI");
        public static readonly WpfFontFamily MonoFont = new WpfFontFamily("Cascadia Mono, Consolas, Malgun Gothic");

        /// <summary>
        /// Injected theme reader; defaults to Windows registry preference reader.
        /// </summary>
        public static IThemePreferenceReader ThemeReader { get; set; } = WindowsThemePreferenceReader.Instance;

        public static bool IsDarkMode => ThemeReader?.IsDarkMode() ?? false;

        public static WpfBrush WindowBg => BrushFrom(IsDarkMode ? "#181A20" : "#F4F6FA");
        public static WpfBrush PanelBg => BrushFrom(IsDarkMode ? "#20232B" : "#FFFFFF");
        public static WpfBrush CardBg => BrushFrom(IsDarkMode ? "#252932" : "#FFFFFF");
        public static WpfBrush SubtleBg => BrushFrom(IsDarkMode ? "#2C313C" : "#EEF1F6");
        public static WpfBrush InputBg => BrushFrom(IsDarkMode ? "#1B1E24" : "#FFFFFF");
        public static WpfBrush BorderBrush => BrushFrom(IsDarkMode ? "#373D4A" : "#DCE1EA");
        public static WpfBrush SubtleBorderBrush => BrushFrom(IsDarkMode ? "#2E333E" : "#E7EBF2");
        public static WpfBrush TextPrimary => BrushFrom(IsDarkMode ? "#F3F4F6" : "#111827");
        public static WpfBrush TextSecondary => BrushFrom(IsDarkMode ? "#9CA3AF" : "#6B7280");

        public static WpfBrush AccentBrush => BrushFrom("#2563EB");
        public static WpfBrush AccentHoverBrush => BrushFrom("#1D4ED8");
        public static WpfBrush AccentSoftBrush => BrushFrom(IsDarkMode ? "#1E3A5F" : "#DBEAFE");
        public static WpfBrush TealBrush => BrushFrom("#0D9488");
        public static WpfBrush GreenBrush => BrushFrom("#16A34A");
        public static WpfBrush GreenSoftBrush => BrushFrom(IsDarkMode ? "#143322" : "#DCFCE7");
        public static WpfBrush OrangeBrush => BrushFrom("#EA580C");
        public static WpfBrush RedBrush => BrushFrom("#DC2626");
        public static WpfBrush RedSoftBrush => BrushFrom(IsDarkMode ? "#3B1818" : "#FEE2E2");

        public static WpfColor ColorOf(WpfBrush brush) => ((SolidColorBrush)brush).Color;

        public static SolidColorBrush BrushFrom(string hex)
        {
            var color = (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public static SolidColorBrush BrushWithAlpha(WpfColor baseColor, byte alpha)
        {
            var b = new SolidColorBrush(WpfColor.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B));
            b.Freeze();
            return b;
        }

        public static WpfBrush ZoneAccentBrush(ScreenZone zone) =>
            zone.IsCorner() ? AccentBrush : TealBrush;

        public static ControlTemplate CreateRoundedButtonTemplate(
            double cornerRadius = 7,
            Thickness? padding = null,
            WpfBrush hoverBackground = null,
            bool addDisabledOpacity = false,
            bool useBoundPadding = true)
        {
            var template = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border), "BtnBorder");
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
            if (useBoundPadding)
            {
                border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            }
            else if (padding.HasValue)
            {
                border.SetValue(Border.PaddingProperty, padding.Value);
            }

            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);
            template.VisualTree = border;

            if (hoverBackground != null)
            {
                var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
                hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBackground, "BtnBorder"));
                template.Triggers.Add(hoverTrigger);
            }

            if (addDisabledOpacity)
            {
                var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
                disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "BtnBorder"));
                template.Triggers.Add(disabledTrigger);
            }

            return template;
        }

        public static CheckBox CreateToggleSwitch(bool isChecked, Action<bool> onChanged)
        {
            var cb = new CheckBox
            {
                IsChecked = isChecked,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };

            var template = new ControlTemplate(typeof(CheckBox));
            var trackFactory = new FrameworkElementFactory(typeof(Border), "Track");
            trackFactory.SetValue(Border.WidthProperty, 38.0);
            trackFactory.SetValue(Border.HeightProperty, 20.0);
            trackFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            trackFactory.SetValue(Border.BackgroundProperty, IsDarkMode ? BrushFrom("#4B5563") : BrushFrom("#CBD5E1"));

            var gridFactory = new FrameworkElementFactory(typeof(Grid));
            var thumbFactory = new FrameworkElementFactory(typeof(Border), "Thumb");
            thumbFactory.SetValue(Border.WidthProperty, 14.0);
            thumbFactory.SetValue(Border.HeightProperty, 14.0);
            thumbFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            thumbFactory.SetValue(Border.BackgroundProperty, Brushes.White);
            thumbFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            thumbFactory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            thumbFactory.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 3, 0));

            gridFactory.AppendChild(thumbFactory);
            trackFactory.AppendChild(gridFactory);
            template.VisualTree = trackFactory;

            var checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, AccentBrush, "Track"));
            checkedTrigger.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right, "Thumb"));
            template.Triggers.Add(checkedTrigger);

            cb.Template = template;
            cb.Checked += (_, _) => onChanged(true);
            cb.Unchecked += (_, _) => onChanged(false);
            return cb;
        }

        public static Button CreateStyledButton(string text, bool isPrimary = false, bool isDanger = false, Action onClick = null)
        {
            var btn = new Button
            {
                Content = text,
                FontFamily = UiFont,
                FontSize = 12,
                FontWeight = isPrimary ? FontWeights.SemiBold : FontWeights.Medium,
                Padding = new Thickness(12, 6, 12, 6),
                Cursor = System.Windows.Input.Cursors.Hand,
                BorderThickness = new Thickness(1)
            };

            WpfBrush bg, fg, bd, hoverBg;
            if (isPrimary)
            {
                bg = AccentBrush;
                fg = Brushes.White;
                bd = AccentBrush;
                hoverBg = AccentHoverBrush;
            }
            else if (isDanger)
            {
                var redColor = ColorOf(RedBrush);
                bg = RedSoftBrush;
                fg = RedBrush;
                bd = BrushWithAlpha(redColor, 70);
                hoverBg = BrushWithAlpha(redColor, 45);
            }
            else
            {
                bg = SubtleBg;
                fg = TextPrimary;
                bd = BorderBrush;
                hoverBg = BrushFrom(IsDarkMode ? "#373D4B" : "#E2E8F0");
            }

            btn.Background = bg;
            btn.Foreground = fg;
            btn.BorderBrush = bd;
            btn.Template = CreateRoundedButtonTemplate(
                cornerRadius: 7,
                hoverBackground: hoverBg,
                addDisabledOpacity: true,
                useBoundPadding: true);

            if (onClick != null)
            {
                btn.Click += (_, _) => onClick();
            }
            return btn;
        }
    }
}
