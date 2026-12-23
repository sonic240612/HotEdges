import CoreGraphics
import Foundation

public struct ScreenDescriptor: Equatable, Sendable {
    public let id: String
    public let frame: CGRect
    public let visibleFrame: CGRect

    public init(id: String, frame: CGRect, visibleFrame: CGRect? = nil) {
        self.id = id
        self.frame = frame
        self.visibleFrame = visibleFrame ?? frame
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
