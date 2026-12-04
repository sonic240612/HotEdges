using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class ZoneGeometryPreviewControl : UserControl
    {
        private readonly AppState _appState;
        private readonly TextBlock _screenResLabel;
        private readonly CheckBox _overlayToggle;
        private readonly Grid _previewHost;
        private readonly Canvas _canvas;
        private readonly TextBlock _cornerLegendText;
        private readonly TextBlock _edgeLegendText;
        private readonly TextBlock _lengthCalloutText;
        private readonly TextBlock _deadzoneCalloutText;

        public ZoneGeometryPreviewControl(AppState appState)
        {
            _appState = appState;

            var root = new StackPanel { Orientation = Orientation.Vertical };

            // Header row
            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "영역 크기 실시간 미리보기",
                FontFamily = Theme.UiFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary
            });
            _screenResLabel = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                Margin = new Thickness(6, 1, 0, 0)
            };
            titleStack.Children.Add(_screenResLabel);
            header.Children.Add(titleStack);

            _overlayToggle = Theme.CreateToggleSwitch(_appState.ShowZoneOverlayOnScreen, val =>
            {
                _appState.SetShowZoneOverlay(val);
            });
            var toggleWrap = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            toggleWrap.Children.Add(new TextBlock
            {
                Text = "실제 화면에 표시",
                FontFamily = Theme.UiFont,
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });
            toggleWrap.Children.Add(_overlayToggle);
            DockPanel.SetDock(toggleWrap, Dock.Right);
            header.Children.Insert(0, toggleWrap);
            root.Children.Add(header);

            // Proportional box
            _previewHost = new Grid { Height = 165 };
            _previewHost.SizeChanged += (_, _) => RenderPreview();

            var boxBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = Theme.InputBg,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1.5),
                ClipToBounds = true
            };

            var innerGrid = new Grid();
            _canvas = new Canvas();
            innerGrid.Children.Add(_canvas);

            // Center callout card
            var calloutStack = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };

            var legendRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            (_cornerLegendText, var cornerChip) = CreateLegendChip(Theme.AccentBrush);
            (_edgeLegendText, var edgeChip) = CreateLegendChip(Theme.TealBrush);
            cornerChip.Margin = new Thickness(0, 0, 12, 0);
            legendRow.Children.Add(cornerChip);
            legendRow.Children.Add(edgeChip);

            _lengthCalloutText = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 10.5,
                Foreground = Theme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };
            _deadzoneCalloutText = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 10.5,
                Foreground = Theme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };

            calloutStack.Children.Add(legendRow);
            calloutStack.Children.Add(_lengthCalloutText);
            calloutStack.Children.Add(_deadzoneCalloutText);

            var calloutCard = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Background = Theme.BrushWithAlpha(((SolidColorBrush)Theme.PanelBg).Color, 225),
                BorderBrush = Theme.SubtleBorderBrush,
                BorderThickness = new Thickness(1),
                Child = calloutStack
            };
            innerGrid.Children.Add(calloutCard);

            boxBorder.Child = innerGrid;
            _previewHost.Children.Add(boxBorder);
            root.Children.Add(_previewHost);

            Content = root;
            Refresh();
        }

        private static (TextBlock label, StackPanel chip) CreateLegendChip(Brush color)
        {
            var c = ((SolidColorBrush)color).Color;
            var swatch = new Border
            {
                Width = 10,
                Height = 10,
                CornerRadius = new CornerRadius(2),
                Background = Theme.BrushWithAlpha(c, 130),
                BorderBrush = color,
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            var lbl = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            var stack = new StackPanel { Orientation = Orientation.Horizontal };
            stack.Children.Add(swatch);
            stack.Children.Add(lbl);
            return (lbl, stack);
        }

        public void Refresh()
        {
            if (_overlayToggle.IsChecked != _appState.ShowZoneOverlayOnScreen)
            {
                _overlayToggle.IsChecked = _appState.ShowZoneOverlayOnScreen;
            }
            RenderPreview();
        }

        private void RenderPreview()
        {
            var screens = NativeMethods.EnumerateScreens();
            var primary = screens.FirstOrDefault();
            double sw = primary != null ? primary.Frame.Width / primary.DpiScale : 1920;
            double sh = primary != null ? primary.Frame.Height / primary.DpiScale : 1080;

            _screenResLabel.Text = $"({(int)Math.Round(sw)} × {(int)Math.Round(sh)} pt 기준)";

            var settings = _appState.Settings;
            var screenRect = new RectD(0, 0, sw, sh);
            var metrics = ScreenGeometry.Metrics(screenRect, settings.CornerSize, settings.EdgeThickness, settings.EdgeLengthRatio, 1.0);
            var zoneRects = ScreenGeometry.ZoneRects(screenRect, settings.CornerSize, settings.EdgeThickness, settings.EdgeLengthRatio, 1.0);

            _cornerLegendText.Text = $"꼭짓점 {(int)Math.Round(metrics.EffectiveCorner)}×{(int)Math.Round(metrics.EffectiveCorner)} pt";
            _edgeLegendText.Text = $"모서리 두께 {(int)Math.Round(metrics.EffectiveEdge)} pt";
            _lengthCalloutText.Text = $"상/하 모서리 길이 {(int)Math.Round(metrics.HorizontalEdgeLength)} pt · 좌/우 {(int)Math.Round(metrics.VerticalEdgeLength)} pt";
            _deadzoneCalloutText.Text = $"꼭짓점 보호 여백: 좌우 {(int)Math.Round(metrics.HorizontalDeadzone)} pt · 상하 {(int)Math.Round(metrics.VerticalDeadzone)} pt";

            double hostW = _previewHost.ActualWidth;
            double hostH = _previewHost.ActualHeight;
            if (hostW <= 20 || hostH <= 20) return;

            double aspect = sw / Math.Max(1.0, sh);
            double boxH = Math.Min(hostH, hostW / aspect);
            double boxW = boxH * aspect;

            if (_previewHost.Children[0] is Border boxBorder)
            {
                boxBorder.Width = boxW;
                boxBorder.Height = boxH;
            }

            _canvas.Width = boxW;
            _canvas.Height = boxH;
            _canvas.Children.Clear();

            // Dashed deadzone inner guide
            var dashed = new Rectangle
            {
                Width = Math.Max(0, boxW - 6),
                Height = Math.Max(0, boxH - 6),
                RadiusX = 5,
                RadiusY = 5,
                Stroke = Theme.BrushWithAlpha(((SolidColorBrush)Theme.TextSecondary).Color, 70),
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 4, 4 }
            };
            Canvas.SetLeft(dashed, 3);
            Canvas.SetTop(dashed, 3);
            _canvas.Children.Add(dashed);

            double scaleX = boxW / sw;
            double scaleY = boxH / sh;
            var accentColor = ((SolidColorBrush)Theme.AccentBrush).Color;
            var tealColor = ((SolidColorBrush)Theme.TealBrush).Color;

            foreach (var zone in ScreenZoneExtensions.All)
            {
                if (!zoneRects.TryGetValue(zone, out var r)) continue;
                double scaledW = r.Width * scaleX;
                double scaledH = r.Height * scaleY;
                double drawW = zone.IsEdge() && (zone == ScreenZone.LeftEdge || zone == ScreenZone.RightEdge) ? Math.Max(scaledW, 4) : Math.Max(scaledW, 6);
                double drawH = zone.IsEdge() && (zone == ScreenZone.TopEdge || zone == ScreenZone.BottomEdge) ? Math.Max(scaledH, 4) : Math.Max(scaledH, 6);

                double posX = r.MidX * scaleX - drawW / 2.0;
                double posY = r.MidY * scaleY - drawH / 2.0;
                if (zone == ScreenZone.LeftEdge) posX = 0;
                if (zone == ScreenZone.RightEdge) posX = boxW - drawW;
                if (zone == ScreenZone.TopEdge) posY = 0;
                if (zone == ScreenZone.BottomEdge) posY = boxH - drawH;

                var color = zone.IsCorner() ? accentColor : tealColor;
                var rect = new Rectangle
                {
                    Width = drawW,
                    Height = drawH,
                    RadiusX = zone.IsCorner() ? 3 : 2,
                    RadiusY = zone.IsCorner() ? 3 : 2,
                    Fill = Theme.BrushWithAlpha(color, 100),
                    Stroke = Theme.BrushWithAlpha(color, 235),
                    StrokeThickness = 1.2
                };
                Canvas.SetLeft(rect, posX);
                Canvas.SetTop(rect, posY);
                _canvas.Children.Add(rect);
            }
        }
    }
}
