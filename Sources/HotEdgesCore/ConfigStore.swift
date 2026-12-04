import Foundation

public final class ConfigStore: @unchecked Sendable {
    public let configURL: URL

    public init(configURL: URL? = nil) {
        if let configURL {
            self.configURL = configURL
        } else {
            let appSupport = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
                ?? URL(fileURLWithPath: NSTemporaryDirectory())
            let dir = appSupport.appendingPathComponent("HotEdges", isDirectory: true)
            self.configURL = dir.appendingPathComponent("config.json")
        }
    }

    public func load() -> AppSettings {
        guard FileManager.default.fileExists(atPath: configURL.path) else {
            return AppSettings()
        }
        do {
            let data = try Data(contentsOf: configURL)
            let decoder = JSONDecoder()
            return try decoder.decode(AppSettings.self, from: data)
        } catch {
            return AppSettings()
        }
    }

    public func save(_ settings: AppSettings) throws {
        let dir = configURL.deletingLastPathComponent()
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
        let data = try encoder.encode(settings)
        try data.write(to: configURL, options: .atomic)
    }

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
