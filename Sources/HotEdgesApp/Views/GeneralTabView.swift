import HotEdgesDomain
import SwiftUI

struct GeneralTabView: View {
    @EnvironmentObject private var appState: AppState

    var body: some View {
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

                LabeledSliderRow(
                    title: "모서리(Edge) 인식 길이",
                    valueText: "\(Int((appState.settings.edgeLengthRatio * 100).rounded()))%",
                    value: $appState.settings.edgeLengthRatio,
                    in: SettingsRanges.edgeLengthRatio,
                    step: SettingsRanges.edgeLengthRatioStep,
                    description: "각 모서리 중앙에서 인식할 길이 비율입니다. 비율을 줄이면 꼭짓점으로 이동할 때 모서리가 먼저 작동하는 현상을 방지합니다."
                )

                LabeledSliderRow(
                    title: "모서리(Edge) 감지 두께",
                    valueText: "\(Int(appState.settings.edgeThickness)) pt",
                    value: $appState.settings.edgeThickness,
                    in: SettingsRanges.edgeThickness,
                    step: SettingsRanges.edgeThicknessStep
                )

                LabeledSliderRow(
                    title: "꼭짓점(Corner) 영역 크기",
                    valueText: "\(Int(appState.settings.cornerSize)) pt",
                    value: $appState.settings.cornerSize,
                    in: SettingsRanges.cornerSize,
                    step: SettingsRanges.cornerSizeStep,
                    description: "각 꼭짓점의 정사각형 감지 크기입니다. 기본 권장값은 \(Int(AppDefaults.cornerSize)) pt입니다."
                )

                LabeledSliderRow(
                    title: "반응 지연 시간 (실수 방지)",
                    valueText: "\(appState.settings.dwellTimeMs) ms",
                    value: Binding(
                        get: { Double(appState.settings.dwellTimeMs) },
                        set: { appState.settings.dwellTimeMs = Int($0.rounded()) }
                    ),
                    in: SettingsRanges.dwellTimeMs,
                    step: SettingsRanges.dwellTimeMsStep,
                    description: "0 ms는 모서리에 닿자마자 즉시 실행됩니다. (기본값: \(AppDefaults.dwellTimeMs) ms)"
                )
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
                AccessibilityBannerView()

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
                        appState.revealConfigFile()
                    }
                }
            }
        }
        .formStyle(.grouped)
        .padding(.vertical, 4)
    }
}
