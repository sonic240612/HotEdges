import Foundation

public struct KeyShortcut: Codable, Hashable, Sendable {
    public var keyCode: UInt16
    public var modifiers: ModifierSet
    public var keyDisplay: String

    public init(keyCode: UInt16, modifiers: ModifierSet, keyDisplay: String) {
        self.keyCode = keyCode
        self.modifiers = modifiers
        self.keyDisplay = keyDisplay
    }

    public var displayString: String {
        "\(modifiers.symbols)\(keyDisplay)"
    }
}
