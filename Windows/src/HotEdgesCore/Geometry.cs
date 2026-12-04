using System;
using System.Collections.Generic;
using System.Linq;

namespace HotEdgesCore
{
    public readonly struct PointD : IEquatable<PointD>
    {
        public double X { get; }
        public double Y { get; }

        public PointD(double x, double y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(PointD other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is PointD other && Equals(other);
        public override int GetHashCode() => unchecked((X.GetHashCode() * 397) ^ Y.GetHashCode());
        public static bool operator ==(PointD a, PointD b) => a.Equals(b);
        public static bool operator !=(PointD a, PointD b) => !a.Equals(b);
    }

    public readonly struct RectD : IEquatable<RectD>
    {
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }

        public double Left => X;
        public double Top => Y;
        public double Right => X + Width;
        public double Bottom => Y + Height;
        public double MidX => X + Width / 2.0;
        public double MidY => Y + Height / 2.0;

        public RectD(double x, double y, double width, double height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public bool Contains(PointD point) =>
            point.X >= Left && point.X < Right &&
            point.Y >= Top && point.Y < Bottom;

        public bool ContainsInclusive(PointD point) =>
            point.X >= Left && point.X <= Right &&
            point.Y >= Top && point.Y <= Bottom;

        public bool Equals(RectD other) =>
            X.Equals(other.X) && Y.Equals(other.Y) &&
            Width.Equals(other.Width) && Height.Equals(other.Height);

        public override bool Equals(object obj) => obj is RectD other && Equals(other);
        public override int GetHashCode() =>
            unchecked((((((X.GetHashCode() * 397) ^ Y.GetHashCode()) * 397) ^ Width.GetHashCode()) * 397) ^ Height.GetHashCode());

        public static bool operator ==(RectD a, RectD b) => a.Equals(b);
        public static bool operator !=(RectD a, RectD b) => !a.Equals(b);
    }

    public sealed class ScreenDescriptor : IEquatable<ScreenDescriptor>
    {
        public string Id { get; }
        public RectD Frame { get; }
        public double DpiScale { get; }

        public ScreenDescriptor(string id, RectD frame, double dpiScale = 1.0)
        {
            Id = id;
            Frame = frame;
            DpiScale = dpiScale > 0 ? dpiScale : 1.0;
        }

        public bool Equals(ScreenDescriptor other)
        {
            if (other is null) return false;
            return string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                   Frame.Equals(other.Frame) &&
                   Math.Abs(DpiScale - other.DpiScale) < 1e-6;
        }

        public override bool Equals(object obj) => Equals(obj as ScreenDescriptor);
        public override int GetHashCode() => unchecked(((Id?.GetHashCode() ?? 0) * 397) ^ Frame.GetHashCode());
    }

    public sealed class ZoneHit : IEquatable<ZoneHit>
    {
        public string ScreenId { get; }
        public ScreenZone Zone { get; }

        public ZoneHit(string screenId, ScreenZone zone)
        {
            ScreenId = screenId;
            Zone = zone;
        }

        public bool Equals(ZoneHit other)
        {
            if (other is null) return false;
            return string.Equals(ScreenId, other.ScreenId, StringComparison.Ordinal) && Zone == other.Zone;
        }

        public override bool Equals(object obj) => Equals(obj as ZoneHit);
        public override int GetHashCode() => unchecked(((ScreenId?.GetHashCode() ?? 0) * 397) ^ (int)Zone);
        public static bool operator ==(ZoneHit a, ZoneHit b) => Equals(a, b);
        public static bool operator !=(ZoneHit a, ZoneHit b) => !Equals(a, b);
    }

    public sealed class ScreenZoneMetrics
    {
        public double EffectiveCorner { get; }
        public double EffectiveEdge { get; }
        public double HalfSpanX { get; }
        public double HalfSpanY { get; }
        public double HorizontalEdgeLength { get; }
        public double VerticalEdgeLength { get; }
        public double HorizontalDeadzone { get; }
        public double VerticalDeadzone { get; }

        public ScreenZoneMetrics(
            double effectiveCorner,
            double effectiveEdge,
            double halfSpanX,
            double halfSpanY,
            double horizontalEdgeLength,
            double verticalEdgeLength,
            double horizontalDeadzone,
            double verticalDeadzone)
        {
            EffectiveCorner = effectiveCorner;
            EffectiveEdge = effectiveEdge;
            HalfSpanX = halfSpanX;
            HalfSpanY = halfSpanY;
            HorizontalEdgeLength = horizontalEdgeLength;
            VerticalEdgeLength = verticalEdgeLength;
            HorizontalDeadzone = horizontalDeadzone;
            VerticalDeadzone = verticalDeadzone;
        }
    }

    public static class ScreenGeometry
    {
        public static ScreenZoneMetrics Metrics(
            RectD frame,
            double cornerSize,
            double edgeThickness,
            double edgeLengthRatio = 0.45,
            double dpiScale = 1.0)
        {
            double scale = dpiScale > 0 ? dpiScale : 1.0;
            double scaledCorner = cornerSize * scale;
            double scaledEdge = edgeThickness * scale;

            double effectiveCorner = Math.Max(4.0, Math.Min(scaledCorner, Math.Min(frame.Width / 3.0, frame.Height / 3.0)));
            double effectiveEdge = Math.Max(1.0, Math.Min(scaledEdge, effectiveCorner));
            double clampedRatio = Math.Max(0.10, Math.Min(edgeLengthRatio, 0.95));

            double availableWidth = Math.Max(0.0, frame.Width - 2.0 * effectiveCorner);
            double halfSpanX = Math.Min(availableWidth / 2.0, (frame.Width * clampedRatio) / 2.0);

            double availableHeight = Math.Max(0.0, frame.Height - 2.0 * effectiveCorner);
            double halfSpanY = Math.Min(availableHeight / 2.0, (frame.Height * clampedRatio) / 2.0);

            return new ScreenZoneMetrics(
                effectiveCorner: effectiveCorner,
                effectiveEdge: effectiveEdge,
                halfSpanX: halfSpanX,
                halfSpanY: halfSpanY,
                horizontalEdgeLength: halfSpanX * 2.0,
                verticalEdgeLength: halfSpanY * 2.0,
                horizontalDeadzone: Math.Max(0.0, availableWidth / 2.0 - halfSpanX),
                verticalDeadzone: Math.Max(0.0, availableHeight / 2.0 - halfSpanY)
            );
        }

        /// <summary>
        /// Returns the exact screen-coordinate rect (+Y down, Windows virtual screen space)
        /// for each of the 8 zones within `frame`.
        /// </summary>
        public static Dictionary<ScreenZone, RectD> ZoneRects(
            RectD frame,
            double cornerSize,
            double edgeThickness,
            double edgeLengthRatio = 0.45,
            double dpiScale = 1.0)
        {
            var m = Metrics(frame, cornerSize, edgeThickness, edgeLengthRatio, dpiScale);
            double c = m.EffectiveCorner;
            double e = m.EffectiveEdge;

            return new Dictionary<ScreenZone, RectD>
            {
                [ScreenZone.TopLeft] = new RectD(frame.Left, frame.Top, c, c),
                [ScreenZone.TopRight] = new RectD(frame.Right - c, frame.Top, c, c),
                [ScreenZone.BottomLeft] = new RectD(frame.Left, frame.Bottom - c, c, c),
                [ScreenZone.BottomRight] = new RectD(frame.Right - c, frame.Bottom - c, c, c),
                [ScreenZone.TopEdge] = new RectD(frame.MidX - m.HalfSpanX, frame.Top, m.HorizontalEdgeLength, e),
                [ScreenZone.BottomEdge] = new RectD(frame.MidX - m.HalfSpanX, frame.Bottom - e, m.HorizontalEdgeLength, e),
                [ScreenZone.LeftEdge] = new RectD(frame.Left, frame.MidY - m.HalfSpanY, e, m.VerticalEdgeLength),
                [ScreenZone.RightEdge] = new RectD(frame.Right - e, frame.MidY - m.HalfSpanY, e, m.VerticalEdgeLength)
            };
        }

        /// <summary>
        /// Determines which screen and zone (4 corners + 4 edges) a point in Windows screen coordinates
        /// (+Y down) falls into.
        /// </summary>
        public static ZoneHit HitTest(
            PointD point,
            IReadOnlyList<ScreenDescriptor> screens,
            double cornerSize,
            double edgeThickness,
            double edgeLengthRatio = 0.45,
            bool ignoreSharedMonitorEdges = true)
        {
            var screen = ScreenContaining(point, screens);
            if (screen == null) return null;

            var frame = screen.Frame;
            var m = Metrics(frame, cornerSize, edgeThickness, edgeLengthRatio, screen.DpiScale);

            bool nearLeft = point.X <= frame.Left + m.EffectiveEdge;
            bool nearRight = point.X >= frame.Right - m.EffectiveEdge;
            bool nearTop = point.Y <= frame.Top + m.EffectiveEdge;
            bool nearBottom = point.Y >= frame.Bottom - m.EffectiveEdge;

            bool inLeftCornerBand = point.X <= frame.Left + m.EffectiveCorner;
            bool inRightCornerBand = point.X >= frame.Right - m.EffectiveCorner;
            bool inTopCornerBand = point.Y <= frame.Top + m.EffectiveCorner;
            bool inBottomCornerBand = point.Y >= frame.Bottom - m.EffectiveCorner;

            bool inHorizontalEdgeSpan =
                point.X >= (frame.MidX - m.HalfSpanX) &&
                point.X <= (frame.MidX + m.HalfSpanX) &&
                !inLeftCornerBand &&
                !inRightCornerBand;

            bool inVerticalEdgeSpan =
                point.Y >= (frame.MidY - m.HalfSpanY) &&
                point.Y <= (frame.MidY + m.HalfSpanY) &&
                !inTopCornerBand &&
                !inBottomCornerBand;

            ScreenZone? detectedZone = null;

            if (inLeftCornerBand && inTopCornerBand)
                detectedZone = ScreenZone.TopLeft;
            else if (inRightCornerBand && inTopCornerBand)
                detectedZone = ScreenZone.TopRight;
            else if (inLeftCornerBand && inBottomCornerBand)
                detectedZone = ScreenZone.BottomLeft;
            else if (inRightCornerBand && inBottomCornerBand)
                detectedZone = ScreenZone.BottomRight;
            else if (nearTop && inHorizontalEdgeSpan)
                detectedZone = ScreenZone.TopEdge;
            else if (nearBottom && inHorizontalEdgeSpan)
                detectedZone = ScreenZone.BottomEdge;
            else if (nearLeft && inVerticalEdgeSpan)
                detectedZone = ScreenZone.LeftEdge;
            else if (nearRight && inVerticalEdgeSpan)
                detectedZone = ScreenZone.RightEdge;

            if (!detectedZone.HasValue) return null;

            var zone = detectedZone.Value;
            if (ignoreSharedMonitorEdges && IsSharedBoundary(point, zone, screen, screens))
            {
                return null;
            }

            return new ZoneHit(screen.Id, zone);
        }

        public static ScreenDescriptor ScreenContaining(PointD point, IReadOnlyList<ScreenDescriptor> screens)
        {
            if (screens == null || screens.Count == 0) return null;

            foreach (var s in screens)
            {
                if (s.Frame.Contains(point))
                    return s;
            }

            foreach (var s in screens)
            {
                if (point.X >= s.Frame.Left - 0.5 && point.X <= s.Frame.Right + 0.5 &&
                    point.Y >= s.Frame.Top - 0.5 && point.Y <= s.Frame.Bottom + 0.5)
                {
                    return s;
                }
            }

            return null;
        }

        /// <summary>
        /// Checks whether moving 3px outward across the triggered edge/corner at `point`
        /// lands inside another connected display (+Y down coordinate space).
        /// </summary>
        public static bool IsSharedBoundary(
            PointD point,
            ScreenZone zone,
            ScreenDescriptor currentScreen,
            IReadOnlyList<ScreenDescriptor> allScreens)
        {
            if (allScreens == null || allScreens.Count <= 1) return false;

            var frame = currentScreen.Frame;
            double probeOffset = Math.Max(3.0, 3.0 * currentScreen.DpiScale);
            double clampedX = Math.Min(Math.Max(point.X, frame.Left + 1), frame.Right - 1);
            double clampedY = Math.Min(Math.Max(point.Y, frame.Top + 1), frame.Bottom - 1);

            PointD[] probes;
            switch (zone)
            {
                case ScreenZone.LeftEdge:
                    probes = new[] { new PointD(frame.Left - probeOffset, clampedY) };
                    break;
                case ScreenZone.RightEdge:
                    probes = new[] { new PointD(frame.Right + probeOffset, clampedY) };
                    break;
                case ScreenZone.TopEdge:
                    probes = new[] { new PointD(clampedX, frame.Top - probeOffset) };
                    break;
                case ScreenZone.BottomEdge:
                    probes = new[] { new PointD(clampedX, frame.Bottom + probeOffset) };
                    break;
                case ScreenZone.TopLeft:
                    probes = new[]
                    {
                        new PointD(frame.Left - probeOffset, clampedY),
                        new PointD(clampedX, frame.Top - probeOffset)
                    };
                    break;
                case ScreenZone.TopRight:
                    probes = new[]
                    {
                        new PointD(frame.Right + probeOffset, clampedY),
                        new PointD(clampedX, frame.Top - probeOffset)
                    };
                    break;
                case ScreenZone.BottomLeft:
                    probes = new[]
                    {
                        new PointD(frame.Left - probeOffset, clampedY),
                        new PointD(clampedX, frame.Bottom + probeOffset)
                    };
                    break;
                case ScreenZone.BottomRight:
                    probes = new[]
                    {
                        new PointD(frame.Right + probeOffset, clampedY),
                        new PointD(clampedX, frame.Bottom + probeOffset)
                    };
                    break;
                default:
                    probes = Array.Empty<PointD>();
                    break;
            }

            foreach (var other in allScreens)
            {
                if (string.Equals(other.Id, currentScreen.Id, StringComparison.Ordinal))
                    continue;

                foreach (var probe in probes)
                {
                    if (other.Frame.Contains(probe))
                        return true;
                }
            }

            return false;
        }

        public static ZoneRule MatchingRule(
            ScreenZone zone,
            ModifierSet modifiers,
            IReadOnlyList<ZoneRule> rules)
        {
            if (rules == null) return null;
            return rules.FirstOrDefault(r => r.IsEnabled && r.Zone == zone && r.Modifiers == modifiers);
        }
    }
}
