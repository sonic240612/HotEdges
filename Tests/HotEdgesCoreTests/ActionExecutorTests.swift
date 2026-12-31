import Foundation
import Testing
import HotEdgesDomain
import HotEdgesPlatform

private final class MockSystemBridge: SystemBridging, @unchecked Sendable {
    var dockNotifications: [String] = []
    var dockResult = true
    var lockCalls = 0
    var lockResult = true
    var notificationCenterCalls = 0
    var notificationCenterResult = ActionExecutionResult.ok()

    func sendDockNotification(_ name: String) -> Bool {
        dockNotifications.append(name)
        return dockResult
    }

    func lockScreenImmediately() -> Bool {
        lockCalls += 1
        return lockResult
    }

    @MainActor
    func toggleNotificationCenter() -> ActionExecutionResult {
        notificationCenterCalls += 1
        return notificationCenterResult
    }
}

private final class MockKeyEventSender: KeyEventSending, @unchecked Sendable {
    var shortcuts: [KeyShortcut] = []
    var rawCombos: [(keyCode: UInt16, rawFlags: UInt64)] = []
    var mediaKeys: [Int32] = []

    @MainActor
    func postKeyShortcut(_ shortcut: KeyShortcut) -> ActionExecutionResult {
        shortcuts.append(shortcut)
        return .ok()
    }

    @MainActor
    func postRawKeyCombo(keyCode: UInt16, rawFlags: UInt64) async -> ActionExecutionResult {
        rawCombos.append((keyCode: keyCode, rawFlags: rawFlags))
        return .ok()
    }

    @MainActor
    func postMediaKey(_ key: Int32) -> ActionExecutionResult {
        mediaKeys.append(key)
        return .ok()
    }
}

private struct MockHotKeyResolver: SymbolicHotKeyResolving {
    let result: ResolvedSymbolicHotKey

    func resolve(id: Int32, defaultKeyCode: UInt16, defaultFlags: UInt64) -> ResolvedSymbolicHotKey {
        result
    }
}

private final class MockProcessRunner: ProcessRunning, @unchecked Sendable {
    var commands: [(executable: String, arguments: [String], waitForExit: Bool)] = []
    var shortcutList: [String] = []
    var runResult: ActionExecutionResult = .ok()
    var capturedInputText: String?

    func run(executable: String, arguments: [String], waitForExit: Bool) async -> ActionExecutionResult {
        commands.append((executable: executable, arguments: arguments, waitForExit: waitForExit))
        if let idx = arguments.firstIndex(of: "--input-path"), idx + 1 < arguments.count {
            capturedInputText = try? String(contentsOfFile: arguments[idx + 1], encoding: .utf8)
        }
        return runResult
    }

    func runCapturingOutput(executable: String, arguments: [String]) async -> [String] {
        commands.append((executable: executable, arguments: arguments, waitForExit: true))
        return shortcutList
    }
}

private final class MockApplicationLauncher: ApplicationLaunching, @unchecked Sendable {
    var openedApps: [(path: String, name: String)] = []
    var openedURLs: [String] = []
    var openURLResult: ActionExecutionResult = .ok()

    @MainActor
    func openApplication(path: String, name: String) -> ActionExecutionResult {
        openedApps.append((path: path, name: name))
        return .ok()
    }

    @MainActor
    func openURLOrPath(_ raw: String) -> ActionExecutionResult {
        openedURLs.append(raw)
        return openURLResult
    }
}

private final class MockAccessibilityService: AccessibilityServicing, @unchecked Sendable {
    var trusted = true

    @MainActor
    func isTrusted() -> Bool { trusted }

    @MainActor
    func requestPermission() {}

    @MainActor
    func openSettings() {}
}

@Suite("DefaultActionExecutor Mock Tests")
struct DefaultActionExecutorTests {
    private func makeExecutor(
        bridge: MockSystemBridge = MockSystemBridge(),
        keySender: MockKeyEventSender = MockKeyEventSender(),
        hotKeyResolver: SymbolicHotKeyResolving = MockHotKeyResolver(
            result: ResolvedSymbolicHotKey(enabled: true, keyCode: 123, rawFlags: 0x840000)
        ),
        processRunner: MockProcessRunner = MockProcessRunner(),
        launcher: MockApplicationLauncher = MockApplicationLauncher(),
        accessibility: MockAccessibilityService = MockAccessibilityService()
    ) -> DefaultActionExecutor {
        DefaultActionExecutor(
            systemBridge: bridge,
            keySender: keySender,
            hotKeyResolver: hotKeyResolver,
            processRunner: processRunner,
            appLauncher: launcher,
            accessibility: accessibility
        )
    }

