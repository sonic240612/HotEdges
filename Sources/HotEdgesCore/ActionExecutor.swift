import AppKit
import ApplicationServices
import CoreGraphics
import Foundation

public struct ActionExecutionResult: Sendable {
    public let success: Bool
    public let message: String?

    public init(success: Bool, message: String? = nil) {
        self.success = success
        self.message = message
    }
}

public enum ActionExecutor {
    private typealias CoreDockSendNotificationFn = @convention(c) (CFString, UnsafeMutableRawPointer?) -> Int32
    private typealias SACLockScreenImmediateFn = @convention(c) () -> Void
    private typealias CGSIsSymbolicHotKeyEnabledFn = @convention(c) (Int32) -> Bool
    private typealias CGSGetSymbolicHotKeyValueFn = @convention(c) (Int32, UnsafeMutablePointer<UInt16>, UnsafeMutablePointer<UInt16>, UnsafeMutablePointer<UInt64>) -> Int32

    public static func execute(_ action: ZoneAction) async -> ActionExecutionResult {
        switch action {
        case .system(let systemAction):
            return await executeSystemAction(systemAction)

        case .keyShortcut(let shortcut):
            return await MainActor.run {
                postKeyShortcut(shortcut)
            }

        case .shellScript(let script, let runInBackground):
            let trimmed = script.trimmingCharacters(in: .whitespacesAndNewlines)
            guard !trimmed.isEmpty else {
                return ActionExecutionResult(success: false, message: "쉘 스크립트가 비어 있습니다.")
            }
            return await runShell(script: trimmed, waitForExit: !runInBackground)

        case .openApp(let path, let name):
            return await MainActor.run {
                openApplication(path: path, name: name)
            }

        case .appleShortcut(let name, let input):
            let trimmed = name.trimmingCharacters(in: .whitespacesAndNewlines)
            guard !trimmed.isEmpty else {
                return ActionExecutionResult(success: false, message: "단축어 이름이 비어 있습니다.")
            }
            return await runAppleShortcut(name: trimmed, input: input)

        case .appleScript(let script):
            let trimmed = script.trimmingCharacters(in: .whitespacesAndNewlines)
            guard !trimmed.isEmpty else {
                return ActionExecutionResult(success: false, message: "AppleScript가 비어 있습니다.")
            }
            return await runProcess(executable: "/usr/bin/osascript", arguments: ["-e", trimmed], waitForExit: true)

        case .openURL(let urlString):
            return await MainActor.run {
                openURLOrPath(urlString)
            }
        }
    }

    // MARK: - System Actions

