import Foundation

public struct AppSettings: Codable, Equatable, Sendable {
    public var isEnabled: Bool
    public var cornerSize: Double
    public var edgeThickness: Double
    public var edgeLengthRatio: Double
    public var dwellTimeMs: Int
    public var requireEntryWithModifiers: Bool
    public var ignoreSharedMonitorEdges: Bool
    public var showToastFeedback: Bool
    public var launchAtLogin: Bool
    public var rules: [ZoneRule]

    public init(
        isEnabled: Bool = AppDefaults.isEnabled,
        cornerSize: Double = AppDefaults.cornerSize,
        edgeThickness: Double = AppDefaults.edgeThickness,
        edgeLengthRatio: Double = AppDefaults.edgeLengthRatio,
        dwellTimeMs: Int = AppDefaults.dwellTimeMs,
        requireEntryWithModifiers: Bool = AppDefaults.requireEntryWithModifiers,
        ignoreSharedMonitorEdges: Bool = AppDefaults.ignoreSharedMonitorEdges,
        showToastFeedback: Bool = AppDefaults.showToastFeedback,
        launchAtLogin: Bool = AppDefaults.launchAtLogin,
        rules: [ZoneRule] = []
    ) {
        self.isEnabled = isEnabled
        self.cornerSize = cornerSize
        self.edgeThickness = edgeThickness
        self.edgeLengthRatio = edgeLengthRatio
        self.dwellTimeMs = dwellTimeMs
        self.requireEntryWithModifiers = requireEntryWithModifiers
        self.ignoreSharedMonitorEdges = ignoreSharedMonitorEdges
        self.showToastFeedback = showToastFeedback
        self.launchAtLogin = launchAtLogin
        self.rules = rules
    }

    public init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        self.isEnabled = try container.decodeIfPresent(Bool.self, forKey: .isEnabled) ?? AppDefaults.isEnabled
        self.cornerSize = try container.decodeIfPresent(Double.self, forKey: .cornerSize) ?? AppDefaults.cornerSize
        self.edgeThickness = try container.decodeIfPresent(Double.self, forKey: .edgeThickness) ?? AppDefaults.edgeThickness
        self.edgeLengthRatio = try container.decodeIfPresent(Double.self, forKey: .edgeLengthRatio) ?? AppDefaults.edgeLengthRatio
        self.dwellTimeMs = try container.decodeIfPresent(Int.self, forKey: .dwellTimeMs) ?? AppDefaults.dwellTimeMs
        self.requireEntryWithModifiers = try container.decodeIfPresent(Bool.self, forKey: .requireEntryWithModifiers) ?? AppDefaults.requireEntryWithModifiers
        self.ignoreSharedMonitorEdges = try container.decodeIfPresent(Bool.self, forKey: .ignoreSharedMonitorEdges) ?? AppDefaults.ignoreSharedMonitorEdges
        self.showToastFeedback = try container.decodeIfPresent(Bool.self, forKey: .showToastFeedback) ?? AppDefaults.showToastFeedback
        self.launchAtLogin = try container.decodeIfPresent(Bool.self, forKey: .launchAtLogin) ?? AppDefaults.launchAtLogin
        self.rules = try container.decodeIfPresent([ZoneRule].self, forKey: .rules) ?? []
    }
}
