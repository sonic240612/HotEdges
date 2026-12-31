import CoreGraphics
import Foundation

public struct ActionExecutionResult: Sendable {
    public let success: Bool
    public let message: String?
    public let requiresAccessibility: Bool

    public init(success: Bool, message: String? = nil, requiresAccessibility: Bool = false) {
        self.success = success
        self.message = message
        self.requiresAccessibility = requiresAccessibility
    }

    public static func ok() -> ActionExecutionResult {
        ActionExecutionResult(success: true)
    }

    public static func fail(_ message: String) -> ActionExecutionResult {
        ActionExecutionResult(success: false, message: message)
    }

    public static func accessibilityRequired(_ message: String) -> ActionExecutionResult {
        ActionExecutionResult(success: false, message: message, requiresAccessibility: true)
    }
}

public protocol ActionExecuting: Sendable {
    func execute(_ action: ZoneAction) async -> ActionExecutionResult
}

public protocol ShortcutsListing: Sendable {
    func fetchAvailableShortcuts() async -> [String]
}

public struct ConfigLoadResult: Sendable {
    public let settings: AppSettings
    public let errorMessage: String?
    public let backupURL: URL?

    public init(settings: AppSettings, errorMessage: String? = nil, backupURL: URL? = nil) {
        self.settings = settings
        self.errorMessage = errorMessage
        self.backupURL = backupURL
    }
}

public protocol ConfigStoring: Sendable {
    var configURL: URL { get }
    func load() -> AppSettings
    func loadWithReport() -> ConfigLoadResult
    func save(_ settings: AppSettings) throws
}

public extension ConfigStoring {
    func loadWithReport() -> ConfigLoadResult {
        ConfigLoadResult(settings: load())
    }
}

public struct ResolvedSymbolicHotKey: Sendable, Equatable {
    public let enabled: Bool
    public let keyCode: UInt16
    public let rawFlags: UInt64

    public init(enabled: Bool, keyCode: UInt16, rawFlags: UInt64) {
        self.enabled = enabled
        self.keyCode = keyCode
        self.rawFlags = rawFlags
    }
}

public protocol SymbolicHotKeyResolving: Sendable {
    func resolve(id: Int32, defaultKeyCode: UInt16, defaultFlags: UInt64) -> ResolvedSymbolicHotKey
}

public protocol KeyEventSending: Sendable {
    @MainActor func postKeyShortcut(_ shortcut: KeyShortcut) -> ActionExecutionResult
    @MainActor func postRawKeyCombo(keyCode: UInt16, rawFlags: UInt64) async -> ActionExecutionResult
    @MainActor func postMediaKey(_ key: Int32) -> ActionExecutionResult
}

public protocol ProcessRunning: Sendable {
    func run(executable: String, arguments: [String], waitForExit: Bool) async -> ActionExecutionResult
    func runCapturingOutput(executable: String, arguments: [String]) async -> [String]
}

public protocol ApplicationLaunching: Sendable {
    @MainActor func openApplication(path: String, name: String) -> ActionExecutionResult
    @MainActor func openURLOrPath(_ raw: String) -> ActionExecutionResult
}

public protocol SystemBridging: Sendable {
    func sendDockNotification(_ name: String) -> Bool
    func lockScreenImmediately() -> Bool
    @MainActor func toggleNotificationCenter() -> ActionExecutionResult
}

public protocol ScreenProviding: Sendable {
    @MainActor func screens() -> [ScreenDescriptor]
    @MainActor func primaryScreenSize() -> CGSize
}

public protocol InputStateReading: Sendable {
    @MainActor func mouseLocation() -> CGPoint
    @MainActor func currentModifiers() -> ModifierSet
    @MainActor func isAnyMouseButtonPressed() -> Bool
}

public protocol AccessibilityServicing: Sendable {
    @MainActor func isTrusted() -> Bool
    @MainActor func requestPermission()
    @MainActor func openSettings()
}

public protocol LaunchAtLoginServicing: Sendable {
    func setEnabled(_ enabled: Bool) throws
}