    @Test("Mission Control uses dock notification first and falls back to launching app")
    func missionControlFallback() async {
        let bridge = MockSystemBridge()
        let launcher = MockApplicationLauncher()
        let executor = makeExecutor(bridge: bridge, launcher: launcher)

        let okResult = await executor.execute(.system(.missionControl))
        #expect(okResult.success)
        #expect(bridge.dockNotifications == [PlatformConstants.DockNotifications.missionControl])
        #expect(launcher.openedApps.isEmpty)

        bridge.dockResult = false
        let fallbackResult = await executor.execute(.system(.missionControl))
        #expect(fallbackResult.success)
        #expect(launcher.openedApps.count == 1)
        #expect(launcher.openedApps.first?.path == PlatformConstants.AppPaths.missionControl)
    }

    @Test("Space switch checks accessibility, symbolic hotkey enabled flag, and sends raw combo")
    func spaceSwitchBehavior() async {
        let keySender = MockKeyEventSender()
        let ax = MockAccessibilityService()
        ax.trusted = false

        let untrustedExec = makeExecutor(keySender: keySender, accessibility: ax)
        let untrustedResult = await untrustedExec.execute(.system(.moveLeftSpace))
        #expect(!untrustedResult.success)
        #expect(untrustedResult.requiresAccessibility)
        #expect(keySender.rawCombos.isEmpty)

        ax.trusted = true
        let disabledExec = makeExecutor(
            keySender: keySender,
            hotKeyResolver: MockHotKeyResolver(
                result: ResolvedSymbolicHotKey(enabled: false, keyCode: 123, rawFlags: 0x840000)
            ),
            accessibility: ax
        )
        let disabledResult = await disabledExec.execute(.system(.moveLeftSpace))
        #expect(!disabledResult.success)
        #expect(keySender.rawCombos.isEmpty)

        let enabledExec = makeExecutor(
            keySender: keySender,
            hotKeyResolver: MockHotKeyResolver(
                result: ResolvedSymbolicHotKey(enabled: true, keyCode: 124, rawFlags: 0x840000)
            ),
            accessibility: ax
        )
        let enabledResult = await enabledExec.execute(.system(.moveRightSpace))
        #expect(enabledResult.success)
        #expect(keySender.rawCombos.count == 1)
        #expect(keySender.rawCombos[0].keyCode == 124)
        #expect(keySender.rawCombos[0].rawFlags == 0x840000)
    }

    @Test("Lock screen falls back to Control+Command+Q when immediate lock fails")
    func lockScreenFallback() async {
        let bridge = MockSystemBridge()
        bridge.lockResult = false
        let keySender = MockKeyEventSender()
        let executor = makeExecutor(bridge: bridge, keySender: keySender)

        let result = await executor.execute(.system(.lockScreen))
        #expect(result.success)
        #expect(bridge.lockCalls == 1)
        #expect(keySender.shortcuts.count == 1)
        #expect(keySender.shortcuts[0].keyCode == KeyCodeTable.q)
        #expect(keySender.shortcuts[0].modifiers == [.control, .command])
    }

    @Test("Validates empty shell, AppleScript, and Apple Shortcut names without spawning processes")
    func emptyInputValidation() async {
        let runner = MockProcessRunner()
        let executor = makeExecutor(processRunner: runner)

        #expect(!(await executor.execute(.shellScript(script: "   \n ", runInBackground: true))).success)
        #expect(!(await executor.execute(.appleScript(script: ""))).success)
        #expect(!(await executor.execute(.appleShortcut(name: "  ", input: "x"))).success)
        #expect(runner.commands.isEmpty)
    }

    @Test("Apple Shortcut passes input via temporary file and cleans it up afterward")
    func appleShortcutTempFileLifecycle() async {
        let runner = MockProcessRunner()
        let executor = makeExecutor(processRunner: runner)

        let result = await executor.execute(.appleShortcut(name: "TestFlow", input: "hello world"))
        #expect(result.success)
        #expect(runner.capturedInputText == "hello world")

        let args = runner.commands.first?.arguments ?? []
        if let idx = args.firstIndex(of: "--input-path"), idx + 1 < args.count {
            #expect(!FileManager.default.fileExists(atPath: args[idx + 1]))
        } else {
            Issue.record("Expected --input-path argument")
        }
    }

    @Test("fetchAvailableShortcuts delegates to processRunner")
    func fetchAvailableShortcutsTest() async {
        let runner = MockProcessRunner()
        runner.shortcutList = ["Focus Mode", "Daily Note"]
        let executor = makeExecutor(processRunner: runner)

        let shortcuts = await executor.fetchAvailableShortcuts()
        #expect(shortcuts == ["Focus Mode", "Daily Note"])
        #expect(runner.commands.first?.executable == PlatformConstants.Executables.shortcuts)
        #expect(runner.commands.first?.arguments == ["list"])
    }
}
