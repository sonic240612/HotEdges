using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace HotEdgesCore
{
    /// <summary>
    /// Dispatches keyboard combinations via Win32 SendInput while isolating physical modifier state.
    /// </summary>
    public sealed class Win32KeyInputSender : IKeyInputSender
    {
        public static readonly Win32KeyInputSender Instance = new Win32KeyInputSender();

        private static readonly (ModifierSet Flag, int LeftVk, int RightVk, bool RestoreIfHeld)[] ModifierKeys =
        {
            (ModifierSet.Ctrl, NativeMethods.VK_LCONTROL, NativeMethods.VK_RCONTROL, true),
            (ModifierSet.Alt, NativeMethods.VK_LMENU, NativeMethods.VK_RMENU, false),
            (ModifierSet.Shift, NativeMethods.VK_LSHIFT, NativeMethods.VK_RSHIFT, true),
            // Do not re-press Win/Alt after releasing them to avoid activating Start Menu or menu bars.
            (ModifierSet.Win, NativeMethods.VK_LWIN, NativeMethods.VK_RWIN, false)
        };

        /// <summary>
        /// Temporarily releases physically held trigger modifiers not needed by the target shortcut,
        /// dispatches the target key combo via SendInput, and leaves non-target physical modifiers clean.
        /// </summary>
        public ActionExecutionResult SendKeyCombo(int virtualKey, ModifierSet targetModifiers)
        {
            var inputs = new List<NativeMethods.INPUT>(16);

            // Release any physically held modifier keys that are NOT part of targetModifiers
            // so e.g. holding Ctrl while triggering Win+Tab doesn't become Ctrl+Win+Tab.
            var heldNonTarget = new List<int>(8);
            foreach (var entry in ModifierKeys)
            {
                bool needed = targetModifiers.HasFlag(entry.Flag);
                if (needed) continue;

                TryReleaseIfHeld(entry.LeftVk, heldNonTarget, inputs);
                TryReleaseIfHeld(entry.RightVk, heldNonTarget, inputs);
            }

            // Press needed modifiers that aren't already held
            var pressedTargetMods = new List<int>(4);
            foreach (var entry in ModifierKeys)
            {
                if (!targetModifiers.HasFlag(entry.Flag)) continue;
                bool alreadyHeld = NativeMethods.IsKeyDown(entry.LeftVk) || NativeMethods.IsKeyDown(entry.RightVk);
                if (!alreadyHeld)
                {
                    pressedTargetMods.Add(entry.LeftVk);
                    inputs.Add(CreateKeyInput(entry.LeftVk, keyUp: false));
                }
            }

            // Press and release target virtual key
            inputs.Add(CreateKeyInput(virtualKey, keyUp: false));
            inputs.Add(CreateKeyInput(virtualKey, keyUp: true));

            // Release target modifiers we pressed in reverse order
            for (int i = pressedTargetMods.Count - 1; i >= 0; i--)
            {
                inputs.Add(CreateKeyInput(pressedTargetMods[i], keyUp: true));
            }

            // Re-press safe non-target modifiers (Ctrl/Shift) if still physically held
            foreach (int vk in heldNonTarget)
            {
                if (ShouldRestoreModifier(vk) && NativeMethods.IsKeyDown(vk))
                {
                    inputs.Add(CreateKeyInput(vk, keyUp: false));
                }
            }

            var arr = inputs.ToArray();
            uint sent = NativeMethods.SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
            if (sent == 0)
            {
                int err = Marshal.GetLastWin32Error();
                return ActionExecutionResult.Fail($"키 입력 전송 실패 (오류 코드: {err})");
            }

            return ActionExecutionResult.Ok();
        }

        private static void TryReleaseIfHeld(int vk, List<int> heldNonTarget, List<NativeMethods.INPUT> inputs)
        {
            if (NativeMethods.IsKeyDown(vk))
            {
                heldNonTarget.Add(vk);
                inputs.Add(CreateKeyInput(vk, keyUp: true));
            }
        }

        private static bool ShouldRestoreModifier(int vk)
        {
            foreach (var entry in ModifierKeys)
            {
                if (entry.LeftVk == vk || entry.RightVk == vk)
                    return entry.RestoreIfHeld;
            }
            return false;
        }

        private static NativeMethods.INPUT CreateKeyInput(int vk, bool keyUp)
        {
            uint flags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0;
            if (KeyCodeMapper.IsExtendedVirtualKey(vk))
            {
                flags |= NativeMethods.KEYEVENTF_EXTENDEDKEY;
            }

            ushort scan = (ushort)NativeMethods.MapVirtualKeyW((uint)vk, 0);

            return new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_KEYBOARD,
                U = new NativeMethods.INPUTUNION
                {
                    ki = new NativeMethods.KEYBDINPUT
                    {
                        wVk = (ushort)vk,
                        wScan = scan,
                        dwFlags = flags,
                        time = 0,
                        dwExtraInfo = NativeMethods.HOTEDGES_SYNTHETIC_TAG
                    }
                }
            };
        }
    }
}
