import Foundation
import HotEdgesDomain

/// High-level action dispatcher that depends only on core service abstractions.
public final class DefaultActionExecutor: ActionExecuting, ShortcutsListing {
    private let systemBridge: SystemBridging
    private let keySender: KeyEventSending
    private let hotKeyResolver: SymbolicHotKeyResolving
    private let processRunner: ProcessRunning
    private let appLauncher: ApplicationLaunching
    private let accessibility: AccessibilityServicing

    public init(
        systemBridge: SystemBridging = MacSystemBridge(),
        keySender: KeyEventSending = MacKeyboardEventSender(),
        hotKeyResolver: SymbolicHotKeyResolving = MacSymbolicHotKeyResolver(),
        processRunner: ProcessRunning = MacProcessRunner(),
        appLauncher: ApplicationLaunching = MacApplicationLauncher(),
        accessibility: AccessibilityServicing = MacAccessibilityService()
    ) {
        self.systemBridge = systemBridge
        self.keySender = keySender
        self.hotKeyResolver = hotKeyResolver
        self.processRunner = processRunner
        self.appLauncher = appLauncher
        self.accessibility = accessibility
    }

    public func execute(_ action: ZoneAction) async -> ActionExecutionResult {
        switch action {
        case .system(let systemAction):
            return await executeSystemAction(systemAction)

        case .keyShortcut(let shortcut):
            return await MainActor.run {
                keySender.postKeyShortcut(shortcut)
            }

        case .shellScript(let script, let runInBackground):
            guard let trimmed = script.trimmedNonEmpty else {
                return .fail("쉘 스크립트가 비어 있습니다.")
            }
            return await processRunner.run(
                executable: PlatformConstants.Executables.zsh,
                arguments: ["-lc", trimmed],
                waitForExit: !runInBackground
            )

        case .openApp(let path, let name):
            return await MainActor.run {
                appLauncher.openApplication(path: path, name: name)
            }

        case .appleShortcut(let name, let input):
            guard let trimmed = name.trimmedNonEmpty else {
                return .fail("단축어 이름이 비어 있습니다.")
            }
            return await runAppleShortcut(name: trimmed, input: input)

        case .appleScript(let script):
            guard let trimmed = script.trimmedNonEmpty else {
                return .fail("AppleScript가 비어 있습니다.")
            }
            return await processRunner.run(
                executable: PlatformConstants.Executables.osascript,
                arguments: ["-e", trimmed],
                waitForExit: true
            )

        case .openURL(let urlString):
            return await MainActor.run {
                appLauncher.openURLOrPath(urlString)
            }
        }
    }

    public func fetchAvailableShortcuts() async -> [String] {
        await processRunner.runCapturingOutput(
            executable: PlatformConstants.Executables.shortcuts,
            arguments: ["list"]
        )
    }

    // MARK: - System Actions

