<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/banner-ko-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="docs/assets/banner-ko-light.svg">
  <img alt="HotEdges — macOS · Windows 네이티브 핫존" src="docs/assets/banner-ko-dark.svg" width="100%">
</picture>

<br>

[🇺🇸 English](README.en.md) &nbsp;·&nbsp; [다운로드](#다운로드) &nbsp;·&nbsp; [주요 기능](#주요-기능) &nbsp;·&nbsp; [빌드 및 실행](#빌드-및-실행) &nbsp;·&nbsp; [프로젝트 구조](#프로젝트-구조) &nbsp;·&nbsp; [Windows 가이드](Windows/README.md)

<br>

![macOS 14+](https://img.shields.io/badge/macOS-14%2B-4A5568?style=flat&logo=apple&logoColor=white)
![Swift 6](https://img.shields.io/badge/Swift-6-F05138?style=flat&logo=swift&logoColor=white)
![Windows 10 / 11 x64](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=flat)
![.NET 4.8 WPF](https://img.shields.io/badge/.NET-4.8%20WPF-512BD4?style=flat&logo=dotnet&logoColor=white)
[![Release v1.1.3](https://img.shields.io/badge/Release-v1.1.3-2EA043?style=flat)](https://github.com/sonic240612/HotEdges/releases/latest)

<br>

화면의 **4개 꼭짓점(Corner) + 4개 모서리(Edge)** 를 모두 활용하는 **macOS · Windows** 네이티브 핫존 유틸리티입니다.

</div>

---

## 한눈에 보기

| 항목 | macOS | Windows |
| --- | --- | --- |
| **UI 형태** | 네이티브 메뉴바 앱 (Swift / SwiftUI) | 네이티브 시스템 트레이 앱 (C# / WPF) |
| **지원 OS** | macOS 14+ (Apple Silicon) | Windows 10 / 11 (x64, .NET Framework 4.8 내장) |
| **감지 영역** | 4 꼭짓점 + 4 모서리 (총 8개 영역) | 4 꼭짓점 + 4 모서리 (총 8개 영역) |
| **보조 키 조합** | `⌃ Control`, `⌥ Option`, `⇧ Shift`, `⌘ Command` | `Ctrl`, `Alt`, `Shift`, `Win` |
| **다중 모니터** | 개별 지원 & 공유 경계 자동 무시 | 개별 지원, 공유 경계 무시 & Per-Monitor DPI V2 |
| **설정 파일** | `~/Library/Application Support/HotEdges/config.json` | `%APPDATA%\HotEdges\config.json` |

---

## 다운로드

| 플랫폼 | 배포 파일 | 설명 |
| --- | --- | --- |
| **macOS (Apple Silicon)** | [HotEdges-v1.1.3-macOS-arm64.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-macOS-arm64.zip) | macOS 14+ 네이티브 메뉴바 앱 |
| **Windows (x64, 설치 파일)** | [HotEdges-v1.1.3-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-Windows-x64-Setup.exe) | 설치 마법사 · 시작 메뉴/바탕화면 바로가기 · 자동 실행 · 제거 지원 |
| **Windows (x64, 무설치 포터블)** | [HotEdges-v1.1.3-Windows-x64-Portable.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-Windows-x64-Portable.zip) | 압축 해제 후 `HotEdges.exe` 단독 실행 |

> 모든 릴리스 목록은 [GitHub Releases](https://github.com/sonic240612/HotEdges/releases)에서 확인할 수 있습니다.  
> Windows 배포 파일은 개인 프로젝트로 코드 서명이 되어 있지 않아 SmartScreen 경고가 나타날 수 있으며, **추가 정보 → 실행**으로 실행할 수 있습니다.

---

## 주요 기능

- **8개 영역 정밀 감지 (꼭짓점 4개 + 모서리 4개)**
  - **꼭짓점**: 좌상단, 우상단, 좌하단, 우하단 (기본 크기 `60 pt`)
  - **모서리**: 상단, 하단, 좌측, 우측 (각 변 중앙 기준 기본 `45%` 길이, `3 pt` 두께)
  - 꼭짓점과 모서리 사이에 **보호 여백(Deadzone)** 을 두어 대각선 이동 시 오작동을 방지합니다.
- **보조 키 조합별 다중 규칙 등록**
  - 보조 키 없이 마우스 이동만으로도 실행할 수 있으며, 같은 영역에 서로 다른 키 조합으로 여러 동작을 등록할 수 있습니다.
  - **진입 시점 키 조합 검사** 옵션을 켜면 이미 모서리에 커서가 있을 때 일반 단축키(`⌘W`, `Ctrl+W` 등)를 눌러도 오작동하지 않습니다.
  - **반응 지연 시간(Dwell Time)** 조절을 지원합니다 (`0 ms` 즉시 실행 – `1000 ms`).
- **실시간 시각화 & 1:1 화면 오버레이**
  - 설정 창에서 현재 모니터 해상도 기준 꼭짓점·모서리·보호 여백 크기를 실시간으로 확인합니다.
  - **실제 화면에 표시** 토글로 클릭 투과 오버레이를 실제 모니터 위에 1:1로 표시할 수 있습니다.
- **다중 모니터 & DPI 대응**
  - 연결된 모든 모니터의 꼭짓점/모서리를 개별적으로 인식합니다.
  - 모니터 간 공유 경계(다른 모니터로 커서를 넘기는 내부 경계)는 기본적으로 무시합니다.
  - Windows 버전은 Per-Monitor DPI Awareness V2로 서로 다른 배율의 모니터를 지원합니다.
- **지원 동작**
  - **macOS 기본 동작**: Mission Control, 응용 프로그램 윈도우, 데스크톱 보기, 왼쪽/오른쪽 데스크탑 이동, Apps/Launchpad, 알림 센터, 화면 잠금, 디스플레이 끄기, 화면 보호기, 빠른 메모, 다크 모드 전환, 스크린샷, 미디어/음량 제어
  - **Windows 기본 동작**: 작업 보기(Task View), 창 전환기(`Ctrl+Alt+Tab`), 바탕 화면 보기(`Win+D`), 왼쪽/오른쪽 가상 데스크톱 이동, 시작 메뉴, 빠른 설정(`Win+A`), 알림 센터(`Win+N`), 화면 잠금, 디스플레이 끄기, 화면 보호기, 스티커 메모, 다크 모드 전환, 스크린샷 영역 캡처(`Win+Shift+S`), 캡처 도구, 미디어/음량 제어
  - **확장 동작 (공통)**: 사용자 정의 단축키 전송(키 레코더 제공), 스크립트 실행(`zsh` / `PowerShell`), 앱 실행, URL/파일/폴더 열기
  - **macOS 전용 확장 동작**: Apple 단축어(`Shortcuts`), `AppleScript` 실행

---

## 빌드 및 실행

### macOS

#### 요구 사항
- macOS 14 이상
- Swift 6 / Xcode Command Line Tools

#### 테스트 및 빌드
```zsh
# 1. Core 단위 테스트 실행
./scripts/test.sh

# 2. 앱 아이콘 생성 (선택)
swift ./scripts/generate-icon.swift

# 3. Release .app 번들 빌드
./scripts/build-app.sh release

# 4. 앱 실행
open dist/HotEdges.app
```

빌드된 `dist/HotEdges.app`을 `/Applications`로 이동해 사용할 수 있습니다.  
> **권한 안내**: 단축키 전송, 왼쪽/오른쪽 데스크탑 이동, 알림 센터 열기 동작은 **시스템 설정 → 개인정보 보호 및 보안 → 손쉬운 사용(Accessibility)** 권한이 필요합니다. 권한을 부여한 뒤에는 **반드시 앱을 재시작**해 주세요. (앱을 재빌드한 경우 기존 항목을 `-`로 제거한 뒤 다시 추가하고 재시작하세요.)

### Windows

#### 요구 사항
- Windows 10 / 11 (x64)
- Visual Studio 2022 Build Tools (Roslyn `csc.exe`) 및 `.NET Framework 4.8`

#### 테스트, 빌드 및 패키징
```powershell
cd Windows

# 1. Core 단위 테스트 실행
.\scripts\test.ps1

# 2. 앱 아이콘 생성 (선택)
.\scripts\generate-icon.ps1

# 3. 단독 실행 파일 빌드 (dist\HotEdges.exe)
.\scripts\build.ps1 -Configuration release

# 4. 설치 파일(Setup.exe) 및 포터블(Portable.zip) 빌드
.\scripts\build-installer.ps1 -Version 1.1.3
```

무인(자동) 설치 및 제거, 상세 사용 안내는 [Windows/README.md](Windows/README.md)를 참고하세요.

---

## 프로젝트 구조

```text
HotEdges/
├── docs/assets/                           # GitHub 다크/라이트 대응 README 배너 SVG
├── Package.swift                          # macOS Swift Package 정의
├── Sources/
│   ├── HotEdgesDomain/                    # macOS 도메인 코어 (플랫폼 비의존)
│   │   ├── Abstractions/                  # 추상 프로토콜 (CoreProtocols)
│   │   ├── Defaults/                      # 기본값·제약 상수 (AppDefaults)
│   │   ├── Engine/                        # 영역 진입·지연 시간 상태 머신 (ZoneTriggerEngine)
│   │   ├── Geometry/                      # 좌표 프리미티브 및 ScreenGeometry 판정
│   │   ├── Helpers/                       # 문자열 등 공용 도메인 유틸
│   │   ├── Mapping/                       # 키 코드 표시명 매퍼 (KeyCodeMapper)
│   │   ├── Models/                        # 도메인 모델 및 메타데이터
│   │   └── Persistence/                   # JSON 설정 원자적 저장/로드 (ConfigStore)
│   ├── HotEdgesPlatform/                  # macOS 시스템 브릿지, 키보드 이벤트, 실행기, Accessibility 3중 검증
│   ├── HotEdgesCore/                      # HotEdgesDomain + HotEdgesPlatform 재노출 래퍼
│   └── HotEdgesApp/                       # macOS SwiftUI 메뉴바 앱 및 오버레이 UI
│       ├── Abstractions/                  # 앱 계층 프로토콜 (AppProtocols)
│       ├── Constants/                     # UI 상수 (UIConstants)
│       ├── Helpers/                       # 좌표 매퍼, 패널 팩토리, 플랫폼 헬퍼
│       └── Views/                         # 탭·규칙 카드·권한 배너 등 분리된 SwiftUI 뷰
├── Tests/HotEdgesCoreTests/               # macOS 단위 테스트 (Domain, Platform, Accessibility)
├── Resources/                             # macOS 앱 아이콘 및 Info.plist
├── scripts/                               # macOS 테스트/빌드/아이콘 생성 스크립트
└── Windows/
    ├── src/
    │   ├── HotEdgesCore/
    │   │   ├── Abstractions/              # IConfigStore, IActionExecutor, IScreenProvider 등 추상 인터페이스
    │   │   ├── Models/                    # 도메인 모델, 메타데이터, 기본값/상수(AppDefaults, SettingsRanges 등)
    │   │   ├── Geometry/                  # 좌표/사각형 프리미티브 및 ScreenGeometry 판정 로직
    │   │   ├── Platform/                  # Win32 P/Invoke, SendInput, Registry, Shell 등 플랫폼 구현체
    │   │   ├── ConfigStore.cs             # JSON 설정 원자적 저장/로드
    │   │   ├── KeyCodeMapper.cs           # 가상 키 표시명/확장 키/보조 키 매퍼
    │   │   └── ZoneTriggerEngine.cs       # 영역 진입·지연 시간(Dwell)·재트리거 방지 상태 머신
    │   ├── HotEdgesApp/
    │   │   ├── Abstractions/              # IPointerMonitor, IToastPresenter, IZoneOverlayPresenter
    │   │   ├── Helpers/                   # UI 상수, DWM/오버레이 윈도우 헬퍼, 아이콘 추출 헬퍼
    │   │   ├── AppState.cs                # 인터페이스 기반 상태 조율자
    │   │   ├── HotEdgesMonitor.cs         # 전역 마우스/키보드 훅 + 폴백 타이머 감시기
    │   │   ├── SettingsWindow.cs          # 설정 창 셸 (탭 전환/이벤트 연결)
    │   │   ├── ZonesTabView.cs            # 영역 지도 및 규칙 편집 탭
    │   │   ├── GeneralTabView.cs          # 일반/감도/다중 모니터 설정 탭
    │   │   ├── RuleCardControl.cs         # 개별 규칙 카드
    │   │   ├── ActionDetailEditorFactory.cs # 동작 유형별 상세 에디터 팩토리
    │   │   ├── ScreenZoneMapControl.cs    # 8영역 인터랙티브 화면 맵
    │   │   ├── ZoneGeometryPreviewControl.cs # 영역 크기/보호 여백 실시간 미리보기
    │   │   ├── ZoneOverlayManager.cs      # 1:1 클릭 투과 화면 오버레이
    │   │   ├── ToastWindow.cs             # 상단 HUD 알림
    │   │   ├── TrayIconManager.cs         # 시스템 트레이 아이콘/컨텍스트 메뉴
    │   │   └── Theme.cs                   # 라이트/다크 테마 및 공용 컨트롤 팩토리
    │   └── HotEdgesInstaller/             # 독립 실행형 Setup.exe / Uninstall.exe
    ├── tests/HotEdgesCoreTests/           # Windows Core 단위 테스트
    └── scripts/                           # Windows 테스트/빌드/인스톨러 스크립트
```

---

## 설정 및 문제 해결

- **설정 초기화**: 앱을 종료한 뒤 설정 파일(`config.json`)을 삭제하고 다시 실행하면 기본값으로 시작합니다.
- **실수 방지 팁**: 꼭짓점으로 이동하다가 모서리가 먼저 반응한다면 **모서리 인식 길이 비율**을 `35–40%`로 줄이거나 **반응 지연 시간**을 `60–120 ms`로 설정해 보세요.
- **다중 모니터**: 모니터 경계를 오갈 때 동작이 실행된다면 **다중 모니터 공유 경계 무시** 옵션이 켜져 있는지 확인하세요.

---

## 기여

버그 제보, 기능 제안, PR은 [Issues](https://github.com/sonic240612/HotEdges/issues)와 [Pull Requests](https://github.com/sonic240612/HotEdges/pulls)를 통해 환영합니다.
