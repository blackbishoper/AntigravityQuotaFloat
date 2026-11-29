<div align="center">

# AntigravityQuotaFloat

**A sleek, always-on-top Windows floating widget for monitoring multi-account Antigravity quotas in real time — pure local loopback reads, zero ban risk, 4 languages.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0ea5e9?style=flat-square)](#quick-start)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20WPF-6366f1?style=flat-square)](#option-b-build-from-source)
[![Safety](https://img.shields.io/badge/Network-127.0.0.1%20Loopback%20Only-10b981?style=flat-square)](#privacy--safety-architecture)
[![Languages](https://img.shields.io/badge/UI%20Languages-EN%20%7C%20%E4%B8%AD%20%7C%20%E6%97%A5%20%7C%20%ED%95%9C-f59e0b?style=flat-square)](#instant-multi-language-switching-en--zh-cn--ja--ko)
[![License](https://img.shields.io/badge/License-MIT-64748b?style=flat-square)](LICENSE)

**English** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

<br/>

![AntigravityQuotaFloat Overview](docs/images/hero-overview.png)

</div>

---

## Highlights

| Feature | Description |
| --- | --- |
| **Compact Always-on-Top Capsule** | Collapses into a sleek translucent pill (`265–350 px`); drag anywhere, remembers coordinates automatically, or hide to the system tray (`✕` / right-click). |
| **Live vs. Inactive Visual States** | Live running accounts (`● Live`) pulse with a soft glowing beacon; inactive cached accounts (`○ Cached`) dim the entire card to slate gray and pause all animations. |
| **4 Quota-Reactive Bar Styles** | Switch instantaneously between **KOF Power Gauge**, **Energy Shimmer**, **Cyber Energy Cells**, and **Laser + Tip Spark**. |
| **4 UI Languages (Hot-Swappable)** | Switch between **English**, **简体中文**, **日本語**, and **한국어** without restarting via the toolbar globe badge or system tray menu. |
| **Zero-Risk Local Loopback Reads** | Queries only `127.0.0.1` local RPC ports exposed by running `agy.exe` / Antigravity daemons—never polls remote Google endpoints aggressively. |
| **Single-File Native Binary** | Written in pure C# WPF (`src/Program.cs`), compiled directly with built-in Windows `.NET Framework 4.x` (`csc.exe`)—zero external dependencies. |

---

## Visual Showcase

### 4 Quota-Reactive Progress Bar Styles
Bars automatically adapt color, glow intensity, and urgency feedback to your remaining 5-hour quota (`≥80% MAX` → `50–79%` → `20–49%` → `<20% NO POWER`):

![4 Progress Bar Styles](docs/images/bar-styles.png)

### Instant Multi-Language Switching (`EN` / `zh-CN` / `ja` / `ko`)
Click the globe badge (**`EN` / `中` / `日` / `한`**) on the toolbar or right-click the system tray icon → **Language**:

![4 Languages Showcase](docs/images/languages-4in1.png)

### Inline Customization Panels
Customize per-account theme colors (8 presets or `#RRGGBB` hex) and auto-refresh frequency (`10s / 30s / 1m / 5m / Manual` or custom seconds ≥ 5s):

![Inline Customization Panels](docs/images/quick-controls.png)

---

## Privacy & Safety Architecture

```mermaid
flowchart LR
    A["Local agy.exe / Antigravity IDE<br/>127.0.0.1 Loopback Port"] -->|"Loopback HTTP RPC<br/>No remote polling"| B["AntigravityQuotaFloat"]
    B -->|"Saved locally only"| C["config.json<br/>(Window pos, theme, language)"]
    B -->|"Cached locally only"| D["accounts_cache.json<br/>(Quota snapshot)"]
    B -.->|"Official login CLI"| E["profiles/<br/>(Local OAuth profiles)"]
```

- **Local-only storage**: `config.json`, `accounts_cache.json`, and `profiles/` are **never** transmitted anywhere and are excluded by [`.gitignore`](.gitignore) and [`package_release.ps1`](package_release.ps1).
- **Safe account onboarding (`+ Add`)**: Calls official `agy.exe acp --login` in your browser with a 2-minute auto-cancel timeout (or click `✕ Cancel` anytime).
- **Cooldown guard**: Manual sync (`↻`) for standalone offline profiles enforces a 5-minute cooldown to prevent accidental repeated requests.

---

## Quick Start

### Option A: Download Prebuilt Release (Recommended)
1. Download the latest `AntigravityQuotaFloat-*-win-x64.zip` from **Releases**.
2. Extract to any folder and double-click **`启动额度悬浮窗.bat`** (or **`AntigravityQuotaFloat.exe`**).
3. Click the capsule (or `▾`) to expand, or left-click the tray icon anytime to show/hide.

### Option B: Build from Source
No Visual Studio or NuGet required—Windows 10/11 includes `.NET Framework 4.x` (`csc.exe`):

```powershell
git clone https://github.com/blackbishoper/AntigravityQuotaFloat.git
cd AntigravityQuotaFloat
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\AntigravityQuotaFloat.exe
```

### Build a Clean Release Package (PII-Safe)
Run [`package_release.ps1`](package_release.ps1) to generate a sanitized GitHub upload folder and Release ZIP—it automatically excludes `accounts_cache.json`, `config.json`, and `profiles/`, and runs a pre-zip privacy check:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\package_release.ps1
```

---

## License
Released under the [MIT License](LICENSE).
