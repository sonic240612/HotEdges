import Foundation

public extension String {
    var trimmedNonEmpty: String? {
        let trimmed = trimmingCharacters(in: .whitespacesAndNewlines)
        return trimmed.isEmpty ? nil : trimmed
    }

    var firstLineSummary: String {
        split(separator: "\n", maxSplits: 1).first.map(String.init) ?? ""
    }
}
