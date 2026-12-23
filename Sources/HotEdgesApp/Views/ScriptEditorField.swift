import AppKit
import SwiftUI

struct ScriptEditorField: View {
    let label: String
    @Binding var text: String

    var body: some View {
        LabeledFormRow(label, alignment: .top, labelTopPadding: 4) {
            TextEditor(text: $text)
                .font(.system(size: 12, design: .monospaced))
                .frame(height: UIConstants.Layout.scriptEditorHeight)
                .padding(4)
                .background(
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .fill(Color(nsColor: .textBackgroundColor))
                )
                .overlay(
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .strokeBorder(Color.secondary.opacity(0.25), lineWidth: 1)
                )
        }
    }
}
