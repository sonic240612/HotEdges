using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace HotEdgesCore
{
    public sealed class Win32ScreenProvider : IScreenProvider
    {
        public static readonly Win32ScreenProvider Instance = new Win32ScreenProvider();

        public IReadOnlyList<ScreenDescriptor> GetScreens()
        {
            var result = new List<ScreenDescriptor>();
            int index = 0;

            NativeMethods.EnumDisplayMonitors(
                IntPtr.Zero,
                IntPtr.Zero,
                (IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprcMonitor, IntPtr dwData) =>
                {
                    var info = new NativeMethods.MONITORINFOEX
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.MONITORINFOEX))
                    };
                    if (NativeMethods.GetMonitorInfoW(hMonitor, ref info))
                    {
                        double dpiScale = ReadMonitorDpiScale(hMonitor);
                        string id = string.IsNullOrWhiteSpace(info.szDevice)
                            ? $"screen-{index}"
                            : info.szDevice.TrimEnd('\0');
                        var frame = new RectD(
                            info.rcMonitor.left,
                            info.rcMonitor.top,
                            info.rcMonitor.right - info.rcMonitor.left,
                            info.rcMonitor.bottom - info.rcMonitor.top);
                        result.Add(new ScreenDescriptor(id, frame, dpiScale));
                    }
                    index++;
                    return true;
                },
                IntPtr.Zero);

            return result;
        }

        private static double ReadMonitorDpiScale(IntPtr hMonitor)
        {
            try
            {
                if (NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 &&
                    dpiX > 0)
                {
                    return dpiX / GeometryConstants.BaseDpi;
                }
            }
            catch
            {
                // Fall back to default DPI scale if shcore API is unavailable.
            }
            return GeometryConstants.DefaultDpiScale;
        }
    }

    public sealed class Win32InputStateReader : IInputStateReader
    {
        public static readonly Win32InputStateReader Instance = new Win32InputStateReader();

        public bool TryGetCursorPosition(out PointD point)
        {
            if (NativeMethods.GetCursorPos(out var pt))
            {
                point = new PointD(pt.x, pt.y);
                return true;
            }
            point = default;
            return false;
        }

        public ModifierSet GetCurrentModifiers() => NativeMethods.GetCurrentModifiers();

        public bool IsAnyMouseButtonPressed() => NativeMethods.IsAnyMouseButtonPressed();
    }
}
