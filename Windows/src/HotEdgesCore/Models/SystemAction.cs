using System;
using System.Collections.Generic;

namespace HotEdgesCore
{
    public enum SystemAction
    {
        TaskView,
        WindowSwitcher,
        ShowDesktop,
        MoveLeftDesktop,
        MoveRightDesktop,
        StartMenu,
        QuickSettings,
        NotificationCenter,
        LockScreen,
        DisplaySleep,
        ScreenSaver,
        QuickNote,
        ToggleDarkMode,
        ScreenshotInteractive,
        ScreenshotApp,
        MediaPlayPause,
        MediaNext,
        MediaPrevious,
        VolumeMute,
        VolumeUp,
        VolumeDown
    }

    public sealed class SystemActionMetadata
    {
        public string DisplayName { get; }
        public string Glyph { get; }

        public SystemActionMetadata(string displayName, string glyph)
        {
            DisplayName = displayName;
            Glyph = glyph;
        }
    }

    public static class SystemActionExtensions
    {
        public static readonly SystemAction[] All = (SystemAction[])Enum.GetValues(typeof(SystemAction));

        private static readonly IReadOnlyDictionary<SystemAction, SystemActionMetadata> Metadata =
            new Dictionary<SystemAction, SystemActionMetadata>
            {
                [SystemAction.TaskView] = new SystemActionMetadata("작업 보기 (Task View)", "⊞"),
                [SystemAction.WindowSwitcher] = new SystemActionMetadata("창 전환기 (Ctrl+Alt+Tab)", "⧉"),
                [SystemAction.ShowDesktop] = new SystemActionMetadata("바탕 화면 보기", "▭"),
                [SystemAction.MoveLeftDesktop] = new SystemActionMetadata("왼쪽 가상 데스크톱으로 이동", "◧"),
                [SystemAction.MoveRightDesktop] = new SystemActionMetadata("오른쪽 가상 데스크톱으로 이동", "◨"),
                [SystemAction.StartMenu] = new SystemActionMetadata("시작 메뉴", "❖"),
                [SystemAction.QuickSettings] = new SystemActionMetadata("빠른 설정 (Win+A)", "⚙"),
                [SystemAction.NotificationCenter] = new SystemActionMetadata("알림 센터 (Win+N)", "🔔"),
                [SystemAction.LockScreen] = new SystemActionMetadata("화면 잠금", "🔒"),
                [SystemAction.DisplaySleep] = new SystemActionMetadata("디스플레이 끄기", "🌙"),
                [SystemAction.ScreenSaver] = new SystemActionMetadata("화면 보호기 시작", "✨"),
                [SystemAction.QuickNote] = new SystemActionMetadata("스티커 메모 / 빠른 메모", "📝"),
                [SystemAction.ToggleDarkMode] = new SystemActionMetadata("다크 모드 전환", "◐"),
                [SystemAction.ScreenshotInteractive] = new SystemActionMetadata("스크린샷 (영역 캡처)", "✂"),
                [SystemAction.ScreenshotApp] = new SystemActionMetadata("캡처 도구 열기", "📷"),
                [SystemAction.MediaPlayPause] = new SystemActionMetadata("미디어 재생 / 일시정지", "⏯"),
                [SystemAction.MediaNext] = new SystemActionMetadata("다음 트랙", "⏭"),
                [SystemAction.MediaPrevious] = new SystemActionMetadata("이전 트랙", "⏮"),
                [SystemAction.VolumeMute] = new SystemActionMetadata("음소거 전환", "🔇"),
                [SystemAction.VolumeUp] = new SystemActionMetadata("음량 높이기", "🔊"),
                [SystemAction.VolumeDown] = new SystemActionMetadata("음량 낮추기", "🔉")
            };

        public static string DisplayName(this SystemAction action) =>
            Metadata.TryGetValue(action, out var meta) ? meta.DisplayName : action.ToString();

        public static string Glyph(this SystemAction action) =>
            Metadata.TryGetValue(action, out var meta) ? meta.Glyph : "⚡";
    }
}
