import AppKit
import HotEdgesDomain
import SwiftUI

struct ZoneGeometryPreviewView: View {
    @EnvironmentObject private var appState: AppState

    var body: some View {
        let screenSize = appState.primaryScreenSize
        let screenRect = CGRect(origin: .zero, size: screenSize)
        let settings = appState.settings
        let metrics = ScreenGeometry.metrics(
            for: screenRect,
            cornerSize: settings.cornerSize,
            edgeThickness: settings.edgeThickness,
            edgeLengthRatio: settings.edgeLengthRatio
        )
        let zoneRects = ScreenGeometry.zoneRects(
            for: screenRect,
            cornerSize: settings.cornerSize,
            edgeThickness: settings.edgeThickness,
            edgeLengthRatio: settings.edgeLengthRatio
        )

        VStack(alignment: .leading, spacing: 10) {
            HStack(alignment: .center) {
                Text("영역 크기 실시간 미리보기")
                    .font(.system(size: 12.5, weight: .semibold))
                Text("(\(Int(screenSize.width)) × \(Int(screenSize.height)) pt 기준)")
                    .font(.caption)
                    .foregroundStyle(.secondary)

                Spacer()

                Toggle(isOn: $appState.showZoneOverlayOnScreen) {
                    Label("실제 화면에 표시", systemImage: appState.showZoneOverlayOnScreen ? "eye.fill" : "eye")
                        .font(.caption)
                }
                .toggleStyle(.button)
                .controlSize(.small)
            }

            GeometryReader { geo in
                let aspect = screenSize.width / max(1, screenSize.height)
                let boxHeight = min(geo.size.height, geo.size.width / aspect)
                let boxWidth = boxHeight * aspect
                let scaleX = boxWidth / screenSize.width
                let scaleY = boxHeight / screenSize.height

                ZStack {
                    RoundedRectangle(cornerRadius: 8, style: .continuous)
                        .fill(Color(nsColor: .textBackgroundColor))
                        .overlay(
                            RoundedRectangle(cornerRadius: 8, style: .continuous)
                                .strokeBorder(Color.secondary.opacity(0.35), lineWidth: 1.5)
                        )

                    // Draw deadzone border guide
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .strokeBorder(style: StrokeStyle(lineWidth: 1, dash: [4, 4]))
                        .foregroundStyle(Color.secondary.opacity(0.25))
                        .padding(3)

                    // Draw exact proportional corner & edge zones
                    ForEach(ScreenZone.allCases) { zone in
                        if let rect = zoneRects[zone] {
                            let scaledW = rect.width * scaleX
                            let scaledH = rect.height * scaleY
                            let minEdge = UIConstants.Layout.previewMinEdgeThickness
                            let minCorner = UIConstants.Layout.previewMinCornerSize
                            let drawW = zone.isEdge && (zone == .leftEdge || zone == .rightEdge) ? max(scaledW, minEdge) : max(scaledW, minCorner)
                            let drawH = zone.isEdge && (zone == .topEdge || zone == .bottomEdge) ? max(scaledH, minEdge) : max(scaledH, minCorner)

                            let center = ZoneCoordinateMapper.swiftUICenter(of: rect, in: screenRect, scaleX: scaleX, scaleY: scaleY)

                            let color: Color = zone.isCorner ? .accentColor : .teal
                            RoundedRectangle(cornerRadius: zone.isCorner ? 3 : 2, style: .continuous)
                                .fill(color.opacity(0.38))
                                .overlay(
                                    RoundedRectangle(cornerRadius: zone.isCorner ? 3 : 2, style: .continuous)
                                        .strokeBorder(color, lineWidth: 1.2)
                                )
                                .frame(width: drawW, height: drawH)
                                .position(center)
                        }
                    }

                    // Center legend & live dimension callouts
                    VStack(spacing: 4) {
                        HStack(spacing: 12) {
                            legendChip(color: .accentColor, title: "꼭짓점 \(Int(metrics.effectiveCorner))×\(Int(metrics.effectiveCorner)) pt")
                            legendChip(color: .teal, title: "모서리 두께 \(Int(metrics.effectiveEdge)) pt")
                        }
                        Text("상/하 모서리 길이 \(Int(metrics.horizontalEdgeLength)) pt · 좌/우 \(Int(metrics.verticalEdgeLength)) pt")
                            .font(.system(size: 10.5))
                            .foregroundStyle(.secondary)
                        Text("꼭짓점 보호 여백: 좌우 \(Int(metrics.horizontalDeadzone)) pt · 상하 \(Int(metrics.verticalDeadzone)) pt")
                            .font(.system(size: 10.5))
                            .foregroundStyle(.secondary)
                    }
                    .padding(.horizontal, 12)
                    .padding(.vertical, 8)
                    .background(.regularMaterial, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                }
                .frame(width: boxWidth, height: boxHeight)
                .frame(maxWidth: .infinity, maxHeight: .infinity)
            }
            .frame(height: UIConstants.Layout.previewHeight)
        }
        .padding(.vertical, 4)
    }

    private func legendChip(color: Color, title: String) -> some View {
        HStack(spacing: 5) {
            RoundedRectangle(cornerRadius: 2)
                .fill(color.opacity(0.5))
                .overlay(RoundedRectangle(cornerRadius: 2).strokeBorder(color, lineWidth: 1))
                .frame(width: 10, height: 10)
            Text(title)
                .font(.system(size: 11, weight: .medium))
        }
    }
}
