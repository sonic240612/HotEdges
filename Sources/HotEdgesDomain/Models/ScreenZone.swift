import Foundation

public enum ScreenZone: String, CaseIterable, Codable, Sendable, Identifiable {
    case topLeft
    case topEdge
    case topRight
    case leftEdge
    case rightEdge
    case bottomLeft
    case bottomEdge
    case bottomRight

    public var id: String { rawValue }

    public var isCorner: Bool {
        switch self {
        case .topLeft, .topRight, .bottomLeft, .bottomRight:
            return true
        case .topEdge, .bottomEdge, .leftEdge, .rightEdge:
            return false
        }
    }

    public var isEdge: Bool { !isCorner }

    public var displayName: String {
        switch self {
        case .topLeft: return "왼쪽 상단 꼭짓점"
        case .topEdge: return "상단 모서리"
        case .topRight: return "오른쪽 상단 꼭짓점"
        case .leftEdge: return "왼쪽 모서리"
        case .rightEdge: return "오른쪽 모서리"
        case .bottomLeft: return "왼쪽 하단 꼭짓점"
        case .bottomEdge: return "하단 모서리"
        case .bottomRight: return "오른쪽 하단 꼭짓점"
        }
    }

    public var shortTitle: String {
        switch self {
        case .topLeft: return "좌상단"
        case .topEdge: return "상단"
        case .topRight: return "우상단"
        case .leftEdge: return "좌측"
        case .rightEdge: return "우측"
        case .bottomLeft: return "좌하단"
        case .bottomEdge: return "하단"
        case .bottomRight: return "우하단"
        }
    }

    public var symbolName: String {
        switch self {
        case .topLeft: return "arrow.up.left"
        case .topEdge: return "arrow.up.to.line"
        case .topRight: return "arrow.up.right"
        case .leftEdge: return "arrow.left.to.line"
        case .rightEdge: return "arrow.right.to.line"
        case .bottomLeft: return "arrow.down.left"
        case .bottomEdge: return "arrow.down.to.line"
        case .bottomRight: return "arrow.down.right"
        }
    }
}
