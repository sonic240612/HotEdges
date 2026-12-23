import AppKit
import HotEdgesDomain

extension ModifierSet {
    init(nsFlags: NSEvent.ModifierFlags) {
        var set = ModifierSet()
        if nsFlags.contains(.command) { set.insert(.command) }
        if nsFlags.contains(.control) { set.insert(.control) }
        if nsFlags.contains(.option)  { set.insert(.option) }
        if nsFlags.contains(.shift)   { set.insert(.shift) }
        self = set
    }
}
