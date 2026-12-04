import AppKit
import HotEdgesCore
import SwiftUI

private struct ScreenOverlayCanvas: View {
    let screen: ScreenDescriptor
    let allScreens: [ScreenDescriptor]
    let settings: AppSettings

    var body: some View {
        let rects = ScreenGeometry.zoneRects(
            for: screen.frame,
            cornerSize: settings.cornerSize,
            edgeThickness: settings.edgeThickness,
            edgeLengthRatio: settings.edgeLengthRatio
        )

        ZStack(alignment: .topLeading) {
            Color.clear

            ForEach(ScreenZone.allCases) { zone in
                if let appKitRect = rects[zone] {
                    let isSuppressed = settings.ignoreSharedMonitorEdges &&
                        ScreenGeometry.isSharedBoundary(
                            point: CGPoint(x: appKitRect.midX, y: appKitRect.midY),
                            zone: zone,
                            currentScreen: screen,
                            allScreens: allScreens
                        )

                    if !isSuppressed {
                        // Convert AppKit coords (+Y up) inside screen.frame to SwiftUI top-left coords (+Y down).
                        let localX = appKitRect.minX - screen.frame.minX
                        let localY = screen.frame.maxY - appKitRect.maxY

                        zoneOverlayShape(zone: zone, width: appKitRect.width, height: appKitRect.height)
                            .position(
                                x: localX + appKitRect.width / 2,
                                y: localY + appKitRect.height / 2
                            )

                        if zone.isCorner {
                            Text("\(Int(appKitRect.width))pt")
                                .font(.system(size: 10, weight: .bold, design: .rounded))
                                .foregroundStyle(.white)
                                .padding(.horizontal, 4)
                                .padding(.vertical, 2)
                                .background(Color.black.opacity(0.45), in: Capsule())
                                .position(
                                    x: localX + appKitRect.width / 2,
                                    y: localY + appKitRect.height / 2
                                )
                        }
                    }
                }
            }
        }
        .frame(width: screen.frame.width, height: screen.frame.height)
    }

    @ViewBuilder
    private func zoneOverlayShape(zone: ScreenZone, width: CGFloat, height: CGFloat) -> some View {
        let color: Color = zone.isCorner ? .accentColor : .teal
        let visibleWidth = zone.isEdge && (zone == .leftEdge || zone == .rightEdge) ? max(width, 6) : width
        let visibleHeight = zone.isEdge && (zone == .topEdge || zone == .bottomEdge) ? max(height, 6) : height

        Rectangle()
            .fill(color.opacity(0.42))
            .overlay(
                Rectangle()
                    .strokeBorder(color.opacity(0.95), lineWidth: 1.5)
            )
            .frame(width: visibleWidth, height: visibleHeight)
    }
}

@MainActor
final class ZoneOverlayWindowController {
    private var windows: [NSWindow] = []

    func update(visible: Bool, settings: AppSettings) {
        guard visible else {
            hideAll()
            return
        }

        let nsScreens = NSScreen.screens
        let descriptors: [ScreenDescriptor] = nsScreens.enumerated().map { idx, screen in
            let num = (screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.stringValue
            return ScreenDescriptor(id: num ?? "screen-\(idx)", frame: screen.frame)
        }

        // Rebuild windows cleanly to match current display layout.
        hideAll()

        for (index, nsScreen) in nsScreens.enumerated() {
            let descriptor = descriptors[index]
            let rootView = ScreenOverlayCanvas(
                screen: descriptor,
                allScreens: descriptors,
                settings: settings
            )
            let hosting = NSHostingView(rootView: rootView)
            hosting.frame = NSRect(origin: .zero, size: nsScreen.frame.size)

            let panel = NSPanel(
                contentRect: nsScreen.frame,
                styleMask: [.borderless, .nonactivatingPanel],
                backing: .buffered,
                defer: false
            )
            panel.isOpaque = false
            panel.backgroundColor = .clear
            panel.hasShadow = false
            panel.ignoresMouseEvents = true
            panel.level = .statusBar
            panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .transient]
            panel.contentView = hosting
            panel.setFrame(nsScreen.frame, display: true)
            panel.orderFrontRegardless()
            windows.append(panel)
        }
    }

    func hideAll() {
        for win in windows {
            win.orderOut(nil)
        }
        windows.removeAll()
    }
}
