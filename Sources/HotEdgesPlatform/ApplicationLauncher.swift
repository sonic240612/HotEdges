import AppKit
import Foundation
import HotEdgesDomain

public struct MacApplicationLauncher: ApplicationLaunching {
    public init() {}

    @MainActor
    public func openApplication(path: String, name: String) -> ActionExecutionResult {
        if let trimmedPath = path.trimmedNonEmpty {
            let url = URL(fileURLWithPath: trimmedPath)
            if FileManager.default.fileExists(atPath: url.path) {
                let config = NSWorkspace.OpenConfiguration()
                config.activates = true
                NSWorkspace.shared.openApplication(at: url, configuration: config)
                return .ok()
            }
        }

        if let trimmedName = name.trimmedNonEmpty,
           let bundleURL = NSWorkspace.shared.urlForApplication(withBundleIdentifier: trimmedName) {
            NSWorkspace.shared.openApplication(at: bundleURL, configuration: NSWorkspace.OpenConfiguration())
            return .ok()
        }

        return .fail("앱을 찾을 수 없습니다: \(name.isEmpty ? path : name)")
    }

    @MainActor
    public func openURLOrPath(_ raw: String) -> ActionExecutionResult {
        guard let trimmed = raw.trimmedNonEmpty else {
            return .fail("열 대상이 비어 있습니다.")
        }

        let expanded = (trimmed as NSString).expandingTildeInPath
        if expanded.hasPrefix("/") {
            let fileURL = URL(fileURLWithPath: expanded)
            if NSWorkspace.shared.open(fileURL) {
                return .ok()
            }
            return .fail("파일/폴더를 열 수 없습니다: \(trimmed)")
        }

        if let url = URL(string: trimmed), NSWorkspace.shared.open(url) {
            return .ok()
        }

        if let encoded = trimmed.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed),
           let url = URL(string: encoded),
           NSWorkspace.shared.open(url) {
            return .ok()
        }

        return .fail("URL을 열 수 없습니다: \(trimmed)")
    }
}
