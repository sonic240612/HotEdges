import AppKit
import HotEdgesDomain
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate {
    var onLaunch: (() -> Void)?
    var onTerminate: (() -> Void)?

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        onLaunch?()
    }

    func applicationWillTerminate(_ notification: Notification) {
        onTerminate?()
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool {
        false
    }
}

@main
struct HotEdgesApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) private var appDelegate
    @StateObject private var appState: AppState
    private let settingsWindow: SettingsWindowController

    init() {
        let state = AppState()
        let windowController = SettingsWindowController(appState: state)
        _appState = StateObject(wrappedValue: state)
        self.settingsWindow = windowController

        appDelegate.onLaunch = { [weak state, weak windowController] in
            Task { @MainActor in
                guard let state else { return }
                state.refreshAccessibilityStatus()

                let openedSettings = state.settings.rules.isEmpty
                if openedSettings {
                    windowController?.show()
                }

                if !state.isAccessibilityTrusted {
                    state.requestAccessibilityPermission()
                    if !openedSettings {
                        Self.presentAccessibilityAlert(state: state)
                    }
                }
            }
        }
        appDelegate.onTerminate = { [weak state] in
            Task { @MainActor in
                state?.flushPendingSave()
            }
        }
    }

    var body: some Scene {
        MenuBarExtra {
            menuContent
        } label: {
            Image(systemName: appState.settings.isEnabled ? "cursorarrow.rays" : "cursorarrow")
                .help("HotEdges")
        }
    }

    @ViewBuilder
    private var menuContent: some View {
        Toggle("HotEdges 활성화", isOn: $appState.settings.isEnabled)

        Divider()

        let activeRules = appState.settings.rules.filter(\.isEnabled)
        if activeRules.isEmpty {
            Text("활성화된 규칙 없음")
                .foregroundStyle(.secondary)
            Button("추천 프리셋 적용") {
                appState.applyRecommendedPreset()
            }
        } else {
            ForEach(ScreenZone.allCases) { zone in
                let zoneRules = activeRules.filter { $0.zone == zone }
                if !zoneRules.isEmpty {
                    Menu("\(zone.shortTitle) (\(zoneRules.count))") {
                        ForEach(zoneRules) { rule in
                            Button {
                                appState.testRule(rule)
                            } label: {
                                Text("\(rule.modifiers.isEmpty ? "항상" : rule.modifiers.symbols) → \(rule.displayLabel)")
                            }
                        }
                        Divider()
                        Button("이 영역 편집...") {
                            appState.selectedZone = zone
                            settingsWindow.show()
                        }
                    }
                }
            }
        }

        Divider()

        if !appState.isAccessibilityTrusted {
            Button("손쉬운 사용 권한 설정...") {
                appState.requestAccessibilityPermission()
                appState.openAccessibilitySettings()
            }
        }

        Button("설정 열기...") {
            settingsWindow.show()
        }
        .keyboardShortcut(",", modifiers: .command)

        Divider()

        Button("종료") {
            NSApp.terminate(nil)
        }
        .keyboardShortcut("q", modifiers: .command)
    }

    @MainActor
    private static func presentAccessibilityAlert(state: AppState) {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = "손쉬운 사용 권한이 필요합니다"
        alert.informativeText = """
        단축키 전송, 데스크탑 이동, 알림 센터 열기 기능을 사용하려면 시스템 설정 → 개인정보 보호 및 보안 → 손쉬운 사용에서 HotEdges를 허용해 주세요.

        권한을 부여한 뒤에는 반드시 HotEdges 앱을 재시작해야 정상적으로 적용됩니다. (앱을 새로 빌드하거나 업데이트했다면 기존 항목을 목록에서 제거(-)한 뒤 다시 추가하고 재시작해 주세요.)
        """
        alert.addButton(withTitle: "설정 열기")
        alert.addButton(withTitle: "나중에")

        if alert.runModal() == .alertFirstButtonReturn {
            state.openAccessibilitySettings()
        }
    }
}
