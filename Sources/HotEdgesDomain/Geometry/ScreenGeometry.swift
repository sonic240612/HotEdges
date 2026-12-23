import CoreGraphics
import Foundation

public enum ScreenGeometry {
    public static func metrics(
        for frame: CGRect,
        cornerSize: Double,
        edgeThickness: Double,
        edgeLengthRatio: Double = AppDefaults.edgeLengthRatio
    ) -> ScreenZoneMetrics {
        let effectiveCorner = max(
            GeometryConstants.minCornerSize,
            min(
                cornerSize,
                frame.width / GeometryConstants.maxCornerScreenDivisor,
                frame.height / GeometryConstants.maxCornerScreenDivisor
            )
        )
        let effectiveEdge = max(GeometryConstants.minEdgeThickness, min(edgeThickness, effectiveCorner))
        let clampedRatio = max(
            GeometryConstants.minEdgeLengthRatio,
            min(edgeLengthRatio, GeometryConstants.maxEdgeLengthRatio)
        )

        let availableWidth = max(0.0, frame.width - 2.0 * effectiveCorner)
        let halfSpanX = min(availableWidth / 2.0, (frame.width * clampedRatio) / 2.0)

        let availableHeight = max(0.0, frame.height - 2.0 * effectiveCorner)
        let halfSpanY = min(availableHeight / 2.0, (frame.height * clampedRatio) / 2.0)

        return ScreenZoneMetrics(
            effectiveCorner: effectiveCorner,
            effectiveEdge: effectiveEdge,
            halfSpanX: halfSpanX,
            halfSpanY: halfSpanY,
            horizontalEdgeLength: halfSpanX * 2.0,
            verticalEdgeLength: halfSpanY * 2.0,
            horizontalDeadzone: max(0.0, availableWidth / 2.0 - halfSpanX),
            verticalDeadzone: max(0.0, availableHeight / 2.0 - halfSpanY)
        )
    }

    /// Returns the exact AppKit-coordinate rect (`+Y` up) for each of the 8 zones within `frame`.
    public static func zoneRects(
        for frame: CGRect,
        cornerSize: Double,
        edgeThickness: Double,
        edgeLengthRatio: Double = AppDefaults.edgeLengthRatio
    ) -> [ScreenZone: CGRect] {
        let m = metrics(
            for: frame,
            cornerSize: cornerSize,
            edgeThickness: edgeThickness,
            edgeLengthRatio: edgeLengthRatio
        )
        let c = m.effectiveCorner
        let e = m.effectiveEdge

        return [
            .topLeft: CGRect(x: frame.minX, y: frame.maxY - c, width: c, height: c),
            .topRight: CGRect(x: frame.maxX - c, y: frame.maxY - c, width: c, height: c),
            .bottomLeft: CGRect(x: frame.minX, y: frame.minY, width: c, height: c),
            .bottomRight: CGRect(x: frame.maxX - c, y: frame.minY, width: c, height: c),
            .topEdge: CGRect(x: frame.midX - m.halfSpanX, y: frame.maxY - e, width: m.horizontalEdgeLength, height: e),
            .bottomEdge: CGRect(x: frame.midX - m.halfSpanX, y: frame.minY, width: m.horizontalEdgeLength, height: e),
            .leftEdge: CGRect(x: frame.minX, y: frame.midY - m.halfSpanY, width: e, height: m.verticalEdgeLength),
            .rightEdge: CGRect(x: frame.maxX - e, y: frame.midY - m.halfSpanY, width: e, height: m.verticalEdgeLength)
        ]
    }

    /// Determines which screen and zone (4 corners + 4 edges) a point in AppKit coordinates
    /// (origin at bottom-left of primary screen, +Y up) falls into.
    public static func hitTest(
        point: CGPoint,
        screens: [ScreenDescriptor],
        cornerSize: Double,
        edgeThickness: Double,
        edgeLengthRatio: Double = AppDefaults.edgeLengthRatio,
        ignoreSharedMonitorEdges: Bool
    ) -> ZoneHit? {
        guard let screen = screenContaining(point: point, in: screens) else {
            return nil
        }

        guard let zone = detectZone(
            point: point,
            in: screen.frame,
            cornerSize: cornerSize,
            edgeThickness: edgeThickness,
            edgeLengthRatio: edgeLengthRatio
        ) else {
            return nil
        }

        if ignoreSharedMonitorEdges && isSharedBoundary(
            point: point,
            zone: zone,
            currentScreen: screen,
            allScreens: screens
        ) {
            return nil
        }

        return ZoneHit(screenID: screen.id, zone: zone)
    }

    /// Finds the screen containing `point`, preferring standard half-open bounds `[min, max)`
    /// and falling back to inclusive bounds `[min, max]` for outermost display boundaries.
    public static func screenContaining(point: CGPoint, in screens: [ScreenDescriptor]) -> ScreenDescriptor? {
        if let exact = screens.first(where: {
            point.x >= $0.frame.minX && point.x < $0.frame.maxX &&
            point.y >= $0.frame.minY && point.y < $0.frame.maxY
        }) {
            return exact
        }

        let tol = GeometryConstants.screenBoundaryTolerance
        return screens.first(where: {
            point.x >= $0.frame.minX - tol && point.x <= $0.frame.maxX + tol &&
            point.y >= $0.frame.minY - tol && point.y <= $0.frame.maxY + tol
        })
    }

