import SwiftUI

struct SettingsView: View {
    var body: some View {
        TabView {
            ZonesTabView()
                .tabItem {
                    Label("영역 및 동작", systemImage: "rectangle.inset.filled.and.cursorarrow")
                }

            GeneralTabView()
                .tabItem {
                    Label("감도 및 일반", systemImage: "slider.horizontal.3")
                }
        }
        .frame(
            minWidth: UIConstants.Window.settingsViewMinWidth,
            minHeight: UIConstants.Window.settingsViewMinHeight
        )
    }
}
