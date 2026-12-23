using System;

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
        public override int GetHashCode() => HashCodeHelper.Combine(X.GetHashCode(), Y.GetHashCode());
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

        public override int GetHashCode()
        {
            int hash = X.GetHashCode();
            hash = HashCodeHelper.Combine(hash, Y.GetHashCode());
            hash = HashCodeHelper.Combine(hash, Width.GetHashCode());
            hash = HashCodeHelper.Combine(hash, Height.GetHashCode());
            return hash;
        }

        public static bool operator ==(RectD a, RectD b) => a.Equals(b);
        public static bool operator !=(RectD a, RectD b) => !a.Equals(b);
    }

    public sealed class ScreenDescriptor : IEquatable<ScreenDescriptor>
    {
        public string Id { get; }
        public RectD Frame { get; }
        public double DpiScale { get; }

        public double LogicalWidth => Frame.Width / DpiScale;
        public double LogicalHeight => Frame.Height / DpiScale;

        public ScreenDescriptor(string id, RectD frame, double dpiScale = GeometryConstants.DefaultDpiScale)
        {
            Id = id;
            Frame = frame;
            DpiScale = dpiScale > 0 ? dpiScale : GeometryConstants.DefaultDpiScale;
        }

        public bool Equals(ScreenDescriptor other)
        {
            if (other is null) return false;
            return string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                   Frame.Equals(other.Frame) &&
                   Math.Abs(DpiScale - other.DpiScale) < GeometryConstants.FloatEpsilon;
        }

        public override bool Equals(object obj) => Equals(obj as ScreenDescriptor);
        public override int GetHashCode() => HashCodeHelper.Combine(Id?.GetHashCode() ?? 0, Frame.GetHashCode());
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
        public override int GetHashCode() => HashCodeHelper.Combine(ScreenId?.GetHashCode() ?? 0, (int)Zone);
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
}
