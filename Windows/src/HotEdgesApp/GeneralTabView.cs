using System;
using System.Windows;
using System.Windows.Controls;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class GeneralTabView : ScrollViewer
    {
        private readonly AppState _appState;
        private readonly CheckBox _enabledSwitch;
        private readonly CheckBox _launchAtLoginSwitch;
        private readonly CheckBox _toastSwitch;
        private readonly ZoneGeometryPreviewControl _geometryPreview;
        private readonly Slider _edgeRatioSlider;
        private readonly TextBlock _edgeRatioValue;
        private readonly Slider _edgeThicknessSlider;
        private readonly TextBlock _edgeThicknessValue;
        private readonly Slider _cornerSizeSlider;
        private readonly TextBlock _cornerSizeValue;
        private readonly Slider _dwellSlider;
        private readonly TextBlock _dwellValue;
        private readonly CheckBox _requireEntrySwitch;
        private readonly CheckBox _ignoreSharedSwitch;
        private bool _suppressEvents;

        public GeneralTabView(AppState appState)
        {
            _appState = appState;
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;

            var container = new StackPanel
            {
                MaxWidth = 780,
                Margin = new Thickness(24, 20, 24, 28)
            };

            // 1. General section
            var genCard = SettingsUiFactory.CreateSectionBody();
            _enabledSwitch = Theme.CreateToggleSwitch(_appState.Settings.IsEnabled, val =>
            {
                if (!_suppressEvents) _appState.SetEnabled(val);
            });
            genCard.Children.Add(SettingsUiFactory.CreateSettingRow("HotEdges 동작 활성화", null, _enabledSwitch));

            _launchAtLoginSwitch = Theme.CreateToggleSwitch(_appState.Settings.LaunchAtLogin, val =>
            {
                if (!_suppressEvents) _appState.SetLaunchAtLogin(val);
            });
            genCard.Children.Add(SettingsUiFactory.CreateSettingRow(
                "Windows 로그인 시 자동 실행", "HKCU 시작프로그램 레지스트리에 등록합니다.", _launchAtLoginSwitch));

            _toastSwitch = Theme.CreateToggleSwitch(_appState.Settings.ShowToastFeedback, val =>
            {
                if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.ShowToastFeedback = val);
            });
            genCard.Children.Add(SettingsUiFactory.CreateSettingRow(
                "동작 실행 시 화면 상단 알림(HUD) 표시", null, _toastSwitch, isLast: true));
            container.Children.Add(SettingsUiFactory.WrapSectionCard("일반", genCard));

            // 2. Geometry & Sensitivity section
            var geoCard = SettingsUiFactory.CreateSectionBody();
            _geometryPreview = new ZoneGeometryPreviewControl(_appState) { Margin = new Thickness(0, 0, 0, 14) };
            geoCard.Children.Add(_geometryPreview);

            (_edgeRatioSlider, _edgeRatioValue, var ratioBlock) = SettingsUiFactory.CreateSliderRow(
                "모서리(Edge) 인식 길이",
                SettingsRanges.EdgeLengthRatioMin, SettingsRanges.EdgeLengthRatioMax, SettingsRanges.EdgeLengthRatioStep,
                "각 모서리 중앙에서 인식할 길이 비율입니다. 비율을 줄이면 꼭짓점으로 이동할 때 모서리가 먼저 작동하는 현상을 방지합니다.",
                val =>
                {
                    if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.EdgeLengthRatio = Math.Round(val, 2));
                });
            geoCard.Children.Add(ratioBlock);

            (_edgeThicknessSlider, _edgeThicknessValue, var thickBlock) = SettingsUiFactory.CreateSliderRow(
                "모서리(Edge) 감지 두께",
                SettingsRanges.EdgeThicknessMin, SettingsRanges.EdgeThicknessMax, SettingsRanges.EdgeThicknessStep,
                null,
                val =>
                {
                    if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.EdgeThickness = Math.Round(val));
                });
            geoCard.Children.Add(thickBlock);

            (_cornerSizeSlider, _cornerSizeValue, var cornerBlock) = SettingsUiFactory.CreateSliderRow(
                "꼭짓점(Corner) 영역 크기",
                SettingsRanges.CornerSizeMin, SettingsRanges.CornerSizeMax, SettingsRanges.CornerSizeStep,
                $"각 꼭짓점의 정사각형 감지 크기입니다. 기본 권장값은 {(int)AppDefaults.CornerSize} pt입니다.",
                val =>
                {
                    if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.CornerSize = Math.Round(val));
                });
            geoCard.Children.Add(cornerBlock);

            (_dwellSlider, _dwellValue, var dwellBlock) = SettingsUiFactory.CreateSliderRow(
                "반응 지연 시간 (실수 방지)",
                SettingsRanges.DwellTimeMsMin, SettingsRanges.DwellTimeMsMax, SettingsRanges.DwellTimeMsStep,
                $"0 ms는 모서리에 닿자마자 즉시 실행됩니다. (기본값: {AppDefaults.DwellTimeMs} ms)",
                val =>
                {
                    if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.DwellTimeMs = (int)Math.Round(val));
                }, isLast: true);
            geoCard.Children.Add(dwellBlock);
            container.Children.Add(SettingsUiFactory.WrapSectionCard("영역 크기 및 반응 감도", geoCard));

            // 3. Behavior & Multi-monitor section
            var behCard = SettingsUiFactory.CreateSectionBody();
            _requireEntrySwitch = Theme.CreateToggleSwitch(_appState.Settings.RequireEntryWithModifiers, val =>
            {
                if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.RequireEntryWithModifiers = val);
            });
            behCard.Children.Add(SettingsUiFactory.CreateSettingRow(
                "모서리 진입 시점부터 키 조합이 눌려 있어야 작동",
                "켜두면 커서가 이미 모서리에 있을 때 단축키(예: Ctrl+W)를 눌러도 오작동하지 않습니다.",
                _requireEntrySwitch));

            _ignoreSharedSwitch = Theme.CreateToggleSwitch(_appState.Settings.IgnoreSharedMonitorEdges, val =>
            {
                if (!_suppressEvents) _appState.UpdateGeneralSettings(s => s.IgnoreSharedMonitorEdges = val);
            });
            behCard.Children.Add(SettingsUiFactory.CreateSettingRow(
                "다중 모니터 공유 경계 무시",
                "켜두면 연결된 다른 모니터로 커서를 넘길 때 경계선에서 오작동하지 않습니다.",
                _ignoreSharedSwitch, isLast: true));
            container.Children.Add(SettingsUiFactory.WrapSectionCard("동작 방식 및 다중 모니터", behCard));

            // 4. Config file section
            var cfgCard = SettingsUiFactory.CreateSectionBody();
            var openBtn = Theme.CreateStyledButton("탐색기에서 보기", onClick: () => _appState.OpenConfigInExplorer());
            cfgCard.Children.Add(SettingsUiFactory.CreateSettingRow("설정 파일 위치", _appState.ConfigFilePath, openBtn, isLast: true));
            container.Children.Add(SettingsUiFactory.WrapSectionCard("설정 파일", cfgCard));

            Content = container;
        }

        public void Refresh()
        {
            _suppressEvents = true;
            try
            {
                var s = _appState.Settings;
                _enabledSwitch.IsChecked = s.IsEnabled;
                _launchAtLoginSwitch.IsChecked = s.LaunchAtLogin;
                _toastSwitch.IsChecked = s.ShowToastFeedback;

                _edgeRatioSlider.Value = s.EdgeLengthRatio;
                _edgeRatioValue.Text = $"{(int)Math.Round(s.EdgeLengthRatio * 100)}%";

                _edgeThicknessSlider.Value = s.EdgeThickness;
                _edgeThicknessValue.Text = $"{(int)Math.Round(s.EdgeThickness)} pt";

                _cornerSizeSlider.Value = s.CornerSize;
                _cornerSizeValue.Text = $"{(int)Math.Round(s.CornerSize)} pt";

                _dwellSlider.Value = s.DwellTimeMs;
                _dwellValue.Text = $"{s.DwellTimeMs} ms";

                _requireEntrySwitch.IsChecked = s.RequireEntryWithModifiers;
                _ignoreSharedSwitch.IsChecked = s.IgnoreSharedMonitorEdges;
            }
            finally
            {
                _suppressEvents = false;
            }

            _geometryPreview.Refresh();
        }

        public void RefreshPreview() => _geometryPreview.Refresh();
    }
}
