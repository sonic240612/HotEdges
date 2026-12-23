using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using HotEdgesCore;

namespace HotEdgesApp
{
    /// <summary>
    /// Centralized UI timing, layout, and visual constants.
    /// </summary>
    public static class UiConstants
    {
        public const int FallbackPollIntervalMs = 20;

        public const int ToastDisplayDurationMs = 1200;
        public const int ToastFadeDurationMs = 240;
        public const int ToastTopMarginPt = 18;
        public const int ToastMinWidthPx = 100;
        public const int ToastMinHeightPx = 40;
        public const double ToastDismissOpacityThreshold = 0.05;

        public const double OverlayOffscreenPosition = -10000.0;
        public const double OverlayInitialSize = 100.0;
        public const double OverlayMinEdgeDrawThickness = 6.0;
        public const double OverlayStrokeThickness = 1.5;
        public const byte OverlayFillAlpha = 108;
        public const byte OverlayStrokeAlpha = 240;
        public const byte OverlayBadgeBgAlpha = 145;
        public const double OverlayBadgeCornerRadius = 8.0;
        public const double OverlayBadgeFontSize = 10.0;

        public const int RuleCardIconSizePx = 24;
        public const double RuleFieldLabelWidth = 80.0;

        public const double MapCornerBaseWidth = 58.0;
        public const double MapCornerBaseHeight = 34.0;
        public const double MapEdgeHorizontalHeight = 32.0;
        public const double MapEdgeVerticalWidth = 54.0;
        public const double MapCornerScaleMin = 0.8;
        public const double MapCornerScaleMax = 1.35;
        public const double MapCornerHeightScaleMax = 1.2;
        public const double MinRenderCanvasSize = 10.0;
        public const double MinPreviewHostSize = 20.0;
    }

    public static class Win32WindowHelper
    {
        public static void ApplyModernChrome(Window window, bool isDarkMode)
        {
            if (window == null) return;
            try
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;
                int dark = isDarkMode ? 1 : 0;
                NativeMethods.DwmSetWindowAttribute(
                    hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = NativeMethods.DWMWCP_ROUND;
                NativeMethods.DwmSetWindowAttribute(
                    hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
            }
            catch
            {
                // Non-critical decoration fallback on older Windows builds.
            }
        }

        public static void MakeClickThroughOverlay(Window window)
        {
            if (window == null) return;
            window.SourceInitialized += (_, _) =>
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;
                int ex = NativeMethods.GetWindowLongW(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLongW(
                    hwnd,
                    NativeMethods.GWL_EXSTYLE,
                    ex | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW);
            };
        }
    }

    public static class IconHelper
    {
        public static BitmapSource ExtractBitmapSource(string path, int? size = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
                using var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (ico == null) return null;
                var sizeOpts = size.HasValue
                    ? BitmapSizeOptions.FromWidthAndHeight(size.Value, size.Value)
                    : BitmapSizeOptions.FromEmptyOptions();
                var bmp = Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, sizeOpts);
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }
    }
}
