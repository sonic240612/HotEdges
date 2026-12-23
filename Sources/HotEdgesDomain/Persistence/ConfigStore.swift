import Foundation

public final class ConfigStore: ConfigStoring, @unchecked Sendable {
    public let configURL: URL

    public init(configURL: URL? = nil) {
        if let configURL {
            self.configURL = configURL
        } else {
            let appSupport = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
                ?? URL(fileURLWithPath: NSTemporaryDirectory())
            let dir = appSupport.appendingPathComponent(AppDefaults.configDirectoryName, isDirectory: true)
            self.configURL = dir.appendingPathComponent(AppDefaults.configFileName)
        }
    }

    public func load() -> AppSettings {
        loadWithReport().settings
    }

    public func loadWithReport() -> ConfigLoadResult {
        guard FileManager.default.fileExists(atPath: configURL.path) else {
            return ConfigLoadResult(settings: AppSettings())
        }
        do {
            let data = try Data(contentsOf: configURL)
            let decoder = JSONDecoder()
            let settings = try decoder.decode(AppSettings.self, from: data)
            return ConfigLoadResult(settings: settings)
        } catch {
            let backupURL = backupCorruptedConfig()
            let message: String
            if let backupURL {
                message = "설정 파일을 읽지 못해 기본값으로 시작했습니다. 기존 파일 백업: \(backupURL.lastPathComponent)"
            } else {
                message = "설정 파일을 읽지 못해 기본값으로 시작했습니다: \(error.localizedDescription)"
            }
            return ConfigLoadResult(
                settings: AppSettings(),
                errorMessage: message,
                backupURL: backupURL
            )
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
        AppDefaults.recommendedPresetRules()
    }

    private func backupCorruptedConfig() -> URL? {
        let formatter = ISO8601DateFormatter()
        formatter.formatOptions = [.withFullDate, .withTime, .withTimeZone]
        let rawStamp = formatter.string(from: Date())
            .replacingOccurrences(of: ":", with: "-")
        let baseName = configURL.deletingPathExtension().lastPathComponent
        let backupName = "\(baseName).corrupted-\(rawStamp).bak"
        let backupURL = configURL.deletingLastPathComponent().appendingPathComponent(backupName)

        do {
            if FileManager.default.fileExists(atPath: backupURL.path) {
                try FileManager.default.removeItem(at: backupURL)
            }
            try FileManager.default.copyItem(at: configURL, to: backupURL)
            return backupURL
        } catch {
            return nil
        }
    }
}
