using System;
using System.Threading;
using System.Windows;
using HotEdgesCore;

namespace HotEdgesApp
{
    public static class Program
    {
        private const string MutexName = @"Local\HotEdgesWindows_SingleInstance_Mutex";
        private const string ShowSettingsEventName = @"Local\HotEdgesWindows_ShowSettings_Event";

        [STAThread]
        public static void Main(string[] args)
        {
            // Enable Per-Monitor DPI Awareness V2 before creating any windows or reading monitor coordinates.
            try
            {
                NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            }
            catch { }

            // Wire platform-specific key character fallback without coupling KeyCodeMapper directly to Win32.
            KeyCodeMapper.FallbackCharResolver = NativeMethods.MapVirtualKeyToChar;

            using var mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool createdNew);
            if (!createdNew)
            {
                try
                {
                    using var evt = EventWaitHandle.OpenExisting(ShowSettingsEventName);
                    evt.Set();
                }
                catch { }
                return;
            }

            using var showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName);

            var app = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };

            var screenProvider = Win32ScreenProvider.Instance;
            var inputReader = Win32InputStateReader.Instance;
            var appState = new AppState(
                store: new ConfigStore(),
                actionExecutor: new ActionExecutor(Win32KeyInputSender.Instance),
                launchAtLoginService: WindowsLaunchAtLoginService.Instance,
                screenProvider: screenProvider,
                monitor: new HotEdgesMonitor(screenProvider, inputReader),
                toast: new ToastWindow(screenProvider, inputReader),
                overlayPresenter: new ZoneOverlayManager(screenProvider));

            var settingsWindow = new SettingsWindow(appState);
            app.MainWindow = settingsWindow;

            appState.OpenSettingsRequested += () =>
            {
                if (!settingsWindow.IsVisible)
                {
                    settingsWindow.Show();
                }
                if (settingsWindow.WindowState == WindowState.Minimized)
                {
                    settingsWindow.WindowState = WindowState.Normal;
                }
                settingsWindow.Activate();
                settingsWindow.Topmost = true;
                settingsWindow.Topmost = false;
                settingsWindow.Focus();
            };

            using var tray = new TrayIconManager(appState, () =>
            {
                settingsWindow.AllowClose = true;
                settingsWindow.Close();
                appState.Shutdown();
                app.Shutdown();
            });

            // Listen for second-instance activations to bring up Settings window
            var signalThread = new Thread(() =>
            {
                while (true)
                {
                    showSettingsEvent.WaitOne();
                    try
                    {
                        app.Dispatcher.BeginInvoke(new Action(() => appState.RequestOpenSettings()));
                    }
                    catch
                    {
                        break;
                    }
                }
            })
            {
                IsBackground = true
            };
            signalThread.Start();

            // Open Settings automatically on first launch if no rules exist yet
            app.Startup += (_, _) =>
            {
                if (appState.Settings.Rules.Count == 0)
                {
                    appState.RequestOpenSettings();
                }
            };

            app.Exit += (_, _) => appState.Shutdown();
            app.Run();
        }
    }
}
