using System;
using System.Collections.Generic;
using System.Linq;

namespace HotEdgesCore
{
    public static class ScreenGeometry
    {
        public static (double Width, double Height) GetPrimaryLogicalSize(IScreenProvider screenProvider)
        {
            var screens = screenProvider?.GetScreens();
            var primary = screens != null && screens.Count > 0 ? screens[0] : null;
            return primary != null
                ? (primary.LogicalWidth, primary.LogicalHeight)
                : (GeometryConstants.FallbackScreenWidth, GeometryConstants.FallbackScreenHeight);
        }

        public static ScreenZoneMetrics Metrics(
            RectD frame,
            double cornerSize,
            double edgeThickness,
            double edgeLengthRatio = AppDefaults.EdgeLengthRatio,
            double dpiScale = GeometryConstants.DefaultDpiScale)
        {
            double scale = dpiScale > 0 ? dpiScale : GeometryConstants.DefaultDpiScale;
            double scaledCorner = cornerSize * scale;
            double scaledEdge = edgeThickness * scale;

            double maxCorner = Math.Min(
                frame.Width / GeometryConstants.MaxCornerScreenDivisor,
                frame.Height / GeometryConstants.MaxCornerScreenDivisor);

            double effectiveCorner = Math.Max(GeometryConstants.MinCornerSize, Math.Min(scaledCorner, maxCorner));
            double effectiveEdge = Math.Max(GeometryConstants.MinEdgeThickness, Math.Min(scaledEdge, effectiveCorner));
            double clampedRatio = Math.Max(
                GeometryConstants.MinEdgeLengthRatio,
                Math.Min(edgeLengthRatio, GeometryConstants.MaxEdgeLengthRatio));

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
            double edgeLengthRatio = AppDefaults.EdgeLengthRatio,
            double dpiScale = GeometryConstants.DefaultDpiScale)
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
            double edgeLengthRatio = AppDefaults.EdgeLengthRatio,
            bool ignoreSharedMonitorEdges = AppDefaults.IgnoreSharedMonitorEdges)
        {
            var screen = ScreenContaining(point, screens);
            if (screen == null) return null;

            var frame = screen.Frame;
            var m = Metrics(frame, cornerSize, edgeThickness, edgeLengthRatio, screen.DpiScale);

            var detectedZone = DetectZone(point, frame, m);
            if (!detectedZone.HasValue) return null;

            var zone = detectedZone.Value;
            if (ignoreSharedMonitorEdges && IsSharedBoundary(point, zone, screen, screens))
            {
                return null;
            }

            return new ZoneHit(screen.Id, zone);
        }

        private static ScreenZone? DetectZone(PointD point, RectD frame, ScreenZoneMetrics m)
        {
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

            if (inLeftCornerBand && inTopCornerBand) return ScreenZone.TopLeft;
            if (inRightCornerBand && inTopCornerBand) return ScreenZone.TopRight;
            if (inLeftCornerBand && inBottomCornerBand) return ScreenZone.BottomLeft;
            if (inRightCornerBand && inBottomCornerBand) return ScreenZone.BottomRight;
            if (nearTop && inHorizontalEdgeSpan) return ScreenZone.TopEdge;
            if (nearBottom && inHorizontalEdgeSpan) return ScreenZone.BottomEdge;
            if (nearLeft && inVerticalEdgeSpan) return ScreenZone.LeftEdge;
            if (nearRight && inVerticalEdgeSpan) return ScreenZone.RightEdge;
            return null;
        }

        public static ScreenDescriptor ScreenContaining(PointD point, IReadOnlyList<ScreenDescriptor> screens)
        {
            if (screens == null || screens.Count == 0) return null;

            foreach (var s in screens)
            {
                if (s.Frame.Contains(point))
                    return s;
            }

            double tol = GeometryConstants.ScreenBoundaryTolerance;
            foreach (var s in screens)
            {
                if (point.X >= s.Frame.Left - tol && point.X <= s.Frame.Right + tol &&
                    point.Y >= s.Frame.Top - tol && point.Y <= s.Frame.Bottom + tol)
                {
                    return s;
                }
            }

            return null;
        }

        /// <summary>
        /// Checks whether moving outward across the triggered edge/corner at `point`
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
            double offset = GeometryConstants.SharedBoundaryProbeOffset;
            double probeOffset = Math.Max(offset, offset * currentScreen.DpiScale);
            double margin = GeometryConstants.SharedBoundaryClampMargin;
            double clampedX = Math.Min(Math.Max(point.X, frame.Left + margin), frame.Right - margin);
            double clampedY = Math.Min(Math.Max(point.Y, frame.Top + margin), frame.Bottom - margin);

            var probes = BuildBoundaryProbes(zone, frame, probeOffset, clampedX, clampedY);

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

        private static PointD[] BuildBoundaryProbes(
            ScreenZone zone,
            RectD frame,
            double probeOffset,
            double clampedX,
            double clampedY) => zone switch
        {
            ScreenZone.LeftEdge => new[] { new PointD(frame.Left - probeOffset, clampedY) },
            ScreenZone.RightEdge => new[] { new PointD(frame.Right + probeOffset, clampedY) },
            ScreenZone.TopEdge => new[] { new PointD(clampedX, frame.Top - probeOffset) },
            ScreenZone.BottomEdge => new[] { new PointD(clampedX, frame.Bottom + probeOffset) },
            ScreenZone.TopLeft => new[]
            {
                new PointD(frame.Left - probeOffset, clampedY),
                new PointD(clampedX, frame.Top - probeOffset)
            },
            ScreenZone.TopRight => new[]
            {
                new PointD(frame.Right + probeOffset, clampedY),
                new PointD(clampedX, frame.Top - probeOffset)
            },
            ScreenZone.BottomLeft => new[]
            {
                new PointD(frame.Left - probeOffset, clampedY),
                new PointD(clampedX, frame.Bottom + probeOffset)
            },
            ScreenZone.BottomRight => new[]
            {
                new PointD(frame.Right + probeOffset, clampedY),
                new PointD(clampedX, frame.Bottom + probeOffset)
            },
            _ => Array.Empty<PointD>()
        };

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
