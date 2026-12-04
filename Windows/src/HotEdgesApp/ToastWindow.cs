using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class ToastWindow : Window
    {
        private readonly Border _pillBorder;
        private readonly TextBlock _iconText;
        private readonly TextBlock _titleText;
        private readonly TextBlock _subtitleText;
        private readonly DispatcherTimer _dismissTimer;

        public ToastWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            IsHitTestVisible = false;

            _iconText = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };

            _titleText = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            };

            _subtitleText = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 11,
                Margin = new Thickness(0, 1, 0, 0)
            };

            var stack = new StackPanel { Orientation = Orientation.Vertical };
            stack.Children.Add(_titleText);
            stack.Children.Add(_subtitleText);

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(_iconText);
            row.Children.Add(stack);

            _pillBorder = new Border
            {
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 10, 18, 10),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(12),
                Child = row,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 16,
                    ShadowDepth = 4,
                    Opacity = 0.25
                }
            };

            Content = _pillBorder;

            _dismissTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(1200)
            };
            _dismissTimer.Tick += (_, _) =>
            {
                _dismissTimer.Stop();
                var anim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(240));
                anim.Completed += (_, _) =>
                {
                    if (Opacity <= 0.05) Hide();
                };
                BeginAnimation(OpacityProperty, anim);
            };

            SourceInitialized += (_, _) =>
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                int ex = NativeMethods.GetWindowLongW(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLongW(hwnd, NativeMethods.GWL_EXSTYLE,
                    ex | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW);
            };
        }

        public void ShowToast(string title, string subtitle, string glyph, bool isError)
        {
            _dismissTimer.Stop();
            BeginAnimation(OpacityProperty, null);

            bool dark = Theme.IsDarkMode;
            _pillBorder.Background = Theme.BrushFrom(dark ? "#EE1F242D" : "#F5FFFFFF");
            _pillBorder.BorderBrush = Theme.BrushFrom(dark ? "#3B4252" : "#DCE1EA");
            _titleText.Foreground = Theme.BrushFrom(dark ? "#F3F4F6" : "#111827");
            _subtitleText.Foreground = Theme.BrushFrom(dark ? "#9CA3AF" : "#6B7280");
            _iconText.Foreground = isError ? Theme.RedBrush : Theme.AccentBrush;

            _iconText.Text = string.IsNullOrEmpty(glyph) ? "⚡" : glyph;
            _titleText.Text = title ?? "";
            _subtitleText.Text = subtitle ?? "";

            Opacity = 1.0;
            if (!IsVisible)
            {
                Show();
            }

            UpdateLayout();
            PositionOnActiveScreen();
            _dismissTimer.Start();
        }

        public void CloseSafe()
        {
            _dismissTimer.Stop();
            try { Close(); } catch { }
        }

        private void PositionOnActiveScreen()
        {
            var screens = NativeMethods.EnumerateScreens();
            ScreenDescriptor target = screens.FirstOrDefault();
            if (NativeMethods.GetCursorPos(out var pt))
            {
                var found = ScreenGeometry.ScreenContaining(new PointD(pt.x, pt.y), screens);
                if (found != null) target = found;
            }
            if (target == null) return;

            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            int physW = Math.Max(100, (int)Math.Round(ActualWidth * target.DpiScale));
            int physH = Math.Max(40, (int)Math.Round(ActualHeight * target.DpiScale));
            int x = (int)Math.Round(target.Frame.MidX - physW / 2.0);
            int y = (int)Math.Round(target.Frame.Top + 18 * target.DpiScale);

            NativeMethods.SetWindowPos(
                hwnd,
                NativeMethods.HWND_TOPMOST,
                x, y, physW, physH,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }
    }
}
