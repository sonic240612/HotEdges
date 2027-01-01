<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../docs/assets/banner-win-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="../docs/assets/banner-win-light.svg">
  <img alt="HotEdges for Windows" src="../docs/assets/banner-win-dark.svg" width="100%">
</picture>

<br>

[← 메인 README](../README.md) &nbsp;·&nbsp; [🇺🇸 English](../README.en.md) &nbsp;·&nbsp; [설치 및 실행](#설치-및-실행-방법) &nbsp;·&nbsp; [주요 기능](#주요-기능) &nbsp;·&nbsp; [소스 빌드](#소스에서-빌드-및-패키징)

<br>

![Windows 10 / 11 x64](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=flat)
![C# WPF](https://img.shields.io/badge/C%23-WPF-239120?style=flat)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?style=flat&logo=dotnet&logoColor=white)
[![Release v1.1.3](https://img.shields.io/badge/Release-v1.1.3-2EA043?style=flat)](https://github.com/sonic240612/HotEdges/releases/latest)

<br>

macOS용 **HotEdges**의 Windows 네이티브 버전 — 화면의 **4개 꼭짓점 + 4개 모서리** 시스템 트레이 앱입니다.

</div>

---

## 설치 및 실행 방법

### 1. 설치 파일 (`Setup.exe`)로 설치 (권장)
1. [HotEdges-v1.1.3-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-Windows-x64-Setup.exe)를 내려받아 실행합니다.
   - 코드 서명이 없는 개인 배포 파일이므로 SmartScreen 경고가 나타나면 **추가 정보 → 실행**을 선택하세요.
2. 설치 폴더(기본: `%LOCALAPPDATA%\Programs\HotEdges`)와 아래 옵션을 선택하고 **설치**를 클릭합니다.
   - 바탕 화면에 바로 가기 만들기
   - 시작 메뉴에 등록하기 (제거 프로그램 포함)
   - Windows 시작 시 자동 실행
   - 설치 완료 후 HotEdges 바로 실행
3. 무인(자동) 설치도 지원합니다:
   ```powershell
   .\HotEdges-v1.1.3-Windows-x64-Setup.exe /S
   ```

### 2. 무설치 포터블 (`Portable.zip`) 실행
- [HotEdges-v1.1.3-Windows-x64-Portable.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-Windows-x64-Portable.zip) 압축을 푼 뒤 `HotEdges.exe`를 실행합니다.
- `.NET Framework 4.8` 기반의 단독 실행 파일로 Windows 10/11에서 별도 런타임 설치 없이 실행됩니다.

### 3. 제거 방법
- **Windows 설정 → 앱 → 설치된 앱**에서 `HotEdges`를 선택해 제거하거나,
- 시작 메뉴의 **HotEdges → HotEdges 제거**를 실행합니다.
- 사용자 설정 파일(`%APPDATA%\HotEdges\config.json`)은 보존되며 필요 시 직접 삭제할 수 있습니다.

---

## 주요 기능

- **8개 영역 지원 (꼭짓점 4개 + 모서리 4개)**
  - 꼭짓점: 좌상단, 우상단, 좌하단, 우하단 (기본 크기 `60 pt`)
  - 모서리: 상단, 하단, 좌측, 우측 (각 변의 중앙 기준 기본 `45%` 길이, `3 pt` 두께로 꼭짓점과 여유 간격 유지)
- **키 조합 지원**
  - `Ctrl`, `Alt`, `Shift`, `Win`의 모든 조합 지원 (키 조합 없이 이동만으로도 설정 가능)
  - 같은 모서리/꼭짓점에 키 조합별로 여러 동작을 등록 가능
- **실시간 시각화 & 1:1 화면 오버레이**
  - 설정 창에서 현재 모니터 해상도 기준 꼭짓점/모서리/보호 여백 크기를 실시간으로 시각화
  - **실제 화면에 표시** 토글로 실제 모니터 위에 1:1 클릭 투과 영역 오버레이 확인 가능
- **다중 모니터 & Per-Monitor DPI V2 지원**
  - 서로 다른 해상도 및 DPI 배율의 다중 모니터 개별 지원
  - 모니터 간 공유 경계(커서를 다른 모니터로 넘기는 내부 경계)는 기본적으로 무시하여 오작동 방지
- **다양한 실행 동작**
  - Windows 기본 동작: 작업 보기(Task View), 창 전환기(`Ctrl+Alt+Tab`), 바탕 화면 보기(`Win+D`), 왼쪽/오른쪽 가상 데스크톱 이동, 시작 메뉴, 빠른 설정(`Win+A`), 알림 센터(`Win+N`), 화면 잠금, 디스플레이 끄기, 화면 보호기, 스티커 메모, 다크 모드 전환, 스크린샷 영역 캡처(`Win+Shift+S`), 캡처 도구, 미디어/음량 제어
  - 사용자 정의 단축키 전송 (키 레코더 제공)
  - PowerShell 스크립트 / 명령어 실행 (창 깜빡임 없이 백그라운드 실행 지원)
  - 앱 실행 (`.exe`, `.lnk`, `.bat`, `.cmd`)
  - URL / 파일 / 폴더 열기

---

## 소스에서 빌드 및 패키징

### 1. 테스트 실행
```powershell
.\scripts\test.ps1
```

### 2. 앱 아이콘 생성 (선택)
```powershell
.\scripts\generate-icon.ps1
```

### 3. `.exe` 단독 빌드
```powershell
.\scripts\build.ps1 -Configuration release
```
결과물: `dist\HotEdges.exe`

### 4. 설치 파일(`Setup.exe`) & 포터블(`.zip`) 빌드
```powershell
.\scripts\build-installer.ps1 -Version 1.1.3
```
결과물:
- `dist\HotEdges-v1.1.3-Windows-x64-Setup.exe`
- `dist\HotEdges-v1.1.3-Windows-x64-Portable.zip`