    /// Checks whether moving outward across the triggered edge/corner at `point`
    /// lands inside another connected display.
    public static func isSharedBoundary(
        point: CGPoint,
        zone: ScreenZone,
        currentScreen: ScreenDescriptor,
        allScreens: [ScreenDescriptor]
    ) -> Bool {
        let otherScreens = allScreens.filter { $0.id != currentScreen.id }
        guard !otherScreens.isEmpty else { return false }

        let probes = outwardProbePoints(for: zone, point: point, in: currentScreen.frame)
        return probes.contains { probe in
            otherScreens.contains { other in
                other.frame.contains(probe)
            }
        }
    }

    /// Returns the first enabled rule matching `zone` and exact `modifiers`.
    public static func matchingRule(
        for zone: ScreenZone,
        modifiers: ModifierSet,
        in rules: [ZoneRule]
    ) -> ZoneRule? {
        rules.first { rule in
            rule.isEnabled && rule.zone == zone && rule.modifiers == modifiers
        }
    }

    // MARK: - Private Helpers

    private static func detectZone(
        point: CGPoint,
        in frame: CGRect,
        cornerSize: Double,
        edgeThickness: Double,
        edgeLengthRatio: Double
    ) -> ScreenZone? {
        let m = metrics(
            for: frame,
            cornerSize: cornerSize,
            edgeThickness: edgeThickness,
            edgeLengthRatio: edgeLengthRatio
        )

        let nearLeft   = point.x <= frame.minX + m.effectiveEdge
        let nearRight  = point.x >= frame.maxX - m.effectiveEdge
        let nearBottom = point.y <= frame.minY + m.effectiveEdge
        let nearTop    = point.y >= frame.maxY - m.effectiveEdge

        let inLeftCornerBand   = point.x <= frame.minX + m.effectiveCorner
        let inRightCornerBand  = point.x >= frame.maxX - m.effectiveCorner
        let inBottomCornerBand = point.y <= frame.minY + m.effectiveCorner
        let inTopCornerBand    = point.y >= frame.maxY - m.effectiveCorner

        let inHorizontalEdgeSpan =
            point.x >= (frame.midX - m.halfSpanX) &&
            point.x <= (frame.midX + m.halfSpanX) &&
            !inLeftCornerBand &&
            !inRightCornerBand

        let inVerticalEdgeSpan =
            point.y >= (frame.midY - m.halfSpanY) &&
            point.y <= (frame.midY + m.halfSpanY) &&
            !inTopCornerBand &&
            !inBottomCornerBand

        // Check corners first (cornerSize x cornerSize squares) so corners and edges are mutually exclusive.
        if inLeftCornerBand && inTopCornerBand { return .topLeft }
        if inRightCornerBand && inTopCornerBand { return .topRight }
        if inLeftCornerBand && inBottomCornerBand { return .bottomLeft }
        if inRightCornerBand && inBottomCornerBand { return .bottomRight }
        if nearTop && inHorizontalEdgeSpan { return .topEdge }
        if nearBottom && inHorizontalEdgeSpan { return .bottomEdge }
        if nearLeft && inVerticalEdgeSpan { return .leftEdge }
        if nearRight && inVerticalEdgeSpan { return .rightEdge }
        return nil
    }

    private static func outwardProbePoints(
        for zone: ScreenZone,
        point: CGPoint,
        in frame: CGRect
    ) -> [CGPoint] {
        let probeOffset = GeometryConstants.sharedBoundaryProbeOffset
        let margin = GeometryConstants.sharedBoundaryClampMargin
        let clampedX = min(max(point.x, frame.minX + margin), frame.maxX - margin)
        let clampedY = min(max(point.y, frame.minY + margin), frame.maxY - margin)

        switch zone {
        case .leftEdge:
            return [CGPoint(x: frame.minX - probeOffset, y: clampedY)]
        case .rightEdge:
            return [CGPoint(x: frame.maxX + probeOffset, y: clampedY)]
        case .topEdge:
            return [CGPoint(x: clampedX, y: frame.maxY + probeOffset)]
        case .bottomEdge:
            return [CGPoint(x: clampedX, y: frame.minY - probeOffset)]
        case .topLeft:
            return [
                CGPoint(x: frame.minX - probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.maxY + probeOffset)
            ]
        case .topRight:
            return [
                CGPoint(x: frame.maxX + probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.maxY + probeOffset)
            ]
        case .bottomLeft:
            return [
                CGPoint(x: frame.minX - probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.minY - probeOffset)
            ]
        case .bottomRight:
            return [
                CGPoint(x: frame.maxX + probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.minY - probeOffset)
            ]
        }
    }
}
