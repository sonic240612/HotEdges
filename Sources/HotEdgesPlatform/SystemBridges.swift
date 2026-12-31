import AppKit
import ApplicationServices
import CoreGraphics
import Foundation
import HotEdgesDomain

public struct MacSystemBridge: SystemBridging {
    private typealias CoreDockSendNotificationFn = @convention(c) (CFString, UnsafeMutableRawPointer?) -> Int32
    private typealias SACLockScreenImmediateFn = @convention(c) () -> Void

    private let accessibility: AccessibilityServicing

    public init(accessibility: AccessibilityServicing = MacAccessibilityService()) {
        self.accessibility = accessibility
    }

    public func sendDockNotification(_ name: String) -> Bool {
        guard let fn = DynamicSymbolLoader.loadFunction(
            frameworkPath: PlatformConstants.Frameworks.applicationServices,
            symbolName: PlatformConstants.Symbols.coreDockSendNotification,
            as: CoreDockSendNotificationFn.self
        ) else {
            return false
        }
        _ = fn(name as CFString, nil)
        return true
    }

    public func lockScreenImmediately() -> Bool {
        guard let fn = DynamicSymbolLoader.loadFunction(
            frameworkPath: PlatformConstants.Frameworks.login,
            symbolName: PlatformConstants.Symbols.sacLockScreenImmediate,
            as: SACLockScreenImmediateFn.self
        ) else {
            return false
        }
        fn()
        return true
    }

    @MainActor
    public func toggleNotificationCenter() -> ActionExecutionResult {
        guard accessibility.isTrusted() else {
            return .accessibilityRequired("알림 센터를 열려면 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }
        guard let controlCenter = NSRunningApplication
            .runningApplications(withBundleIdentifier: PlatformConstants.BundleIdentifiers.controlCenter)
            .first else {
            return .fail("ControlCenter 프로세스를 찾을 수 없습니다.")
        }

        let appElement = AXUIElementCreateApplication(controlCenter.processIdentifier)
        var menuBarRef: CFTypeRef?
        let err = AXUIElementCopyAttributeValue(appElement, kAXExtrasMenuBarAttribute as CFString, &menuBarRef)
        if err == .apiDisabled {
            return .accessibilityRequired("알림 센터를 열려면 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }
        guard err == .success, let menuBarRef else {
            return .fail("메뉴 막대 요소에 접근할 수 없습니다.")
        }

        let menuBar = unsafeDowncast(menuBarRef, to: AXUIElement.self)
        var childrenRef: CFTypeRef?
        let childrenErr = AXUIElementCopyAttributeValue(menuBar, kAXChildrenAttribute as CFString, &childrenRef)
        if childrenErr == .apiDisabled {
            return .accessibilityRequired("알림 센터를 열려면 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }
        guard childrenErr == .success,
              let items = childrenRef as? [AXUIElement],
              !items.isEmpty else {
            return .fail("알림 센터 메뉴 막대 항목을 찾을 수 없습니다.")
        }

        guard let itemToPress = findNotificationCenterItem(in: items) else {
            return .fail("알림 센터 트리거를 찾지 못했습니다.")
        }

        let pressResult = AXUIElementPerformAction(itemToPress, kAXPressAction as CFString)
        if pressResult == .success {
            return .ok()
        }
        if pressResult == .apiDisabled {
            return .accessibilityRequired("알림 센터를 열려면 손쉬운 사용(Accessibility) 권한이 필요합니다.")
        }
        return .fail("알림 센터 실행 실패 (AX 오류: \(pressResult.rawValue))")
    }

    // Look for the clock / notification center extra by identifier, or fall back to the rightmost extra item.
    @MainActor
    private func findNotificationCenterItem(in items: [AXUIElement]) -> AXUIElement? {
        var rightmostX: CGFloat = -.greatestFiniteMagnitude
        var rightmostItem: AXUIElement?

        for item in items {
            var idRef: CFTypeRef?
            if AXUIElementCopyAttributeValue(item, kAXIdentifierAttribute as CFString, &idRef) == .success,
               let identifier = idRef as? String,
               identifier.localizedCaseInsensitiveContains(PlatformConstants.Accessibility.clockKeyword) ||
               identifier.localizedCaseInsensitiveContains(PlatformConstants.Accessibility.notificationKeyword) {
                return item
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

        return rightmostItem
    }
}
