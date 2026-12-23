using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace HotEdgesCore
{
    [DataContract]
    public sealed class AppSettings : IEquatable<AppSettings>
    {
        [DataMember(Name = "isEnabled")]
        public bool IsEnabled { get; set; } = AppDefaults.IsEnabled;

        [DataMember(Name = "cornerSize")]
        public double CornerSize { get; set; } = AppDefaults.CornerSize;

        [DataMember(Name = "edgeThickness")]
        public double EdgeThickness { get; set; } = AppDefaults.EdgeThickness;

        [DataMember(Name = "edgeLengthRatio")]
        public double EdgeLengthRatio { get; set; } = AppDefaults.EdgeLengthRatio;

        [DataMember(Name = "dwellTimeMs")]
        public int DwellTimeMs { get; set; } = AppDefaults.DwellTimeMs;

        [DataMember(Name = "requireEntryWithModifiers")]
        public bool RequireEntryWithModifiers { get; set; } = AppDefaults.RequireEntryWithModifiers;

        [DataMember(Name = "ignoreSharedMonitorEdges")]
        public bool IgnoreSharedMonitorEdges { get; set; } = AppDefaults.IgnoreSharedMonitorEdges;

        [DataMember(Name = "showToastFeedback")]
        public bool ShowToastFeedback { get; set; } = AppDefaults.ShowToastFeedback;

        [DataMember(Name = "launchAtLogin")]
        public bool LaunchAtLogin { get; set; } = AppDefaults.LaunchAtLogin;

        [DataMember(Name = "rules")]
        public List<ZoneRule> Rules { get; set; } = new List<ZoneRule>();

        public AppSettings() { }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            ApplyDefaults();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (CornerSize <= 0) CornerSize = AppDefaults.CornerSize;
            if (EdgeThickness <= 0) EdgeThickness = AppDefaults.EdgeThickness;
            if (EdgeLengthRatio <= 0) EdgeLengthRatio = AppDefaults.EdgeLengthRatio;
            if (Rules == null) Rules = new List<ZoneRule>();
        }

        private void ApplyDefaults()
        {
            IsEnabled = AppDefaults.IsEnabled;
            CornerSize = AppDefaults.CornerSize;
            EdgeThickness = AppDefaults.EdgeThickness;
            EdgeLengthRatio = AppDefaults.EdgeLengthRatio;
            DwellTimeMs = AppDefaults.DwellTimeMs;
            RequireEntryWithModifiers = AppDefaults.RequireEntryWithModifiers;
            IgnoreSharedMonitorEdges = AppDefaults.IgnoreSharedMonitorEdges;
            ShowToastFeedback = AppDefaults.ShowToastFeedback;
            LaunchAtLogin = AppDefaults.LaunchAtLogin;
            Rules = new List<ZoneRule>();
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
                Math.Abs(CornerSize - other.CornerSize) > GeometryConstants.FloatEpsilon ||
                Math.Abs(EdgeThickness - other.EdgeThickness) > GeometryConstants.FloatEpsilon ||
                Math.Abs(EdgeLengthRatio - other.EdgeLengthRatio) > GeometryConstants.FloatEpsilon ||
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
