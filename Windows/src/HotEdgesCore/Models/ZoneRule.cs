using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace HotEdgesCore
{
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
            int hash = Id?.GetHashCode() ?? 0;
            hash = HashCodeHelper.Combine(hash, (int)Zone);
            hash = HashCodeHelper.Combine(hash, ModifiersRaw);
            hash = HashCodeHelper.CombineObject(hash, Action);
            hash = HashCodeHelper.Combine(hash, IsEnabled.GetHashCode());
            hash = HashCodeHelper.CombineObject(hash, CustomLabel);
            return hash;
        }
    }

    public static class RuleQueries
    {
        public static bool HasDuplicateModifiers(ZoneRule rule, IReadOnlyList<ZoneRule> zoneRules)
        {
            if (rule == null || !rule.IsEnabled || zoneRules == null) return false;
            var sameMod = zoneRules.Where(r => r.IsEnabled && r.Modifiers == rule.Modifiers).ToList();
            if (sameMod.Count <= 1) return false;
            return !string.Equals(sameMod[0].Id, rule.Id, StringComparison.Ordinal);
        }
    }
}
