using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace HotEdgesCore
{
    public enum ScreenZone
    {
        TopLeft,
        TopEdge,
        TopRight,
        LeftEdge,
        RightEdge,
        BottomLeft,
        BottomEdge,
        BottomRight
    }

    public static class ScreenZoneExtensions
    {
        public static readonly ScreenZone[] All =
        {
            ScreenZone.TopLeft,
            ScreenZone.TopEdge,
            ScreenZone.TopRight,
            ScreenZone.LeftEdge,
            ScreenZone.RightEdge,
            ScreenZone.BottomLeft,
            ScreenZone.BottomEdge,
            ScreenZone.BottomRight
        };

        public static bool IsCorner(this ScreenZone zone) =>
            zone == ScreenZone.TopLeft ||
            zone == ScreenZone.TopRight ||
            zone == ScreenZone.BottomLeft ||
            zone == ScreenZone.BottomRight;

        public static bool IsEdge(this ScreenZone zone) => !zone.IsCorner();

        public static string DisplayName(this ScreenZone zone) => zone switch
        {
            ScreenZone.TopLeft => "왼쪽 상단 꼭짓점",
            ScreenZone.TopEdge => "상단 모서리",
            ScreenZone.TopRight => "오른쪽 상단 꼭짓점",
            ScreenZone.LeftEdge => "왼쪽 모서리",
            ScreenZone.RightEdge => "오른쪽 모서리",
            ScreenZone.BottomLeft => "왼쪽 하단 꼭짓점",
            ScreenZone.BottomEdge => "하단 모서리",
            ScreenZone.BottomRight => "오른쪽 하단 꼭짓점",
            _ => zone.ToString()
        };

        public static string ShortTitle(this ScreenZone zone) => zone switch
        {
            ScreenZone.TopLeft => "좌상단",
            ScreenZone.TopEdge => "상단",
            ScreenZone.TopRight => "우상단",
            ScreenZone.LeftEdge => "좌측",
            ScreenZone.RightEdge => "우측",
            ScreenZone.BottomLeft => "좌하단",
            ScreenZone.BottomEdge => "하단",
            ScreenZone.BottomRight => "우하단",
            _ => zone.ToString()
        };

        public static string ArrowGlyph(this ScreenZone zone) => zone switch
        {
            ScreenZone.TopLeft => "↖",
            ScreenZone.TopEdge => "↑",
            ScreenZone.TopRight => "↗",
            ScreenZone.LeftEdge => "←",
            ScreenZone.RightEdge => "→",
            ScreenZone.BottomLeft => "↙",
            ScreenZone.BottomEdge => "↓",
            ScreenZone.BottomRight => "↘",
            _ => "•"
        };
    }

    [Flags]
    public enum ModifierSet
    {
        None = 0,
        Win = 1 << 0,
        Ctrl = 1 << 1,
        Alt = 1 << 2,
        Shift = 1 << 3
    }

    public static class ModifierSetExtensions
    {
        public static readonly ModifierSet[] AllModifiers =
        {
            ModifierSet.Ctrl,
            ModifierSet.Alt,
            ModifierSet.Shift,
            ModifierSet.Win
        };

        public static string Symbols(this ModifierSet mods)
        {
            if (mods == ModifierSet.None) return string.Empty;
            var parts = new List<string>(4);
            if (mods.HasFlag(ModifierSet.Ctrl)) parts.Add("Ctrl");
            if (mods.HasFlag(ModifierSet.Alt)) parts.Add("Alt");
            if (mods.HasFlag(ModifierSet.Shift)) parts.Add("Shift");
            if (mods.HasFlag(ModifierSet.Win)) parts.Add("Win");
            return string.Join("+", parts);
        }

        public static string CompactSymbols(this ModifierSet mods)
        {
            if (mods == ModifierSet.None) return string.Empty;
            var parts = new List<string>(4);
            if (mods.HasFlag(ModifierSet.Ctrl)) parts.Add("Ctrl");
            if (mods.HasFlag(ModifierSet.Alt)) parts.Add("Alt");
            if (mods.HasFlag(ModifierSet.Shift)) parts.Add("Shift");
            if (mods.HasFlag(ModifierSet.Win)) parts.Add("⊞");
            return string.Join("+", parts);
        }

        public static string DisplayString(this ModifierSet mods) =>
            mods == ModifierSet.None ? "키 조합 없음" : mods.Symbols();

        public static string ShortLabel(this ModifierSet mod) => mod switch
        {
            ModifierSet.Ctrl => "Ctrl",
            ModifierSet.Alt => "Alt",
            ModifierSet.Shift => "Shift",
            ModifierSet.Win => "⊞ Win",
            _ => mod.DisplayString()
        };
    }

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

    public static class SystemActionExtensions
    {
        public static readonly SystemAction[] All = (SystemAction[])Enum.GetValues(typeof(SystemAction));

        public static string DisplayName(this SystemAction action) => action switch
        {
            SystemAction.TaskView => "작업 보기 (Task View)",
            SystemAction.WindowSwitcher => "창 전환기 (Ctrl+Alt+Tab)",
            SystemAction.ShowDesktop => "바탕 화면 보기",
            SystemAction.MoveLeftDesktop => "왼쪽 가상 데스크톱으로 이동",
            SystemAction.MoveRightDesktop => "오른쪽 가상 데스크톱으로 이동",
            SystemAction.StartMenu => "시작 메뉴",
            SystemAction.QuickSettings => "빠른 설정 (Win+A)",
            SystemAction.NotificationCenter => "알림 센터 (Win+N)",
            SystemAction.LockScreen => "화면 잠금",
            SystemAction.DisplaySleep => "디스플레이 끄기",
            SystemAction.ScreenSaver => "화면 보호기 시작",
            SystemAction.QuickNote => "스티커 메모 / 빠른 메모",
            SystemAction.ToggleDarkMode => "다크 모드 전환",
            SystemAction.ScreenshotInteractive => "스크린샷 (영역 캡처)",
            SystemAction.ScreenshotApp => "캡처 도구 열기",
            SystemAction.MediaPlayPause => "미디어 재생 / 일시정지",
            SystemAction.MediaNext => "다음 트랙",
            SystemAction.MediaPrevious => "이전 트랙",
            SystemAction.VolumeMute => "음소거 전환",
            SystemAction.VolumeUp => "음량 높이기",
            SystemAction.VolumeDown => "음량 낮추기",
            _ => action.ToString()
        };

        public static string Glyph(this SystemAction action) => action switch
        {
            SystemAction.TaskView => "⊞",
            SystemAction.WindowSwitcher => "⧉",
            SystemAction.ShowDesktop => "▭",
            SystemAction.MoveLeftDesktop => "◧",
            SystemAction.MoveRightDesktop => "◨",
            SystemAction.StartMenu => "❖",
            SystemAction.QuickSettings => "⚙",
            SystemAction.NotificationCenter => "🔔",
            SystemAction.LockScreen => "🔒",
            SystemAction.DisplaySleep => "🌙",
            SystemAction.ScreenSaver => "✨",
            SystemAction.QuickNote => "📝",
            SystemAction.ToggleDarkMode => "◐",
            SystemAction.ScreenshotInteractive => "✂",
            SystemAction.ScreenshotApp => "📷",
            SystemAction.MediaPlayPause => "⏯",
            SystemAction.MediaNext => "⏭",
            SystemAction.MediaPrevious => "⏮",
            SystemAction.VolumeMute => "🔇",
            SystemAction.VolumeUp => "🔊",
            SystemAction.VolumeDown => "🔉",
            _ => "⚡"
        };
    }

    [DataContract]
    public sealed class KeyShortcut : IEquatable<KeyShortcut>
    {
        [DataMember(Name = "virtualKey")]
        public int VirtualKey { get; set; }

        [DataMember(Name = "modifiers")]
        public int ModifiersRaw { get; set; }

        [DataMember(Name = "keyDisplay")]
        public string KeyDisplay { get; set; } = string.Empty;

        public ModifierSet Modifiers
        {
            get => (ModifierSet)ModifiersRaw;
            set => ModifiersRaw = (int)value;
        }

        public KeyShortcut() { }

        public KeyShortcut(int virtualKey, ModifierSet modifiers, string keyDisplay)
        {
            VirtualKey = virtualKey;
            ModifiersRaw = (int)modifiers;
            KeyDisplay = keyDisplay ?? string.Empty;
        }

        public string DisplayString
        {
            get
            {
                var prefix = Modifiers.Symbols();
                return string.IsNullOrEmpty(prefix) ? KeyDisplay : $"{prefix}+{KeyDisplay}";
            }
        }

        public KeyShortcut Clone() => new KeyShortcut(VirtualKey, Modifiers, KeyDisplay);

        public bool Equals(KeyShortcut other)
        {
            if (other is null) return false;
            return VirtualKey == other.VirtualKey &&
                   ModifiersRaw == other.ModifiersRaw &&
                   string.Equals(KeyDisplay, other.KeyDisplay, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => Equals(obj as KeyShortcut);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = VirtualKey;
                hash = (hash * 397) ^ ModifiersRaw;
                hash = (hash * 397) ^ (KeyDisplay?.GetHashCode() ?? 0);
                return hash;
            }
        }
    }

    public enum ZoneActionKind
    {
        System,
        KeyShortcut,
        ShellScript,
        OpenApp,
        OpenURL
    }

    public static class ZoneActionKindExtensions
    {
        public static readonly ZoneActionKind[] All =
        {
            ZoneActionKind.System,
            ZoneActionKind.KeyShortcut,
            ZoneActionKind.ShellScript,
            ZoneActionKind.OpenApp,
            ZoneActionKind.OpenURL
        };

        public static string DisplayName(this ZoneActionKind kind) => kind switch
        {
            ZoneActionKind.System => "Windows 기본 동작",
            ZoneActionKind.KeyShortcut => "단축키 실행",
            ZoneActionKind.ShellScript => "PowerShell / 명령어",
            ZoneActionKind.OpenApp => "앱 실행",
            ZoneActionKind.OpenURL => "URL / 파일 / 폴더 열기",
            _ => kind.ToString()
        };

        public static string Glyph(this ZoneActionKind kind) => kind switch
        {
            ZoneActionKind.System => "⊞",
            ZoneActionKind.KeyShortcut => "⌨",
            ZoneActionKind.ShellScript => ">_",
            ZoneActionKind.OpenApp => "▣",
            ZoneActionKind.OpenURL => "🔗",
            _ => "⚡"
        };
    }

    [DataContract]
    public sealed class ZoneAction : IEquatable<ZoneAction>
    {
        [DataMember(Name = "kind")]
        public string KindRaw { get; set; } = ZoneActionKind.System.ToString();

        [DataMember(Name = "systemAction", EmitDefaultValue = false)]
        public string SystemActionRaw { get; set; }

        [DataMember(Name = "shortcut", EmitDefaultValue = false)]
        public KeyShortcut Shortcut { get; set; }

        [DataMember(Name = "script", EmitDefaultValue = false)]
        public string Script { get; set; }

        [DataMember(Name = "runInBackground", EmitDefaultValue = false)]
        public bool RunInBackground { get; set; } = true;

        [DataMember(Name = "appPath", EmitDefaultValue = false)]
        public string AppPath { get; set; }

        [DataMember(Name = "appName", EmitDefaultValue = false)]
        public string AppName { get; set; }

        [DataMember(Name = "urlString", EmitDefaultValue = false)]
        public string UrlString { get; set; }

        public ZoneActionKind Kind
        {
            get => Enum.TryParse<ZoneActionKind>(KindRaw, true, out var k) ? k : ZoneActionKind.System;
            set => KindRaw = value.ToString();
        }

        public SystemAction SystemActionValue
        {
            get => Enum.TryParse<SystemAction>(SystemActionRaw, true, out var s) ? s : SystemAction.TaskView;
            set => SystemActionRaw = value.ToString();
        }

        public static ZoneAction System(SystemAction action) => new ZoneAction
        {
            Kind = ZoneActionKind.System,
            SystemActionValue = action
        };

        public static ZoneAction KeyShortcutAction(KeyShortcut shortcut) => new ZoneAction
        {
            Kind = ZoneActionKind.KeyShortcut,
            Shortcut = shortcut?.Clone() ?? new KeyShortcut(0x20, ModifierSet.Ctrl, "Space")
        };

        public static ZoneAction ShellScript(string script, bool runInBackground = true) => new ZoneAction
        {
            Kind = ZoneActionKind.ShellScript,
            Script = script ?? string.Empty,
            RunInBackground = runInBackground
        };

        public static ZoneAction OpenApp(string path, string name) => new ZoneAction
        {
            Kind = ZoneActionKind.OpenApp,
            AppPath = path ?? string.Empty,
            AppName = name ?? string.Empty
        };

        public static ZoneAction OpenURL(string urlString) => new ZoneAction
        {
            Kind = ZoneActionKind.OpenURL,
            UrlString = urlString ?? string.Empty
        };

        public string Summary
        {
            get
            {
                switch (Kind)
                {
                    case ZoneActionKind.System:
                        return SystemActionValue.DisplayName();
                    case ZoneActionKind.KeyShortcut:
                        return $"단축키: {Shortcut?.DisplayString ?? ""}";
                    case ZoneActionKind.ShellScript:
                        var firstLine = FirstLine(Script);
                        return string.IsNullOrEmpty(firstLine) ? "PowerShell 스크립트 (비어 있음)" : $"스크립트: {firstLine}";
                    case ZoneActionKind.OpenApp:
                        return string.IsNullOrWhiteSpace(AppName) ? (string.IsNullOrWhiteSpace(AppPath) ? "앱 선택 안 됨" : $"앱 열기: {AppPath}") : $"앱 열기: {AppName}";
                    case ZoneActionKind.OpenURL:
                        return string.IsNullOrWhiteSpace(UrlString) ? "URL/경로 없음" : $"열기: {UrlString}";
                    default:
                        return "동작";
                }
            }
        }

        public string Glyph => Kind == ZoneActionKind.System ? SystemActionValue.Glyph() : Kind.Glyph();

        public ZoneAction Clone() => new ZoneAction
        {
            KindRaw = KindRaw,
            SystemActionRaw = SystemActionRaw,
            Shortcut = Shortcut?.Clone(),
            Script = Script,
            RunInBackground = RunInBackground,
            AppPath = AppPath,
            AppName = AppName,
            UrlString = UrlString
        };

        private static string FirstLine(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var idx = text.IndexOfAny(new[] { '\r', '\n' });
            return (idx >= 0 ? text.Substring(0, idx) : text).Trim();
        }

        public bool Equals(ZoneAction other)
        {
            if (other is null) return false;
            return Kind == other.Kind &&
                   SystemActionValue == other.SystemActionValue &&
                   Equals(Shortcut, other.Shortcut) &&
                   string.Equals(Script ?? string.Empty, other.Script ?? string.Empty, StringComparison.Ordinal) &&
                   RunInBackground == other.RunInBackground &&
                   string.Equals(AppPath ?? string.Empty, other.AppPath ?? string.Empty, StringComparison.Ordinal) &&
                   string.Equals(AppName ?? string.Empty, other.AppName ?? string.Empty, StringComparison.Ordinal) &&
                   string.Equals(UrlString ?? string.Empty, other.UrlString ?? string.Empty, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => Equals(obj as ZoneAction);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Kind;
                hash = (hash * 397) ^ (int)SystemActionValue;
                hash = (hash * 397) ^ (Shortcut?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ (Script?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ RunInBackground.GetHashCode();
                hash = (hash * 397) ^ (AppPath?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ (AppName?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ (UrlString?.GetHashCode() ?? 0);
                return hash;
            }
        }
    }

    [DataContract]
    public sealed class ZoneRule : IEquatable<ZoneRule>
    {
        [DataMember(Name = "id")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [DataMember(Name = "zone")]
        public string ZoneRaw { get; set; } = ScreenZone.TopEdge.ToString();

        [DataMember(Name = "modifiers")]
        public int ModifiersRaw { get; set; }

        [DataMember(Name = "action")]
        public ZoneAction Action { get; set; } = ZoneAction.System(SystemAction.TaskView);

        [DataMember(Name = "isEnabled")]
        public bool IsEnabled { get; set; } = true;

        [DataMember(Name = "customLabel", EmitDefaultValue = false)]
        public string CustomLabel { get; set; }

        public ScreenZone Zone
        {
            get => Enum.TryParse<ScreenZone>(ZoneRaw, true, out var z) ? z : ScreenZone.TopEdge;
            set => ZoneRaw = value.ToString();
        }

        public ModifierSet Modifiers
        {
            get => (ModifierSet)ModifiersRaw;
            set => ModifiersRaw = (int)value;
        }

        public ZoneRule() { }

        public ZoneRule(
            ScreenZone zone,
            ModifierSet modifiers,
            ZoneAction action,
            bool isEnabled = true,
            string customLabel = null,
            string id = null)
        {
            Id = string.IsNullOrEmpty(id) ? Guid.NewGuid().ToString() : id;
            Zone = zone;
            Modifiers = modifiers;
            Action = action ?? ZoneAction.System(SystemAction.TaskView);
            IsEnabled = isEnabled;
            CustomLabel = customLabel;
        }

        public string DisplayLabel =>
            !string.IsNullOrWhiteSpace(CustomLabel) ? CustomLabel : (Action?.Summary ?? string.Empty);

        public ZoneRule Clone() => new ZoneRule(
            Zone,
            Modifiers,
            Action?.Clone(),
            IsEnabled,
            CustomLabel,
            Id
        );

        public bool Equals(ZoneRule other)
        {
            if (other is null) return false;
            return string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                   Zone == other.Zone &&
                   ModifiersRaw == other.ModifiersRaw &&
                   Equals(Action, other.Action) &&
                   IsEnabled == other.IsEnabled &&
                   string.Equals(CustomLabel ?? string.Empty, other.CustomLabel ?? string.Empty, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => Equals(obj as ZoneRule);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Id?.GetHashCode() ?? 0;
                hash = (hash * 397) ^ (int)Zone;
                hash = (hash * 397) ^ ModifiersRaw;
                hash = (hash * 397) ^ (Action?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ IsEnabled.GetHashCode();
                hash = (hash * 397) ^ (CustomLabel?.GetHashCode() ?? 0);
                return hash;
            }
        }
    }

    [DataContract]
    public sealed class AppSettings : IEquatable<AppSettings>
    {
        [DataMember(Name = "isEnabled")]
        public bool IsEnabled { get; set; } = true;

        [DataMember(Name = "cornerSize")]
        public double CornerSize { get; set; } = 60.0;

        [DataMember(Name = "edgeThickness")]
        public double EdgeThickness { get; set; } = 3.0;

        [DataMember(Name = "edgeLengthRatio")]
        public double EdgeLengthRatio { get; set; } = 0.45;

        [DataMember(Name = "dwellTimeMs")]
        public int DwellTimeMs { get; set; } = 0;

        [DataMember(Name = "requireEntryWithModifiers")]
        public bool RequireEntryWithModifiers { get; set; } = true;

        [DataMember(Name = "ignoreSharedMonitorEdges")]
        public bool IgnoreSharedMonitorEdges { get; set; } = true;

        [DataMember(Name = "showToastFeedback")]
        public bool ShowToastFeedback { get; set; } = false;

        [DataMember(Name = "launchAtLogin")]
        public bool LaunchAtLogin { get; set; } = false;

        [DataMember(Name = "rules")]
        public List<ZoneRule> Rules { get; set; } = new List<ZoneRule>();

        public AppSettings() { }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            IsEnabled = true;
            CornerSize = 60.0;
            EdgeThickness = 3.0;
            EdgeLengthRatio = 0.45;
            DwellTimeMs = 0;
            RequireEntryWithModifiers = true;
            IgnoreSharedMonitorEdges = true;
            ShowToastFeedback = false;
            LaunchAtLogin = false;
            Rules = new List<ZoneRule>();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (CornerSize <= 0) CornerSize = 60.0;
            if (EdgeThickness <= 0) EdgeThickness = 3.0;
            if (EdgeLengthRatio <= 0) EdgeLengthRatio = 0.45;
            if (Rules == null) Rules = new List<ZoneRule>();
        }

        public AppSettings Clone()
        {
            var copy = new AppSettings
            {
                IsEnabled = IsEnabled,
                CornerSize = CornerSize,
                EdgeThickness = EdgeThickness,
                EdgeLengthRatio = EdgeLengthRatio,
                DwellTimeMs = DwellTimeMs,
                RequireEntryWithModifiers = RequireEntryWithModifiers,
                IgnoreSharedMonitorEdges = IgnoreSharedMonitorEdges,
                ShowToastFeedback = ShowToastFeedback,
                LaunchAtLogin = LaunchAtLogin,
                Rules = new List<ZoneRule>(Rules.Count)
            };
            foreach (var r in Rules)
            {
                copy.Rules.Add(r.Clone());
            }
            return copy;
        }

        public bool Equals(AppSettings other)
        {
            if (other is null) return false;
            if (IsEnabled != other.IsEnabled ||
                Math.Abs(CornerSize - other.CornerSize) > 1e-6 ||
                Math.Abs(EdgeThickness - other.EdgeThickness) > 1e-6 ||
                Math.Abs(EdgeLengthRatio - other.EdgeLengthRatio) > 1e-6 ||
                DwellTimeMs != other.DwellTimeMs ||
                RequireEntryWithModifiers != other.RequireEntryWithModifiers ||
                IgnoreSharedMonitorEdges != other.IgnoreSharedMonitorEdges ||
                ShowToastFeedback != other.ShowToastFeedback ||
                LaunchAtLogin != other.LaunchAtLogin)
            {
                return false;
            }
            if (Rules.Count != other.Rules.Count) return false;
            for (int i = 0; i < Rules.Count; i++)
            {
                if (!Equals(Rules[i], other.Rules[i])) return false;
            }
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as AppSettings);

        public override int GetHashCode() => Rules?.Count ?? 0;
    }
}
