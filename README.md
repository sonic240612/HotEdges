# HotEdges

화면의 **4개 꼭짓점 + 4개 모서리 끝(상/하/좌/우)** 을 모두 핫존으로 활용할 수 있는 네이티브 유틸리티입니다.  
**macOS (Swift / AppKit)** 와 **Windows (WPF / Win32)** 네이티브 버전을 모두 지원합니다.

---

## 다운로드 (GitHub Releases)

| 플랫폼 | 파일 | 비고 |
| --- | --- | --- |
| **Windows (x64, 설치 파일)** | [HotEdges-v1.1.0-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Setup.exe) | 마법사 설치 / 시작 메뉴·바탕화면 바로가기 / 자동 실행 / 제거 지원 |
| **Windows (x64, 무설치 포터블)** | [HotEdges-v1.1.0-Windows-x64-Portable.zip](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Portable.zip) | 압축 해제 후 `HotEdges.exe` 바로 실행 |
| **macOS (Apple Silicon)** | [HotEdges-v1.0.0-macOS-arm64.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.0.0/HotEdges-v1.0.0-macOS-arm64.zip) | macOS 14+ 네이티브 메뉴바 앱 |

> 모든 릴리스 목록은 [Releases 페이지](https://github.com/sonic240612/HotEdges/releases)에서 확인할 수 있습니다.

---

## 주요 기능 (공통)

- **8개 영역 지원 (꼭짓점 4개 + 모서리 4개)**
  - 꼭짓점: 좌상단, 우상단, 좌하단, 우하단 (기본 크기 `60 pt`)
  - 모서리: 상단, 하단, 좌측, 우측 (각 변의 중앙 기준 기본 `45%` 길이, `3 pt` 두께로 꼭짓점과 여유 간격 유지)
- **보조 키 조합 지원**
  - macOS: `⌃ Control`, `⌥ Option`, `⇧ Shift`, `⌘ Command`
  - Windows: `Ctrl`, `Alt`, `Shift`, `⊞ Win`
  - 키 조합 없이 커서 이동만으로도 동작 설정 가능, 같은 영역에 키 조합별로 여러 규칙 등록 가능
- **실시간 시각화 & 1:1 화면 오버레이**
  - 설정 창에서 현재 모니터 해상도 기준 꼭짓점/모서리/보호 여백 크기를 실시간으로 시각화
  - **실제 화면에 표시** 토글로 실제 모니터 위에 1:1 클릭 투과 오버레이 확인 가능
- **다중 모니터 지원**
  - 연결된 모든 모니터의 모서리와 꼭짓점 개별 지원 (Windows는 Per-Monitor DPI V2 지원)
  - 모니터 간 공유 경계(커서를 다른 모니터로 넘기는 내부 경계)는 기본적으로 무시하여 오작동 방지

---

## Windows 버전 안내

자세한 Windows 전용 가이드는 [Windows/README.md](Windows/README.md)에서도 확인할 수 있습니다.

### 1. 설치 및 실행
- **설치 파일 사용 (권장)**
  1. [HotEdges-v1.1.0-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Setup.exe)를 다운로드해 실행합니다.
  2. 설치 경로(`%LOCALAPPDATA%\Programs\HotEdges`)와 옵션(바탕 화면 바로 가기, 시작 메뉴 등록, Windows 시작 시 자동 실행)을 선택하고 **설치**를 누릅니다.
  3. 관리자 권한(UAC) 없이 현재 사용자 계정에 깔끔하게 설치되며, **설정 → 앱 → 설치된 앱** 또는 시작 메뉴의 **HotEdges 제거**로 언제든 제거할 수 있습니다.
- **무설치(Portable) 사용**
  - `HotEdges-v1.1.0-Windows-x64-Portable.zip` 압축을 풀고 `HotEdges.exe`를 실행합니다.
  - `.NET Framework 4.8` 기반 단독 실행 파일이므로 Windows 10/11에서 별도 런타임 설치 없이 실행됩니다.

> 참고: 코드 서명이 포함되지 않은 개인 배포 바이너리이므로 첫 실행 시 Windows SmartScreen 경고가 표시될 수 있습니다. **추가 정보 → 실행**을 선택해 실행할 수 있습니다.

### 2. 지원 동작 (Windows)
- **Windows 기본 동작**: 작업 보기(Task View), 창 전환기(`Ctrl+Alt+Tab`), 바탕 화면 보기(`Win+D`), 왼쪽/오른쪽 가상 데스크톱 이동, 시작 메뉴, 빠른 설정(`Win+A`), 알림 센터(`Win+N`), 화면 잠금, 디스플레이 끄기, 화면 보호기, 스티커 메모, 다크 모드 전환, 스크린샷 영역 캡처(`Win+Shift+S`), 캡처 도구, 미디어/음량 제어
- **사용자 정의 단축키 전송** (키 레코더 제공)
- **PowerShell 스크립트 / 명령어** (창 깜빡임 없이 백그라운드 실행 지원)
- **앱 실행** (`.exe`, `.lnk`, `.bat`, `.cmd`) 및 **URL / 파일 / 폴더 열기**

### 3. 소스에서 Windows 버전 빌드 및 패키징
Windows 10/11 환경에서 Visual Studio 2022 Build Tools(Roslyn `csc.exe`)가 설치되어 있으면 아래 스크립트로 바로 빌드할 수 있습니다.

```powershell
# 1. 코어 단위 테스트 실행
.\Windows\scripts\test.ps1

# 2. HotEdges.exe 단독 빌드 (dist\HotEdges.exe)
.\Windows\scripts\build.ps1 -Configuration release

# 3. 설치 파일(Setup.exe) 및 포터블(.zip) 패키지 생성
.\Windows\scripts\build-installer.ps1 -Version 1.1.0
```

---

## macOS 버전 안내

### 1. 지원 동작 (macOS)
- **macOS 기본 동작**: Mission Control, 응용 프로그램 윈도우, 데스크톱 보기, 왼쪽/오른쪽 데스크탑으로 이동, Apps/Launchpad, 알림 센터, 화면 잠금, 디스플레이 끄기, 화면 보호기, 빠른 메모, 다크 모드 전환, 스크린샷, 미디어/음량 제어
- **사용자 정의 단축키 전송** (키 레코더 제공)
- **쉘 스크립트 (`zsh`)**, **앱 실행 (`.app`)**, **Apple 단축어 (`Shortcuts`)**, **`AppleScript`**, **URL / 파일 / 폴더 열기**

### 2. 빌드 및 실행 방법 (macOS)

```zsh
# 1. 테스트 실행
./scripts/test.sh

# 2. 앱 아이콘 생성 (선택)
swift ./scripts/generate-icon.swift

# 3. .app 번들 빌드 (dist/HotEdges.app)
./scripts/build-app.sh release

# 4. 앱 실행
open dist/HotEdges.app
```

상단 메뉴 막대의 커서 아이콘에서 **설정 열기...** 를 선택하거나, `/Applications` 폴더로 옮겨 사용할 수 있습니다.

> 참고: 단축키 전송, 왼쪽/오른쪽 데스크탑 이동, 알림 센터 열기 동작은 **시스템 설정 → 개인정보 보호 및 보안 → 손쉬운 사용(Accessibility)** 권한이 필요합니다.
