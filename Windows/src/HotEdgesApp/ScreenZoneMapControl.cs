using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class ScreenZoneMapControl : UserControl
    {
        private readonly AppState _appState;
        private readonly Canvas _proportionalCanvas;
        private readonly TextBlock _centerGlyph;
        private readonly TextBlock _centerTitle;
        private readonly TextBlock _centerCount;
        private readonly TextBlock _centerMetrics;
        private readonly Grid _buttonGrid;
        private readonly Dictionary<ScreenZone, Button> _zoneButtons = new Dictionary<ScreenZone, Button>();

        public ScreenZoneMapControl(AppState appState)
        {
            _appState = appState;

            var rootStack = new StackPanel { Orientation = Orientation.Vertical };

            var bezel = new Border
            {
                Height = 238,
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1.5),
                BorderBrush = Theme.BorderBrush,
                ClipToBounds = true,
                Background = new LinearGradientBrush(
                    Theme.ColorOf(Theme.PanelBg),
                    Theme.ColorOf(Theme.SubtleBg),
                    new Point(0, 0),
                    new Point(1, 1))
            };

            var outerGrid = new Grid();

            // Inner wallpaper preview
            var wallpaper = new Border
            {
                Margin = new Thickness(34),
                CornerRadius = new CornerRadius(8),
                Background = new LinearGradientBrush(
                    Color.FromArgb(26, 37, 99, 235),
                    Color.FromArgb(18, 13, 148, 136),
                    new Point(0, 0),
                    new Point(1, 1))
            };
            outerGrid.Children.Add(wallpaper);

            // Proportional perimeter visualizer
            _proportionalCanvas = new Canvas { IsHitTestVisible = false };
            _proportionalCanvas.SizeChanged += (_, _) => RenderProportionalZones();
            outerGrid.Children.Add(_proportionalCanvas);

            // Center summary
            var centerStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Margin = new Thickness(12, 0, 12, 0)
            };

            _centerGlyph = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.AccentBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _centerTitle = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };
            _centerCount = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 11,
                Foreground = Theme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };
            _centerMetrics = new TextBlock
            {
                FontFamily = Theme.UiFont,
                FontSize = 10,
                Foreground = Theme.TextSecondary,
                Opacity = 0.85,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };

            centerStack.Children.Add(_centerGlyph);
            centerStack.Children.Add(_centerTitle);
            centerStack.Children.Add(_centerCount);
            centerStack.Children.Add(_centerMetrics);
            outerGrid.Children.Add(centerStack);

            // 3x3 interactive zone overlay buttons
            _buttonGrid = new Grid { Margin = new Thickness(10) };
            _buttonGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _buttonGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _buttonGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _buttonGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _buttonGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _buttonGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            AddZoneButton(ScreenZone.TopLeft, 0, 0);
            AddZoneButton(ScreenZone.TopEdge, 0, 1);
            AddZoneButton(ScreenZone.TopRight, 0, 2);
            AddZoneButton(ScreenZone.LeftEdge, 1, 0);
            AddZoneButton(ScreenZone.RightEdge, 1, 2);
            AddZoneButton(ScreenZone.BottomLeft, 2, 0);
            AddZoneButton(ScreenZone.BottomEdge, 2, 1);
            AddZoneButton(ScreenZone.BottomRight, 2, 2);

            outerGrid.Children.Add(_buttonGrid);
            bezel.Child = outerGrid;
            rootStack.Children.Add(bezel);

            rootStack.Children.Add(new TextBlock
            {
                Text = "모서리 또는 꼭짓점을 클릭하여 동작과 키 조합을 설정하세요.",
                FontFamily = Theme.UiFont,
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0)
            });

            Content = rootStack;
            Refresh();
        }

        private void AddZoneButton(ScreenZone zone, int row, int col)
        {
            var btn = new Button
            {
                Cursor = Cursors.Hand,
                BorderThickness = new Thickness(1.2),
                Margin = new Thickness(4),
                Template = Theme.CreateRoundedButtonTemplate(
                    cornerRadius: 8,
                    padding: new Thickness(4, 2, 4, 2),
                    useBoundPadding: false)
            };
            btn.Click += (_, _) => _appState.SelectZone(zone);

            Grid.SetRow(btn, row);
            Grid.SetColumn(btn, col);
            _buttonGrid.Children.Add(btn);
            _zoneButtons[zone] = btn;
        }

        public void Refresh()
        {
            var settings = _appState.Settings;
            var selected = _appState.SelectedZone;

            _centerGlyph.Text = selected.ArrowGlyph();
            _centerTitle.Text = selected.DisplayName();
            int selectedCount = _appState.RulesFor(selected).Count(r => r.IsEnabled);
            _centerCount.Text = selectedCount > 0 ? $"활성 규칙 {selectedCount}개" : "지정된 동작 없음";
            _centerMetrics.Text = $"꼭짓점 {(int)Math.Round(settings.CornerSize)}pt · 모서리 {(int)Math.Round(settings.EdgeLengthRatio * 100)}%";

            double cornerScale = Math.Min(
                Math.Max(settings.CornerSize / AppDefaults.CornerSize, UiConstants.MapCornerScaleMin),
                UiConstants.MapCornerScaleMax);
            double cornerW = UiConstants.MapCornerBaseWidth * cornerScale;
            double cornerH = UiConstants.MapCornerBaseHeight * Math.Min(cornerScale, UiConstants.MapCornerHeightScaleMax);

            var accentColor = Theme.ColorOf(Theme.AccentBrush);
            var greenColor = Theme.ColorOf(Theme.GreenBrush);

            foreach (var kvp in _zoneButtons)
            {
                var zone = kvp.Key;
                var btn = kvp.Value;

                ApplyButtonGeometry(btn, zone, cornerW, cornerH);

                var rules = _appState.RulesFor(zone).Where(r => r.IsEnabled).ToList();
                bool isSelected = selected == zone;
                bool isLiveHit = _appState.ActiveHit?.Zone == zone;

                ApplyButtonStateStyle(btn, isSelected, isLiveHit, rules.Count > 0, accentColor, greenColor);
                btn.Content = BuildButtonContent(zone, rules, isSelected);
            }

            RenderProportionalZones();
        }

        private static void ApplyButtonGeometry(Button btn, ScreenZone zone, double cornerW, double cornerH)
        {
            if (zone.IsCorner())
            {
                btn.Width = cornerW;
                btn.Height = cornerH;
            }
            else if (zone == ScreenZone.TopEdge || zone == ScreenZone.BottomEdge)
            {
                btn.Height = UiConstants.MapEdgeHorizontalHeight;
                btn.Width = double.NaN;
                btn.HorizontalAlignment = HorizontalAlignment.Stretch;
            }
            else
            {
                btn.Width = UiConstants.MapEdgeVerticalWidth;
                btn.Height = double.NaN;
                btn.VerticalAlignment = VerticalAlignment.Stretch;
            }
        }

        private static void ApplyButtonStateStyle(
            Button btn,
            bool isSelected,
            bool isLiveHit,
            bool hasRules,
            Color accentColor,
            Color greenColor)
        {
            if (isLiveHit)
            {
                btn.Background = Theme.BrushWithAlpha(greenColor, 85);
                btn.BorderBrush = Theme.GreenBrush;
                btn.BorderThickness = new Thickness(1.8);
            }
            else if (isSelected)
            {
                btn.Background = Theme.AccentBrush;
                btn.BorderBrush = Theme.AccentBrush;
                btn.BorderThickness = new Thickness(1.8);
            }
            else if (hasRules)
            {
                btn.Background = Theme.BrushWithAlpha(accentColor, 36);
                btn.BorderBrush = Theme.BrushWithAlpha(accentColor, 140);
                btn.BorderThickness = new Thickness(1.2);
            }
            else
            {
                btn.Background = Theme.BrushWithAlpha(Theme.ColorOf(Theme.CardBg), 220);
                btn.BorderBrush = Theme.BorderBrush;
                btn.BorderThickness = new Thickness(1);
            }
        }

        private static StackPanel BuildButtonContent(ScreenZone zone, List<ZoneRule> rules, bool isSelected)
        {
            var stack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            stack.Children.Add(new TextBlock
            {
                Text = zone.ShortTitle(),
                FontFamily = Theme.UiFont,
                FontSize = 10.5,
                FontWeight = isSelected ? FontWeights.Bold : FontWeights.Medium,
                Foreground = isSelected ? Brushes.White : Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            if (rules.Count > 0)
            {
                var first = rules[0];
                string modText = first.Modifiers == ModifierSet.None ? "항상" : first.Modifiers.CompactSymbols();
                string sub = rules.Count > 1 ? $"{modText} +{rules.Count - 1}" : modText;
                stack.Children.Add(new TextBlock
                {
                    Text = sub,
                    FontFamily = Theme.UiFont,
                    FontSize = 9,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isSelected ? Theme.BrushWithAlpha(Colors.White, 235) : Theme.AccentBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }

            return stack;
        }

        private void RenderProportionalZones()
        {
            _proportionalCanvas.Children.Clear();
            double w = _proportionalCanvas.ActualWidth;
            double h = _proportionalCanvas.ActualHeight;
            if (w <= UiConstants.MinRenderCanvasSize || h <= UiConstants.MinRenderCanvasSize) return;

            var (sw, sh) = ScreenGeometry.GetPrimaryLogicalSize(_appState.ScreenProvider);
            var rect = new RectD(0, 0, sw, sh);
            var settings = _appState.Settings;
            var zoneRects = ScreenGeometry.ZoneRects(
                rect, settings.CornerSize, settings.EdgeThickness, settings.EdgeLengthRatio, GeometryConstants.DefaultDpiScale);

            double scaleX = w / sw;
            double scaleY = h / sh;

            foreach (var zone in ScreenZoneExtensions.All)
            {
                if (!zoneRects.TryGetValue(zone, out var zr)) continue;
                double zw = Math.Max(zr.Width * scaleX, zone.IsCorner() ? 8 : 4);
                double zh = Math.Max(zr.Height * scaleY, zone.IsCorner() ? 8 : 4);
                double zx = zr.MidX * scaleX - zw / 2.0;
                double zy = zr.MidY * scaleY - zh / 2.0;

                bool isSelected = _appState.SelectedZone == zone;
                var color = Theme.ColorOf(Theme.ZoneAccentBrush(zone));

                var shape = new Rectangle
                {
                    Width = zw,
                    Height = zh,
                    RadiusX = 2,
                    RadiusY = 2,
                    Fill = Theme.BrushWithAlpha(color, (byte)(isSelected ? 140 : 65))
                };
                Canvas.SetLeft(shape, zx);
                Canvas.SetTop(shape, zy);
                _proportionalCanvas.Children.Add(shape);
            }
        }
    }
}
