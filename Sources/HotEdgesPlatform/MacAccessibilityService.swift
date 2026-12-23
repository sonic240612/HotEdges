import AppKit
import ApplicationServices
import Foundation
import HotEdgesDomain

public struct MacAccessibilityService: AccessibilityServicing {
    public init() {}

    @MainActor
    public func isTrusted() -> Bool {
        AXIsProcessTrusted()
    }

    @MainActor
    public func requestPermission() {
        let promptKey = PlatformConstants.Accessibility.trustedCheckOptionPromptKey as CFString
        let options = [promptKey: true] as CFDictionary
        _ = AXIsProcessTrustedWithOptions(options)
    }

    @MainActor
    public func openSettings() {
        if let url = URL(string: PlatformConstants.URLs.accessibilitySettings) {
            NSWorkspace.shared.open(url)
        }
    }
}
