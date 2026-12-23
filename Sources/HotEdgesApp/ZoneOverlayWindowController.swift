import AppKit
import HotEdgesDomain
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
                        let center = ZoneCoordinateMapper.swiftUICenter(of: appKitRect, in: screen.frame)

                        zoneOverlayShape(zone: zone, width: appKitRect.width, height: appKitRect.height)
                            .position(center)

                        if zone.isCorner {
                            Text("\(Int(appKitRect.width))pt")
                                .font(.system(size: 10, weight: .bold, design: .rounded))
                                .foregroundStyle(.white)
                                .padding(.horizontal, 4)
                                .padding(.vertical, 2)
                                .background(Color.black.opacity(0.45), in: Capsule())
                                .position(center)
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
        let minEdge = UIConstants.Layout.overlayMinEdgeThickness
        let visibleWidth = zone.isEdge && (zone == .leftEdge || zone == .rightEdge) ? max(width, minEdge) : width
        let visibleHeight = zone.isEdge && (zone == .topEdge || zone == .bottomEdge) ? max(height, minEdge) : height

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
final class ZoneOverlayWindowController: ZoneOverlayPresenting {
    private struct PanelEntry {
        let panel: NSPanel
        let hostingView: NSHostingView<ScreenOverlayCanvas>
    }

    private let screenProvider: ScreenProviding
    private var entriesByScreenID: [String: PanelEntry] = [:]

    init(screenProvider: ScreenProviding = MacScreenProvider()) {
        self.screenProvider = screenProvider
    }

    func update(visible: Bool, settings: AppSettings) {
        guard visible else {
            hideAll()
            return
        }

        let descriptors = screenProvider.screens()
        let activeIDs = Set(descriptors.map(\.id))

        // Remove panels for disconnected displays only.
        for (id, entry) in entriesByScreenID where !activeIDs.contains(id) {
            entry.panel.orderOut(nil)
            entriesByScreenID.removeValue(forKey: id)
        }

        // Reuse existing NSPanel + NSHostingView per display ID, updating rootView in place.
        for descriptor in descriptors {
            let rootView = ScreenOverlayCanvas(
                screen: descriptor,
                allScreens: descriptors,
                settings: settings
            )

            if let existing = entriesByScreenID[descriptor.id] {
                existing.hostingView.rootView = rootView
                if existing.panel.frame != descriptor.frame {
                    existing.hostingView.frame = NSRect(origin: .zero, size: descriptor.frame.size)
                    existing.panel.setFrame(descriptor.frame, display: true)
                }
                if !existing.panel.isVisible {
                    existing.panel.orderFrontRegardless()
                }
            } else {
                let hosting = NSHostingView(rootView: rootView)
                hosting.frame = NSRect(origin: .zero, size: descriptor.frame.size)

                let panel = FloatingPanelFactory.makeOverlayPanel(contentRect: descriptor.frame)
                panel.contentView = hosting
                panel.setFrame(descriptor.frame, display: true)
                panel.orderFrontRegardless()
                entriesByScreenID[descriptor.id] = PanelEntry(panel: panel, hostingView: hosting)
            }
        }
    }

    func hideAll() {
        for entry in entriesByScreenID.values {
            entry.panel.orderOut(nil)
        }
        entriesByScreenID.removeAll()
    }
}
