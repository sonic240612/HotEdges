import AppKit
import CoreGraphics
import HotEdgesCore

extension ModifierSet {
    init(nsFlags: NSEvent.ModifierFlags) {
        var set = ModifierSet()
        if nsFlags.contains(.command) { set.insert(.command) }
        if nsFlags.contains(.control) { set.insert(.control) }
        if nsFlags.contains(.option)  { set.insert(.option) }
        if nsFlags.contains(.shift)   { set.insert(.shift) }
        self = set
    }

    init(cgFlags: CGEventFlags) {
        var set = ModifierSet()
        if cgFlags.contains(.maskCommand)   { set.insert(.command) }
        if cgFlags.contains(.maskControl)   { set.insert(.control) }
        if cgFlags.contains(.maskAlternate) { set.insert(.option) }
        if cgFlags.contains(.maskShift)     { set.insert(.shift) }
        self = set
    }
}

@MainActor
final class HotEdgesMonitor {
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
                self?.engine?.reset()
                self?.lastObservedPoint = nil
                self?.lastObservedModifiers = nil
                self?.onActiveHitChanged?(nil)
            }
        }

        syncFallbackTimer()
    }

    func updateSettings(_ settings: AppSettings) {
        currentSettings = settings
        if !settings.isEnabled {
            engine?.reset()
            lastObservedPoint = nil
            lastObservedModifiers = nil
            onActiveHitChanged?(nil)
        }
        syncFallbackTimer()
    }

    func stop() {
        stopMonitors()
        engine?.reset()
        engine = nil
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
            let timer = Timer(timeInterval: 0.02, repeats: true) { [weak self] _ in
                MainActor.assumeIsolated {
                    self?.processIfPointerChanged()
                }
            }
            timer.tolerance = 0.005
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
        cachedScreens = NSScreen.screens.enumerated().map { idx, screen in
            let num = (screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.stringValue
            return ScreenDescriptor(id: num ?? "screen-\(idx)", frame: screen.frame)
        }
    }

    private func processIfPointerChanged() {
        let point = NSEvent.mouseLocation
        let modifiers = ModifierSet(cgFlags: CGEventSource.flagsState(.combinedSessionState))
        if point == lastObservedPoint && modifiers == lastObservedModifiers {
            return
        }
        processCurrentPointerState(point: point, modifiers: modifiers)
    }

    private func processCurrentPointerState() {
        let point = NSEvent.mouseLocation
        let modifiers = ModifierSet(cgFlags: CGEventSource.flagsState(.combinedSessionState))
        processCurrentPointerState(point: point, modifiers: modifiers)
    }

    private func processCurrentPointerState(point: CGPoint, modifiers: ModifierSet) {
        lastObservedPoint = point
        lastObservedModifiers = modifiers

        // Ignore while dragging/holding mouse buttons (prevents interfering with window snapping/tiling).
        guard NSEvent.pressedMouseButtons == 0 else {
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