    private static func executeSystemAction(_ action: SystemAction) async -> ActionExecutionResult {
        switch action {
        case .missionControl:
            if sendDockNotification("com.apple.expose.awake") {
                return ActionExecutionResult(success: true)
            }
            return await MainActor.run {
                openApplication(path: "/System/Applications/Mission Control.app", name: "Mission Control")
            }

        case .applicationWindows:
            if sendDockNotification("com.apple.expose.front.awake") {
                return ActionExecutionResult(success: true)
            }
            return ActionExecutionResult(success: false, message: "응용 프로그램 윈도우를 열 수 없습니다.")

        case .showDesktop:
            if sendDockNotification("com.apple.showdesktop.awake") {
                return ActionExecutionResult(success: true)
            }
            return ActionExecutionResult(success: false, message: "데스크톱 보기를 실행할 수 없습니다.")

        case .moveLeftSpace:
            return await triggerSpaceSwitch(symbolicHotKeyID: 79, defaultKeyCode: 123)

        case .moveRightSpace:
            return await triggerSpaceSwitch(symbolicHotKeyID: 81, defaultKeyCode: 124)

        case .launchpad:
            if FileManager.default.fileExists(atPath: "/System/Applications/Apps.app") {
                return await MainActor.run {
                    openApplication(path: "/System/Applications/Apps.app", name: "Apps")
                }
            }
            if sendDockNotification("com.apple.launchpad.toggle") {
                return ActionExecutionResult(success: true)
            }
            return await MainActor.run {
                openApplication(path: "/System/Applications/Launchpad.app", name: "Launchpad")
            }

        case .notificationCenter:
            return await MainActor.run {
                toggleNotificationCenterViaAccessibility()
            }

        case .lockScreen:
            if lockScreenImmediately() {
                return ActionExecutionResult(success: true)
            }
            return await MainActor.run {
                postKeyShortcut(KeyShortcut(keyCode: 12, modifiers: [.control, .command], keyDisplay: "Q"))
            }

        case .displaySleep:
            return await runProcess(executable: "/usr/bin/pmset", arguments: ["displaysleepnow"], waitForExit: false)

        case .screenSaver:
            return await MainActor.run {
                openApplication(path: "/System/Library/CoreServices/ScreenSaverEngine.app", name: "ScreenSaverEngine")
            }

        case .quickNote:
            return await MainActor.run {
                if let url = URL(string: "applenotes:quicknote"), NSWorkspace.shared.open(url) {
                    return ActionExecutionResult(success: true)
                }
                return openApplication(path: "/System/Applications/Notes.app", name: "Notes")
            }

        case .toggleDarkMode:
            let script = """
            tell application "System Events"
                tell appearance preferences
                    set dark mode to not dark mode
                end tell
            end tell
            """
            return await runProcess(executable: "/usr/bin/osascript", arguments: ["-e", script], waitForExit: true)

        case .screenshotInteractive:
            return await runProcess(executable: "/usr/sbin/screencapture", arguments: ["-i", "-c"], waitForExit: false)

        case .screenshotApp:
            return await MainActor.run {
                openApplication(path: "/System/Applications/Utilities/Screenshot.app", name: "Screenshot")
            }

        case .mediaPlayPause:
            return await MainActor.run { postMediaKey(16) } // NX_KEYTYPE_PLAY
        case .mediaNext:
            return await MainActor.run { postMediaKey(17) } // NX_KEYTYPE_NEXT
        case .mediaPrevious:
            return await MainActor.run { postMediaKey(18) } // NX_KEYTYPE_PREVIOUS
        case .volumeMute:
            return await MainActor.run { postMediaKey(7) }  // NX_KEYTYPE_MUTE
        case .volumeUp:
            return await MainActor.run { postMediaKey(0) }  // NX_KEYTYPE_SOUND_UP
        case .volumeDown:
            return await MainActor.run { postMediaKey(1) }  // NX_KEYTYPE_SOUND_DOWN
        }
    }

    // MARK: - Private macOS Bridges

    private static func sendDockNotification(_ name: String) -> Bool {
        let path = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices"
        guard let handle = dlopen(path, RTLD_LAZY),
              let sym = dlsym(handle, "CoreDockSendNotification") else {
            return false
        }
        let fn = unsafeBitCast(sym, to: CoreDockSendNotificationFn.self)
        _ = fn(name as CFString, nil)
        return true
    }

    private static func lockScreenImmediately() -> Bool {
        let path = "/System/Library/PrivateFrameworks/login.framework/Versions/A/login"
        guard let handle = dlopen(path, RTLD_LAZY),
              let sym = dlsym(handle, "SACLockScreenImmediate") else {
            return false
        }
        let fn = unsafeBitCast(sym, to: SACLockScreenImmediateFn.self)
        fn()
        return true
    }

    @MainActor
    private static func toggleNotificationCenterViaAccessibility() -> ActionExecutionResult {
        guard AXIsProcessTrusted() else {
            return ActionExecutionResult(
                success: false,
                message: "알림 센터를 열려면 손쉬운 사용(Accessibility) 권한이 필요합니다."
            )
        }
        guard let controlCenter = NSRunningApplication
            .runningApplications(withBundleIdentifier: "com.apple.controlcenter")
            .first else {
            return ActionExecutionResult(success: false, message: "ControlCenter 프로세스를 찾을 수 없습니다.")
        }

        let appElement = AXUIElementCreateApplication(controlCenter.processIdentifier)
        var menuBarRef: CFTypeRef?
        let err = AXUIElementCopyAttributeValue(appElement, kAXExtrasMenuBarAttribute as CFString, &menuBarRef)
        guard err == .success, let menuBarRef else {
            return ActionExecutionResult(success: false, message: "메뉴 막대 요소에 접근할 수 없습니다.")
        }

        let menuBar = unsafeDowncast(menuBarRef, to: AXUIElement.self)
        var childrenRef: CFTypeRef?
        guard AXUIElementCopyAttributeValue(menuBar, kAXChildrenAttribute as CFString, &childrenRef) == .success,
              let items = childrenRef as? [AXUIElement],
              !items.isEmpty else {
            return ActionExecutionResult(success: false, message: "알림 센터 메뉴 막대 항목을 찾을 수 없습니다.")
        }

        // Look for the clock / notification center extra by identifier, or fall back to the rightmost extra item.
        var targetItem: AXUIElement?
        var rightmostX: CGFloat = -.greatestFiniteMagnitude
        var rightmostItem: AXUIElement?

        for item in items {
            var idRef: CFTypeRef?
            if AXUIElementCopyAttributeValue(item, kAXIdentifierAttribute as CFString, &idRef) == .success,
               let identifier = idRef as? String,
               identifier.localizedCaseInsensitiveContains("clock") || identifier.localizedCaseInsensitiveContains("notification") {
                targetItem = item
                break
            }

            var posRef: CFTypeRef?
            if AXUIElementCopyAttributeValue(item, kAXPositionAttribute as CFString, &posRef) == .success,
               let posVal = posRef {
                var point = CGPoint.zero
                if AXValueGetValue(unsafeDowncast(posVal, to: AXValue.self), .cgPoint, &point),
                   point.x > rightmostX {
                    rightmostX = point.x
                    rightmostItem = item
                }
            }
        }

        guard let itemToPress = targetItem ?? rightmostItem else {
            return ActionExecutionResult(success: false, message: "알림 센터 트리거를 찾지 못했습니다.")
        }

        let pressResult = AXUIElementPerformAction(itemToPress, kAXPressAction as CFString)
        if pressResult == .success {
            return ActionExecutionResult(success: true)
        }
        return ActionExecutionResult(success: false, message: "알림 센터 실행 실패 (AX 오류: \(pressResult.rawValue))")
    }

