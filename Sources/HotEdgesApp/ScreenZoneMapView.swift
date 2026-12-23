import HotEdgesDomain
import SwiftUI

private struct ZoneButtonView: View {
    @EnvironmentObject private var appState: AppState
    @EnvironmentObject private var runtimeState: RuntimeMonitorState

    let zone: ScreenZone
    let width: CGFloat?
    let height: CGFloat?

    var body: some View {
        let rules = appState.rules(for: zone).filter(\.isEnabled)
        let isSelected = appState.selectedZone == zone
        let isLiveHit = runtimeState.activeHit?.zone == zone
        let hasRules = !rules.isEmpty

        Button {
            appState.selectedZone = zone
        } label: {
            VStack(spacing: 2) {
                Text(zone.shortTitle)
                    .font(.system(size: 10.5, weight: isSelected ? .bold : .medium))
                    .lineLimit(1)
                if let first = rules.first {
                    Text(rules.count > 1 ? "\(first.modifiers.symbols) +\(rules.count - 1)" : (first.modifiers.isEmpty ? "항상" : first.modifiers.symbols))
                        .font(.system(size: 9.5, weight: .semibold))
                        .foregroundStyle(isSelected ? .white.opacity(0.95) : Color.accentColor)
                        .lineLimit(1)
                }
            }
            .frame(maxWidth: width ?? .infinity, maxHeight: height ?? .infinity)
            .frame(width: width, height: height)
            .background(
                RoundedRectangle(cornerRadius: 8, style: .continuous)
                    .fill(backgroundColor(isSelected: isSelected, isLiveHit: isLiveHit, hasRules: hasRules))
            )
            .overlay(
                RoundedRectangle(cornerRadius: 8, style: .continuous)
                    .strokeBorder(
                        borderColor(isSelected: isSelected, isLiveHit: isLiveHit, hasRules: hasRules),
                        lineWidth: isSelected || isLiveHit ? 1.8 : 1
                    )
            )
            .foregroundStyle(isSelected ? Color.white : Color.primary)
        }
        .buttonStyle(.plain)
    }

    private func backgroundColor(isSelected: Bool, isLiveHit: Bool, hasRules: Bool) -> Color {
        if isLiveHit { return Color.green.opacity(0.32) }
        if isSelected { return Color.accentColor }
        if hasRules { return Color.accentColor.opacity(0.14) }
        return Color(nsColor: .controlBackgroundColor).opacity(0.85)
    }

    private func borderColor(isSelected: Bool, isLiveHit: Bool, hasRules: Bool) -> Color {
        if isLiveHit { return Color.green }
        if isSelected { return Color.accentColor }
        if hasRules { return Color.accentColor.opacity(0.55) }
        return Color.secondary.opacity(0.25)
    }
}

struct ScreenZoneMapView: View {
    @EnvironmentObject private var appState: AppState