    private func executeSystemAction(_ action: SystemAction) async -> ActionExecutionResult {
        switch action {
        case .missionControl:
            if systemBridge.sendDockNotification(PlatformConstants.DockNotifications.missionControl) {
                return .ok()
            }
            return await MainActor.run {
                appLauncher.openApplication(path: PlatformConstants.AppPaths.missionControl, name: "Mission Control")
            }

        case .applicationWindows:
            return systemBridge.sendDockNotification(PlatformConstants.DockNotifications.applicationWindows)
                ? .ok()
                : .fail("응용 프로그램 윈도우를 열 수 없습니다.")

        case .showDesktop:
            return systemBridge.sendDockNotification(PlatformConstants.DockNotifications.showDesktop)
                ? .ok()
                : .fail("데스크톱 보기를 실행할 수 없습니다.")

        case .moveLeftSpace:
            return await triggerSpaceSwitch(
                symbolicHotKeyID: PlatformConstants.SymbolicHotKeys.moveLeftSpaceID,
                defaultKeyCode: PlatformConstants.KeyCodes.leftArrow
            )

        case .moveRightSpace:
            return await triggerSpaceSwitch(
                symbolicHotKeyID: PlatformConstants.SymbolicHotKeys.moveRightSpaceID,
                defaultKeyCode: PlatformConstants.KeyCodes.rightArrow
            )

        case .launchpad:
            if FileManager.default.fileExists(atPath: PlatformConstants.AppPaths.apps) {
                return await MainActor.run {
                    appLauncher.openApplication(path: PlatformConstants.AppPaths.apps, name: "Apps")
                }
            }
            if systemBridge.sendDockNotification(PlatformConstants.DockNotifications.launchpadToggle) {
                return .ok()
            }
            return await MainActor.run {
                appLauncher.openApplication(path: PlatformConstants.AppPaths.launchpad, name: "Launchpad")
            }

        case .notificationCenter:
            return await MainActor.run {
                systemBridge.toggleNotificationCenter()
            }

        case .lockScreen:
            if systemBridge.lockScreenImmediately() {
                return .ok()
            }
            return await MainActor.run {
                keySender.postKeyShortcut(
                    KeyShortcut(
                        keyCode: PlatformConstants.KeyCodes.q,
                        modifiers: [.control, .command],
                        keyDisplay: "Q"
                    )
                )
            }

        case .displaySleep:
            return await processRunner.run(
                executable: PlatformConstants.Executables.pmset,
                arguments: ["displaysleepnow"],
                waitForExit: false
            )

        case .screenSaver:
            return await MainActor.run {
                appLauncher.openApplication(path: PlatformConstants.AppPaths.screenSaverEngine, name: "ScreenSaverEngine")
            }

        case .quickNote:
            return await MainActor.run {
                let openResult = appLauncher.openURLOrPath(PlatformConstants.URLs.quickNote)
                if openResult.success {
                    return openResult
                }
                return appLauncher.openApplication(path: PlatformConstants.AppPaths.notes, name: "Notes")
            }

        case .toggleDarkMode:
            return await processRunner.run(
                executable: PlatformConstants.Executables.osascript,
                arguments: ["-e", PlatformConstants.Scripts.toggleDarkMode],
                waitForExit: true
            )

        case .screenshotInteractive:
            return await processRunner.run(
                executable: PlatformConstants.Executables.screencapture,
                arguments: ["-i", "-c"],
                waitForExit: false
            )

        case .screenshotApp:
            return await MainActor.run {
                appLauncher.openApplication(path: PlatformConstants.AppPaths.screenshot, name: "Screenshot")
            }

        case .mediaPlayPause:
            return await MainActor.run { keySender.postMediaKey(PlatformConstants.MediaKeys.playPause) }
        case .mediaNext:
            return await MainActor.run { keySender.postMediaKey(PlatformConstants.MediaKeys.next) }
        case .mediaPrevious:
            return await MainActor.run { keySender.postMediaKey(PlatformConstants.MediaKeys.previous) }
        case .volumeMute:
            return await MainActor.run { keySender.postMediaKey(PlatformConstants.MediaKeys.mute) }
        case .volumeUp:
            return await MainActor.run { keySender.postMediaKey(PlatformConstants.MediaKeys.soundUp) }
        case .volumeDown:
            return await MainActor.run { keySender.postMediaKey(PlatformConstants.MediaKeys.soundDown) }
        }
    }

    private func triggerSpaceSwitch(symbolicHotKeyID: Int32, defaultKeyCode: UInt16) async -> ActionExecutionResult {
        let isTrusted = await MainActor.run { accessibility.isTrusted() }
        guard isTrusted else {
            return .accessibilityRequired("데스크탑 이동에는 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }

        let resolved = hotKeyResolver.resolve(
            id: symbolicHotKeyID,
            defaultKeyCode: defaultKeyCode,
            defaultFlags: PlatformConstants.SymbolicHotKeys.defaultArrowSpaceFlags
        )

        guard resolved.enabled else {
            return .fail("시스템 설정(키보드 → 단축키 → Mission Control)에서 데스크탑 이동 단축키가 꺼져 있습니다.")
        }

        return await keySender.postRawKeyCombo(keyCode: resolved.keyCode, rawFlags: resolved.rawFlags)
    }

    private func runAppleShortcut(name: String, input: String) async -> ActionExecutionResult {
        var args = ["run", name]
        var tempURL: URL?
        if let trimmedInput = input.trimmedNonEmpty {
            let fileName = "\(PlatformConstants.TempFiles.shortcutInputPrefix)\(UUID().uuidString).\(PlatformConstants.TempFiles.shortcutInputExtension)"
            let file = FileManager.default.temporaryDirectory.appendingPathComponent(fileName)
            try? trimmedInput.write(to: file, atomically: true, encoding: .utf8)
            tempURL = file
            args.append(contentsOf: ["--input-path", file.path])
        }
        let result = await processRunner.run(
            executable: PlatformConstants.Executables.shortcuts,
            arguments: args,
            waitForExit: true
        )
        if let tempURL {
            try? FileManager.default.removeItem(at: tempURL)
        }
        return result
    }
}
