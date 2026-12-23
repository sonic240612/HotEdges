using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace HotEdgesCore
{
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

        public static KeyShortcut CreateDefault() => new KeyShortcut(
            AppDefaults.DefaultShortcutVirtualKey,
            AppDefaults.DefaultShortcutModifiers,
            AppDefaults.DefaultShortcutKeyDisplay);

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
            int hash = VirtualKey;
            hash = HashCodeHelper.Combine(hash, ModifiersRaw);
            hash = HashCodeHelper.CombineObject(hash, KeyDisplay);
            return hash;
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

    public sealed class ZoneActionKindMetadata
    {
        public string DisplayName { get; }
        public string Glyph { get; }

        public ZoneActionKindMetadata(string displayName, string glyph)
        {
            DisplayName = displayName;
            Glyph = glyph;
        }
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

        private static readonly IReadOnlyDictionary<ZoneActionKind, ZoneActionKindMetadata> Metadata =
            new Dictionary<ZoneActionKind, ZoneActionKindMetadata>
            {
                [ZoneActionKind.System] = new ZoneActionKindMetadata("Windows 기본 동작", "⊞"),
                [ZoneActionKind.KeyShortcut] = new ZoneActionKindMetadata("단축키 실행", "⌨"),
                [ZoneActionKind.ShellScript] = new ZoneActionKindMetadata("PowerShell / 명령어", ">_"),
                [ZoneActionKind.OpenApp] = new ZoneActionKindMetadata("앱 실행", "▣"),
                [ZoneActionKind.OpenURL] = new ZoneActionKindMetadata("URL / 파일 / 폴더 열기", "🔗")
            };

        public static string DisplayName(this ZoneActionKind kind) =>
            Metadata.TryGetValue(kind, out var meta) ? meta.DisplayName : kind.ToString();

        public static string Glyph(this ZoneActionKind kind) =>
            Metadata.TryGetValue(kind, out var meta) ? meta.Glyph : "⚡";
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
            Shortcut = shortcut?.Clone() ?? KeyShortcut.CreateDefault()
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

        public static ZoneAction CreateDefault(ZoneActionKind kind) => kind switch
        {
            ZoneActionKind.System => System(SystemAction.TaskView),
            ZoneActionKind.KeyShortcut => KeyShortcutAction(KeyShortcut.CreateDefault()),
            ZoneActionKind.ShellScript => ShellScript(AppDefaults.DefaultShellScript, runInBackground: true),
            ZoneActionKind.OpenApp => OpenApp(AppDefaults.DefaultAppPath, AppDefaults.DefaultAppName),
            ZoneActionKind.OpenURL => OpenURL(AppDefaults.DefaultUrlTemplate),
            _ => System(SystemAction.TaskView)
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
                        return string.IsNullOrWhiteSpace(AppName)
                            ? (string.IsNullOrWhiteSpace(AppPath) ? "앱 선택 안 됨" : $"앱 열기: {AppPath}")
                            : $"앱 열기: {AppName}";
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
            int hash = (int)Kind;
            hash = HashCodeHelper.Combine(hash, (int)SystemActionValue);
            hash = HashCodeHelper.CombineObject(hash, Shortcut);
            hash = HashCodeHelper.CombineObject(hash, Script);
            hash = HashCodeHelper.Combine(hash, RunInBackground.GetHashCode());
            hash = HashCodeHelper.CombineObject(hash, AppPath);
            hash = HashCodeHelper.CombineObject(hash, AppName);
            hash = HashCodeHelper.CombineObject(hash, UrlString);
            return hash;
        }
    }
}