    var body: some View {
        VStack(spacing: 12) {
            ZStack {
                // Display bezel background
                RoundedRectangle(cornerRadius: 14, style: .continuous)
                    .fill(
                        LinearGradient(
                            colors: [
                                Color(nsColor: .windowBackgroundColor).opacity(0.95),
                                Color(nsColor: .controlBackgroundColor)
                            ],
                            startPoint: .topLeading,
                            endPoint: .bottomTrailing
                        )
                    )
                    .overlay(
                        RoundedRectangle(cornerRadius: 14, style: .continuous)
                            .strokeBorder(Color.secondary.opacity(0.28), lineWidth: 1.5)
                    )

                // Subtle wallpaper-like inner screen preview
                RoundedRectangle(cornerRadius: 8, style: .continuous)
                    .fill(
                        LinearGradient(
                            colors: [
                                Color.accentColor.opacity(0.10),
                                Color.purple.opacity(0.08),
                                Color.blue.opacity(0.06)
                            ],
                            startPoint: .topLeading,
                            endPoint: .bottomTrailing
                        )
                    )
                    .padding(34)

                // Proportional perimeter visualizer along the bezel edge
                GeometryReader { geo in
                    let screenSize = appState.primaryScreenSize
                    let rect = CGRect(origin: .zero, size: screenSize)
                    let zoneRects = ScreenGeometry.zoneRects(
                        for: rect,
                        cornerSize: appState.settings.cornerSize,
                        edgeThickness: appState.settings.edgeThickness,
                        edgeLengthRatio: appState.settings.edgeLengthRatio
                    )
                    let scaleX = geo.size.width / screenSize.width
                    let scaleY = geo.size.height / screenSize.height

                    ZStack {
                        ForEach(ScreenZone.allCases) { zone in
                            if let zr = zoneRects[zone] {
                                let w = max(zr.width * scaleX, zone.isCorner ? UIConstants.Layout.zoneMapMinCornerSize : UIConstants.Layout.zoneMapMinEdgeThickness)
                                let h = max(zr.height * scaleY, zone.isCorner ? UIConstants.Layout.zoneMapMinCornerSize : UIConstants.Layout.zoneMapMinEdgeThickness)
                                let center = ZoneCoordinateMapper.swiftUICenter(of: zr, in: rect, scaleX: scaleX, scaleY: scaleY)
                                let isSelected = appState.selectedZone == zone
                                let color: Color = zone.isCorner ? .accentColor : .teal

                                RoundedRectangle(cornerRadius: 2)
                                    .fill(color.opacity(isSelected ? 0.55 : 0.25))
                                    .frame(width: w, height: h)
                                    .position(center)
                            }
                        }
                    }
                }
                .clipShape(RoundedRectangle(cornerRadius: 13, style: .continuous))

                // Center summary label
                VStack(spacing: 4) {
                    Image(systemName: appState.selectedZone.symbolName)
                        .font(.system(size: 20, weight: .semibold))
                        .foregroundStyle(Color.accentColor)
                    Text(appState.selectedZone.displayName)
                        .font(.system(size: 13, weight: .semibold))
                    let count = appState.rules(for: appState.selectedZone).filter(\.isEnabled).count
                    Text(count > 0 ? "활성 규칙 \(count)개" : "지정된 동작 없음")
                        .font(.system(size: 11))
                        .foregroundStyle(.secondary)
                    Text("꼭짓점 \(Int(appState.settings.cornerSize))pt · 모서리 \(Int((appState.settings.edgeLengthRatio * 100).rounded()))%")
                        .font(.system(size: 10))
                        .foregroundStyle(.secondary.opacity(0.85))
                }
                .padding(.horizontal, 12)

                // 3x3 interactive zone overlay around the screen perimeter
                let gap = max(UIConstants.Layout.zoneMapMinGap, (1.0 - appState.settings.edgeLengthRatio) * UIConstants.Layout.zoneMapGapFactor)
                let cornerScale = min(
                    max(appState.settings.cornerSize / UIConstants.Layout.zoneMapCornerBaseScale, UIConstants.Layout.zoneMapCornerMinScale),
                    UIConstants.Layout.zoneMapCornerMaxScale
                )
                let cornerW = UIConstants.Layout.zoneMapCornerBaseWidth * cornerScale
                let cornerH = UIConstants.Layout.zoneMapCornerBaseHeight * min(cornerScale, UIConstants.Layout.zoneMapCornerMaxHeightScale)
                VStack(spacing: gap * UIConstants.Layout.zoneMapVerticalGapRatio) {
                    HStack(spacing: gap) {
                        ZoneButtonView(zone: .topLeft, width: cornerW, height: cornerH)
                        ZoneButtonView(zone: .topEdge, width: nil, height: UIConstants.Layout.zoneMapEdgeButtonHeight)
                        ZoneButtonView(zone: .topRight, width: cornerW, height: cornerH)
                    }
                    HStack(spacing: 6) {
                        ZoneButtonView(zone: .leftEdge, width: UIConstants.Layout.zoneMapEdgeButtonWidth, height: nil)
                        Spacer()
                        ZoneButtonView(zone: .rightEdge, width: UIConstants.Layout.zoneMapEdgeButtonWidth, height: nil)
                    }
                    HStack(spacing: gap) {
                        ZoneButtonView(zone: .bottomLeft, width: cornerW, height: cornerH)
                        ZoneButtonView(zone: .bottomEdge, width: nil, height: UIConstants.Layout.zoneMapEdgeButtonHeight)
                        ZoneButtonView(zone: .bottomRight, width: cornerW, height: cornerH)
                    }
                }
                .padding(10)
            }
            .frame(height: UIConstants.Layout.zoneMapHeight)

            Text("모서리 또는 꼭짓점을 클릭하여 동작과 키 조합을 설정하세요.")
                .font(.caption)
                .foregroundStyle(.secondary)
        }
    }
}
