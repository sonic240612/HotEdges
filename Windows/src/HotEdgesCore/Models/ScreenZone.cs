using System.Collections.Generic;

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

    public sealed class ScreenZoneMetadata
    {
        public string DisplayName { get; }
        public string ShortTitle { get; }
        public string ArrowGlyph { get; }
        public bool IsCorner { get; }

        public ScreenZoneMetadata(string displayName, string shortTitle, string arrowGlyph, bool isCorner)
        {
            DisplayName = displayName;
            ShortTitle = shortTitle;
            ArrowGlyph = arrowGlyph;
            IsCorner = isCorner;
        }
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

        private static readonly IReadOnlyDictionary<ScreenZone, ScreenZoneMetadata> Metadata =
            new Dictionary<ScreenZone, ScreenZoneMetadata>
            {
                [ScreenZone.TopLeft] = new ScreenZoneMetadata("왼쪽 상단 꼭짓점", "좌상단", "↖", isCorner: true),
                [ScreenZone.TopEdge] = new ScreenZoneMetadata("상단 모서리", "상단", "↑", isCorner: false),
                [ScreenZone.TopRight] = new ScreenZoneMetadata("오른쪽 상단 꼭짓점", "우상단", "↗", isCorner: true),
                [ScreenZone.LeftEdge] = new ScreenZoneMetadata("왼쪽 모서리", "좌측", "←", isCorner: false),
                [ScreenZone.RightEdge] = new ScreenZoneMetadata("오른쪽 모서리", "우측", "→", isCorner: false),
                [ScreenZone.BottomLeft] = new ScreenZoneMetadata("왼쪽 하단 꼭짓점", "좌하단", "↙", isCorner: true),
                [ScreenZone.BottomEdge] = new ScreenZoneMetadata("하단 모서리", "하단", "↓", isCorner: false),
                [ScreenZone.BottomRight] = new ScreenZoneMetadata("오른쪽 하단 꼭짓점", "우하단", "↘", isCorner: true)
            };

        public static bool IsCorner(this ScreenZone zone) =>
            Metadata.TryGetValue(zone, out var meta) && meta.IsCorner;

        public static bool IsEdge(this ScreenZone zone) => !zone.IsCorner();

        public static string DisplayName(this ScreenZone zone) =>
            Metadata.TryGetValue(zone, out var meta) ? meta.DisplayName : zone.ToString();

        public static string ShortTitle(this ScreenZone zone) =>
            Metadata.TryGetValue(zone, out var meta) ? meta.ShortTitle : zone.ToString();

        public static string ArrowGlyph(this ScreenZone zone) =>
            Metadata.TryGetValue(zone, out var meta) ? meta.ArrowGlyph : "•";
    }
}
