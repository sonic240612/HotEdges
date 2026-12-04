import AppKit
import HotEdgesCore
import SwiftUI

struct SettingsView: View {
    @EnvironmentObject private var appState: AppState

    var body: some View {
        TabView {
            zonesTab
                .tabItem {
                    Label("영역 및 동작", systemImage: "rectangle.inset.filled.and.cursorarrow")
                }

            generalTab
                .tabItem {
                    Label("감도 및 일반", systemImage: "slider.horizontal.3")
                }
        }
        .frame(minWidth: 860, minHeight: 580)
    }

    private var zonesTab: some View {
        HSplitView {
            // Left panel: Visual monitor map + quick actions + permission status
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
                    Label("실제 화면에 꼭짓점/모서리 범위 표시", systemImage: appState.showZoneOverlayOnScreen ? "eye.fill" : "eye")
                        .font(.caption)
                }
                .toggleStyle(.button)
                .controlSize(.small)

                Divider()

                accessibilityBanner

                if let status = appState.lastActionStatus {
                    HStack(spacing: 6) {
                        Image(systemName: "bolt.circle.fill")
                            .foregroundStyle(.secondary)
                        Text(status)
                            .font(.caption)
                            .foregroundStyle(.secondary)
                            .lineLimit(2)
                    }
                }

                Spacer(minLength: 0)
            }
            .padding(18)
            .frame(minWidth: 320, idealWidth: 350, maxWidth: 390)

            // Right panel: Rules editor for selected zone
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
                                let hasDup = hasDuplicateModifiers(rule, in: zoneRules)
                                RuleCardView(rule: rule, hasDuplicateModifiers: hasDup)
                            }
                        }
                        .padding(.bottom, 12)
                    }
                }
            }
            .padding(18)
            .frame(minWidth: 480)
        }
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

    private var accessibilityBanner: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack(spacing: 6) {
                Image(systemName: appState.isAccessibilityTrusted ? "checkmark.shield.fill" : "exclamationmark.shield.fill")
                    .foregroundStyle(appState.isAccessibilityTrusted ? .green : .orange)
                Text(appState.isAccessibilityTrusted ? "손쉬운 사용 권한 허용됨" : "손쉬운 사용 권한 미허용")
                    .font(.system(size: 12, weight: .semibold))
            }

            Text(
                appState.isAccessibilityTrusted
                ? "단축키 전송, 데스크탑 이동, 알림 센터 열기 등 모든 동작을 사용할 수 있습니다."
                : "단축키 전송, 데스크탑 이동, 알림 센터 열기를 사용하려면 시스템 설정에서 권한을 허용해 주세요. (앱을 다시 빌드한 경우 목록에서 제거(-) 후 다시 추가해 주세요.)"
            )
            .font(.caption)
            .foregroundStyle(.secondary)

            if !appState.isAccessibilityTrusted {
                HStack(spacing: 8) {
                    Button("권한 요청") {
                        appState.requestAccessibilityPermission()
                    }
                    .controlSize(.small)

                    Button("설정 열기") {
                        appState.openAccessibilitySettings()
                    }
                    .controlSize(.small)
                }
                .padding(.top, 2)
            }
        }
        .padding(10)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(
            RoundedRectangle(cornerRadius: 10, style: .continuous)
                .fill(appState.isAccessibilityTrusted ? Color.green.opacity(0.08) : Color.orange.opacity(0.10))
        )
    }

    private var generalTab: some View {
        Form {
            Section("일반") {
                Toggle("HotEdges 동작 활성화", isOn: $appState.settings.isEnabled)

                Toggle("로그인 시 자동 실행", isOn: Binding(
                    get: { appState.settings.launchAtLogin },
                    set: { appState.setLaunchAtLogin($0) }
                ))

                Toggle("동작 실행 시 화면 상단 알림(HUD) 표시", isOn: $appState.settings.showToastFeedback)
            }

            Section("영역 크기 및 반응 감도") {
                ZoneGeometryPreviewView()

                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text("모서리(Edge) 인식 길이")
                        Spacer()
                        Text("\(Int((appState.settings.edgeLengthRatio * 100).rounded()))%")
                            .monospacedDigit()
                            .foregroundStyle(.secondary)
                    }
                    Slider(value: $appState.settings.edgeLengthRatio, in: 0.15...0.90, step: 0.05)
                    Text("각 모서리 중앙에서 인식할 길이 비율입니다. 비율을 줄이면 꼭짓점으로 이동할 때 모서리가 먼저 작동하는 현상을 방지합니다.")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                }

                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text("모서리(Edge) 감지 두께")
                        Spacer()
                        Text("\(Int(appState.settings.edgeThickness)) pt")
                            .monospacedDigit()
                            .foregroundStyle(.secondary)
                    }
                    Slider(value: $appState.settings.edgeThickness, in: 1...20, step: 1)
                }

                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text("꼭짓점(Corner) 영역 크기")
                        Spacer()
                        Text("\(Int(appState.settings.cornerSize)) pt")
                            .monospacedDigit()
                            .foregroundStyle(.secondary)
                    }
                    Slider(value: $appState.settings.cornerSize, in: 12...160, step: 4)
                    Text("각 꼭짓점의 정사각형 감지 크기입니다. 기본 권장값은 60 pt입니다.")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                }

                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text("반응 지연 시간 (실수 방지)")
                        Spacer()
                        Text("\(appState.settings.dwellTimeMs) ms")
                            .monospacedDigit()
                            .foregroundStyle(.secondary)
                    }
                    Slider(
                        value: Binding(
                            get: { Double(appState.settings.dwellTimeMs) },
                            set: { appState.settings.dwellTimeMs = Int($0.rounded()) }
                        ),
                        in: 0...1000,
                        step: 20
                    )
                    Text("0 ms는 모서리에 닿자마자 즉시 실행됩니다. (기본값: 0 ms)")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                }
            }

            Section("동작 방식 및 다중 모니터") {
                Toggle("모서리 진입 시점부터 키 조합이 눌려 있어야 작동", isOn: $appState.settings.requireEntryWithModifiers)
                Text("켜두면 커서가 이미 모서리에 있을 때 단축키(예: ⌘W)를 눌러도 오작동하지 않습니다.")
                    .font(.caption)
                    .foregroundStyle(.secondary)

                Toggle("다중 모니터 공유 경계 무시", isOn: $appState.settings.ignoreSharedMonitorEdges)
                Text("켜두면 연결된 다른 모니터로 커서를 넘길 때 경계선에서 오작동하지 않습니다.")
                    .font(.caption)
                    .foregroundStyle(.secondary)
            }

            Section("권한 및 설정 파일") {
                accessibilityBanner

                HStack {
                    VStack(alignment: .leading, spacing: 2) {
                        Text("설정 파일 위치")
                            .font(.subheadline)
                        Text(appState.configFileURL.path)
                            .font(.caption)
                            .foregroundStyle(.secondary)
                            .textSelection(.enabled)
                    }
                    Spacer()
                    Button("Finder에서 보기") {
                        NSWorkspace.shared.activateFileViewerSelecting([appState.configFileURL])
                    }
                }
            }
        }
        .formStyle(.grouped)
        .padding(.vertical, 4)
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
