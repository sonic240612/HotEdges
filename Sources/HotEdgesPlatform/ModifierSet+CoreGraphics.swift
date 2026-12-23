import CoreGraphics
import HotEdgesDomain

public extension ModifierSet {
    init(cgFlags: CGEventFlags) {
        var set = ModifierSet()
        if cgFlags.contains(.maskCommand)   { set.insert(.command) }
        if cgFlags.contains(.maskControl)   { set.insert(.control) }
        if cgFlags.contains(.maskAlternate) { set.insert(.option) }
        if cgFlags.contains(.maskShift)     { set.insert(.shift) }
        self = set
    }

    var cgEventFlags: CGEventFlags {
        var flags = CGEventFlags()
        if contains(.command) { flags.insert(.maskCommand) }
        if contains(.control) { flags.insert(.maskControl) }
        if contains(.option)  { flags.insert(.maskAlternate) }
        if contains(.shift)   { flags.insert(.maskShift) }
        return flags
    }
}