    // MARK: - Keyboard & Media Events

    private static func triggerSpaceSwitch(
        symbolicHotKeyID: Int32,
        defaultKeyCode: UInt16
    ) async -> ActionExecutionResult {
        let isTrusted = await MainActor.run { AXIsProcessTrusted() }
        guard isTrusted else {
            return ActionExecutionResult(
                success: false,
                message: "데스크탑 이동에는 손쉬운 사용(Accessibility) 권한이 필요합니다."
            )
        }

        let (enabled, keyCode, rawFlags) = resolveSymbolicHotKey(
            id: symbolicHotKeyID,
            defaultKeyCode: defaultKeyCode,
            defaultFlags: 0x840000 // Control (0x40000) + SecondaryFn (0x800000) for arrow keys
        )

        guard enabled else {
            return ActionExecutionResult(
                success: false,
                message: "시스템 설정(키보드 → 단축키 → Mission Control)에서 데스크탑 이동 단축키가 꺼져 있습니다."
            )
        }

        return await postRawKeyCombo(keyCode: keyCode, rawFlags: rawFlags)
    }

    private static func resolveSymbolicHotKey(
        id: Int32,
        defaultKeyCode: UInt16,
        defaultFlags: UInt64
    ) -> (enabled: Bool, keyCode: UInt16, rawFlags: UInt64) {
        let cgPath = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics"
        if let handle = dlopen(cgPath, RTLD_LAZY) {
            if let enabledSym = dlsym(handle, "CGSIsSymbolicHotKeyEnabled") {
                let isEnabledFn = unsafeBitCast(enabledSym, to: CGSIsSymbolicHotKeyEnabledFn.self)
                if !isEnabledFn(id) {
                    return (false, defaultKeyCode, defaultFlags)
                }
            }
            if let valueSym = dlsym(handle, "CGSGetSymbolicHotKeyValue") {
                let getValueFn = unsafeBitCast(valueSym, to: CGSGetSymbolicHotKeyValueFn.self)
                var charCode: UInt16 = 0
                var virtualKey: UInt16 = 0
                var modifiers: UInt64 = 0
                if getValueFn(id, &charCode, &virtualKey, &modifiers) == 0, virtualKey != 0 {
                    return (true, virtualKey, modifiers)
                }
            }
        }

        if let hotKeys = UserDefaults(suiteName: "com.apple.symbolichotkeys")?
            .dictionary(forKey: "AppleSymbolicHotKeys"),
           let entry = hotKeys[String(id)] as? [String: Any] {
            if let enabled = entry["enabled"] as? Bool, !enabled {
                return (false, defaultKeyCode, defaultFlags)
            }
            if let value = entry["value"] as? [String: Any],
               let params = value["parameters"] as? [NSNumber],
               params.count >= 3 {
                return (true, UInt16(params[1].intValue), params[2].uint64Value)
            }
        }

        return (true, defaultKeyCode, defaultFlags)
    }

