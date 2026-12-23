import Foundation
import HotEdgesDomain

/// Backwards-compatible static façade over `DefaultActionExecutor`.
public enum ActionExecutor {
    public static let shared = DefaultActionExecutor()

    public static func execute(_ action: ZoneAction) async -> ActionExecutionResult {
        await shared.execute(action)
    }

    public static func fetchAvailableShortcuts() async -> [String] {
        await shared.fetchAvailableShortcuts()
    }
}
