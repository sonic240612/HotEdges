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
        private readonly ConfigStore _store;
        private readonly HotEdgesMonitor _monitor;
        private readonly ToastWindow _toast;
        private readonly ZoneOverlayManager _overlayManager;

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

        public AppState(ConfigStore store = null)
        {
            _store = store ?? new ConfigStore();
            Settings = _store.Load();
            Settings.LaunchAtLogin = ActionExecutor.IsLaunchAtLoginEnabled();
            _toast = new ToastWindow();
            _overlayManager = new ZoneOverlayManager();

            _monitor = new HotEdgesMonitor();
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
                    ActionExecutor.SetLaunchAtLogin(enabled, exePath);
                }
            }
            catch (Exception ex)
            {
                LastActionStatus = $"로그인 시 자동 실행 설정 실패: {ex.Message}";
                StatusChanged?.Invoke();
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
            _overlayManager.Update(ShowZoneOverlayOnScreen, Settings);
        }

        public void OpenConfigInExplorer()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{ConfigFilePath}\"",
                        UseShellExecute = true
                    });
                }
                else
                {
                    string dir = Path.GetDirectoryName(ConfigFilePath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = dir,
                            UseShellExecute = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                LastActionStatus = $"탐색기 열기 실패: {ex.Message}";
                StatusChanged?.Invoke();
            }
        }

        public void Shutdown()
        {
            _monitor.Stop();
            _overlayManager.HideAll();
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
                LastActionStatus = $"설정 저장 실패: {ex.Message}";
                StatusChanged?.Invoke();
            }
        }

        private void ExecuteRule(ZoneRule rule)
        {
            if (rule == null) return;
            string modLabel = rule.Modifiers == ModifierSet.None ? "" : $"{rule.Modifiers.Symbols()} ";
            string zoneLabel = $"{modLabel}{rule.Zone.ShortTitle()}";

            _ = Task.Run(async () =>
            {
                var result = await ActionExecutor.ExecuteAsync(rule.Action).ConfigureAwait(false);
                Application.Current?.Dispatcher?.BeginInvoke(new Action(() =>
                {
                    if (result.Success)
                    {
                        LastActionStatus = $"{zoneLabel} → {rule.DisplayLabel}";
                        StatusChanged?.Invoke();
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
                        LastActionStatus = $"오류: {errMsg}";
                        StatusChanged?.Invoke();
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
