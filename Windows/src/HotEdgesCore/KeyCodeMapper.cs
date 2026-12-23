using System;
using System.Collections.Generic;

namespace HotEdgesCore
{
    public static class KeyCodeMapper
    {
        /// <summary>
        /// Optional platform-provided fallback that maps a virtual key code to a printable character.
        /// Wired by the platform layer so KeyCodeMapper stays free of direct Win32 dependencies.
        /// </summary>
        public static Func<int, char?> FallbackCharResolver { get; set; }

        public static string DisplayName(int virtualKey)
        {
            if (SpecialKeys.TryGetValue(virtualKey, out var mapped))
            {
                return mapped;
            }

            if (virtualKey >= VirtualKeyCodes.Digit0 && virtualKey <= VirtualKeyCodes.Digit9)
            {
                return ((char)virtualKey).ToString();
            }

            if (virtualKey >= VirtualKeyCodes.KeyA && virtualKey <= VirtualKeyCodes.KeyZ)
            {
                return ((char)virtualKey).ToString();
            }

            if (virtualKey >= VirtualKeyCodes.F1 && virtualKey <= VirtualKeyCodes.F24)
            {
                return $"F{virtualKey - VirtualKeyCodes.F1 + 1}";
            }

            var resolved = FallbackCharResolver?.Invoke(virtualKey);
            if (resolved.HasValue &&
                resolved.Value >= VirtualKeyCodes.FirstPrintableAscii &&
                resolved.Value <= VirtualKeyCodes.LastPrintableAscii)
            {
                return char.ToUpperInvariant(resolved.Value).ToString();
            }

            return $"Key(0x{virtualKey:X2})";
        }

        public static bool IsModifierVirtualKey(int vk) => ModifierVirtualKeys.Contains(vk);

        public static bool IsExtendedVirtualKey(int vk) => ExtendedVirtualKeys.Contains(vk);

        private static readonly HashSet<int> ModifierVirtualKeys = new HashSet<int>
        {
            VirtualKeyCodes.Shift,
            VirtualKeyCodes.LeftShift,
            VirtualKeyCodes.RightShift,
            VirtualKeyCodes.Control,
            VirtualKeyCodes.LeftControl,
            VirtualKeyCodes.RightControl,
            VirtualKeyCodes.Alt,
            VirtualKeyCodes.LeftAlt,
            VirtualKeyCodes.RightAlt,
            VirtualKeyCodes.LeftWin,
            VirtualKeyCodes.RightWin
        };

        private static readonly HashSet<int> ExtendedVirtualKeys = new HashSet<int>
        {
            VirtualKeyCodes.Left,
            VirtualKeyCodes.Up,
            VirtualKeyCodes.Right,
            VirtualKeyCodes.Down,
            VirtualKeyCodes.PageUp,
            VirtualKeyCodes.PageDown,
            VirtualKeyCodes.End,
            VirtualKeyCodes.Home,
            VirtualKeyCodes.Insert,
            VirtualKeyCodes.Delete,
            VirtualKeyCodes.LeftWin,
            VirtualKeyCodes.RightWin,
            VirtualKeyCodes.Apps,
            VirtualKeyCodes.RightControl,
            VirtualKeyCodes.RightAlt,
            VirtualKeyCodes.NumPadDivide,
            VirtualKeyCodes.PrintScreen
        };

        private static readonly Dictionary<int, string> SpecialKeys = new Dictionary<int, string>
        {
            [VirtualKeyCodes.Backspace] = "Backspace",
            [VirtualKeyCodes.Tab] = "Tab",
            [VirtualKeyCodes.Enter] = "Enter",
            [VirtualKeyCodes.Pause] = "Pause",
            [VirtualKeyCodes.CapsLock] = "CapsLock",
            [VirtualKeyCodes.Escape] = "Esc",
            [VirtualKeyCodes.Space] = "Space",
            [VirtualKeyCodes.PageUp] = "PgUp",
            [VirtualKeyCodes.PageDown] = "PgDn",
            [VirtualKeyCodes.End] = "End",
            [VirtualKeyCodes.Home] = "Home",
            [VirtualKeyCodes.Left] = "←",
            [VirtualKeyCodes.Up] = "↑",
            [VirtualKeyCodes.Right] = "→",
            [VirtualKeyCodes.Down] = "↓",
            [VirtualKeyCodes.PrintScreen] = "PrtSc",
            [VirtualKeyCodes.Insert] = "Insert",
            [VirtualKeyCodes.Delete] = "Delete",
            [VirtualKeyCodes.Apps] = "Menu",
            [0x60] = "Num0",
            [0x61] = "Num1",
            [0x62] = "Num2",
            [0x63] = "Num3",
            [0x64] = "Num4",
            [0x65] = "Num5",
            [0x66] = "Num6",
            [0x67] = "Num7",
            [0x68] = "Num8",
            [0x69] = "Num9",
            [0x6A] = "Num*",
            [0x6B] = "Num+",
            [0x6D] = "Num-",
            [0x6E] = "Num.",
            [VirtualKeyCodes.NumPadDivide] = "Num/",
            [0xBA] = ";",
            [0xBB] = "=",
            [0xBC] = ",",
            [0xBD] = "-",
            [0xBE] = ".",
            [0xBF] = "/",
            [0xC0] = "`",
            [0xDB] = "[",
            [0xDC] = "\\",
            [0xDD] = "]",
            [0xDE] = "'",
            [VirtualKeyCodes.VolumeMute] = "Mute",
            [VirtualKeyCodes.VolumeDown] = "Vol-",
            [VirtualKeyCodes.VolumeUp] = "Vol+",
            [VirtualKeyCodes.MediaNextTrack] = "Next",
            [VirtualKeyCodes.MediaPrevTrack] = "Prev",
            [VirtualKeyCodes.MediaStop] = "Stop",
            [VirtualKeyCodes.MediaPlayPause] = "Play"
        };
    }
}
