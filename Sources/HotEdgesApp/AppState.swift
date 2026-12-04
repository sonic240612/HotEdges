import AppKit
import ApplicationServices
import Combine
import HotEdgesCore
import ServiceManagement
import SwiftUI

@MainActor
final class AppState: ObservableObject {
    @Published var settings: AppSettings {
        didSet {
            monitor.updateSettings(settings)
            persistSettings()
            updateZoneOverlay()
        }
    }

    @Published var selectedZone: ScreenZone = .topEdge
    @Published var activeHit: ZoneHit?
    @Published var isAccessibilityTrusted: Bool = AXIsProcessTrusted()
    @Published var availableShortcuts: [String] = []
    @Published var lastActionStatus: String?
    @Published var showZoneOverlayOnScreen: Bool = false {
        didSet {
            updateZoneOverlay()
        }
    }

    private let store: ConfigStore
    private let monitor = HotEdgesMonitor()
    private let toastController = ToastPanelController()
    private let overlayController = ZoneOverlayWindowController()
    private var axTimer: Timer?

    init(store: ConfigStore = ConfigStore()) {
        self.store = store
        self.settings = store.load()

        monitor.onRuleTriggered = { [weak self] rule, _ in
            self?.executeRule(rule)
        }
        monitor.onActiveHitChanged = { [weak self] hit in
            self?.activeHit = hit
        }
        monitor.start(settings: settings)

        refreshAccessibilityStatus()
        startAccessibilityWatcher()
        Task {
            await reloadShortcutsList()
        }
    }

    func refreshAccessibilityStatus() {
        isAccessibilityTrusted = AXIsProcessTrusted()
    }

    func requestAccessibilityPermission() {
        // Trigger system prompt without blocking Swift concurrency.
        let promptKey = "AXTrustedCheckOptionPrompt" as CFString
        let options = [promptKey: true] as CFDictionary
        _ = AXIsProcessTrustedWithOptions(options)
        refreshAccessibilityStatus()
    }

    func openAccessibilitySettings() {
        if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility") {
            NSWorkspace.shared.open(url)
        }
    }

    func reloadShortcutsList() async {
        availableShortcuts = await ActionExecutor.fetchAvailableShortcuts()
    }

    func rules(for zone: ScreenZone) -> [ZoneRule] {
        settings.rules.filter { $0.zone == zone }
    }

    func upsertRule(_ rule: ZoneRule) {
        if let index = settings.rules.firstIndex(where: { $0.id == rule.id }) {
            settings.rules[index] = rule
        } else {
            settings.rules.append(rule)
        }
    }

    func deleteRule(id: UUID) {
        settings.rules.removeAll { $0.id == id }
    }

    func applyRecommendedPreset() {
        settings.rules = ConfigStore.recommendedPresetRules()
    }

    func clearAllRules() {
        settings.rules.removeAll()
    }

    func testRule(_ rule: ZoneRule) {
        executeRule(rule)
    }

    func setLaunchAtLogin(_ enabled: Bool) {
        settings.launchAtLogin = enabled
        guard Bundle.main.bundleURL.pathExtension == "app" else { return }
        do {
            if enabled {
                try SMAppService.mainApp.register()
            } else {
                try SMAppService.mainApp.unregister()
            }
        } catch {
            lastActionStatus = "로그인 시 자동 실행 설정 실패: \(error.localizedDescription)"
        }
    }

    func updateZoneOverlay() {
        overlayController.update(visible: showZoneOverlayOnScreen, settings: settings)
    }

    var configFileURL: URL {
        store.configURL
    }

    private func executeRule(_ rule: ZoneRule) {
        let modLabel = rule.modifiers.isEmpty ? "" : "\(rule.modifiers.symbols) "
        let zoneLabel = "\(modLabel)\(rule.zone.shortTitle)"

        Task {
            let result = await ActionExecutor.execute(rule.action)
            if result.success {
                lastActionStatus = "\(zoneLabel) → \(rule.displayLabel)"
                if settings.showToastFeedback {
                    toastController.show(
                        title: rule.displayLabel,
                        subtitle: "\(rule.zone.displayName) (\(rule.modifiers.displayString))",
                        iconName: rule.action.iconName,
                        isError: false
                    )
                }
            } else {
                let errMsg = result.message ?? "실행 실패"
                lastActionStatus = "오류: \(errMsg)"
                if settings.showToastFeedback {
                    toastController.show(
                        title: "실행 오류",
                        subtitle: errMsg,
                        iconName: "exclamationmark.triangle.fill",
                        isError: true
                    )
                }
            }
        }
    }

    private func persistSettings() {
        do {
            try store.save(settings)
        } catch {
            lastActionStatus = "설정 저장 실패: \(error.localizedDescription)"
        }
    }

    private func startAccessibilityWatcher() {
        axTimer = Timer.scheduledTimer(withTimeInterval: 2.0, repeats: true) { [weak self] _ in
            Task { @MainActor [weak self] in
                self?.refreshAccessibilityStatus()
            }
        }
    }
}
