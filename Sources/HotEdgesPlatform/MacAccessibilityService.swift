import AppKit
import ApplicationServices
import CoreGraphics
import Foundation
import HotEdgesDomain

public struct MacAccessibilityService: AccessibilityServicing {
    private let checkAXTrusted: @Sendable () -> Bool
    private let checkPostEventAccess: @Sendable () -> Bool
    private let probeSystemWideAX: @Sendable () -> Bool
    private let triggerAXPrompt: @MainActor @Sendable () -> Void
    private let triggerPostEventPrompt: @MainActor @Sendable () -> Void
    private let openAccessibilityURL: @MainActor @Sendable () -> Void

    public init() {
        self.init(
            checkAXTrusted: Self.defaultCheckAXTrusted,
            checkPostEventAccess: Self.defaultCheckPostEventAccess,
            probeSystemWideAX: Self.defaultProbeSystemWideAX,
            triggerAXPrompt: Self.defaultTriggerAXPrompt,
            triggerPostEventPrompt: Self.defaultTriggerPostEventPrompt,
            openAccessibilityURL: Self.defaultOpenAccessibilityURL
        )
    }

    public init(
        checkAXTrusted: @escaping @Sendable () -> Bool,
        checkPostEventAccess: @escaping @Sendable () -> Bool,
        probeSystemWideAX: @escaping @Sendable () -> Bool,
        triggerAXPrompt: @escaping @MainActor @Sendable () -> Void = {},
        triggerPostEventPrompt: @escaping @MainActor @Sendable () -> Void = {},
        openAccessibilityURL: @escaping @MainActor @Sendable () -> Void = {}
    ) {
        self.checkAXTrusted = checkAXTrusted
        self.checkPostEventAccess = checkPostEventAccess
        self.probeSystemWideAX = probeSystemWideAX
        self.triggerAXPrompt = triggerAXPrompt
        self.triggerPostEventPrompt = triggerPostEventPrompt
        self.openAccessibilityURL = openAccessibilityURL
    }

    @MainActor
    public func isTrusted() -> Bool {
        // Cross-check three signals to avoid false positives from stale TCC/AX caches:
        // 1) Explicit AX trust evaluation (prompt: false)
        // 2) CoreGraphics event-posting preflight (required for shortcuts & Space switching)
        // 3) Live system-wide AX query ensuring WindowServer doesn't return .apiDisabled
        guard checkAXTrusted() else { return false }
        guard checkPostEventAccess() else { return false }
        guard probeSystemWideAX() else { return false }
        return true
    }

    @MainActor
    public func requestPermission() {
        triggerAXPrompt()
        if !checkPostEventAccess() {
            triggerPostEventPrompt()
        }
    }

    @MainActor
    public func openSettings() {
        openAccessibilityURL()
    }

    // MARK: - Default System Implementations

    private static func defaultCheckAXTrusted() -> Bool {
        let promptKey = PlatformConstants.Accessibility.trustedCheckOptionPromptKey as CFString
        let options = [promptKey: false] as CFDictionary
        return AXIsProcessTrustedWithOptions(options)
    }

    private static func defaultCheckPostEventAccess() -> Bool {
        CGPreflightPostEventAccess()
    }

    private static func defaultProbeSystemWideAX() -> Bool {
        let systemWide = AXUIElementCreateSystemWide()
        var valueRef: CFTypeRef?
        let result = AXUIElementCopyAttributeValue(
            systemWide,
            kAXFocusedApplicationAttribute as CFString,
            &valueRef
        )
        return result != .apiDisabled
    }

    @MainActor
    private static func defaultTriggerAXPrompt() {
        let promptKey = PlatformConstants.Accessibility.trustedCheckOptionPromptKey as CFString
        let options = [promptKey: true] as CFDictionary
        _ = AXIsProcessTrustedWithOptions(options)
    }

    @MainActor
    private static func defaultTriggerPostEventPrompt() {
        _ = CGRequestPostEventAccess()
    }

    @MainActor
    private static func defaultOpenAccessibilityURL() {
        if let url = URL(string: PlatformConstants.URLs.accessibilitySettings) {
            NSWorkspace.shared.open(url)
        }
    }
}
