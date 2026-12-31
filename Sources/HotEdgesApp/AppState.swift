import AppKit
import Combine
import Foundation
import HotEdgesDomain
import HotEdgesPlatform

@MainActor
final class AppState: ObservableObject {
    private struct OverlayGeometryKey: Equatable {
        let visible: Bool
        let cornerSize: Double
        let edgeThickness: Double
        let edgeLengthRatio: Double
        let ignoreSharedMonitorEdges: Bool
    }

    @Published var settings: AppSettings {
        didSet {
            monitor.updateSettings(settings)
            scheduleDebouncedSave()
            updateZoneOverlayIfNeeded()
        }
    }

    @Published var selectedZone: ScreenZone = .topEdge
    @Published var isAccessibilityTrusted: Bool
    @Published var accessibilityNeedsManualEnable: Bool = false
    @Published var availableShortcuts: [String] = []
    @Published var showZoneOverlayOnScreen: Bool = false {
        didSet {
            updateZoneOverlayIfNeeded()
        }
    }

    let runtimeState: RuntimeMonitorState

    private let store: ConfigStoring
    private let monitor: PointerMonitoring
    private let actionExecutor: ActionExecuting
    private let shortcutsListing: ShortcutsListing
    private let accessibilityService: AccessibilityServicing
    private let launchAtLoginService: LaunchAtLoginServicing
    private let toastController: ToastPresenting
    private let overlayController: ZoneOverlayPresenting
    private let screenProvider: ScreenProviding
    private let fileRevealer: FileRevealing
    private let saveDebounceMs: Int

    private var axTimer: Timer?
    private var axDistributedObserver: NSObjectProtocol?
    private var appActiveObserver: NSObjectProtocol?
    private var pendingSaveTask: Task<Void, Never>?
    private var pendingAXRecheckTask: Task<Void, Never>?
    private var hasUnsavedChanges: Bool = false
    private var lastOverlayKey: OverlayGeometryKey?

    init(
        store: ConfigStoring = ConfigStore(),
        monitor: PointerMonitoring? = nil,
        actionExecutor: ActionExecuting = ActionExecutor.shared,
        shortcutsListing: ShortcutsListing = ActionExecutor.shared,
        accessibilityService: AccessibilityServicing = MacAccessibilityService(),
        launchAtLoginService: LaunchAtLoginServicing = MacLaunchAtLoginService(),
        toastController: ToastPresenting? = nil,
        overlayController: ZoneOverlayPresenting? = nil,
        screenProvider: ScreenProviding = MacScreenProvider(),
        inputReader: InputStateReading = MacInputStateReader(),
        fileRevealer: FileRevealing = MacFileRevealer(),
        runtimeState: RuntimeMonitorState? = nil,
        saveDebounceMs: Int = UIConstants.Timing.configSaveDebounceMs,
        enableBackgroundWatchers: Bool = true
    ) {
        let resolvedMonitor = monitor ?? HotEdgesMonitor(screenProvider: screenProvider, inputReader: inputReader)
        let resolvedRuntime = runtimeState ?? RuntimeMonitorState()
        self.store = store
        self.monitor = resolvedMonitor
        self.actionExecutor = actionExecutor
        self.shortcutsListing = shortcutsListing
        self.accessibilityService = accessibilityService
        self.launchAtLoginService = launchAtLoginService
        self.toastController = toastController ?? ToastPanelController(
            screenProvider: screenProvider,
            inputReader: inputReader
        )
        self.overlayController = overlayController ?? ZoneOverlayWindowController(screenProvider: screenProvider)
        self.screenProvider = screenProvider
        self.fileRevealer = fileRevealer
        self.runtimeState = resolvedRuntime
        self.saveDebounceMs = max(0, saveDebounceMs)

        let loadResult = store.loadWithReport()
        self.settings = loadResult.settings
        self.isAccessibilityTrusted = accessibilityService.isTrusted()
        if let loadError = loadResult.errorMessage {
            resolvedRuntime.lastActionStatus = loadError
        }

        resolvedMonitor.onRuleTriggered = { [weak self] rule, _ in
            self?.executeRule(rule)
        }
        resolvedMonitor.onActiveHitChanged = { [weak self] hit in
            self?.runtimeState.activeHit = hit
        }
        resolvedMonitor.start(settings: settings)

        if enableBackgroundWatchers {
            refreshAccessibilityStatus()
            startAccessibilityWatcher()
            Task {
                await reloadShortcutsList()
            }
        }
    }

    var primaryScreenSize: CGSize {
        screenProvider.primaryScreenSize()
    }

    var configFileURL: URL {
        store.configURL
    }

    func refreshAccessibilityStatus() {
        let trusted = accessibilityService.isTrusted()
        isAccessibilityTrusted = trusted
        if trusted {
            accessibilityNeedsManualEnable = false
        }
    }

    func requestAccessibilityPermission() {
        accessibilityService.requestPermission()
        refreshAccessibilityStatus()

        pendingAXRecheckTask?.cancel()
        pendingAXRecheckTask = Task { [weak self] in
            do {
                try await Task.sleep(for: .milliseconds(UIConstants.Timing.accessibilityPromptCheckDelayMs))
            } catch {
                return
            }
            guard let self, !Task.isCancelled else { return }
            self.refreshAccessibilityStatus()
            if !self.isAccessibilityTrusted {
                self.accessibilityNeedsManualEnable = true
            }
        }
    }

