using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class ZoneOverlayManager
    {
        private readonly List<Window> _windows = new List<Window>();

        public void Update(bool visible, AppSettings settings)
        {
            HideAll();
            if (!visible || settings == null) return;

            var screens = NativeMethods.EnumerateScreens();
            foreach (var screen in screens)
            {
                var win = CreateOverlayWindow(screen, screens, settings);
                win.Show();

                var hwnd = new WindowInteropHelper(win).Handle;
                NativeMethods.SetWindowPos(
                    hwnd,
                    NativeMethods.HWND_TOPMOST,
                    (int)Math.Round(screen.Frame.Left),
                    (int)Math.Round(screen.Frame.Top),
                    (int)Math.Round(screen.Frame.Width),
                    (int)Math.Round(screen.Frame.Height),
                    NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);

                _windows.Add(win);
            }
        }

        public void HideAll()
        {
            foreach (var win in _windows)
            {
                try { win.Close(); } catch { }
            }
            _windows.Clear();
        }

        private static Window CreateOverlayWindow(
            ScreenDescriptor screen,
            IReadOnlyList<ScreenDescriptor> allScreens,
            AppSettings settings)
        {
            var win = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                Topmost = true,
                ShowInTaskbar = false,
                ShowActivated = false,
                ResizeMode = ResizeMode.NoResize,
                IsHitTestVisible = false,
                Left = -10000,
                Top = -10000,
                Width = 100,
                Height = 100
            };

            win.SourceInitialized += (_, _) =>
            {
                var hwnd = new WindowInteropHelper(win).Handle;
                int ex = NativeMethods.GetWindowLongW(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLongW(hwnd, NativeMethods.GWL_EXSTYLE,
                    ex | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW);
            };

            var viewbox = new Viewbox
            {
                Stretch = Stretch.Fill
            };

            var canvas = new Canvas
            {
                Width = screen.Frame.Width,
                Height = screen.Frame.Height,
                Background = Brushes.Transparent
            };

            var rects = ScreenGeometry.ZoneRects(
                screen.Frame,
                settings.CornerSize,
                settings.EdgeThickness,
                settings.EdgeLengthRatio,
                screen.DpiScale);

            var cornerColor = ((SolidColorBrush)Theme.AccentBrush).Color;
            var edgeColor = ((SolidColorBrush)Theme.TealBrush).Color;

            foreach (var zone in ScreenZoneExtensions.All)
            {
                if (!rects.TryGetValue(zone, out var r)) continue;

                bool isSuppressed = settings.IgnoreSharedMonitorEdges &&
                                    ScreenGeometry.IsSharedBoundary(
                                        new PointD(r.MidX, r.MidY),
                                        zone,
                                        screen,
                                        allScreens);
                if (isSuppressed) continue;

                double localX = r.Left - screen.Frame.Left;
                double localY = r.Top - screen.Frame.Top;

                bool isCorner = zone.IsCorner();
                var baseColor = isCorner ? cornerColor : edgeColor;

                double drawW = (!isCorner && (zone == ScreenZone.LeftEdge || zone == ScreenZone.RightEdge))
                    ? Math.Max(r.Width, 6 * screen.DpiScale)
                    : r.Width;
                double drawH = (!isCorner && (zone == ScreenZone.TopEdge || zone == ScreenZone.BottomEdge))
                    ? Math.Max(r.Height, 6 * screen.DpiScale)
                    : r.Height;

                if (zone == ScreenZone.RightEdge && drawW > r.Width)
                    localX -= (drawW - r.Width);
                if (zone == ScreenZone.BottomEdge && drawH > r.Height)
                    localY -= (drawH - r.Height);

                var rectShape = new Rectangle
                {
                    Width = drawW,
                    Height = drawH,
                    Fill = Theme.BrushWithAlpha(baseColor, 108),
                    Stroke = Theme.BrushWithAlpha(baseColor, 240),
                    StrokeThickness = Math.Max(1.5, 1.5 * screen.DpiScale)
                };

                Canvas.SetLeft(rectShape, localX);
                Canvas.SetTop(rectShape, localY);
                canvas.Children.Add(rectShape);

                if (isCorner)
                {
                    var badge = new Border
                    {
                        Background = Theme.BrushWithAlpha(Colors.Black, 145),
                        CornerRadius = new CornerRadius(8 * screen.DpiScale),
                        Padding = new Thickness(6 * screen.DpiScale, 2 * screen.DpiScale, 6 * screen.DpiScale, 2 * screen.DpiScale),
                        Child = new TextBlock
                        {
                            Text = $"{(int)Math.Round(settings.CornerSize)}pt",
                            FontFamily = Theme.UiFont,
                            FontSize = 10 * screen.DpiScale,
                            FontWeight = FontWeights.Bold,
                            Foreground = Brushes.White
                        }
                    };
                    badge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Canvas.SetLeft(badge, localX + (r.Width - badge.DesiredSize.Width) / 2.0);
                    Canvas.SetTop(badge, localY + (r.Height - badge.DesiredSize.Height) / 2.0);
                    canvas.Children.Add(badge);
                }
            }

            viewbox.Child = canvas;
            win.Content = viewbox;
            return win;
        }
    }
}
