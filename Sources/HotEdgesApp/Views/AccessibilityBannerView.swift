import SwiftUI

struct AccessibilityBannerView: View {
    @EnvironmentObject private var appState: AppState

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack(spacing: 6) {
                Image(systemName: appState.isAccessibilityTrusted ? "checkmark.shield.fill" : "exclamationmark.shield.fill")
                    .foregroundStyle(appState.isAccessibilityTrusted ? .green : .orange)
                Text(appState.isAccessibilityTrusted ? "손쉬운 사용 권한 허용됨" : "손쉬운 사용 권한 미허용")
                    .font(.system(size: 12, weight: .semibold))
                Spacer()
                Button {
                    appState.refreshAccessibilityStatus()
                } label: {
                    Image(systemName: "arrow.clockwise")
                        .font(.system(size: 11))
                }
                .buttonStyle(.borderless)
                .help("권한 상태 다시 확인")
            }

            Text(
                appState.isAccessibilityTrusted
                ? "단축키 전송, 데스크탑 이동, 알림 센터 열기 등 모든 동작을 사용할 수 있습니다."
                : "단축키 전송, 데스크탑 이동, 알림 센터 열기를 사용하려면 시스템 설정에서 권한을 허용한 뒤 반드시 앱을 재시작해 주세요. (앱을 다시 빌드/업데이트한 경우 목록에서 제거(-) 후 다시 추가하고 재시작해 주세요.)"
            )
            .font(.caption)
            .foregroundStyle(.secondary)

            if !appState.isAccessibilityTrusted {
                if appState.accessibilityNeedsManualEnable {
                    Text("시스템 팝업이 나타나지 않으면 '설정 열기'에서 직접 허용한 뒤 반드시 '앱 재시작'을 눌러 주세요.")
                        .font(.caption2)
                        .foregroundStyle(.orange)
                }

                HStack(spacing: 8) {
                    Button("권한 요청") {
                        appState.requestAccessibilityPermission()
                    }
                    .controlSize(.small)

                    Button("설정 열기") {
                        appState.openAccessibilitySettings()
                    }
                    .controlSize(.small)

                    Button("앱 재시작") {
                        appState.relaunchApplication()
                    }
                    .controlSize(.small)
                }
                .padding(.top, 2)
            } else {
                HStack(spacing: 8) {
                    Button("시스템 설정 열기") {
                        appState.openAccessibilitySettings()
                    }
                    .buttonStyle(.link)
                    .font(.caption)
                }
            }
        }
        .padding(10)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(
            RoundedRectangle(cornerRadius: 10, style: .continuous)
                .fill(appState.isAccessibilityTrusted ? Color.green.opacity(0.08) : Color.orange.opacity(0.10))
        )
    }
}
