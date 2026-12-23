using System;
using System.Runtime.InteropServices;

namespace HotEdgesCore
{
    public static class NativeMethods
    {
        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;

        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MBUTTONUP = 0x0208;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;

        public const int WM_SYSCOMMAND = 0x0112;
        public const int WM_SETTINGCHANGE = 0x001A;
        public const int SC_SCREENSAVE = 0xF140;
        public const int SC_MONITORPOWER = 0xF170;

        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public const uint SMTO_ABORTIFHUNG = 0x0002;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint MAPVK_VK_TO_CHAR = 2;

        public static readonly IntPtr HOTEDGES_SYNTHETIC_TAG = new IntPtr(0x484F5445);

        // Aliases kept in sync with VirtualKeyCodes for Win32 interop readability.
        public const int VK_LBUTTON = VirtualKeyCodes.LeftButton;
        public const int VK_RBUTTON = VirtualKeyCodes.RightButton;
        public const int VK_MBUTTON = VirtualKeyCodes.MiddleButton;
        public const int VK_SHIFT = VirtualKeyCodes.Shift;
        public const int VK_CONTROL = VirtualKeyCodes.Control;
        public const int VK_MENU = VirtualKeyCodes.Alt;
        public const int VK_ESCAPE = VirtualKeyCodes.Escape;
        public const int VK_TAB = VirtualKeyCodes.Tab;
        public const int VK_PRIOR = VirtualKeyCodes.PageUp;
        public const int VK_NEXT = VirtualKeyCodes.PageDown;
        public const int VK_END = VirtualKeyCodes.End;
        public const int VK_HOME = VirtualKeyCodes.Home;
        public const int VK_LEFT = VirtualKeyCodes.Left;
        public const int VK_UP = VirtualKeyCodes.Up;
        public const int VK_RIGHT = VirtualKeyCodes.Right;
        public const int VK_DOWN = VirtualKeyCodes.Down;
        public const int VK_SNAPSHOT = VirtualKeyCodes.PrintScreen;
        public const int VK_INSERT = VirtualKeyCodes.Insert;
        public const int VK_DELETE = VirtualKeyCodes.Delete;
        public const int VK_LWIN = VirtualKeyCodes.LeftWin;
        public const int VK_RWIN = VirtualKeyCodes.RightWin;
        public const int VK_APPS = VirtualKeyCodes.Apps;
        public const int VK_DIVIDE = VirtualKeyCodes.NumPadDivide;
        public const int VK_LSHIFT = VirtualKeyCodes.LeftShift;
        public const int VK_RSHIFT = VirtualKeyCodes.RightShift;
        public const int VK_LCONTROL = VirtualKeyCodes.LeftControl;
        public const int VK_RCONTROL = VirtualKeyCodes.RightControl;
        public const int VK_LMENU = VirtualKeyCodes.LeftAlt;
        public const int VK_RMENU = VirtualKeyCodes.RightAlt;

        public const int VK_VOLUME_MUTE = VirtualKeyCodes.VolumeMute;
        public const int VK_VOLUME_DOWN = VirtualKeyCodes.VolumeDown;
        public const int VK_VOLUME_UP = VirtualKeyCodes.VolumeUp;
        public const int VK_MEDIA_NEXT_TRACK = VirtualKeyCodes.MediaNextTrack;
        public const int VK_MEDIA_PREV_TRACK = VirtualKeyCodes.MediaPrevTrack;
        public const int VK_MEDIA_PLAY_PAUSE = VirtualKeyCodes.MediaPlayPause;

        public const int MDT_EFFECTIVE_DPI = 0;

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MONITORINFOEX
        {
            public uint cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public INPUTUNION U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookExW(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, [In] INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKeyW(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool LockWorkStation();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool PostMessageW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SendMessageTimeoutW(
            IntPtr hWnd, uint Msg, IntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll")]
        public static extern int GetWindowLongW(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLongW(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static bool IsKeyDown(int vKey) =>
            (GetAsyncKeyState(vKey) & PlatformConstants.KeyStatePressedMask) != 0;

        public static char? MapVirtualKeyToChar(int virtualKey)
        {
            uint ch = MapVirtualKeyW((uint)virtualKey, MAPVK_VK_TO_CHAR) & 0xFFFF;
            return ch > 0 ? (char?)((char)ch) : null;
        }

        public static ModifierSet GetCurrentModifiers()
        {
            var mods = ModifierSet.None;
            if (IsKeyDown(VK_CONTROL)) mods |= ModifierSet.Ctrl;
            if (IsKeyDown(VK_MENU)) mods |= ModifierSet.Alt;
            if (IsKeyDown(VK_SHIFT)) mods |= ModifierSet.Shift;
            if (IsKeyDown(VK_LWIN) || IsKeyDown(VK_RWIN)) mods |= ModifierSet.Win;
            return mods;
        }

        public static bool IsAnyMouseButtonPressed() =>
            IsKeyDown(VK_LBUTTON) || IsKeyDown(VK_RBUTTON) || IsKeyDown(VK_MBUTTON);
    }
}
