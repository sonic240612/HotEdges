# HotEdges

macOS의 기본 **핫 코너(Hot Corners)** 기능을 **화면의 4개 꼭짓점 + 4개 모서리 끝(상/하/좌/우)** 까지 확장한 네이티브 메뉴바 앱입니다.  
Windows용 네이티브 버전도 함께 제공되며, Windows 전용 설치 및 사용 안내는 [Windows/README.md](Windows/README.md)에서 확인할 수 있습니다.

---

## 다운로드

| 플랫폼 | 파일 | 비고 |
| --- | --- | --- |
| **macOS (Apple Silicon)** | [HotEdges-v1.0.0-macOS-arm64.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.0.0/HotEdges-v1.0.0-macOS-arm64.zip) | macOS 14+ 네이티브 메뉴바 앱 |
| **Windows (x64, 설치 파일)** | [HotEdges-v1.1.0-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Setup.exe) | 마법사 설치 / 시작 메뉴·바탕화면 바로가기 / 자동 실행 / 제거 지원 |
| **Windows (x64, 무설치 포터블)** | [HotEdges-v1.1.0-Windows-x64-Portable.zip](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Portable.zip) | 압축 해제 후 `HotEdges.exe` 바로 실행 |

> 모든 릴리스 목록은 [Releases 페이지](https://github.com/sonic240612/HotEdges/releases)에서 확인할 수 있습니다.

---

## 주요 기능 (macOS)

- **8개 영역 지원 (꼭짓점 4개 + 모서리 4개)**
  - 꼭짓점: 좌상단, 우상단, 좌하단, 우하단 (기본 크기 `60 pt`)
  - 모서리: 상단, 하단, 좌측, 우측 (각 변의 중앙 기준 기본 `45%` 길이, `3 pt` 두께로 꼭짓점과 여유 간격 유지)
- **키 조합 지원**
  - `⌃ Control`, `⌥ Option`, `⇧ Shift`, `⌘ Command`의 모든 조합 지원 (키 조합 없이 이동만으로도 설정 가능)
  - 같은 모서리/꼭짓점에 키 조합별로 여러 동작을 등록 가능
- **실시간 시각화 & 1:1 화면 오버레이**
  - 설정 창에서 현재 모니터 해상도 기준 꼭짓점/모서리/보호 여백 크기를 실시간으로 시각화
  - **실제 화면에 표시** 토글로 실제 모니터 위에 1:1 영역 오버레이 확인 가능
- **다중 모니터 지원**
  - 연결된 모든 모니터의 모서리와 꼭짓점 개별 지원
  - 모니터 간 공유 경계(커서를 다른 모니터로 넘기는 내부 경계)는 기본적으로 무시하여 오작동 방지
- **다양한 실행 동작**
  - macOS 기본 동작: Mission Control, 응용 프로그램 윈도우, 데스크톱 보기, 왼쪽/오른쪽 데스크탑으로 이동, Apps/Launchpad, 알림 센터, 화면 잠금, 디스플레이 끄기, 화면 보호기, 빠른 메모, 다크 모드 전환, 스크린샷, 미디어/음량 제어
  - 사용자 정의 단축키 전송 (키 레코더 제공)
  - 쉘 스크립트 (`zsh`) 실행
  - 앱 실행 (`.app` 선택)
  - Apple 단축어 (`Shortcuts`) 실행
  - `AppleScript` 실행
  - URL / 파일 / 폴더 열기

## 빌드 및 실행 방법 (macOS)

### 1. 테스트 실행
```zsh
./scripts/test.sh
```

### 2. 앱 아이콘 생성 (선택)
```zsh
swift ./scripts/generate-icon.swift
```

### 3. `.app` 번들 빌드
```zsh
./scripts/build-app.sh release
```
빌드 결과물은 `dist/HotEdges.app`에 생성됩니다.

### 4. 앱 실행
```zsh
open dist/HotEdges.app
```
상단 메뉴 막대의 커서 아이콘에서 **설정 열기...** 를 선택하거나, `/Applications` 폴더로 옮겨 사용할 수 있습니다.

> 참고: 단축키 전송, 왼쪽/오른쪽 데스크탑 이동, 알림 센터 열기 동작은 **시스템 설정 → 개인정보 보호 및 보안 → 손쉬운 사용(Accessibility)** 권한이 필요합니다.

---

## Windows 버전 안내

Windows 10/11 환경에서는 [Windows/README.md](Windows/README.md)에 상세한 설치 및 사용 안내가 정리되어 있습니다.

- **설치 파일 실행**: [HotEdges-v1.1.0-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Setup.exe)를 내려받아 설치하면 시작 메뉴·바탕화면 바로가기와 자동 실행을 간편하게 구성할 수 있습니다. (코드 서명이 없는 개인 배포 파일이므로 첫 실행 시 SmartScreen 경고가 뜨면 **추가 정보 → 실행**을 선택하세요.)
- **포터블 실행**: [HotEdges-v1.1.0-Windows-x64-Portable.zip](https://github.com/sonic240612/HotEdges/releases/latest/download/HotEdges-v1.1.0-Windows-x64-Portable.zip)의 압축을 풀고 `HotEdges.exe`를 바로 실행할 수 있습니다.
- **소스 빌드 / 패키징**: 자세한 명령어와 지원 동작 목록은 [Windows/README.md](Windows/README.md)를 참고하세요.
