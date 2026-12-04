using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace HotEdgesCore
{
    public sealed class ActionExecutionResult
    {
        public bool Success { get; }
        public string Message { get; }

        public ActionExecutionResult(bool success, string message = null)
        {
            Success = success;
            Message = message;
        }
    }

    public static class ActionExecutor
    {
        public static async Task<ActionExecutionResult> ExecuteAsync(ZoneAction action)
        {
            if (action == null)
                return new ActionExecutionResult(false, "동작이 지정되지 않았습니다.");

            switch (action.Kind)
            {
                case ZoneActionKind.System:
                    return await ExecuteSystemActionAsync(action.SystemActionValue).ConfigureAwait(false);

                case ZoneActionKind.KeyShortcut:
                    return SendKeyShortcut(action.Shortcut);

                case ZoneActionKind.ShellScript:
                    if (string.IsNullOrWhiteSpace(action.Script))
                        return new ActionExecutionResult(false, "스크립트가 비어 있습니다.");
                    return await RunPowerShellAsync(action.Script.Trim(), !action.RunInBackground).ConfigureAwait(false);

                case ZoneActionKind.OpenApp:
                    return OpenApplication(action.AppPath, action.AppName);

                case ZoneActionKind.OpenURL:
                    return OpenUrlOrPath(action.UrlString);

                default:
                    return new ActionExecutionResult(false, "지원되지 않는 동작 유형입니다.");
            }
        }

        private static async Task<ActionExecutionResult> ExecuteSystemActionAsync(SystemAction action)
        {
            switch (action)
            {
                case SystemAction.TaskView:
                    return SendKeyCombo(NativeMethods.VK_TAB, ModifierSet.Win);

                case SystemAction.WindowSwitcher:
                    return SendKeyCombo(NativeMethods.VK_TAB, ModifierSet.Ctrl | ModifierSet.Alt);

                case SystemAction.ShowDesktop:
                    return SendKeyCombo('D', ModifierSet.Win);

                case SystemAction.MoveLeftDesktop:
                    return SendKeyCombo(NativeMethods.VK_LEFT, ModifierSet.Ctrl | ModifierSet.Win);

                case SystemAction.MoveRightDesktop:
                    return SendKeyCombo(NativeMethods.VK_RIGHT, ModifierSet.Ctrl | ModifierSet.Win);

                case SystemAction.StartMenu:
                    return SendKeyCombo(NativeMethods.VK_ESCAPE, ModifierSet.Ctrl);

                case SystemAction.QuickSettings:
                    return SendKeyCombo('A', ModifierSet.Win);

                case SystemAction.NotificationCenter:
                    return SendKeyCombo('N', ModifierSet.Win);

                case SystemAction.LockScreen:
                    return NativeMethods.LockWorkStation()
                        ? new ActionExecutionResult(true)
                        : new ActionExecutionResult(false, "화면 잠금을 실행할 수 없습니다.");

                case SystemAction.DisplaySleep:
                    // Brief delay so pointer movement or key release doesn't immediately wake the display.
                    await Task.Delay(180).ConfigureAwait(false);
                    NativeMethods.PostMessageW(
                        NativeMethods.HWND_BROADCAST,
                        NativeMethods.WM_SYSCOMMAND,
                        new IntPtr(NativeMethods.SC_MONITORPOWER),
                        new IntPtr(2));
                    return new ActionExecutionResult(true);

                case SystemAction.ScreenSaver:
                {
                    var target = NativeMethods.GetForegroundWindow();
                    if (target == IntPtr.Zero) target = NativeMethods.GetDesktopWindow();
                    NativeMethods.PostMessageW(
                        target,
                        NativeMethods.WM_SYSCOMMAND,
                        new IntPtr(NativeMethods.SC_SCREENSAVE),
                        IntPtr.Zero);
                    return new ActionExecutionResult(true);
                }

                case SystemAction.QuickNote:
                    return OpenStickyNotesOrNotepad();

                case SystemAction.ToggleDarkMode:
                    return ToggleWindowsDarkMode();

                case SystemAction.ScreenshotInteractive:
                    return SendKeyCombo('S', ModifierSet.Win | ModifierSet.Shift);

                case SystemAction.ScreenshotApp:
                    return OpenUrlOrPath("ms-screenclip:");

                case SystemAction.MediaPlayPause:
                    return SendKeyCombo(NativeMethods.VK_MEDIA_PLAY_PAUSE, ModifierSet.None);

                case SystemAction.MediaNext:
                    return SendKeyCombo(NativeMethods.VK_MEDIA_NEXT_TRACK, ModifierSet.None);

                case SystemAction.MediaPrevious:
                    return SendKeyCombo(NativeMethods.VK_MEDIA_PREV_TRACK, ModifierSet.None);

                case SystemAction.VolumeMute:
                    return SendKeyCombo(NativeMethods.VK_VOLUME_MUTE, ModifierSet.None);

                case SystemAction.VolumeUp:
                    return SendKeyCombo(NativeMethods.VK_VOLUME_UP, ModifierSet.None);

                case SystemAction.VolumeDown:
                    return SendKeyCombo(NativeMethods.VK_VOLUME_DOWN, ModifierSet.None);

                default:
                    return new ActionExecutionResult(false, "알 수 없는 시스템 동작입니다.");
            }
        }

        private static ActionExecutionResult SendKeyShortcut(KeyShortcut shortcut)
        {
            if (shortcut == null || shortcut.VirtualKey <= 0)
                return new ActionExecutionResult(false, "단축키가 설정되지 않았습니다.");

            return SendKeyCombo(shortcut.VirtualKey, shortcut.Modifiers);
        }

        /// <summary>
        /// Temporarily releases physically held trigger modifiers not needed by the target shortcut,
        /// dispatches the target key combo via SendInput, and leaves non-target physical modifiers clean.
        /// </summary>
        private static ActionExecutionResult SendKeyCombo(int virtualKey, ModifierSet targetModifiers)
        {
            var inputs = new List<NativeMethods.INPUT>(16);

            // Release any physically held modifier keys that are NOT part of targetModifiers
            // so e.g. holding Ctrl while triggering Win+Tab doesn't become Ctrl+Win+Tab.
            var heldNonTarget = new List<int>(8);
            void ReleaseIfHeld(int vk, bool needed)
            {
                if (!needed && (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0)
                {
                    heldNonTarget.Add(vk);
                    inputs.Add(CreateKeyInput(vk, keyUp: true));
                }
            }

            ReleaseIfHeld(NativeMethods.VK_LCONTROL, targetModifiers.HasFlag(ModifierSet.Ctrl));
            ReleaseIfHeld(NativeMethods.VK_RCONTROL, targetModifiers.HasFlag(ModifierSet.Ctrl));
            ReleaseIfHeld(NativeMethods.VK_LMENU, targetModifiers.HasFlag(ModifierSet.Alt));
            ReleaseIfHeld(NativeMethods.VK_RMENU, targetModifiers.HasFlag(ModifierSet.Alt));
            ReleaseIfHeld(NativeMethods.VK_LSHIFT, targetModifiers.HasFlag(ModifierSet.Shift));
            ReleaseIfHeld(NativeMethods.VK_RSHIFT, targetModifiers.HasFlag(ModifierSet.Shift));
            ReleaseIfHeld(NativeMethods.VK_LWIN, targetModifiers.HasFlag(ModifierSet.Win));
            ReleaseIfHeld(NativeMethods.VK_RWIN, targetModifiers.HasFlag(ModifierSet.Win));

            // Press needed modifiers that aren't already held
            var pressedTargetMods = new List<int>(4);
            void PressIfNeeded(ModifierSet flag, int vk, int altVk = 0)
            {
                if (!targetModifiers.HasFlag(flag)) return;
                bool alreadyHeld = (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0 ||
                                   (altVk != 0 && (NativeMethods.GetAsyncKeyState(altVk) & 0x8000) != 0);
                if (!alreadyHeld)
                {
                    pressedTargetMods.Add(vk);
                    inputs.Add(CreateKeyInput(vk, keyUp: false));
                }
            }

            PressIfNeeded(ModifierSet.Ctrl, NativeMethods.VK_LCONTROL, NativeMethods.VK_RCONTROL);
            PressIfNeeded(ModifierSet.Alt, NativeMethods.VK_LMENU, NativeMethods.VK_RMENU);
            PressIfNeeded(ModifierSet.Shift, NativeMethods.VK_LSHIFT, NativeMethods.VK_RSHIFT);
            PressIfNeeded(ModifierSet.Win, NativeMethods.VK_LWIN, NativeMethods.VK_RWIN);

            // Press and release target virtual key
            inputs.Add(CreateKeyInput(virtualKey, keyUp: false));
            inputs.Add(CreateKeyInput(virtualKey, keyUp: true));

            // Release target modifiers we pressed in reverse order
            for (int i = pressedTargetMods.Count - 1; i >= 0; i--)
            {
                inputs.Add(CreateKeyInput(pressedTargetMods[i], keyUp: true));
            }

            // Note: we deliberately do NOT re-press Alt or Win after releasing them,
            // because synthesizing Alt/Win down-without-key could activate menu bars or Start Menu.
            // Re-pressing Ctrl/Shift if still physically held keeps rapid multi-zone triggers smooth.
            foreach (int vk in heldNonTarget)
            {
                if (vk == NativeMethods.VK_LCONTROL || vk == NativeMethods.VK_RCONTROL ||
                    vk == NativeMethods.VK_LSHIFT || vk == NativeMethods.VK_RSHIFT)
                {
                    if ((NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0)
                    {
                        inputs.Add(CreateKeyInput(vk, keyUp: false));
                    }
                }
            }

            var arr = inputs.ToArray();
            uint sent = NativeMethods.SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
            if (sent == 0)
            {
                int err = Marshal.GetLastWin32Error();
                return new ActionExecutionResult(false, $"키 입력 전송 실패 (오류 코드: {err})");
            }

            return new ActionExecutionResult(true);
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

        private static ActionExecutionResult ToggleWindowsDarkMode()
        {
            const string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true)
                                ?? Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
                if (key == null)
                    return new ActionExecutionResult(false, "테마 레지스트리에 접근할 수 없습니다.");

                int current = 1;
                var val = key.GetValue("AppsUseLightTheme");
                if (val is int intVal) current = intVal;

                int next = current == 0 ? 1 : 0;
                key.SetValue("AppsUseLightTheme", next, RegistryValueKind.DWord);
                key.SetValue("SystemUsesLightTheme", next, RegistryValueKind.DWord);

                NativeMethods.SendMessageTimeoutW(
                    NativeMethods.HWND_BROADCAST,
                    NativeMethods.WM_SETTINGCHANGE,
                    IntPtr.Zero,
                    "ImmersiveColorSet",
                    NativeMethods.SMTO_ABORTIFHUNG,
                    250,
                    out _);

                return new ActionExecutionResult(true);
            }
            catch (Exception ex)
            {
                return new ActionExecutionResult(false, $"다크 모드 전환 실패: {ex.Message}");
            }
        }

        private static ActionExecutionResult OpenStickyNotesOrNotepad()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = @"shell:AppsFolder\Microsoft.MicrosoftStickyNotes_8wekyb3d8bbwe!App",
                    UseShellExecute = true
                };
                Process.Start(psi);
                return new ActionExecutionResult(true);
            }
            catch
            {
                return OpenApplication("notepad.exe", "메모장");
            }
        }

        private static ActionExecutionResult OpenApplication(string path, string name)
        {
            try
            {
                string target = !string.IsNullOrWhiteSpace(path) ? Environment.ExpandEnvironmentVariables(path.Trim()) : null;
                if (string.IsNullOrWhiteSpace(target))
                {
                    target = name?.Trim();
                }

                if (string.IsNullOrWhiteSpace(target))
                    return new ActionExecutionResult(false, "실행할 앱 경로가 비어 있습니다.");

                var psi = new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true
                };
                Process.Start(psi);
                return new ActionExecutionResult(true);
            }
            catch (Exception ex)
            {
                return new ActionExecutionResult(false, $"앱 실행 실패: {ex.Message}");
            }
        }

        private static ActionExecutionResult OpenUrlOrPath(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return new ActionExecutionResult(false, "열 대상이 비어 있습니다.");

            try
            {
                string target = raw.Trim();
                if (target.StartsWith("~\\", StringComparison.Ordinal) || target.StartsWith("~/", StringComparison.Ordinal) || target == "~")
                {
                    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    target = target.Length == 1 ? home : Path.Combine(home, target.Substring(2));
                }
                target = Environment.ExpandEnvironmentVariables(target);

                var psi = new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true
                };
                Process.Start(psi);
                return new ActionExecutionResult(true);
            }
            catch (Exception ex)
            {
                return new ActionExecutionResult(false, $"열기 실패: {ex.Message}");
            }
        }

        private static Task<ActionExecutionResult> RunPowerShellAsync(string script, bool waitForExit)
        {
            return Task.Run(() =>
            {
                try
                {
                    string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = waitForExit,
                        RedirectStandardOutput = waitForExit
                    };

                    var proc = Process.Start(psi);
                    if (proc == null)
                        return new ActionExecutionResult(false, "PowerShell 프로세스를 시작할 수 없습니다.");

                    if (!waitForExit)
                        return new ActionExecutionResult(true);

                    string stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();

                    if (proc.ExitCode == 0)
                        return new ActionExecutionResult(true);

                    string errMsg = string.IsNullOrWhiteSpace(stderr)
                        ? $"명령 실행 실패 (종료 코드 {proc.ExitCode})"
                        : stderr.Trim();
                    return new ActionExecutionResult(false, errMsg);
                }
                catch (Exception ex)
                {
                    return new ActionExecutionResult(false, ex.Message);
                }
            });
        }

        public static bool IsLaunchAtLoginEnabled()
        {
            const string runKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
            const string valueName = "HotEdges";
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: false);
                return key?.GetValue(valueName) != null;
            }
            catch
            {
                return false;
            }
        }

        public static void SetLaunchAtLogin(bool enabled, string executablePath)
        {
            const string runKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
            const string valueName = "HotEdges";
            using var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(runKeyPath, writable: true);
            if (key == null) return;

            if (enabled)
            {
                key.SetValue(valueName, $"\"{executablePath}\"", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(valueName, throwOnMissingValue: false);
            }
        }
    }
}
