import CoreGraphics

enum ZoneCoordinateMapper {
    /// Converts an AppKit rect (`+Y` up) relative to `containerFrame` into a SwiftUI center point (`+Y` down)
    /// scaled by `(scaleX, scaleY)`.
    static func swiftUICenter(
        of appKitRect: CGRect,
        in containerFrame: CGRect,
        scaleX: CGFloat = 1.0,
        scaleY: CGFloat = 1.0
    ) -> CGPoint {
        let localX = appKitRect.midX - containerFrame.minX
        let localY = containerFrame.maxY - appKitRect.midY
        return CGPoint(x: localX * scaleX, y: localY * scaleY)
    }
}
