using System.Collections.Generic;

namespace HotEdgesCore
{
    public static class KeyCodeMapper
    {
        public static string DisplayName(int virtualKey)
        {
            if (SpecialKeys.TryGetValue(virtualKey, out var mapped))
            {
                return mapped;
            }

            if (virtualKey >= 0x30 && virtualKey <= 0x39) // 0-9
            {
                return ((char)virtualKey).ToString();
            }

            if (virtualKey >= 0x41 && virtualKey <= 0x5A) // A-Z
            {
                return ((char)virtualKey).ToString();
            }

            if (virtualKey >= 0x70 && virtualKey <= 0x87) // F1-F24
            {
                return $"F{virtualKey - 0x70 + 1}";
            }

            uint ch = NativeMethods.MapVirtualKeyW((uint)virtualKey, NativeMethods.MAPVK_VK_TO_CHAR) & 0xFFFF;
            if (ch >= 33 && ch <= 126)
            {
                return char.ToUpperInvariant((char)ch).ToString();
            }

            return $"Key(0x{virtualKey:X2})";
        }

        public static bool IsModifierVirtualKey(int vk) =>
            vk == NativeMethods.VK_SHIFT || vk == NativeMethods.VK_LSHIFT || vk == NativeMethods.VK_RSHIFT ||
            vk == NativeMethods.VK_CONTROL || vk == NativeMethods.VK_LCONTROL || vk == NativeMethods.VK_RCONTROL ||
            vk == NativeMethods.VK_MENU || vk == NativeMethods.VK_LMENU || vk == NativeMethods.VK_RMENU ||
            vk == NativeMethods.VK_LWIN || vk == NativeMethods.VK_RWIN;

        public static bool IsExtendedVirtualKey(int vk) =>
            vk == NativeMethods.VK_LEFT || vk == NativeMethods.VK_UP ||
            vk == NativeMethods.VK_RIGHT || vk == NativeMethods.VK_DOWN ||
            vk == NativeMethods.VK_PRIOR || vk == NativeMethods.VK_NEXT ||
            vk == NativeMethods.VK_END || vk == NativeMethods.VK_HOME ||
            vk == NativeMethods.VK_INSERT || vk == NativeMethods.VK_DELETE ||
            vk == NativeMethods.VK_LWIN || vk == NativeMethods.VK_RWIN ||
            vk == NativeMethods.VK_APPS || vk == NativeMethods.VK_RCONTROL ||
            vk == NativeMethods.VK_RMENU || vk == NativeMethods.VK_DIVIDE ||
            vk == NativeMethods.VK_SNAPSHOT;

        private static readonly Dictionary<int, string> SpecialKeys = new Dictionary<int, string>
        {
            [0x08] = "Backspace",
            [0x09] = "Tab",
            [0x0D] = "Enter",
            [0x13] = "Pause",
            [0x14] = "CapsLock",
            [0x1B] = "Esc",
            [0x20] = "Space",
            [0x21] = "PgUp",
            [0x22] = "PgDn",
            [0x23] = "End",
            [0x24] = "Home",
            [0x25] = "←",
            [0x26] = "↑",
            [0x27] = "→",
            [0x28] = "↓",
            [0x2C] = "PrtSc",
            [0x2D] = "Insert",
            [0x2E] = "Delete",
            [0x5D] = "Menu",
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
            [0x6F] = "Num/",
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
            [0xAD] = "Mute",
            [0xAE] = "Vol-",
            [0xAF] = "Vol+",
            [0xB0] = "Next",
            [0xB1] = "Prev",
            [0xB2] = "Stop",
            [0xB3] = "Play"
        };
    }
}
