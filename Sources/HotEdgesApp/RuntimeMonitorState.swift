import Combine
import Foundation
import HotEdgesDomain

/// Separates high-frequency runtime monitoring state (`activeHit`, `lastActionStatus`)
/// from persistent `AppSettings` so cursor movement doesn't trigger full settings UI re-renders.
@MainActor
final class RuntimeMonitorState: ObservableObject {
    @Published var activeHit: ZoneHit?
    @Published var lastActionStatus: String?
}
