import AppKit
import CoreGraphics
import Foundation
import HotEdgesDomain

public struct MacKeyboardEventSender: KeyEventSending {
    private let accessibility: AccessibilityServicing

    public init(accessibility: AccessibilityServicing = MacAccessibilityService()) {
        self.accessibility = accessibility
    }

    @MainActor
    public func postRawKeyCombo(keyCode: UInt16, rawFlags: UInt64) async -> ActionExecutionResult {
        guard accessibility.isTrusted() else {
            return .accessibilityRequired("단축키/데스크탑 이동에는 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }
        guard let pair = makeKeyEventPair(keyCode: keyCode, flags: CGEventFlags(rawValue: rawFlags)) else {
            return .fail("키보드 이벤트 생성 실패")
        }

        pair.keyDown.post(tap: .cghidEventTap)
        try? await Task.sleep(for: .milliseconds(PlatformConstants.Timing.rawKeyComboHoldMs))
        pair.keyUp.post(tap: .cghidEventTap)
        return .ok()
    }

    @MainActor
    public func postKeyShortcut(_ shortcut: KeyShortcut) -> ActionExecutionResult {
        guard accessibility.isTrusted() else {
            return .accessibilityRequired("단축키 전송에는 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }

        var flags = shortcut.modifiers.cgEventFlags
        if PlatformConstants.KeyCodes.arrowAndNavigation.contains(shortcut.keyCode) {
            flags.insert(.maskSecondaryFn)
        }

        guard let pair = makeKeyEventPair(keyCode: shortcut.keyCode, flags: flags) else {
            return .fail("키보드 이벤트 생성 실패")
        }

        pair.keyDown.post(tap: .cghidEventTap)
        pair.keyUp.post(tap: .cghidEventTap)
        return .ok()
    }

    @MainActor
    public func postMediaKey(_ key: Int32) -> ActionExecutionResult {
        sendMediaKeyEvent(key: key, isKeyDown: true)
        sendMediaKeyEvent(key: key, isKeyDown: false)
        return .ok()
    }

    @MainActor
    private func makeKeyEventPair(keyCode: UInt16, flags: CGEventFlags) -> (keyDown: CGEvent, keyUp: CGEvent)? {
        guard let source = CGEventSource(stateID: .privateState),
              let keyDown = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(keyCode), keyDown: true),
              let keyUp = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(keyCode), keyDown: false) else {
            return nil
        }
        keyDown.flags = flags
        keyUp.flags = flags
        return (keyDown, keyUp)
    }

    @MainActor
    private func sendMediaKeyEvent(key: Int32, isKeyDown: Bool) {
        let flagsRaw = isKeyDown ? PlatformConstants.MediaKeys.keyDownFlagsRaw : PlatformConstants.MediaKeys.keyUpFlagsRaw
        let stateByte = isKeyDown ? PlatformConstants.MediaKeys.keyDownDataByte : PlatformConstants.MediaKeys.keyUpDataByte
        let data1 = Int((key << PlatformConstants.MediaKeys.keyCodeShift) | (stateByte << PlatformConstants.MediaKeys.keyStateShift))

        let event = NSEvent.otherEvent(
            with: .systemDefined,
            location: .zero,
            modifierFlags: NSEvent.ModifierFlags(rawValue: flagsRaw),
            timestamp: ProcessInfo.processInfo.systemUptime,
            windowNumber: 0,
            context: nil,
            subtype: PlatformConstants.MediaKeys.systemDefinedSubtype,
            data1: data1,
            data2: PlatformConstants.MediaKeys.systemDefinedData2
        )
        event?.cgEvent?.post(tap: .cghidEventTap)
    }
}
