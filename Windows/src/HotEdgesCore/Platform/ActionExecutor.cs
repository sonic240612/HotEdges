using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace HotEdgesCore
{
    public static class ShellLauncher
    {
        public static void StartShellExecute(string fileName, string arguments = null)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = true
            };
            Process.Start(psi);
        }

        public static string ExpandUserPath(string raw)
        {
            string target = raw.Trim();
            if (target.StartsWith("~\\", StringComparison.Ordinal) ||
                target.StartsWith("~/", StringComparison.Ordinal) ||
                target == "~")
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                target = target.Length == 1 ? home : Path.Combine(home, target.Substring(2));
            }
            return Environment.ExpandEnvironmentVariables(target);
        }
    }

    public sealed class ActionExecutor : IActionExecutor
    {
        private readonly IKeyInputSender _keyInputSender;

        public ActionExecutor(IKeyInputSender keyInputSender = null)
        {
            _keyInputSender = keyInputSender ?? Win32KeyInputSender.Instance;
        }

        public Task<ActionExecutionResult> ExecuteAsync(ZoneAction action) =>
            ExecuteInternalAsync(action);

        private async Task<ActionExecutionResult> ExecuteInternalAsync(ZoneAction action)
        {
            if (action == null)
                return ActionExecutionResult.Fail("동작이 지정되지 않았습니다.");

            switch (action.Kind)
            {
                case ZoneActionKind.System:
                    return await ExecuteSystemActionAsync(action.SystemActionValue).ConfigureAwait(false);

                case ZoneActionKind.KeyShortcut:
                    return SendKeyShortcut(action.Shortcut);

                case ZoneActionKind.ShellScript:
                    if (string.IsNullOrWhiteSpace(action.Script))
                        return ActionExecutionResult.Fail("스크립트가 비어 있습니다.");
                    return await RunPowerShellAsync(action.Script.Trim(), !action.RunInBackground).ConfigureAwait(false);

                case ZoneActionKind.OpenApp:
                    return OpenApplication(action.AppPath, action.AppName);

                case ZoneActionKind.OpenURL:
                    return OpenUrlOrPath(action.UrlString);

                default:
                    return ActionExecutionResult.Fail("지원되지 않는 동작 유형입니다.");
            }
        }

        private async Task<ActionExecutionResult> ExecuteSystemActionAsync(SystemAction action)
        {
            if (SystemActionMappings.KeyCombos.TryGetValue(action, out var combo))
            {
                return _keyInputSender.SendKeyCombo(combo.VirtualKey, combo.Modifiers);
            }

            switch (action)
            {
                case SystemAction.LockScreen:
                    return NativeMethods.LockWorkStation()
                        ? ActionExecutionResult.Ok()
                        : ActionExecutionResult.Fail("화면 잠금을 실행할 수 없습니다.");

                case SystemAction.DisplaySleep:
                    // Brief delay so pointer movement or key release doesn't immediately wake the display.
                    await Task.Delay(PlatformConstants.DisplaySleepDelayMs).ConfigureAwait(false);
                    NativeMethods.PostMessageW(
                        NativeMethods.HWND_BROADCAST,
                        NativeMethods.WM_SYSCOMMAND,
                        new IntPtr(NativeMethods.SC_MONITORPOWER),
                        new IntPtr(PlatformConstants.DisplaySleepMonitorPowerOffParam));
                    return ActionExecutionResult.Ok();

                case SystemAction.ScreenSaver:
                {
                    var target = NativeMethods.GetForegroundWindow();
                    if (target == IntPtr.Zero) target = NativeMethods.GetDesktopWindow();
                    NativeMethods.PostMessageW(
                        target,
                        NativeMethods.WM_SYSCOMMAND,
                        new IntPtr(NativeMethods.SC_SCREENSAVE),
                        IntPtr.Zero);
                    return ActionExecutionResult.Ok();
                }

                case SystemAction.QuickNote:
                    return OpenStickyNotesOrNotepad();

                case SystemAction.ToggleDarkMode:
                    return ToggleWindowsDarkMode();

                case SystemAction.ScreenshotApp:
                    return OpenUrlOrPath(PlatformConstants.ScreenClipUri);

                default:
                    return ActionExecutionResult.Fail("알 수 없는 시스템 동작입니다.");
            }
        }

        private ActionExecutionResult SendKeyShortcut(KeyShortcut shortcut)
        {
            if (shortcut == null || shortcut.VirtualKey <= 0)
                return ActionExecutionResult.Fail("단축키가 설정되지 않았습니다.");

            return _keyInputSender.SendKeyCombo(shortcut.VirtualKey, shortcut.Modifiers);
        }

        private static ActionExecutionResult ToggleWindowsDarkMode()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(PlatformConstants.PersonalizeRegistryKey, writable: true)
                                ?? Registry.CurrentUser.CreateSubKey(PlatformConstants.PersonalizeRegistryKey, writable: true);
                if (key == null)
                    return ActionExecutionResult.Fail("테마 레지스트리에 접근할 수 없습니다.");

                int current = 1;
                var val = key.GetValue(PlatformConstants.AppsUseLightThemeValue);
                if (val is int intVal) current = intVal;

                int next = current == 0 ? 1 : 0;
                key.SetValue(PlatformConstants.AppsUseLightThemeValue, next, RegistryValueKind.DWord);
                key.SetValue(PlatformConstants.SystemUsesLightThemeValue, next, RegistryValueKind.DWord);

                NativeMethods.SendMessageTimeoutW(
                    NativeMethods.HWND_BROADCAST,
                    NativeMethods.WM_SETTINGCHANGE,
                    IntPtr.Zero,
                    PlatformConstants.ImmersiveColorSetMessage,
                    NativeMethods.SMTO_ABORTIFHUNG,
                    PlatformConstants.SettingChangeBroadcastTimeoutMs,
                    out _);

                return ActionExecutionResult.Ok();
            }
            catch (Exception ex)
            {
                return ActionExecutionResult.Fail($"다크 모드 전환 실패: {ex.Message}");
            }
        }

        private static ActionExecutionResult OpenStickyNotesOrNotepad()
        {
            try
            {
                ShellLauncher.StartShellExecute(
                    PlatformConstants.ExplorerExecutable,
                    PlatformConstants.StickyNotesAppsFolderUri);
                return ActionExecutionResult.Ok();
            }
            catch
            {
                return OpenApplication(PlatformConstants.NotepadExecutable, PlatformConstants.NotepadFallbackName);
            }
        }

        private static ActionExecutionResult OpenApplication(string path, string name)
        {
            try
            {
                string target = !string.IsNullOrWhiteSpace(path)
                    ? Environment.ExpandEnvironmentVariables(path.Trim())
                    : null;
                if (string.IsNullOrWhiteSpace(target))
                {
                    target = name?.Trim();
                }

                if (string.IsNullOrWhiteSpace(target))
                    return ActionExecutionResult.Fail("실행할 앱 경로가 비어 있습니다.");

                ShellLauncher.StartShellExecute(target);
                return ActionExecutionResult.Ok();
            }
            catch (Exception ex)
            {
                return ActionExecutionResult.Fail($"앱 실행 실패: {ex.Message}");
            }
        }

        private static ActionExecutionResult OpenUrlOrPath(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return ActionExecutionResult.Fail("열 대상이 비어 있습니다.");

            try
            {
                ShellLauncher.StartShellExecute(ShellLauncher.ExpandUserPath(raw));
                return ActionExecutionResult.Ok();
            }
            catch (Exception ex)
            {
                return ActionExecutionResult.Fail($"열기 실패: {ex.Message}");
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
                        FileName = PlatformConstants.PowerShellExecutable,
                        Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = waitForExit,
                        RedirectStandardOutput = waitForExit
                    };

                    var proc = Process.Start(psi);
                    if (proc == null)
                        return ActionExecutionResult.Fail("PowerShell 프로세스를 시작할 수 없습니다.");

                    if (!waitForExit)
                        return ActionExecutionResult.Ok();

                    string stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();

                    if (proc.ExitCode == 0)
                        return ActionExecutionResult.Ok();

                    string errMsg = string.IsNullOrWhiteSpace(stderr)
                        ? $"명령 실행 실패 (종료 코드 {proc.ExitCode})"
                        : stderr.Trim();
                    return ActionExecutionResult.Fail(errMsg);
                }
                catch (Exception ex)
                {
                    return ActionExecutionResult.Fail(ex.Message);
                }
            });
        }
    }
}
