<div align="center">

# AntigravityQuotaFloat

**항상 위에 띄워두는 Windows용 다중 계정 Antigravity 할당량 모니터 · 로컬 루프백 조회로 차단 위험 없음 · 4개 언어 지원**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0ea5e9?style=flat-square)](#빠른-시작)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20WPF-6366f1?style=flat-square)](#빠른-시작)
[![Safety](https://img.shields.io/badge/Network-127.0.0.1%20Loopback%20Only-10b981?style=flat-square)](#개인정보-보호-및-안전성)
[![Languages](https://img.shields.io/badge/UI%20Languages-EN%20%7C%20%E4%B8%AD%20%7C%20%E6%97%A5%20%7C%20%ED%95%9C-f59e0b?style=flat-square)](#4개-언어-즉시-전환)
[![License](https://img.shields.io/badge/License-MIT-64748b?style=flat-square)](LICENSE)

[English](README.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md) | **한국어**

<br/>

![AntigravityQuotaFloat 개요](docs/images/hero-overview.png)

</div>

---

## 주요 기능

| 기능 | 설명 |
| --- | --- |
| **컴팩트 항상 위 캡슐** | 접으면 작은 캡슐(`265–350 px`)로 유지되며 위치를 자동 기억하고, `✕` 또는 우클릭으로 트레이에 숨길 수 있습니다. |
| **활성 / 비활성 직관 구분** | 실행 중인 계정(`● 실시간`)은 우측 상단 점이 은은하게 발광 점멸하고, 비활성 계정(`○ 캐시`)은 카드 전체가 어두워지며 모든 애니메이션이 멈춥니다. |
| **4가지 반응형 프로그레스 바** | **🔥 KOF 파워 게이지**, **에너지 시머**, **사이버 셀**, **레이저 + 스파크** 원클릭 전환. |
| **4개 언어 재시작 없이 전환** | 도구 모음 지구본 아이콘(`中 / 日 / 한 / EN`) 또는 트레이 메뉴에서 **한국어 / 简体中文 / 日本語 / English** 즉시 변경. |
| **로컬 루프백 조회 (차단 위험 0)** | 로컬 `agy.exe` / Antigravity 데몬의 `127.0.0.1` 포트만 읽으며 Google 원격 서버에 과도한 요청을 보내지 않습니다. |

---

## 화면 미리보기

### 4가지 프로그레스 바 스타일
5시간 잔량(`≥80% MAX` → `50~79%` → `20~49%` → `<20% POWER 부족`)에 따라 색상과 효과가 자동 전환됩니다:

![4가지 프로그레스 바 스타일](docs/images/bar-styles.png)

### 4개 언어 즉시 전환
도구 모음 우측의 **`한 / 中 / 日 / EN`** 버튼 또는 트레이 우클릭 → `표시 언어 / Language`에서 전환할 수 있습니다:

![4개 언어 전환 미리보기](docs/images/languages-4in1.png)

### 인라인 맞춤 설정 패널
계정별 색상(8종 프리셋 및 `#RRGGBB` 직접 입력)과 자동 새로고침 주기(`10초 / 30초 / 1분 / 5분 / 수동` 또는 최소 5초)를 설정합니다:

![맞춤 설정 패널](docs/images/quick-controls.png)

---

## 개인정보 보호 및 안전성

```mermaid
flowchart LR
    A["로컬 agy.exe / Antigravity IDE<br/>127.0.0.1 루프백"] -->|"로컬 HTTP RPC만 사용"| B["AntigravityQuotaFloat"]
    B -->|"로컬 전용 저장"| C["config.json"]
    B -->|"로컬 전용 저장"| D["accounts_cache.json"]
    B -.->|"공식 로그인 CLI"| E["profiles/"]
```

- `config.json`, `accounts_cache.json`, `profiles/`는 로컬에만 저장되며 [`.gitignore`](.gitignore) 및 [`package_release.ps1`](package_release.ps1)로 업로드 및 패키징에서 철저히 제외됩니다.
- **`＋ 추가`**: 공식 `agy.exe acp --login`으로 브라우저 로그인(2분 자동 취소 지원). 오프라인 동기화(`↻`)는 5분 쿨다운을 적용합니다.

---

## 빠른 시작

1. **Releases**에서 `AntigravityQuotaFloat-*-win-x64.zip`을 받아 압축 해제 후 **`启动额度悬浮窗.bat`** 또는 **`AntigravityQuotaFloat.exe`**를 실행합니다.
2. 소스에서 빌드하기 (Visual Studio 불필요, Windows 기본 `.NET Framework 4.x` 사용):
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 라이선스
[MIT License](LICENSE)
