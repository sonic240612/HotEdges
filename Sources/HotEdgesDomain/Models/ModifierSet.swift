import Foundation

public struct ModifierSet: OptionSet, Codable, Hashable, Sendable {
    public let rawValue: Int

    public init(rawValue: Int) {
        self.rawValue = rawValue
    }

    public static let command = ModifierSet(rawValue: 1 << 0)
    public static let control = ModifierSet(rawValue: 1 << 1)
    public static let option  = ModifierSet(rawValue: 1 << 2)
    public static let shift   = ModifierSet(rawValue: 1 << 3)

    public static let allModifiers: [ModifierSet] = [.control, .option, .shift, .command]

    public var symbols: String {
        var result = ""
        if contains(.control) { result += "⌃" }
        if contains(.option) { result += "⌥" }
        if contains(.shift) { result += "⇧" }
        if contains(.command) { result += "⌘" }
        return result
    }

    public var displayString: String {
        isEmpty ? "키 조합 없음" : symbols
    }

    public var shortLabel: String {
        switch self {
        case .control: return "⌃ Control"
        case .option: return "⌥ Option"
        case .shift: return "⇧ Shift"
        case .command: return "⌘ Command"
        default: return displayString
        }
    }
}
