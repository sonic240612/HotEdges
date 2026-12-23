import HotEdgesDomain
import SwiftUI

private struct ActionStatusFooterView: View {
    @EnvironmentObject private var runtimeState: RuntimeMonitorState

    var body: some View {
        if let status = runtimeState.lastActionStatus {
            HStack(spacing: 6) {
                Image(systemName: "bolt.circle.fill")
                    .foregroundStyle(.secondary)
                Text(status)
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .lineLimit(2)
            }
        }
    }
}

struct ZonesTabView: View {
    @EnvironmentObject private var appState: AppState

    var body: some View {
        HSplitView {
            leftPanel
            rightPanel
        }
    }

    private var leftPanel: some View {
        VStack(alignment: .leading, spacing: 14) {
            HStack {
                Toggle("HotEdges 활성화", isOn: $appState.settings.isEnabled)
                    .toggleStyle(.switch)
                    .font(.system(size: 13, weight: .semibold))
                Spacer()
            }

            ScreenZoneMapView()

            HStack(spacing: 8) {
                Button {
                    appState.applyRecommendedPreset()
                } label: {
                    Label("추천 프리셋 적용", systemImage: "wand.and.stars")
                }
                .controlSize(.small)

                Button(role: .destructive) {
                    appState.clearAllRules()
                } label: {
                    Label("전체 비우기", systemImage: "trash")
                }
                .controlSize(.small)
                .disabled(appState.settings.rules.isEmpty)
            }

            Toggle(isOn: $appState.showZoneOverlayOnScreen) {
                Label(
                    "실제 화면에 꼭짓점/모서리 범위 표시",
                    systemImage: appState.showZoneOverlayOnScreen ? "eye.fill" : "eye"
                )
                .font(.caption)
            }
            .toggleStyle(.button)
            .controlSize(.small)

            Divider()

            AccessibilityBannerView()

            ActionStatusFooterView()

            Spacer(minLength: 0)
        }
        .padding(18)
        .frame(
            minWidth: UIConstants.Layout.settingsSidePanelMinWidth,
            idealWidth: UIConstants.Layout.settingsSidePanelIdealWidth,
            maxWidth: UIConstants.Layout.settingsSidePanelMaxWidth
        )
    }

    private var rightPanel: some View {
        VStack(alignment: .leading, spacing: 14) {
            HStack {
                HStack(spacing: 8) {
                    Image(systemName: appState.selectedZone.symbolName)
                        .font(.title3)
                        .foregroundStyle(Color.accentColor)
                    VStack(alignment: .leading, spacing: 2) {
                        Text(appState.selectedZone.displayName)
                            .font(.headline)
                        Text(appState.selectedZone.isCorner ? "화면 꼭짓점 영역" : "꼭짓점을 제외한 화면 모서리 끝 영역")
                            .font(.caption)
                            .foregroundStyle(.secondary)
                    }
                }

                Spacer()

                Button {
                    addRuleForSelectedZone()
                } label: {
                    Label("규칙 추가", systemImage: "plus")
                }
                .buttonStyle(.borderedProminent)
            }

            Divider()

            let zoneRules = appState.rules(for: appState.selectedZone)
            if zoneRules.isEmpty {
                emptyZonePlaceholder
            } else {
                ScrollView {
                    LazyVStack(spacing: 12) {
                        ForEach(zoneRules) { rule in
                            RuleCardView(
                                rule: rule,
                                hasDuplicateModifiers: hasDuplicateModifiers(rule, in: zoneRules)
                            )
                        }
                    }
                    .padding(.bottom, 12)
                }
            }
        }
        .padding(18)
        .frame(minWidth: UIConstants.Layout.settingsDetailPanelMinWidth)
    }

    private var emptyZonePlaceholder: some View {
        VStack(spacing: 12) {
            Spacer()
            Image(systemName: "cursorarrow.click.2")
                .font(.system(size: 34))
                .foregroundStyle(.secondary)
            Text("'\(appState.selectedZone.displayName)'에 설정된 동작이 없습니다.")
                .font(.system(size: 14, weight: .medium))
            Text("같은 모서리에도 ⌘, ⌥, ⇧ 등 서로 다른 키 조합으로 여러 동작을 등록할 수 있습니다.")
                .font(.caption)
                .foregroundStyle(.secondary)
                .multilineTextAlignment(.center)
                .frame(maxWidth: 340)

            Button {
                addRuleForSelectedZone()
            } label: {
                Label("이 영역에 동작 추가", systemImage: "plus.circle.fill")
            }
            .buttonStyle(.borderedProminent)
            .padding(.top, 4)
            Spacer()
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
    }

    private func addRuleForSelectedZone() {
        let existing = appState.rules(for: appState.selectedZone)
        let defaultMod: ModifierSet = existing.isEmpty ? [.command] : [.command, .shift]
        let newRule = ZoneRule(
            zone: appState.selectedZone,
            modifiers: defaultMod,
            action: .system(.missionControl)
        )
        appState.upsertRule(newRule)
    }

    private func hasDuplicateModifiers(_ rule: ZoneRule, in zoneRules: [ZoneRule]) -> Bool {
        guard rule.isEnabled else { return false }
        let enabledSameMod = zoneRules.filter { $0.isEnabled && $0.modifiers == rule.modifiers }
        guard enabledSameMod.count > 1 else { return false }
        return enabledSameMod.first?.id != rule.id
    }
}
