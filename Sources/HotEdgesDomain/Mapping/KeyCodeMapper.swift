import Foundation

public enum KeyCodeMapper {
    public static func displayName(for keyCode: UInt16, charactersIgnoringModifiers: String? = nil) -> String {
        if let mapped = KeyCodeTable.specialKeyDisplayNames[keyCode] {
            return mapped
        }
        if let chars = charactersIgnoringModifiers?.trimmedNonEmpty {
            return chars.uppercased()
        }
        return "Key(\(keyCode))"
    }
}
