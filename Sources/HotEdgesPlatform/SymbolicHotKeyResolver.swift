import Foundation
import HotEdgesDomain

public struct MacSymbolicHotKeyResolver: SymbolicHotKeyResolving {
    private typealias CGSIsSymbolicHotKeyEnabledFn = @convention(c) (Int32) -> Bool
    private typealias CGSGetSymbolicHotKeyValueFn = @convention(c) (
        Int32,
        UnsafeMutablePointer<UInt16>,
        UnsafeMutablePointer<UInt16>,
        UnsafeMutablePointer<UInt64>
    ) -> Int32

    public init() {}

    public func resolve(id: Int32, defaultKeyCode: UInt16, defaultFlags: UInt64) -> ResolvedSymbolicHotKey {
        if let resolved = resolveViaCoreGraphics(id: id, defaultKeyCode: defaultKeyCode, defaultFlags: defaultFlags) {
            return resolved
        }

        if let resolved = resolveViaUserDefaults(id: id, defaultKeyCode: defaultKeyCode, defaultFlags: defaultFlags) {
            return resolved
        }

        return ResolvedSymbolicHotKey(enabled: true, keyCode: defaultKeyCode, rawFlags: defaultFlags)
    }

    private func resolveViaCoreGraphics(
        id: Int32,
        defaultKeyCode: UInt16,
        defaultFlags: UInt64
    ) -> ResolvedSymbolicHotKey? {
        if let isEnabledFn = DynamicSymbolLoader.loadFunction(
            frameworkPath: PlatformConstants.Frameworks.coreGraphics,
            symbolName: PlatformConstants.Symbols.cgsIsSymbolicHotKeyEnabled,
            as: CGSIsSymbolicHotKeyEnabledFn.self
        ), !isEnabledFn(id) {
            return ResolvedSymbolicHotKey(enabled: false, keyCode: defaultKeyCode, rawFlags: defaultFlags)
        }

        if let getValueFn = DynamicSymbolLoader.loadFunction(
            frameworkPath: PlatformConstants.Frameworks.coreGraphics,
            symbolName: PlatformConstants.Symbols.cgsGetSymbolicHotKeyValue,
            as: CGSGetSymbolicHotKeyValueFn.self
        ) {
            var charCode: UInt16 = 0
            var virtualKey: UInt16 = 0
            var modifiers: UInt64 = 0
            if getValueFn(id, &charCode, &virtualKey, &modifiers) == 0, virtualKey != 0 {
                return ResolvedSymbolicHotKey(enabled: true, keyCode: virtualKey, rawFlags: modifiers)
            }
        }

        return nil
    }

    private func resolveViaUserDefaults(
        id: Int32,
        defaultKeyCode: UInt16,
        defaultFlags: UInt64
    ) -> ResolvedSymbolicHotKey? {
        guard let hotKeys = UserDefaults(suiteName: PlatformConstants.SymbolicHotKeys.suiteName)?
            .dictionary(forKey: PlatformConstants.SymbolicHotKeys.dictionaryKey),
              let entry = hotKeys[String(id)] as? [String: Any] else {
            return nil
        }

        if let enabled = entry["enabled"] as? Bool, !enabled {
            return ResolvedSymbolicHotKey(enabled: false, keyCode: defaultKeyCode, rawFlags: defaultFlags)
        }

        if let value = entry["value"] as? [String: Any],
           let params = value["parameters"] as? [NSNumber],
           params.count >= 3 {
            return ResolvedSymbolicHotKey(
                enabled: true,
                keyCode: UInt16(params[1].intValue),
                rawFlags: params[2].uint64Value
            )
        }

        return nil
    }
}