    @MainActor
    private static func postRawKeyCombo(keyCode: UInt16, rawFlags: UInt64) async -> ActionExecutionResult {
        guard let source = CGEventSource(stateID: .privateState) else {
            return ActionExecutionResult(success: false, message: "CGEventSource 생성 실패")
        }

        let targetFlags = CGEventFlags(rawValue: rawFlags)

        guard let keyDown = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(keyCode), keyDown: true),
              let keyUp = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(keyCode), keyDown: false) else {
            return ActionExecutionResult(success: false, message: "키보드 이벤트 생성 실패")
        }

        keyDown.flags = targetFlags
        keyUp.flags = targetFlags

        keyDown.post(tap: .cghidEventTap)
        try? await Task.sleep(for: .milliseconds(18))
        keyUp.post(tap: .cghidEventTap)

        return ActionExecutionResult(success: true)
    }

    @MainActor
    private static func postKeyShortcut(_ shortcut: KeyShortcut) -> ActionExecutionResult {
        guard AXIsProcessTrusted() else {
            return ActionExecutionResult(
                success: false,
                message: "단축키 전송에는 손쉬운 사용(Accessibility) 권한이 필요합니다."
            )
        }

        guard let source = CGEventSource(stateID: .privateState) else {
            return ActionExecutionResult(success: false, message: "CGEventSource 생성 실패")
        }

        var flags = CGEventFlags()
        if shortcut.modifiers.contains(.command) { flags.insert(.maskCommand) }
        if shortcut.modifiers.contains(.control) { flags.insert(.maskControl) }
        if shortcut.modifiers.contains(.option)  { flags.insert(.maskAlternate) }
        if shortcut.modifiers.contains(.shift)   { flags.insert(.maskShift) }
        if Self.arrowAndNavigationKeyCodes.contains(shortcut.keyCode) {
            flags.insert(.maskSecondaryFn)
        }

        let keyCode = CGKeyCode(shortcut.keyCode)
        guard let keyDown = CGEvent(keyboardEventSource: source, virtualKey: keyCode, keyDown: true),
              let keyUp = CGEvent(keyboardEventSource: source, virtualKey: keyCode, keyDown: false) else {
            return ActionExecutionResult(success: false, message: "키보드 이벤트 생성 실패")
        }

        keyDown.flags = flags
        keyUp.flags = flags

        keyDown.post(tap: .cghidEventTap)
        keyUp.post(tap: .cghidEventTap)
        return ActionExecutionResult(success: true)
    }

    private static let arrowAndNavigationKeyCodes: Set<UInt16> = [
        115, 116, 117, 119, 121, 123, 124, 125, 126
    ]

    @MainActor
    private static func postMediaKey(_ key: Int32) -> ActionExecutionResult {
        func send(down: Bool) {
            let flags = NSEvent.ModifierFlags(rawValue: down ? 0xa00 : 0xb00)
            let data1 = Int((key << 16) | ((down ? 0xa : 0xb) << 8))
            let event = NSEvent.otherEvent(
                with: .systemDefined,
                location: .zero,
                modifierFlags: flags,
                timestamp: ProcessInfo.processInfo.systemUptime,
                windowNumber: 0,
                context: nil,
                subtype: 8,
                data1: data1,
                data2: -1
            )
            event?.cgEvent?.post(tap: .cghidEventTap)
        }

        send(down: true)
        send(down: false)
        return ActionExecutionResult(success: true)
    }

    // MARK: - Apps, URLs, Scripts, Shortcuts

    @MainActor
    private static func openApplication(path: String, name: String) -> ActionExecutionResult {
        let trimmedPath = path.trimmingCharacters(in: .whitespacesAndNewlines)
        if !trimmedPath.isEmpty {
            let url = URL(fileURLWithPath: trimmedPath)
            if FileManager.default.fileExists(atPath: url.path) {
                let config = NSWorkspace.OpenConfiguration()
                config.activates = true
                NSWorkspace.shared.openApplication(at: url, configuration: config)
                return ActionExecutionResult(success: true)
            }
        }

        let trimmedName = name.trimmingCharacters(in: .whitespacesAndNewlines)
        if !trimmedName.isEmpty,
           let bundleURL = NSWorkspace.shared.urlForApplication(withBundleIdentifier: trimmedName) {
            NSWorkspace.shared.openApplication(at: bundleURL, configuration: NSWorkspace.OpenConfiguration())
            return ActionExecutionResult(success: true)
        }

        return ActionExecutionResult(success: false, message: "앱을 찾을 수 없습니다: \(name.isEmpty ? path : name)")
    }

    @MainActor
    private static func openURLOrPath(_ raw: String) -> ActionExecutionResult {
        let trimmed = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty else {
            return ActionExecutionResult(success: false, message: "열 대상이 비어 있습니다.")
        }

        let expanded = (trimmed as NSString).expandingTildeInPath
        if expanded.hasPrefix("/") {
            let fileURL = URL(fileURLWithPath: expanded)
            if NSWorkspace.shared.open(fileURL) {
                return ActionExecutionResult(success: true)
            }
            return ActionExecutionResult(success: false, message: "파일/폴더를 열 수 없습니다: \(trimmed)")
        }

        if let url = URL(string: trimmed), NSWorkspace.shared.open(url) {
            return ActionExecutionResult(success: true)
        }

        if let encoded = trimmed.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed),
           let url = URL(string: encoded),
           NSWorkspace.shared.open(url) {
            return ActionExecutionResult(success: true)
        }

        return ActionExecutionResult(success: false, message: "URL을 열 수 없습니다: \(trimmed)")
    }

    private static func runShell(script: String, waitForExit: Bool) async -> ActionExecutionResult {
        await runProcess(executable: "/bin/zsh", arguments: ["-lc", script], waitForExit: waitForExit)
    }

    private static func runAppleShortcut(name: String, input: String) async -> ActionExecutionResult {
        var args = ["run", name]
        let trimmedInput = input.trimmingCharacters(in: .whitespacesAndNewlines)
        var tempURL: URL?
        if !trimmedInput.isEmpty {
            let file = FileManager.default.temporaryDirectory
                .appendingPathComponent("hotedges-shortcut-input-\(UUID().uuidString).txt")
            try? trimmedInput.write(to: file, atomically: true, encoding: .utf8)
            tempURL = file
            args.append(contentsOf: ["--input-path", file.path])
        }
        let result = await runProcess(executable: "/usr/bin/shortcuts", arguments: args, waitForExit: true)
        if let tempURL {
            try? FileManager.default.removeItem(at: tempURL)
        }
        return result
    }

    private static func runProcess(executable: String, arguments: [String], waitForExit: Bool) async -> ActionExecutionResult {
        await withCheckedContinuation { continuation in
            DispatchQueue.global(qos: .userInitiated).async {
                let process = Process()
                process.executableURL = URL(fileURLWithPath: executable)
                process.arguments = arguments

                let errorPipe = Pipe()
                process.standardError = errorPipe
                process.standardOutput = Pipe()

                do {
                    try process.run()
                } catch {
                    continuation.resume(returning: ActionExecutionResult(success: false, message: error.localizedDescription))
                    return
                }

                if !waitForExit {
                    continuation.resume(returning: ActionExecutionResult(success: true))
                    return
                }

                process.waitUntilExit()
                if process.terminationStatus == 0 {
                    continuation.resume(returning: ActionExecutionResult(success: true))
                } else {
                    let errData = errorPipe.fileHandleForReading.readDataToEndOfFile()
                    let errStr = String(data: errData, encoding: .utf8)?
                        .trimmingCharacters(in: .whitespacesAndNewlines)
                    let msg = (errStr?.isEmpty == false)
                        ? errStr!
                        : "명령 실행 실패 (종료 코드 \(process.terminationStatus))"
                    continuation.resume(returning: ActionExecutionResult(success: false, message: msg))
                }
            }
        }
    }

    /// Lists available Apple Shortcuts on this Mac for picker convenience.
    public static func fetchAvailableShortcuts() async -> [String] {
        await withCheckedContinuation { continuation in
            DispatchQueue.global(qos: .utility).async {
                let process = Process()
                process.executableURL = URL(fileURLWithPath: "/usr/bin/shortcuts")
                process.arguments = ["list"]
                let out = Pipe()
                process.standardOutput = out
                process.standardError = Pipe()
                do {
                    try process.run()
                    process.waitUntilExit()
                    let data = out.fileHandleForReading.readDataToEndOfFile()
                    let lines = (String(data: data, encoding: .utf8) ?? "")
                        .split(whereSeparator: \.isNewline)
                        .map { $0.trimmingCharacters(in: .whitespaces) }
                        .filter { !$0.isEmpty }
                    continuation.resume(returning: lines)
                } catch {
                    continuation.resume(returning: [])
                }
            }
        }
    }
}
