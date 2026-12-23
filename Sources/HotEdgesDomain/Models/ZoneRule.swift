import Foundation

public struct ZoneRule: Identifiable, Codable, Hashable, Sendable {
    public var id: UUID
    public var zone: ScreenZone
    public var modifiers: ModifierSet
    public var action: ZoneAction
    public var isEnabled: Bool
    public var customLabel: String?

    public init(
        id: UUID = UUID(),
        zone: ScreenZone,
        modifiers: ModifierSet = [],
        action: ZoneAction,
        isEnabled: Bool = true,
        customLabel: String? = nil
    ) {
        self.id = id
        self.zone = zone
        self.modifiers = modifiers
        self.action = action
        self.isEnabled = isEnabled
        self.customLabel = customLabel
    }

    public var displayLabel: String {
        customLabel?.trimmedNonEmpty ?? action.summary
    }
}
