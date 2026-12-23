import CoreGraphics
import Foundation

/// Centralized pure domain defaults, geometry constraints, settings ranges, and key code display table.
/// Contains zero OS/AppKit/ApplicationServices dependencies.
public enum AppDefaults {
    // AppSettings defaults
    public static let isEnabled: Bool = true
    public static let cornerSize: Double = 60
    public static let edgeThickness: Double = 3
    public static let edgeLengthRatio: Double = 0.45
    public static let dwellTimeMs: Int = 0
    public static let requireEntryWithModifiers: Bool = true
    public static let ignoreSharedMonitorEdges: Bool = true
    public static let showToastFeedback: Bool = false
    public static let launchAtLogin: Bool = false

    // Default key shortcut when adding/switching to a key shortcut rule (⌘Space)
    public static let defaultShortcutKeyCode: UInt16 = KeyCodeTable.space
    public static let defaultShortcutModifiers: ModifierSet = [.command]
    public static let defaultShortcutKeyDisplay: String = "Space"

    // Default templates for newly switched rule kinds
    public static let defaultShellScript: String = "open -a Terminal"
    public static let defaultAppPath: String = "/System/Applications/Utilities/Terminal.app"
    public static let defaultAppName: String = "Terminal"
    public static let defaultAppleScript: String = "display notification \"HotEdges 실행됨\" with title \"HotEdges\""
    public static let defaultURLTemplate: String = "https://"

    // Config storage
    public static let configDirectoryName: String = "HotEdges"
    public static let configFileName: String = "config.json"

    // Recommended preset factory
    public static func recommendedPresetRules() -> [ZoneRule] {
        [
            ZoneRule(zone: .topEdge, modifiers: [.command], action: .system(.missionControl)),
            ZoneRule(zone: .bottomEdge, modifiers: [.command], action: .system(.showDesktop)),
            ZoneRule(zone: .leftEdge, modifiers: [.command], action: .system(.moveLeftSpace)),
            ZoneRule(zone: .rightEdge, modifiers: [.command], action: .system(.moveRightSpace)),
            ZoneRule(zone: .topRight, modifiers: [.command, .option], action: .system(.lockScreen))
        ]
    }
}

public enum GeometryConstants {
    public static let minCornerSize: Double = 4.0
    public static let maxCornerScreenDivisor: Double = 3.0
    public static let minEdgeThickness: Double = 1.0
    public static let minEdgeLengthRatio: Double = 0.10
    public static let maxEdgeLengthRatio: Double = 0.95

    public static let screenBoundaryTolerance: CGFloat = 0.5
    public static let sharedBoundaryProbeOffset: CGFloat = 3.0
    public static let sharedBoundaryClampMargin: CGFloat = 1.0

    public static let fallbackScreenSize = CGSize(width: 1440, height: 900)
}

public enum SettingsRanges {
    public static let edgeLengthRatio: ClosedRange<Double> = 0.15...0.90
    public static let edgeLengthRatioStep: Double = 0.05

    public static let edgeThickness: ClosedRange<Double> = 1...20
    public static let edgeThicknessStep: Double = 1

    public static let cornerSize: ClosedRange<Double> = 12...160
    public static let cornerSizeStep: Double = 4

    public static let dwellTimeMs: ClosedRange<Double> = 0...1000
    public static let dwellTimeMsStep: Double = 20
}

public enum KeyCodeTable {
    public static let q: UInt16 = 12
    public static let space: UInt16 = 49
    public static let escape: UInt16 = 53
    public static let leftArrow: UInt16 = 123
    public static let rightArrow: UInt16 = 124

    public static let arrowAndNavigation: Set<UInt16> = [
        115, 116, 117, 119, 121, 123, 124, 125, 126
    ]

    public static let specialKeyDisplayNames: [UInt16: String] = [
        0: "A", 1: "S", 2: "D", 3: "F", 4: "H", 5: "G", 6: "Z", 7: "X",
        8: "C", 9: "V", 11: "B", 12: "Q", 13: "W", 14: "E", 15: "R",
        16: "Y", 17: "T", 18: "1", 19: "2", 20: "3", 21: "4", 22: "6",
        23: "5", 24: "=", 25: "9", 26: "7", 27: "-", 28: "8", 29: "0",
        30: "]", 31: "O", 32: "U", 33: "[", 34: "I", 35: "P", 37: "L",
        38: "J", 39: "'", 40: "K", 41: ";", 42: "\\", 43: ",", 44: "/",
        45: "N", 46: "M", 47: ".", 50: "`",
        36: "↩", 48: "⇥", 49: "Space", 51: "⌫", 53: "⎋",
        64: "F17", 65: ".", 67: "*", 69: "+", 71: "Clear", 75: "/",
        76: "⌤", 78: "-", 79: "F18", 80: "F19", 81: "=",
        82: "0", 83: "1", 84: "2", 85: "3", 86: "4", 87: "5", 88: "6",
        89: "7", 90: "F20", 91: "8", 92: "9",
        96: "F5", 97: "F6", 98: "F7", 99: "F3", 100: "F8", 101: "F9",
        103: "F11", 105: "F13", 106: "F16", 107: "F14", 109: "F10",
        111: "F12", 113: "F15", 114: "Help", 115: "↖", 116: "⇞",
        117: "⌦", 118: "F4", 119: "↘", 120: "F2", 121: "⇟", 122: "F1",
        123: "←", 124: "→", 125: "↓", 126: "↑"
    ]
}
