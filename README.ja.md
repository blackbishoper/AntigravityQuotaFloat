<div align="center">

# AntigravityQuotaFloat

**常に最前面に表示できる Windows 向けマルチアカウント Antigravity クォータモニター · ローカルループバック読取で BAN リスクゼロ · 4 言語対応**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0ea5e9?style=flat-square)](#クイックスタート)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20WPF-6366f1?style=flat-square)](#クイックスタート)
[![Safety](https://img.shields.io/badge/Network-127.0.0.1%20Loopback%20Only-10b981?style=flat-square)](#プライバシーと安全性)
[![Languages](https://img.shields.io/badge/UI%20Languages-EN%20%7C%20%E4%B8%AD%20%7C%20%E6%97%A5%20%7C%20%ED%95%9C-f59e0b?style=flat-square)](#4-言語の即時切り替え)
[![License](https://img.shields.io/badge/License-MIT-64748b?style=flat-square)](LICENSE)

[English](README.md) | [简体中文](README.zh-CN.md) | **日本語** | [한국어](README.ko.md)

<br/>

![AntigravityQuotaFloat 概要](docs/images/hero-overview.png)

</div>

---

## 主な特徴

| 機能 | 説明 |
| --- | --- |
| **省スペース最前面カプセル** | 折りたたみ時はコンパクトなカプセル（`265–350 px`）。ドラッグ位置を自動記憶し、`✕` または右クリックでタスクトレイに格納可能。 |
| **稼働中 / 停止中の直感表示** | 稼働中アカウント（`● リアルタイム`）は右上の丸点がゆっくり発光点滅し、停止中（`○ キャッシュ`）はカード全体が暗転して全アニメを停止します。 |
| **残量連動 4 種プログレスバー** | **🔥 KOF パワーゲージ**・**エネルギーシマー**・**サイバーセル**・**レーザースパーク** をワンクリック切替。 |
| **4 言語を即時切り替え** | ツールバーの地球アイコン（`中 / 日 / 한 / EN`）またはトレイメニューから **日本語 / 简体中文 / 한국어 / English** を再起動なしで切替可能。 |
| **ローカル限定読取 (BAN リスク 0)** | ローカルの `agy.exe` / Antigravity デーモンの `127.0.0.1` のみを参照し、Google サーバーへ高頻度アクセスしません。 |

---

## ビジュアル紹介

### 4 種類のプログレスバー演出
5 時間残量（`≥80% MAX` → `50~79%` → `20~49%` → `<20% POWER不足`）に応じて色と発光が変化します：

![4 種類のプログレスバー](docs/images/bar-styles.png)

### 4 言語の即時切り替え
ツールバー右上の **`日 / 中 / 한 / EN`** ボタン、またはトレイ右クリック → `表示言語 / Language` から切り替えられます：

![4 言語切り替えプレビュー](docs/images/languages-4in1.png)

### カスタマイズパネル
アカウントごとのテーマカラー（8 色プリセット＋`#RRGGBB` 指定）と自動更新間隔（`10秒 / 30秒 / 1分 / 5分 / 手動` または 5 秒以上の任意秒数）を設定できます：

![カスタマイズパネル](docs/images/quick-controls.png)

---

## プライバシーと安全性

```mermaid
flowchart LR
    A["ローカル agy.exe / Antigravity IDE<br/>127.0.0.1 ループバック"] -->|"ローカル HTTP RPC のみ"| B["AntigravityQuotaFloat"]
    B -->|"ローカル保存のみ"| C["config.json"]
    B -->|"ローカル保存のみ"| D["accounts_cache.json"]
    B -.->|"公式ログイン CLI"| E["profiles/"]
```

- `config.json`・`accounts_cache.json`・`profiles/` はすべてローカル保存専用で、外部送信されず [`.gitignore`](.gitignore) および [`package_release.ps1`](package_release.ps1) で除外されます。
- **`＋ 追加`**：公式 `agy.exe acp --login` 経由でブラウザログイン（2 分タイムアウト・途中キャンセル可）。オフライン同期（`↻`）には 5 分クールダウンを内蔵。

---

## クイックスタート

1. **Releases** から `AntigravityQuotaFloat-*-win-x64.zip` をダウンロードして解凍し、**`启动额度悬浮窗.bat`** または **`AntigravityQuotaFloat.exe`** をダブルクリックします。
2. ソースからビルドする場合（Visual Studio 不要、Windows 標準 `.NET Framework 4.x` を使用）：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## ライセンス
[MIT License](LICENSE)
