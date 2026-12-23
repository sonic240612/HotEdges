using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class AppState
    {
        private readonly IConfigStore _store;
        private readonly IActionExecutor _actionExecutor;
        private readonly ILaunchAtLoginService _launchAtLoginService;
        private readonly IPointerMonitor _monitor;
        private readonly IToastPresenter _toast;
        private readonly IZoneOverlayPresenter _overlayPresenter;

        public IScreenProvider ScreenProvider { get; }
        public AppSettings Settings { get; private set; }
        public ScreenZone SelectedZone { get; private set; } = ScreenZone.TopEdge;
        public ZoneHit ActiveHit { get; private set; }
        public string LastActionStatus { get; private set; }
        public bool ShowZoneOverlayOnScreen { get; private set; }

        public string ConfigFilePath => _store.ConfigPath;

        public event Action SettingsChanged;
        public event Action SelectedZoneChanged;
        public event Action ActiveHitChanged;
        public event Action StatusChanged;
        public event Action OverlayVisibilityChanged;
        public event Action OpenSettingsRequested;

        public AppState(
            IConfigStore store = null,
            IActionExecutor actionExecutor = null,
            ILaunchAtLoginService launchAtLoginService = null,
            IScreenProvider screenProvider = null,
            IPointerMonitor monitor = null,
            IToastPresenter toast = null,
            IZoneOverlayPresenter overlayPresenter = null)
        {
            _store = store ?? new ConfigStore();
            _actionExecutor = actionExecutor ?? new ActionExecutor();
            _launchAtLoginService = launchAtLoginService ?? WindowsLaunchAtLoginService.Instance;
            ScreenProvider = screenProvider ?? Win32ScreenProvider.Instance;
            _toast = toast ?? new ToastWindow(ScreenProvider);
            _overlayPresenter = overlayPresenter ?? new ZoneOverlayManager(ScreenProvider);
            _monitor = monitor ?? new HotEdgesMonitor(ScreenProvider);

            Settings = _store.Load();
            Settings.LaunchAtLogin = _launchAtLoginService.IsEnabled();

            _monitor.RuleTriggered += (rule, _) => ExecuteRule(rule);
            _monitor.ActiveHitChanged += hit =>
            {
                ActiveHit = hit;
                ActiveHitChanged?.Invoke();
            };
            _monitor.Start(Settings);
        }

        public void RequestOpenSettings(ScreenZone? selectZone = null)
        {
            if (selectZone.HasValue)
            {
                SelectZone(selectZone.Value);
            }
            OpenSettingsRequested?.Invoke();
        }

        public void SelectZone(ScreenZone zone)
        {
            if (SelectedZone == zone) return;
            SelectedZone = zone;
            SelectedZoneChanged?.Invoke();
        }

        public List<ZoneRule> RulesFor(ScreenZone zone) =>
            Settings.Rules.Where(r => r.Zone == zone).ToList();

        public void SetEnabled(bool enabled)
        {
            if (Settings.IsEnabled == enabled) return;
            Settings.IsEnabled = enabled;
            OnSettingsMutated();
        }

        public void UpdateGeneralSettings(Action<AppSettings> mutate)
        {
            mutate(Settings);
            OnSettingsMutated();
        }

        public void SetLaunchAtLogin(bool enabled)
        {
            Settings.LaunchAtLogin = enabled;
            try
            {
                string exePath = Assembly.GetEntryAssembly()?.Location ?? Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                {
                    _launchAtLoginService.SetEnabled(enabled, exePath);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"로그인 시 자동 실행 설정 실패: {ex.Message}");
            }
            OnSettingsMutated();
        }

        public void UpsertRule(ZoneRule rule)
        {
            int idx = Settings.Rules.FindIndex(r => string.Equals(r.Id, rule.Id, StringComparison.Ordinal));
            if (idx >= 0)
            {
                Settings.Rules[idx] = rule;
            }
            else
            {
                Settings.Rules.Add(rule);
            }
            OnSettingsMutated();
        }

        public void DeleteRule(string id)
        {
            Settings.Rules.RemoveAll(r => string.Equals(r.Id, id, StringComparison.Ordinal));
            OnSettingsMutated();
        }

        public void ApplyRecommendedPreset()
        {
            Settings.Rules = ConfigStore.RecommendedPresetRules();
            OnSettingsMutated();
        }

        public void ClearAllRules()
        {
            Settings.Rules.Clear();
            OnSettingsMutated();
        }

        public void TestRule(ZoneRule rule)
        {
            ExecuteRule(rule);
        }

        public void SetShowZoneOverlay(bool visible)
        {
            if (ShowZoneOverlayOnScreen == visible) return;
            ShowZoneOverlayOnScreen = visible;
            UpdateZoneOverlay();
            OverlayVisibilityChanged?.Invoke();
        }

        public void UpdateZoneOverlay()
        {
            _overlayPresenter.Update(ShowZoneOverlayOnScreen, Settings);
        }

        public void OpenConfigInExplorer()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    ShellLauncher.StartShellExecute(PlatformConstants.ExplorerExecutable, $"/select,\"{ConfigFilePath}\"");
                }
                else
                {
                    string dir = Path.GetDirectoryName(ConfigFilePath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                        ShellLauncher.StartShellExecute(dir);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus($"탐색기 열기 실패: {ex.Message}");
            }
        }

        public void Shutdown()
        {
            _monitor.Stop();
            _overlayPresenter.HideAll();
            _toast.CloseSafe();
        }

        private void OnSettingsMutated()
        {
            _monitor.UpdateSettings(Settings);
            PersistSettings();
            UpdateZoneOverlay();
            SettingsChanged?.Invoke();
        }

        private void PersistSettings()
        {
            try
            {
                _store.Save(Settings);
            }
            catch (Exception ex)
            {
                SetStatus($"설정 저장 실패: {ex.Message}");
            }
        }

        private void SetStatus(string status)
        {
            LastActionStatus = status;
            StatusChanged?.Invoke();
        }

        private void ExecuteRule(ZoneRule rule)
        {
            if (rule == null) return;
            string modLabel = rule.Modifiers == ModifierSet.None ? "" : $"{rule.Modifiers.Symbols()} ";
            string zoneLabel = $"{modLabel}{rule.Zone.ShortTitle()}";

            _ = Task.Run(async () =>
            {
                var result = await _actionExecutor.ExecuteAsync(rule.Action).ConfigureAwait(false);
                Application.Current?.Dispatcher?.BeginInvoke(new Action(() =>
                {
                    if (result.Success)
                    {
                        SetStatus($"{zoneLabel} → {rule.DisplayLabel}");
                        if (Settings.ShowToastFeedback)
                        {
                            _toast.ShowToast(
                                rule.DisplayLabel,
                                $"{rule.Zone.DisplayName()} ({rule.Modifiers.DisplayString()})",
                                rule.Action.Glyph,
                                isError: false);
                        }
                    }
                    else
                    {
                        string errMsg = string.IsNullOrWhiteSpace(result.Message) ? "실행 실패" : result.Message;
                        SetStatus($"오류: {errMsg}");
                        if (Settings.ShowToastFeedback)
                        {
                            _toast.ShowToast("실행 오류", errMsg, "⚠", isError: true);
                        }
                    }
                }));
            });
        }
    }
}
