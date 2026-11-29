<div align="center">

# AntigravityQuotaFloat

**高颜值置顶 Windows 多账号 Antigravity 额度监控悬浮窗 · 纯本地回环零封号风险 · 支持中 / 日 / 韩 / 英四语切换**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0ea5e9?style=flat-square)](#快速开始)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20WPF-6366f1?style=flat-square)](#方式二从源码编译)
[![Safety](https://img.shields.io/badge/Network-127.0.0.1%20%E7%BA%AF%E6%9C%AC%E5%9C%B0%E5%9B%9E%E7%8E%AF-10b981?style=flat-square)](#隐私与防封安全机制)
[![Languages](https://img.shields.io/badge/UI%20Languages-EN%20%7C%20%E4%B8%AD%20%7C%20%E6%97%A5%20%7C%20%ED%95%9C-f59e0b?style=flat-square)](#四语言即时切换)
[![License](https://img.shields.io/badge/License-MIT-64748b?style=flat-square)](LICENSE)

[English](README.md) | **简体中文** | [日本語](README.ja.md) | [한국어](README.ko.md)

<br/>

![AntigravityQuotaFloat 总览](docs/images/hero-overview.png)

</div>

---

## 核心特性

| 特性 | 说明 |
| --- | --- |
| **极简置顶小胶囊** | 平时可折叠成小胶囊（`265–350 px`），左键拖拽自动记住位置；点 `✕` 或右键隐藏进系统托盘，左键托盘图标秒呼出。 |
| **在线 / 离线状态一目了然** | 运行中账号（`● 实时`）右上角圆点缓慢泛光呼吸闪烁；未运行缓存账号（`○ 缓存`）整张卡片变灰暗并停止全部动画。 |
| **4 套额度反应式进度条特效** | 支持 **🔥 拳皇爆气 (Power)**、**✨ 能量流光波**、**✨ 赛博分段能量格**、**✨ 激光 + 末端火花** 一键切换。 |
| **四语言无重启即时切换** | 点击工具栏地球图标（`中 / 日 / 한 / EN`）或右键托盘菜单 `界面语言 / Language`，随时切换简体中文 / 日本語 / 한국어 / English。 |
| **纯本地回环读取（0 封号风险）** | 仅读取本机 `agy.exe` / Antigravity 引擎的 `127.0.0.1` 回环端口，不向 Google 远端服务器高频刷请求。 |
| **单文件零依赖编译** | 纯 C# WPF 单文件源码（`src/Program.cs`），直接调用 Windows 自带 `.NET Framework 4.x` 编译，无需装任何运行库。 |

---

## 图文预览

### 4 套进度条动态特效
按 5 小时剩余额度自动切换发光强度与低电量警报（`80%+ MAX` → `50~79%` → `20~49%` → `<20% 无POWER`）：

![4 套进度条特效对比](docs/images/bar-styles.png)

### 四语言即时切换
点击工具栏右上角带地球图标的 **`中 / 日 / 한 / EN`** 按钮，或右键托盘图标 -> `界面语言 / Language`：

![四语言切换预览](docs/images/languages-4in1.png)

### 个性化定制面板
支持点击账号圆点自选 8 种配色或输入 `#RRGGBB` 色号，以及自定义刷新间隔（`10秒 / 30秒 / 1分钟 / 5分钟 / 手动` 或任意 ≥ 5 秒）：

![内联配置面板](docs/images/quick-controls.png)

---

## 隐私与防封安全机制

```mermaid
flowchart LR
    A["本地 agy.exe / Antigravity IDE<br/>127.0.0.1 回环端口"] -->|"仅本地 HTTP RPC<br/>不直接高频请求远端"| B["AntigravityQuotaFloat"]
    B -->|"仅存本地"| C["config.json<br/>(位置 / 配色 / 语言)"]
    B -->|"仅存本地"| D["accounts_cache.json<br/>(本地额度缓存)"]
    B -.->|"官方登录命令"| E["profiles/<br/>(本地独立登录目录)"]
```

- **绝对隐私隔离**：`config.json`、`accounts_cache.json` 与 `profiles/` 仅保存在你的本地文件夹，已写入 [`.gitignore`](.gitignore) 并被 [`package_release.ps1`](package_release.ps1) 强制排除，绝不会上传或打包泄露个人信息。
- **添加新账号 (`＋ 添加账号`)**：调用官方 `agy.exe acp --login` 唤醒浏览器完成正常 Google 登录，2 分钟未完成自动取消并清理，也可随时点击 `✕ 取消登录`。
- **防风控冷却锁**：离线独立账号手动同步（`↻`）内置 5 分钟冷却，防止误触频繁刷号。

---

## 快速开始

### 方式一：直接下载 Release 成品包（小白推荐）
1. 前往 GitHub **Releases** 下载 `AntigravityQuotaFloat-*-win-x64.zip`。
2. 解压到任意文件夹，双击 **`启动额度悬浮窗.bat`**（或直接双击 **`AntigravityQuotaFloat.exe`**）。
3. 单击悬浮窗胶囊（或右侧 `▾` / `▴` 箭头）展开多账号卡片。

### 方式二：从源码编译
无需安装 Visual Studio，Windows 10/11 自带 `.NET Framework 4.x` 即可一行编译：

```powershell
git clone https://github.com/blackbishoper/AntigravityQuotaFloat.git
cd AntigravityQuotaFloat
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\AntigravityQuotaFloat.exe
```

### 一键纯净打包（防泄密校验）
执行 [`package_release.ps1`](package_release.ps1) 可自动生成干净的 GitHub 上传目录和 Release ZIP 包，打包前会自动扫描排除一切个人邮箱、缓存与登录凭证：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\package_release.ps1
```

---

## 开源协议
本项目基于 [MIT License](LICENSE) 开源。
