import CoreGraphics
import Foundation

public struct ScreenDescriptor: Equatable, Sendable {
    public let id: String
    public let frame: CGRect

    public init(id: String, frame: CGRect) {
        self.id = id
        self.frame = frame
    }
}

public struct ZoneHit: Equatable, Sendable {
    public let screenID: String
    public let zone: ScreenZone

    public init(screenID: String, zone: ScreenZone) {
        self.screenID = screenID
        self.zone = zone
    }
}

public struct ScreenZoneMetrics: Equatable, Sendable {
    public let effectiveCorner: Double
    public let effectiveEdge: Double
    public let halfSpanX: Double
    public let halfSpanY: Double
    public let horizontalEdgeLength: Double
    public let verticalEdgeLength: Double
    public let horizontalDeadzone: Double
    public let verticalDeadzone: Double
}

public enum ScreenGeometry {
    public static func metrics(
        for frame: CGRect,
        cornerSize: Double,
        edgeThickness: Double,
        edgeLengthRatio: Double = 0.45
    ) -> ScreenZoneMetrics {
        let effectiveCorner = max(4.0, min(cornerSize, frame.width / 3.0, frame.height / 3.0))
        let effectiveEdge = max(1.0, min(edgeThickness, effectiveCorner))
        let clampedRatio = max(0.10, min(edgeLengthRatio, 0.95))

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
        edgeLengthRatio: Double = 0.45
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
        edgeLengthRatio: Double = 0.45,
        ignoreSharedMonitorEdges: Bool
    ) -> ZoneHit? {
        guard let screen = screenContaining(point: point, in: screens) else {
            return nil
        }

        let frame = screen.frame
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

        let detectedZone: ScreenZone?

        // Check corners first (cornerSize x cornerSize squares) so corners and edges are mutually exclusive.
        if inLeftCornerBand && inTopCornerBand {
            detectedZone = .topLeft
        } else if inRightCornerBand && inTopCornerBand {
            detectedZone = .topRight
        } else if inLeftCornerBand && inBottomCornerBand {
            detectedZone = .bottomLeft
        } else if inRightCornerBand && inBottomCornerBand {
            detectedZone = .bottomRight
        } else if nearTop && inHorizontalEdgeSpan {
            detectedZone = .topEdge
        } else if nearBottom && inHorizontalEdgeSpan {
            detectedZone = .bottomEdge
        } else if nearLeft && inVerticalEdgeSpan {
            detectedZone = .leftEdge
        } else if nearRight && inVerticalEdgeSpan {
            detectedZone = .rightEdge
        } else {
            detectedZone = nil
        }

        guard let zone = detectedZone else {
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

        return screens.first(where: {
            point.x >= $0.frame.minX - 0.5 && point.x <= $0.frame.maxX + 0.5 &&
            point.y >= $0.frame.minY - 0.5 && point.y <= $0.frame.maxY + 0.5
        })
    }

    /// Checks whether moving 3pt outward across the triggered edge/corner at `point`
    /// lands inside another connected display.
    public static func isSharedBoundary(
        point: CGPoint,
        zone: ScreenZone,
        currentScreen: ScreenDescriptor,
        allScreens: [ScreenDescriptor]
    ) -> Bool {
        let otherScreens = allScreens.filter { $0.id != currentScreen.id }
        guard !otherScreens.isEmpty else { return false }

        let frame = currentScreen.frame
        let probeOffset: CGFloat = 3.0
        let clampedX = min(max(point.x, frame.minX + 1), frame.maxX - 1)
        let clampedY = min(max(point.y, frame.minY + 1), frame.maxY - 1)

        let probes: [CGPoint]
        switch zone {
        case .leftEdge:
            probes = [CGPoint(x: frame.minX - probeOffset, y: clampedY)]
        case .rightEdge:
            probes = [CGPoint(x: frame.maxX + probeOffset, y: clampedY)]
        case .topEdge:
            probes = [CGPoint(x: clampedX, y: frame.maxY + probeOffset)]
        case .bottomEdge:
            probes = [CGPoint(x: clampedX, y: frame.minY - probeOffset)]
        case .topLeft:
            probes = [
                CGPoint(x: frame.minX - probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.maxY + probeOffset)
            ]
        case .topRight:
            probes = [
                CGPoint(x: frame.maxX + probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.maxY + probeOffset)
            ]
        case .bottomLeft:
            probes = [
                CGPoint(x: frame.minX - probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.minY - probeOffset)
            ]
        case .bottomRight:
            probes = [
                CGPoint(x: frame.maxX + probeOffset, y: clampedY),
                CGPoint(x: clampedX, y: frame.minY - probeOffset)
            ]
        }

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
}
