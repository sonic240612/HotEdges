using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using HotEdgesCore;
using Microsoft.Win32;

namespace HotEdgesApp
{
    public sealed class HotEdgesMonitor : IPointerMonitor
    {
        private readonly Dispatcher _dispatcher;
        private readonly IScreenProvider _screenProvider;
        private readonly IInputStateReader _inputReader;

        private ZoneTriggerEngine _engine;
        private AppSettings _currentSettings = new AppSettings();
        private IReadOnlyList<ScreenDescriptor> _cachedScreens = Array.Empty<ScreenDescriptor>();

        private IntPtr _mouseHook = IntPtr.Zero;
        private IntPtr _keyboardHook = IntPtr.Zero;
        private NativeMethods.LowLevelHookProc _mouseProcDelegate;
        private NativeMethods.LowLevelHookProc _keyboardProcDelegate;
        private DispatcherTimer _fallbackTimer;

        private PointD? _lastObservedPoint;
        private ModifierSet? _lastObservedModifiers;
        private int _pendingDispatch;

        public event Action<ZoneRule, ZoneHit> RuleTriggered;
        public event Action<ZoneHit> ActiveHitChanged;

        public HotEdgesMonitor(
            IScreenProvider screenProvider = null,
            IInputStateReader inputReader = null)
        {
            _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            _screenProvider = screenProvider ?? Win32ScreenProvider.Instance;
            _inputReader = inputReader ?? Win32InputStateReader.Instance;
        }

        public void Start(AppSettings settings)
        {
            _currentSettings = settings?.Clone() ?? new AppSettings();
            RefreshScreens();

            _engine = new ZoneTriggerEngine(
                (rule, hit) => RuleTriggered?.Invoke(rule, hit),
                action => _dispatcher.BeginInvoke(action));

            StopHooksAndTimer();
            InstallHooks();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SyncFallbackTimer();
        }

        public void UpdateSettings(AppSettings settings)
        {
            _currentSettings = settings?.Clone() ?? new AppSettings();
            if (!_currentSettings.IsEnabled)
            {
                ResetStateAndNotify();
            }
            SyncFallbackTimer();
        }

        public void Stop()
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            StopHooksAndTimer();
            _engine?.Reset();
            _engine = null;
        }

        private void ResetStateAndNotify()
        {
            _engine?.Reset();
            _lastObservedPoint = null;
            _lastObservedModifiers = null;
            ActiveHitChanged?.Invoke(null);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            _dispatcher.BeginInvoke(new Action(() =>
            {
                RefreshScreens();
                ResetStateAndNotify();
            }));
        }

        private void InstallHooks()
        {
            using var curProcess = Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule;
            IntPtr moduleHandle = NativeMethods.GetModuleHandleW(curModule?.ModuleName);

            _mouseProcDelegate = MouseHookCallback;
            _keyboardProcDelegate = KeyboardHookCallback;

            _mouseHook = NativeMethods.SetWindowsHookExW(
                NativeMethods.WH_MOUSE_LL,
                _mouseProcDelegate,
                moduleHandle,
                0);

            _keyboardHook = NativeMethods.SetWindowsHookExW(
                NativeMethods.WH_KEYBOARD_LL,
                _keyboardProcDelegate,
                moduleHandle,
                0);
        }

        private void StopHooksAndTimer()
        {
            if (_fallbackTimer != null)
            {
                _fallbackTimer.Stop();
                _fallbackTimer = null;
            }
            if (_mouseHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
            if (_keyboardHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_keyboardHook);
                _keyboardHook = IntPtr.Zero;
            }
        }

        private void SyncFallbackTimer()
        {
            bool shouldRun = _currentSettings.IsEnabled && _currentSettings.Rules.Any(r => r.IsEnabled);
            if (shouldRun && _fallbackTimer == null)
            {
                _fallbackTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
                {
                    Interval = TimeSpan.FromMilliseconds(UiConstants.FallbackPollIntervalMs)
                };
                _fallbackTimer.Tick += (_, _) => ProcessIfPointerChanged();
                _fallbackTimer.Start();
            }
            else if (!shouldRun && _fallbackTimer != null)
            {
                _fallbackTimer.Stop();
                _fallbackTimer = null;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_MOUSEMOVE ||
                    msg == NativeMethods.WM_LBUTTONDOWN || msg == NativeMethods.WM_LBUTTONUP ||
                    msg == NativeMethods.WM_RBUTTONDOWN || msg == NativeMethods.WM_RBUTTONUP ||
                    msg == NativeMethods.WM_MBUTTONDOWN || msg == NativeMethods.WM_MBUTTONUP)
                {
                    SchedulePointerUpdate();
                }
            }
            return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var kbd = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
                // Ignore synthetic key events generated by HotEdges itself to prevent re-trigger loops.
                if (kbd.dwExtraInfo != NativeMethods.HOTEDGES_SYNTHETIC_TAG &&
                    KeyCodeMapper.IsModifierVirtualKey((int)kbd.vkCode))
                {
                    SchedulePointerUpdate();
                }
            }
            return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        private void SchedulePointerUpdate()
        {
            if (Interlocked.Exchange(ref _pendingDispatch, 1) == 0)
            {
                _dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    Interlocked.Exchange(ref _pendingDispatch, 0);
                    ProcessCurrentPointerState();
                }));
            }
        }

        private void RefreshScreens()
        {
            _cachedScreens = _screenProvider.GetScreens();
        }

        private void ProcessIfPointerChanged()
        {
            if (!_inputReader.TryGetCursorPosition(out var point)) return;
            var modifiers = _inputReader.GetCurrentModifiers();
            if (_lastObservedPoint.HasValue &&
                _lastObservedPoint.Value == point &&
                _lastObservedModifiers.HasValue &&
                _lastObservedModifiers.Value == modifiers)
            {
                return;
            }
            ProcessCurrentPointerState(point, modifiers);
        }

        private void ProcessCurrentPointerState()
        {
            if (!_inputReader.TryGetCursorPosition(out var point)) return;
            ProcessCurrentPointerState(point, _inputReader.GetCurrentModifiers());
        }

        private void ProcessCurrentPointerState(PointD point, ModifierSet modifiers)
        {
            _lastObservedPoint = point;
            _lastObservedModifiers = modifiers;

            // Ignore while mouse buttons are held (prevents interfering with window drag/snap).
            if (_inputReader.IsAnyMouseButtonPressed())
            {
                _engine?.Reset();
                ActiveHitChanged?.Invoke(null);
                return;
            }

            if (_cachedScreens.Count == 0)
            {
                RefreshScreens();
            }

            _engine?.HandlePointerUpdate(point, modifiers, _cachedScreens, _currentSettings);
            ActiveHitChanged?.Invoke(_engine?.CurrentHit);
        }
    }
}
