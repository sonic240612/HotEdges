import AppKit
import CoreGraphics
import HotEdgesDomain
import HotEdgesPlatform

@MainActor
final class HotEdgesMonitor: PointerMonitoring {
    private let screenProvider: ScreenProviding
    private let inputReader: InputStateReading

    private var globalMonitor: Any?
    private var localMonitor: Any?
    private var screenObserver: NSObjectProtocol?
    private var fallbackTimer: Timer?
    private var engine: ZoneTriggerEngine?

    private var currentSettings: AppSettings = AppSettings()
    private var cachedScreens: [ScreenDescriptor] = []
    private var lastObservedPoint: CGPoint?
    private var lastObservedModifiers: ModifierSet?

    var onRuleTriggered: ((ZoneRule, ZoneHit) -> Void)?
    var onActiveHitChanged: ((ZoneHit?) -> Void)?

    init(
        screenProvider: ScreenProviding = MacScreenProvider(),
        inputReader: InputStateReading = MacInputStateReader()
    ) {
        self.screenProvider = screenProvider
        self.inputReader = inputReader
    }

    func start(settings: AppSettings) {
        currentSettings = settings
        refreshScreens()

        engine = ZoneTriggerEngine { [weak self] rule, hit in
            self?.onRuleTriggered?(rule, hit)
        }

        stopMonitors()

        let mask: NSEvent.EventTypeMask = [.mouseMoved, .flagsChanged]

        globalMonitor = NSEvent.addGlobalMonitorForEvents(matching: mask) { [weak self] _ in
            self?.dispatchPointerUpdate()
        }

        localMonitor = NSEvent.addLocalMonitorForEvents(matching: mask) { [weak self] event in
            self?.dispatchPointerUpdate()
            return event
        }

        screenObserver = NotificationCenter.default.addObserver(
            forName: NSApplication.didChangeScreenParametersNotification,
            object: nil,
            queue: .main
        ) { [weak self] _ in
            Task { @MainActor [weak self] in
                self?.refreshScreens()
                self?.resetState()
            }
        }

        syncFallbackTimer()
    }

    func updateSettings(_ settings: AppSettings) {
        currentSettings = settings
        if !settings.isEnabled {
            resetState()
        }
        syncFallbackTimer()
    }

    func stop() {
        stopMonitors()
        engine?.reset()
        engine = nil
    }

    private func resetState() {
        engine?.reset()
        lastObservedPoint = nil
        lastObservedModifiers = nil
        onActiveHitChanged?(nil)
    }

    private func stopMonitors() {
        fallbackTimer?.invalidate()
        fallbackTimer = nil
        if let globalMonitor {
            NSEvent.removeMonitor(globalMonitor)
            self.globalMonitor = nil
        }
        if let localMonitor {
            NSEvent.removeMonitor(localMonitor)
            self.localMonitor = nil
        }
        if let screenObserver {
            NotificationCenter.default.removeObserver(screenObserver)
            self.screenObserver = nil
        }
    }

    /// Lightweight 50 Hz fallback so pointer movement & modifier changes are still tracked
    /// immediately during Mission Control, Space transitions, or open menus where NSEvent global
    /// monitors may pause delivery.
    private func syncFallbackTimer() {
        let shouldRun = currentSettings.isEnabled && currentSettings.rules.contains(where: \.isEnabled)
        if shouldRun, fallbackTimer == nil {
            let timer = Timer(
                timeInterval: UIConstants.Timing.monitorFallbackInterval,
                repeats: true
            ) { [weak self] _ in
                MainActor.assumeIsolated {
                    self?.processIfPointerChanged()
                }
            }
            timer.tolerance = UIConstants.Timing.monitorFallbackTolerance
            RunLoop.main.add(timer, forMode: .common)
            fallbackTimer = timer
        } else if !shouldRun, let fallbackTimer {
            fallbackTimer.invalidate()
            self.fallbackTimer = nil
        }
    }

    private nonisolated func dispatchPointerUpdate() {
        if Thread.isMainThread {
            MainActor.assumeIsolated {
                self.processCurrentPointerState()
            }
        } else {
            DispatchQueue.main.async { [weak self] in
                self?.processCurrentPointerState()
            }
        }
    }

    private func refreshScreens() {
        cachedScreens = screenProvider.screens()
    }

    private func processIfPointerChanged() {
        let point = inputReader.mouseLocation()
        let modifiers = inputReader.currentModifiers()
        if point == lastObservedPoint && modifiers == lastObservedModifiers {
            return
        }
        processCurrentPointerState(point: point, modifiers: modifiers)
    }

    private func processCurrentPointerState() {
        let point = inputReader.mouseLocation()
        let modifiers = inputReader.currentModifiers()
        processCurrentPointerState(point: point, modifiers: modifiers)
    }

    private func processCurrentPointerState(point: CGPoint, modifiers: ModifierSet) {
        lastObservedPoint = point
        lastObservedModifiers = modifiers

        // Ignore while dragging/holding mouse buttons (prevents interfering with window snapping/tiling).
        guard !inputReader.isAnyMouseButtonPressed() else {
            engine?.reset()
            onActiveHitChanged?(nil)
            return
        }

        if cachedScreens.isEmpty {
            refreshScreens()
        }

        engine?.handlePointerUpdate(
            point: point,
            modifiers: modifiers,
            screens: cachedScreens,
            settings: currentSettings
        )

        onActiveHitChanged?(engine?.currentHit)
    }
}