    func openAccessibilitySettings() {
        accessibilityService.openSettings()
    }

    func relaunchApplication() {
        flushPendingSave()
        let config = NSWorkspace.OpenConfiguration()
        config.createsNewApplicationInstance = true
        NSWorkspace.shared.openApplication(at: Bundle.main.bundleURL, configuration: config) { _, error in
            guard error == nil else { return }
            DispatchQueue.main.async {
                NSApp.terminate(nil)
            }
        }
    }

    func revealConfigFile() {
        fileRevealer.reveal(store.configURL)
    }

    func reloadShortcutsList() async {
        availableShortcuts = await shortcutsListing.fetchAvailableShortcuts()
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
        settings.rules = AppDefaults.recommendedPresetRules()
    }

    func clearAllRules() {
        settings.rules.removeAll()
    }

    func testRule(_ rule: ZoneRule) {
        executeRule(rule)
    }

    func setLaunchAtLogin(_ enabled: Bool) {
        settings.launchAtLogin = enabled
        do {
            try launchAtLoginService.setEnabled(enabled)
        } catch {
            runtimeState.lastActionStatus = "로그인 시 자동 실행 설정 실패: \(error.localizedDescription)"
        }
    }

    func updateZoneOverlay() {
        lastOverlayKey = currentOverlayKey()
        overlayController.update(visible: showZoneOverlayOnScreen, settings: settings)
    }

    func flushPendingSave() {
        pendingSaveTask?.cancel()
        pendingSaveTask = nil
        guard hasUnsavedChanges else { return }
        persistSettingsNow()
    }

    private func currentOverlayKey() -> OverlayGeometryKey {
        OverlayGeometryKey(
            visible: showZoneOverlayOnScreen,
            cornerSize: settings.cornerSize,
            edgeThickness: settings.edgeThickness,
            edgeLengthRatio: settings.edgeLengthRatio,
            ignoreSharedMonitorEdges: settings.ignoreSharedMonitorEdges
        )
    }

    private func updateZoneOverlayIfNeeded() {
        let key = currentOverlayKey()
        guard key != lastOverlayKey else { return }
        lastOverlayKey = key
        overlayController.update(visible: showZoneOverlayOnScreen, settings: settings)
    }

    private func executeRule(_ rule: ZoneRule) {
        let modLabel = rule.modifiers.isEmpty ? "" : "\(rule.modifiers.symbols) "
        let zoneLabel = "\(modLabel)\(rule.zone.shortTitle)"

        Task {
            let result = await actionExecutor.execute(rule.action)
            if result.success {
                runtimeState.lastActionStatus = "\(zoneLabel) → \(rule.displayLabel)"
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
                runtimeState.lastActionStatus = "오류: \(errMsg)"
                if result.requiresAccessibility {
                    isAccessibilityTrusted = false
                    accessibilityNeedsManualEnable = true
                }
                if settings.showToastFeedback || result.requiresAccessibility {
                    toastController.show(
                        title: result.requiresAccessibility ? "손쉬운 사용 권한 필요" : "실행 오류",
                        subtitle: errMsg,
                        iconName: result.requiresAccessibility ? "exclamationmark.shield.fill" : "exclamationmark.triangle.fill",
                        isError: true
                    )
                }
            }
        }
    }

    private func scheduleDebouncedSave() {
        hasUnsavedChanges = true
        pendingSaveTask?.cancel()
        pendingSaveTask = nil

        if saveDebounceMs == 0 {
            persistSettingsNow()
            return
        }

        let delayMs = saveDebounceMs
        pendingSaveTask = Task { [weak self] in
            do {
                try await Task.sleep(for: .milliseconds(delayMs))
            } catch {
                return
            }
            guard let self, !Task.isCancelled else { return }
            self.pendingSaveTask = nil
            self.persistSettingsNow()
        }
    }

    private func persistSettingsNow() {
        hasUnsavedChanges = false
        do {
            try store.save(settings)
        } catch {
            runtimeState.lastActionStatus = "설정 저장 실패: \(error.localizedDescription)"
        }
    }

    private func startAccessibilityWatcher() {
        axTimer = Timer.scheduledTimer(
            withTimeInterval: UIConstants.Timing.accessibilityPollInterval,
            repeats: true
        ) { [weak self] _ in
            Task { @MainActor [weak self] in
                self?.refreshAccessibilityStatus()
            }
        }

        axDistributedObserver = DistributedNotificationCenter.default().addObserver(
            forName: NSNotification.Name(PlatformConstants.Accessibility.distributedNotificationName),
            object: nil,
            queue: .main
        ) { [weak self] _ in
            Task { @MainActor [weak self] in
                try? await Task.sleep(for: .milliseconds(UIConstants.Timing.accessibilityNotificationSettleMs))
                self?.refreshAccessibilityStatus()
            }
        }

        appActiveObserver = NotificationCenter.default.addObserver(
            forName: NSApplication.didBecomeActiveNotification,
            object: nil,
            queue: .main
        ) { [weak self] _ in
            Task { @MainActor [weak self] in
                self?.refreshAccessibilityStatus()
            }
        }
    }
}
