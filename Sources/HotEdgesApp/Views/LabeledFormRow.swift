import SwiftUI

struct LabeledFormRow<Content: View>: View {
    let label: String
    let alignment: VerticalAlignment
    let labelTopPadding: CGFloat
    @ViewBuilder let content: () -> Content

    init(
        _ label: String,
        alignment: VerticalAlignment = .center,
        labelTopPadding: CGFloat = 0,
        @ViewBuilder content: @escaping () -> Content
    ) {
        self.label = label
        self.alignment = alignment
        self.labelTopPadding = labelTopPadding
        self.content = content
    }

    var body: some View {
        HStack(alignment: alignment, spacing: 8) {
            Text(label)
                .font(.caption)
                .foregroundStyle(.secondary)
                .frame(width: UIConstants.Layout.formLabelWidth, alignment: .leading)
                .padding(.top, labelTopPadding)

            content()
        }
    }
}
