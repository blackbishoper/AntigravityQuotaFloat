using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using LinearGradientBrush = System.Windows.Media.LinearGradientBrush;
using Orientation = System.Windows.Controls.Orientation;

namespace AntigravityQuotaFloat
{
    public class QuotaPoolInfo
    {
        public string Name { get; set; }
        public double FiveHourPct { get; set; }
        public string FiveHourResetUtc { get; set; }
        public double WeeklyPct { get; set; }
        public string WeeklyResetUtc { get; set; }
        public bool HasData { get; set; }

        public QuotaPoolInfo()
        {
            Name = "";
            FiveHourPct = -1;
            FiveHourResetUtc = "";
            WeeklyPct = -1;
            WeeklyResetUtc = "";
            HasData = false;
        }
    }

    public class AccountQuotaRecord
    {
        public string Email { get; set; }
        public string Tier { get; set; }
        public bool IsLive { get; set; }
        public int Port { get; set; }
        public string ProfileDir { get; set; }
        public string LastUpdatedUtc { get; set; }
        public string LastManualSyncUtc { get; set; }
        public QuotaPoolInfo Gemini { get; set; }
        public QuotaPoolInfo ThirdParty { get; set; }

        public AccountQuotaRecord()
        {
            Email = "";
            Tier = "Free";
            IsLive = false;
            Port = 0;
            ProfileDir = "";
            LastUpdatedUtc = "";
            LastManualSyncUtc = "";
            Gemini = new QuotaPoolInfo { Name = "Gemini" };
            ThirdParty = new QuotaPoolInfo { Name = "Claude / GPT" };
        }
    }

    public class AppConfig
    {
        public double Left { get; set; }
        public double Top { get; set; }
        public bool Topmost { get; set; }
        public bool Expanded { get; set; }
        public string BarEffectStyle { get; set; }
        public int RefreshIntervalSeconds { get; set; }
        public string Language { get; set; }
        public Dictionary<string, string> AccountColors { get; set; }
        public List<string> AccountOrder { get; set; }

        public AppConfig()
        {
            Left = -1;
            Top = -1;
            Topmost = true;
            Expanded = false;
            BarEffectStyle = "kof";
            RefreshIntervalSeconds = 30;
            Language = "zh-CN";
            AccountColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            AccountOrder = new List<string>();
        }
    }

    public class LocalEndpoint
    {
        public int Port { get; set; }
        public string CsrfToken { get; set; }
        public string Source { get; set; }
    }

    public static class AppPaths
    {
        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string CacheFile
        {
            get { return Path.Combine(BaseDir, "accounts_cache.json"); }
        }

        public static string ConfigFile
        {
            get { return Path.Combine(BaseDir, "config.json"); }
        }

        public static string ProfilesDir
        {
            get { return Path.Combine(BaseDir, "profiles"); }
        }
    }

    public static class L10n
    {
        public static readonly string[] SupportedCodes = new string[] { "zh-CN", "ja", "ko", "en" };
        public static readonly string[] LanguageLabels = new string[] { "简体中文", "日本語", "한국어", "English" };

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            // Order: [0]=zh-CN, [1]=ja, [2]=ko, [3]=en
            { "win_title", new[] { "Antigravity 额度悬浮窗", "Antigravity クォータモニター", "Antigravity 할당량 모니터", "Antigravity Quota Float" } },
            { "tray_title", new[] { "Antigravity 多账号额度监控", "Antigravity マルチアカウント監視", "Antigravity 다중 계정 모니터", "Antigravity Multi-Account Monitor" } },
            { "hide_tip", new[] { "隐藏到托盘", "トレイに隠す", "트레이로 숨기기", "Hide to Tray" } },
            { "btn_add", new[] { "＋ 添加账号", "＋ 追加", "＋ 추가", "+ Add" } },
            { "btn_cancel_login", new[] { "✕ 取消登录", "✕ キャンセル", "✕ 취소", "✕ Cancel" } },
            { "tip_effect", new[] { "点击切换进度条特效（拳皇爆气 / 流光 / 能量格 / 火花）", "バー演出を切替（KOF / シマー / セル / スパーク）", "바 효과 전환 (KOF / 시머 / 셀 / 스파크)", "Cycle bar effect (KOF / Shimmer / Cells / Spark)" } },
            { "tip_refresh_cfg", new[] { "点击自定义自动刷新间隔", "自動更新間隔を設定", "자동 새로고침 간격 설정", "Set auto-refresh interval" } },
            { "tip_refresh_now", new[] { "立即刷新活跃账号额度", "稼働中アカウントを今すぐ更新", "활성 계정 지금 새로고침", "Refresh live accounts now" } },
            { "tip_lang", new[] { "切换界面语言 (中 / 日 / 한 / EN)", "言語切替 (中 / 日 / 한 / EN)", "언어 변경 (中 / 日 / 한 / EN)", "Switch UI language (中 / 日 / 한 / EN)" } },
            { "eff_kof", new[] { "🔥 拳皇", "🔥 KOF", "🔥 KOF", "🔥 KOF" } },
            { "eff_shimmer", new[] { "✨ 流光", "✨ シマー", "✨ 시머", "✨ Shimmer" } },
            { "eff_cells", new[] { "✨ 能量格", "✨ セル", "✨ 셀", "✨ Cells" } },
            { "eff_spark", new[] { "✨ 火花", "✨ スパーク", "✨ 스파크", "✨ Spark" } },
            { "ref_manual", new[] { "⏱ 手动", "⏱ 手動", "⏱ 수동", "⏱ Manual" } },
            { "ref_min", new[] { "⏱ {0}分", "⏱ {0}分", "⏱ {0}분", "⏱ {0}m" } },
            { "ref_sec", new[] { "⏱ {0}s", "⏱ {0}s", "⏱ {0}s", "⏱ {0}s" } },
            { "ref_panel_title", new[] { "自定义活跃账号刷新频率 (纯本地不耗流量、0风控)", "自動更新の間隔設定 (ローカル読取・通信量/BANリスクなし)", "활성 계정 새로고침 주기 (로컬 전용·위험 없음)", "Auto-refresh interval (local only, zero risk)" } },
            { "ref_10s", new[] { "10秒", "10秒", "10초", "10s" } },
            { "ref_30s", new[] { "30秒", "30秒", "30초", "30s" } },
            { "ref_1m", new[] { "1分钟", "1分", "1분", "1m" } },
            { "ref_5m", new[] { "5分钟", "5分", "5분", "5m" } },
            { "ref_man", new[] { "手动", "手動", "수동", "Manual" } },
            { "ref_unit", new[] { " 秒 (>=5秒，0=手动)", " 秒 (>=5秒, 0=手動)", " 초 (>=5초, 0=수동)", " sec (>=5, 0=Manual)" } },
            { "btn_apply", new[] { "应用", "適用", "적용", "Apply" } },
            { "toast_ref_manual", new[] { "已切换为仅手动刷新。", "手動更新のみに切り替えました。", "수동 새로고침으로 전환되었습니다.", "Switched to manual refresh only." } },
            { "toast_ref_set", new[] { "已设置自动刷新间隔：{0} 秒", "自動更新間隔を設定しました：{0} 秒", "자동 새로고침 간격 설정: {0}초", "Auto-refresh set to {0}s." } },
            { "toast_ref_invalid", new[] { "请输入有效的整数秒数。", "有効な整数秒数を入力してください。", "유효한 정수(초)를 입력하세요.", "Please enter a valid whole number of seconds." } },
            { "lang_panel_title", new[] { "选择界面语言 / Language", "表示言語を選択 / Language", "표시 언어 선택 / Language", "Select UI Language" } },
            { "lang_switched", new[] { "界面语言已切换为：简体中文", "表示言語を「日本語」に切り替えました", "표시 언어가 한국어로 변경되었습니다", "UI language switched to English." } },
            { "tray_toggle", new[] { "显示 / 隐藏悬浮窗", "表示 / 非表示", "창 표시 / 숨기기", "Show / Hide Floating Window" } },
            { "tray_refresh_now", new[] { "立即刷新活跃账号", "稼働中アカウントを更新", "활성 계정 지금 새로고침", "Refresh Live Accounts Now" } },
            { "tray_add", new[] { "＋ 添加新账号 (官方登录)", "＋ アカウント追加 (公式ログイン)", "＋ 계정 추가 (공식 로그인)", "+ Add Account (Official Login)" } },
            { "tray_ref_menu", new[] { "自动刷新频率", "自動更新間隔", "자동 새로고침 간격", "Auto-Refresh Interval" } },
            { "tray_ref_10s", new[] { "10 秒", "10 秒", "10초", "10 Seconds" } },
            { "tray_ref_30s", new[] { "30 秒 (默认)", "30 秒 (デフォルト)", "30초 (기본)", "30 Seconds (Default)" } },
            { "tray_ref_1m", new[] { "1 分钟", "1 分", "1분", "1 Minute" } },
            { "tray_ref_5m", new[] { "5 分钟", "5 分", "5분", "5 Minutes" } },
            { "tray_ref_man", new[] { "仅手动刷新", "手動更新のみ", "수동 새로고침만", "Manual Only" } },
            { "tray_eff_menu", new[] { "进度条特效", "バー演出効果", "프로그레스 바 효과", "Progress Bar Effect" } },
            { "tray_eff_kof", new[] { "🔥 拳皇爆气 (Power)", "🔥 KOF パワーゲージ", "🔥 KOF 파워 게이지", "🔥 KOF Power Gauge" } },
            { "tray_eff_shimmer", new[] { "能量流光波", "エネルギーシマー", "에너지 시머", "Energy Shimmer" } },
            { "tray_eff_cells", new[] { "赛博分段能量格", "サイバーセル", "사이버 셀", "Cyber Energy Cells" } },
            { "tray_eff_spark", new[] { "激光 + 末端火花", "レーザースパーク", "레이저 + 스파크", "Laser + Tip Spark" } },
            { "tray_lang_menu", new[] { "界面语言 / Language", "表示言語 / Language", "표시 언어 / Language", "Language / 语言" } },
            { "tray_topmost", new[] { "窗口置顶", "常に最前面に表示", "항상 위에 표시", "Always on Top" } },
            { "tray_autostart", new[] { "开机自动启动", "Windows 起動時に実行", "Windows 시작 시 자동 실행", "Launch at Startup" } },
            { "tray_reset_pos", new[] { "重置窗口位置 (右上角)", "位置をリセット (右上)", "창 위치 초기화 (오른쪽 위)", "Reset Position (Top-Right)" } },
            { "tray_open_dir", new[] { "打开工具所在目录", "フォルダを開く", "도구 폴더 열기", "Open Tool Folder" } },
            { "tray_exit", new[] { "退出", "終了", "종료", "Exit" } },
            { "empty_msg", new[] { "当前未检测到运行中的账号，点击上方「＋ 添加账号」或先打开 T3 Code / Antigravity 即可自动识别。", "稼働中のアカウントが見つかりません。「＋ 追加」からログインするか、T3 Code / Antigravity を起動してください。", "실행 중인 계정이 감지되지 않았습니다. 위의 「＋ 추가」를 누르거나 T3 Code / Antigravity를 실행하세요.", "No live accounts detected. Click \"+ Add\" above or launch T3 Code / Antigravity to detect automatically." } },
            { "state_live", new[] { "● 实时", "● リアルタイム", "● 실시간", "● Live" } },
            { "state_cached", new[] { "○ 缓存 {0}", "○ キャッシュ {0}", "○ 캐시 {0}", "○ Cached {0}" } },
            { "tip_dot_live", new[] { "运行中 · 点击自定义该账号颜色", "稼働中 · クリックして色を変更", "실행 중 · 클릭하여 계정 색상 변경", "Active · Click to customize account color" } },
            { "tip_dot_off", new[] { "未运行 · 点击自定义该账号颜色", "停止中 · クリックして色を変更", "비활성 · 클릭하여 계정 색상 변경", "Inactive · Click to customize account color" } },
            { "tip_sync", new[] { "安全同步该离线账号(5分钟冷却)", "オフラインアカウントを安全同期 (5分クールダウン)", "오프라인 계정 안전 동기화 (5분 쿨다운)", "Safely sync offline account (5m cooldown)" } },
            { "tip_del", new[] { "从列表移除缓存记录", "キャッシュ記録を削除", "캐시 기록 삭제", "Remove cached record" } },
            { "btn_ok", new[] { "确定", "確定", "확인", "OK" } },
            { "toast_hex_bad", new[] { "色号格式无效，请填写如 #34D399。", "カラーコードが無効です（例: #34D399）。", "색상 코드 형식이 잘못되었습니다 (예: #34D399).", "Invalid hex color. Use format like #34D399." } },
            { "week_pct", new[] { "周:{0:0}%", "週:{0:0}%", "주:{0:0}%", "Wk:{0:0}%" } },
            { "week_only", new[] { "仅周额度", "週間枠のみ", "주간 한도만", "Weekly Only" } },
            { "week_depleted_cd", new[] { "⏳ 周额度已用完 · {0}可用", "⏳ 週枠上限 · {0}利用可", "⏳ 주간 한도 소진 · {0} 사용 가능", "⏳ Weekly depleted · ready {0}" } },
            { "week_reset_cd", new[] { "周额度 · {0}重置", "週リセット · {0}", "주간 초기화 · {0}", "Weekly resets {0}" } },
            { "week_reset_tip", new[] { "周额度恢复时间：{0}", "週間クォータ回復時刻：{0}", "주간 할당량 초기화 시각: {0}", "Weekly quota resets at {0}" } },
            { "stage_kof_0", new[] { "MAX", "MAX", "MAX", "MAX" } },
            { "stage_kof_1", new[] { "爆气", "爆気", "폭기", "SURGE" } },
            { "stage_kof_2", new[] { "超必杀", "超必殺", "초필살", "SUPER" } },
            { "stage_kof_3", new[] { "有气", "気力有", "기력有", "READY" } },
            { "stage_kof_4", new[] { "半气", "半減", "절반", "HALF" } },
            { "stage_kof_5", new[] { "残血", "瀕死", "빈사", "LOW" } },
            { "stage_kof_6", new[] { "无POWER", "POWER不足", "POWER 부족", "NO POWER" } },
            { "stage_kof_7", new[] { "K.O.", "K.O.", "K.O.", "K.O." } },
            { "stage_shimmer_0", new[] { "MAX", "MAX", "MAX", "MAX" } },
            { "stage_shimmer_1", new[] { "极光", "極光", "오로라", "AURORA" } },
            { "stage_shimmer_2", new[] { "耀斑", "フレア", "플레어", "FLARE" } },
            { "stage_shimmer_3", new[] { "流光", "流光", "유광", "GLOW" } },
            { "stage_shimmer_4", new[] { "微芒", "微光", "미광", "FAINT" } },
            { "stage_shimmer_5", new[] { "余晖", "残光", "여광", "DUSK" } },
            { "stage_shimmer_6", new[] { "将熄", "消えかけ", "깜빡", "DIM" } },
            { "stage_shimmer_7", new[] { "黯灭", "暗転", "암전", "DARK" } },
            { "stage_cells_0", new[] { "MAX", "MAX", "MAX", "MAX" } },
            { "stage_cells_1", new[] { "满格", "満充電", "풀셀", "FULL" } },
            { "stage_cells_2", new[] { "高能", "高出力", "고출력", "HIGH" } },
            { "stage_cells_3", new[] { "稳态", "安定", "안정", "SYNC" } },
            { "stage_cells_4", new[] { "半格", "半分", "절반", "HALF" } },
            { "stage_cells_5", new[] { "低电", "低電力", "저전력", "LOW" } },
            { "stage_cells_6", new[] { "告警", "警告", "경고", "CRIT" } },
            { "stage_cells_7", new[] { "断电", "電源断", "전원단", "DEAD" } },
            { "stage_spark_0", new[] { "MAX", "MAX", "MAX", "MAX" } },
            { "stage_spark_1", new[] { "超频", "OC", "오버", "OVER" } },
            { "stage_spark_2", new[] { "烈焰", "烈火", "화염", "BLAZE" } },
            { "stage_spark_3", new[] { "炽热", "灼熱", "작열", "HEAT" } },
            { "stage_spark_4", new[] { "火星", "火花", "불꽃", "SPARK" } },
            { "stage_spark_5", new[] { "余烬", "残り火", "불씨", "EMBER" } },
            { "stage_spark_6", new[] { "冒烟", "煙", "연기", "SMOKE" } },
            { "stage_spark_7", new[] { "熄灭", "消火", "소화", "OUT" } },
            { "footer_init", new[] { "纯本地安全读取 · 0 封号风险", "ローカル安全読取 · BANリスクなし", "로컬 안전 조회 · 차단 위험 없음", "Local Safe Read · Zero Ban Risk" } },
            { "footer_fmt", new[] { "纯本地安全读取 · 活跃 {0}/{1} · 更新 {2}", "ローカル安全読取 · 稼働 {0}/{1} · 更新 {2}", "로컬 안전 조회 · 활성 {0}/{1} · 갱신 {2}", "Local Safe Read · Live {0}/{1} · {2}" } },
            { "tray_tip_fmt", new[] { "AntigravityQuotaFloat ({0}号)\nGemini: {1:0.#}% | Claude: {2:0.#}%", "AntigravityQuotaFloat ({0}件)\nGemini: {1:0.#}% | Claude: {2:0.#}%", "AntigravityQuotaFloat ({0}계정)\nGemini: {1:0.#}% | Claude: {2:0.#}%", "AntigravityQuotaFloat ({0} accts)\nGemini: {1:0.#}% | Claude: {2:0.#}%" } },
            { "tray_tip_empty", new[] { "AntigravityQuotaFloat (无活跃账号)", "AntigravityQuotaFloat (稼働なし)", "AntigravityQuotaFloat (활성 계정 없음)", "AntigravityQuotaFloat (No live accounts)" } },
            { "toast_login_wait", new[] { "请在浏览器授权后，将授权码右键粘贴到弹出的官方黑色终端窗口并按回车（3分钟超时）...", "ブラウザ認証後、表示された公式黒画面にコードを貼付けて Enter（3分でタイムアウト）...", "브라우저 인증 후 공식 터미널 창에 코드를 붙여넣고 Enter를 누르세요 (3분 제한)...", "Authorize in browser, paste the code into the official console window & press Enter (3m timeout)..." } },
            { "toast_login_rem", new[] { "请在官方黑色终端窗口右键粘贴授权码并按回车（剩余 {0} 秒自动取消）...", "公式端末ウィンドウにコードを貼付けて Enter（残り {0} 秒）...", "공식 터미널 창에 코드를 붙여넣고 Enter를 누르세요 (남은 시간 {0}초)...", "Paste code into the official console window & press Enter ({0}s left)..." } },
            { "toast_add_ok", new[] { "已成功添加并读取账号：{0}", "アカウントを追加・取得しました：{0}", "계정 추가 및 조회 완료: {0}", "Account added & loaded: {0}" } },
            { "toast_add_fail", new[] { "添加未完成。", "追加が完了しませんでした。", "계정 추가가 완료되지 않았습니다.", "Account addition incomplete." } },
            { "add_panel_title", new[] { "选择添加账号方式", "アカウント追加方法を選択", "계정 추가 방식 선택", "Choose Add-Account Method" } },
            { "add_cli_btn", new[] { "官方终端登录 (需粘贴授权码)", "公式端末ログイン (コード貼付)", "공식 터미널 로그인 (코드 붙여넣기)", "Official CLI Login (Paste Code)" } },
            { "add_cli_desc", new[] { "弹出官方命令行黑框，复制授权码右键粘贴回车（支持离线独立刷新）", "公式端末を開きコードを貼付けて Enter（オフライン個別更新可）", "공식 터미널에 코드를 붙여넣고 Enter (오프라인 개별 갱신 가능)", "Opens official CLI window to paste code (supports offline sync)" } },
            { "add_nocode_btn", new[] { "免授权码 (识别本地客户端)", "コード不要 (ローカル自動検出)", "코드 없음 (로컬 자동 감지)", "No Code (Detect Local App)" } },
            { "add_nocode_desc", new[] { "无需输码：直接在 Antigravity / T3 Code 登录或切号后点此抓取", "コード不要：Antigravity / T3 Code でログイン・切替後にクリック", "코드 불필요: Antigravity / T3 Code 로그인·전환 후 클릭하여 감지", "No code needed: sign in via Antigravity / T3 Code, then click to detect" } },
            { "toast_nocode_found", new[] { "已免授权码识别到 {0} 个活跃本地账号。", "コード不要で {0} 件の稼働アカウントを検出しました。", "코드 없이 {0}개의 활성 로컬 계정을 감지했습니다.", "Detected {0} live local account(s) without auth code." } },
            { "toast_nocode_none", new[] { "暂未发现运行中的本地客户端。请先在 Antigravity / T3 Code 登录目标账号再点此识别。", "稼働中のクライアントが見つかりません。先に Antigravity / T3 Code でログインしてください。", "실행 중인 클라이언트가 없습니다. 먼저 Antigravity / T3 Code에 로그인한 후 다시 시도하세요.", "No live client found. Sign in via Antigravity / T3 Code first, then retry." } },
            { "toast_syncing", new[] { "正在通过本地引擎安全同步 {0}...", "ローカルエンジンで {0} を安全同期中...", "로컬 엔진으로 {0} 안전 동기화 중...", "Safely syncing {0} via local engine..." } },
            { "err_no_agy", new[] { "未找到 agy.exe，请先确认已安装 Antigravity CLI。", "agy.exe が見つかりません。Antigravity CLI を確認してください。", "agy.exe를 찾을 수 없습니다. Antigravity CLI 설치를 확인하세요.", "agy.exe not found. Please confirm Antigravity CLI is installed." } },
            { "err_login_cancel", new[] { "已取消添加账号。", "アカウント追加をキャンセルしました。", "계정 추가가 취소되었습니다.", "Account addition cancelled." } },
            { "err_login_timeout", new[] { "超过 3 分钟未完成登录，已自动取消。", "3分以内にログインが完了しなかったためキャンセルしました。", "3분 내에 로그인이 완료되지 않아 자동 취소되었습니다.", "Login timed out after 3 minutes and was cancelled." } },
            { "err_no_token", new[] { "登录未完成或已取消，未生成有效凭证。", "ログイン未完了またはキャンセルされたため認証情報がありません。", "로그인이 완료되지 않았거나 취소되어 유효한 인증이 없습니다.", "Login incomplete or cancelled; no valid credential generated." } },
            { "err_no_profile", new[] { "该账号未绑定独立配置目录，在 T3 Code 或 Antigravity 中切换使用它即可自动更新。", "独立プロファイル未連携です。T3 Code / Antigravity で切り替えると自動更新されます。", "독립 프로필이 연결되지 않았습니다. T3 Code / Antigravity에서 전환하면 자동 갱신됩니다.", "No standalone profile bound. Switch to it in T3 Code / Antigravity to auto-update." } },
            { "err_cooldown", new[] { "为防止触发风控，离线上号冷却中：请 {0}分{1}秒 后再试。", "制限防止のためクールダウン中です：{0}分{1}秒後に再試行してください。", "제한 방지를 위한 쿨다운 중입니다: {0}분 {1}초 후 다시 시도하세요.", "Cooldown active to avoid rate limits: retry in {0}m {1}s." } },
            { "err_no_agy_short", new[] { "未找到 agy.exe。", "agy.exe が見つかりません。", "agy.exe를 찾을 수 없습니다.", "agy.exe not found." } },
            { "err_refresh_fail", new[] { "刷新失败。", "更新に失敗しました。", "새로고침에 실패했습니다.", "Refresh failed." } },
            { "msg_sync_ok", new[] { "已安全刷新：{0}", "安全に更新しました：{0}", "안전하게 갱신됨: {0}", "Safely refreshed: {0}" } },
            { "err_wait_quota_timeout", new[] { "已登录，但等待本地引擎返回额度超时（请检查网络代理后点击重试）。", "ログイン済みですが、ローカルエンジンからの取得がタイムアウトしました（プロキシ等を確認して再試行）。", "로그인되었으나 로컬 엔진 할당량 응답 시간이 초과되었습니다 (프록시 확인 후 재시도).", "Logged in, but local engine quota timed out (check proxy & retry)." } },
            { "err_temp_sync", new[] { "启动临时同步失败: {0}", "一時同期の起動に失敗しました: {0}", "임시 동기화 시작 실패: {0}", "Failed to start temporary sync: {0}" } },
            { "cd_soon", new[] { "即将重置", "まもなくリセット", "곧 초기화", "Resetting" } },
            { "cd_days", new[] { "{0}天{1}小时后", "{0}日{1}時間後", "{0}일 {1}시간 후", "in {0}d {1}h" } },
            { "cd_hours", new[] { "{0}小时{1}分后", "{0}時間{1}分後", "{0}시간 {1}분 후", "in {0}h {1}m" } },
            { "cd_mins", new[] { "{0}分后", "{0}分後", "{0}분 후", "in {0}m" } }
        };

        private static volatile int _langIndex = 0;

        public static string CurrentLang
        {
            get { return SupportedCodes[_langIndex]; }
        }

        public static string NormalizeLang(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return "zh-CN";
            string s = lang.Trim().ToLowerInvariant();
            if (s == "ja" || s.StartsWith("ja-")) return "ja";
            if (s == "ko" || s.StartsWith("ko-")) return "ko";
            if (s == "en" || s.StartsWith("en-")) return "en";
            return "zh-CN";
        }

        public static void SetLanguage(string lang)
        {
            string norm = NormalizeLang(lang);
            for (int i = 0; i < SupportedCodes.Length; i++)
            {
                if (SupportedCodes[i] == norm)
                {
                    _langIndex = i;
                    return;
                }
            }
            _langIndex = 0;
        }

        public static string T(string key, params object[] args)
        {
            string[] row;
            if (!Table.TryGetValue(key, out row) || row == null) return key;
            int idx = _langIndex;
            string tpl = (idx >= 0 && idx < row.Length) ? row[idx] : row[0];
            if (args != null && args.Length > 0)
            {
                return string.Format(tpl, args);
            }
            return tpl;
        }

        public static System.Windows.Media.FontFamily GetUiFont()
        {
            switch (_langIndex)
            {
                case 1: return new System.Windows.Media.FontFamily("Yu Gothic UI, Meiryo UI, Segoe UI");
                case 2: return new System.Windows.Media.FontFamily("Malgun Gothic, Segoe UI");
                case 3: return new System.Windows.Media.FontFamily("Segoe UI, Microsoft YaHei UI");
                default: return new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI");
            }
        }
    }

    public static class QuotaEngine
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 10485760 };
        private static readonly object SyncLock = new object();
        private static readonly object RefreshLock = new object();

        public static string FindAgyExecutable()
        {
            string envExe = Environment.GetEnvironmentVariable("ANTIGRAVITY_AGENTAPI_EXE");
            if (!string.IsNullOrEmpty(envExe) && File.Exists(envExe)) return envExe;

            string wingetExe = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft\\WinGet\\Links\\agy.EXE"
            );
            if (File.Exists(wingetExe)) return wingetExe;

            string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathVar.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try
                {
                    string candidate = Path.Combine(dir.Trim(), "agy.exe");
                    if (File.Exists(candidate)) return candidate;
                    string candidateCmd = Path.Combine(dir.Trim(), "agy.EXE");
                    if (File.Exists(candidateCmd)) return candidateCmd;
                }
                catch { }
            }
            return null;
        }

        public static List<LocalEndpoint> DiscoverLocalEndpoints()
        {
            List<LocalEndpoint> endpoints = new List<LocalEndpoint>();
            HashSet<int> seenPorts = new HashSet<int>();

            // 1. Discover alive agy.exe processes and their listening 127.0.0.1 ports via netstat
            try
            {
                HashSet<int> agyPids = new HashSet<int>();
                Process[] agyProcs = Process.GetProcessesByName("agy");
                foreach (Process p in agyProcs)
                {
                    try { agyPids.Add(p.Id); } catch { }
                    finally { try { p.Dispose(); } catch { } }
                }

                if (agyPids.Count > 0)
                {
                    ProcessStartInfo psi = new ProcessStartInfo("netstat.exe", "-ano -p TCP")
                    {
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (Process netstat = Process.Start(psi))
                    {
                        string output = netstat.StandardOutput.ReadToEnd();
                        netstat.WaitForExit(3000);
                        Regex rx = new Regex(@"TCP\s+127\.0\.0\.1:(\d+)\s+0\.0\.0\.0:0\s+LISTENING\s+(\d+)", RegexOptions.IgnoreCase);
                        foreach (Match m in rx.Matches(output))
                        {
                            int port;
                            int pid;
                            if (int.TryParse(m.Groups[1].Value, out port) && int.TryParse(m.Groups[2].Value, out pid))
                            {
                                if (agyPids.Contains(pid) && !seenPorts.Contains(port))
                                {
                                    seenPorts.Add(port);
                                    endpoints.Add(new LocalEndpoint { Port = port, CsrfToken = "", Source = "agy:" + pid });
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            // 2. Discover alive Antigravity IDE daemon hub_*.json files
            try
            {
                string daemonDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".gemini\\antigravity\\daemon"
                );
                if (Directory.Exists(daemonDir))
                {
                    HashSet<int> alivePids = new HashSet<int>();
                    Process[] allProcs = Process.GetProcesses();
                    foreach (Process p in allProcs)
                    {
                        try { alivePids.Add(p.Id); } catch { }
                        finally { try { p.Dispose(); } catch { } }
                    }

                    foreach (string file in Directory.GetFiles(daemonDir, "hub_*.json"))
                    {
                        try
                        {
                            string raw = File.ReadAllText(file, Encoding.UTF8);
                            Dictionary<string, object> obj = Json.Deserialize<Dictionary<string, object>>(raw);
                            if (obj == null) continue;
                            int pid = obj.ContainsKey("pid") ? Convert.ToInt32(obj["pid"]) : 0;
                            int httpPort = obj.ContainsKey("httpPort") ? Convert.ToInt32(obj["httpPort"]) : 0;
                            string csrf = obj.ContainsKey("csrfToken") ? Convert.ToString(obj["csrfToken"]) : "";
                            if (pid > 0 && alivePids.Contains(pid) && httpPort > 0 && !seenPorts.Contains(httpPort))
                            {
                                seenPorts.Add(httpPort);
                                endpoints.Add(new LocalEndpoint { Port = httpPort, CsrfToken = csrf, Source = "hub:" + pid });
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            return endpoints;
        }

        private static Dictionary<string, object> PostLocalRpc(int port, string csrfToken, string method)
        {
            string url = string.Format("http://127.0.0.1:{0}/exa.language_server_pb.LanguageServerService/{1}", port, method);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.Proxy = null; // Pure loopback, never route through system/v2ray proxy
            req.Timeout = 1500;
            req.ReadWriteTimeout = 1500;
            req.ContentType = "application/json";
            req.Headers.Add("Connect-Protocol-Version", "1");
            if (!string.IsNullOrEmpty(csrfToken))
            {
                req.Headers.Add("X-Codeium-Csrf-Token", csrfToken);
            }

            byte[] payload = Encoding.UTF8.GetBytes("{}");
            req.ContentLength = payload.Length;
            using (Stream reqStream = req.GetRequestStream())
            {
                reqStream.Write(payload, 0, payload.Length);
            }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string body = reader.ReadToEnd();
                return Json.Deserialize<Dictionary<string, object>>(body);
            }
        }

        public static AccountQuotaRecord QueryEndpoint(LocalEndpoint ep)
        {
            try
            {
                Dictionary<string, object> statusRoot = PostLocalRpc(ep.Port, ep.CsrfToken, "GetUserStatus");
                if (statusRoot == null || !statusRoot.ContainsKey("userStatus")) return null;

                Dictionary<string, object> us = statusRoot["userStatus"] as Dictionary<string, object>;
                if (us == null) return null;

                string email = us.ContainsKey("email") ? Convert.ToString(us["email"]) : "";
                if (string.IsNullOrWhiteSpace(email)) return null;

                AccountQuotaRecord rec = new AccountQuotaRecord();
                rec.Email = email.Trim();
                rec.IsLive = true;
                rec.Port = ep.Port;
                rec.LastUpdatedUtc = DateTime.UtcNow.ToString("o");

                if (us.ContainsKey("userTier") && us["userTier"] is Dictionary<string, object>)
                {
                    Dictionary<string, object> tierDict = (Dictionary<string, object>)us["userTier"];
                    if (tierDict.ContainsKey("name"))
                    {
                        rec.Tier = Convert.ToString(tierDict["name"]);
                    }
                }

                // Prefer RetrieveUserQuotaSummary for accurate 5h + Weekly breakdown
                bool gotSummary = false;
                try
                {
                    Dictionary<string, object> sumRoot = PostLocalRpc(ep.Port, ep.CsrfToken, "RetrieveUserQuotaSummary");
                    if (sumRoot != null && sumRoot.ContainsKey("response") && sumRoot["response"] is Dictionary<string, object>)
                    {
                        Dictionary<string, object> respObj = (Dictionary<string, object>)sumRoot["response"];
                        if (respObj.ContainsKey("groups") && respObj["groups"] is ArrayList)
                        {
                            ArrayList groups = (ArrayList)respObj["groups"];
                            foreach (object gObj in groups)
                            {
                                Dictionary<string, object> g = gObj as Dictionary<string, object>;
                                if (g == null) continue;
                                string disp = g.ContainsKey("displayName") ? Convert.ToString(g["displayName"]) : "";
                                ArrayList buckets = g.ContainsKey("buckets") ? (g["buckets"] as ArrayList) : null;
                                if (buckets == null) continue;

                                QuotaPoolInfo target = disp.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0
                                    ? rec.Gemini
                                    : rec.ThirdParty;

                                foreach (object bObj in buckets)
                                {
                                    Dictionary<string, object> b = bObj as Dictionary<string, object>;
                                    if (b == null) continue;
                                    string win = b.ContainsKey("window") ? Convert.ToString(b["window"]) : "";
                                    double rem = b.ContainsKey("remainingFraction") ? Convert.ToDouble(b["remainingFraction"]) * 100.0 : -1;
                                    string rst = b.ContainsKey("resetTime") ? Convert.ToString(b["resetTime"]) : "";

                                    if (win == "5h")
                                    {
                                        target.FiveHourPct = rem;
                                        target.FiveHourResetUtc = rst;
                                        target.HasData = true;
                                    }
                                    else if (win == "weekly")
                                    {
                                        target.WeeklyPct = rem;
                                        target.WeeklyResetUtc = rst;
                                        target.HasData = true;
                                    }
                                }
                            }
                            gotSummary = rec.Gemini.HasData || rec.ThirdParty.HasData;
                        }
                    }
                }
                catch { }

                // Fallback to GetUserStatus clientModelConfigs if summary unavailable
                if (!gotSummary && us.ContainsKey("cascadeModelConfigData") && us["cascadeModelConfigData"] is Dictionary<string, object>)
                {
                    Dictionary<string, object> cmc = (Dictionary<string, object>)us["cascadeModelConfigData"];
                    if (cmc.ContainsKey("clientModelConfigs") && cmc["clientModelConfigs"] is ArrayList)
                    {
                        foreach (object mObj in (ArrayList)cmc["clientModelConfigs"])
                        {
                            Dictionary<string, object> m = mObj as Dictionary<string, object>;
                            if (m == null) continue;
                            string label = m.ContainsKey("label") ? Convert.ToString(m["label"]) : "";
                            Dictionary<string, object> qi = m.ContainsKey("quotaInfo") ? (m["quotaInfo"] as Dictionary<string, object>) : null;
                            if (qi == null || !qi.ContainsKey("remainingFraction")) continue;

                            double pct = Convert.ToDouble(qi["remainingFraction"]) * 100.0;
                            string rst = qi.ContainsKey("resetTime") ? Convert.ToString(qi["resetTime"]) : "";

                            if (label.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                if (!rec.Gemini.HasData || pct < rec.Gemini.FiveHourPct)
                                {
                                    rec.Gemini.FiveHourPct = pct;
                                    rec.Gemini.FiveHourResetUtc = rst;
                                    rec.Gemini.HasData = true;
                                }
                            }
                            else if (label.IndexOf("Claude", StringComparison.OrdinalIgnoreCase) >= 0 || label.IndexOf("GPT", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                if (!rec.ThirdParty.HasData || pct < rec.ThirdParty.FiveHourPct)
                                {
                                    rec.ThirdParty.FiveHourPct = pct;
                                    rec.ThirdParty.FiveHourResetUtc = rst;
                                    rec.ThirdParty.HasData = true;
                                }
                            }
                        }
                    }
                }

                return rec;
            }
            catch
            {
                return null;
            }
        }

        public static List<AccountQuotaRecord> LoadCache()
        {
            lock (SyncLock)
            {
                try
                {
                    if (!File.Exists(AppPaths.CacheFile)) return new List<AccountQuotaRecord>();
                    string raw = File.ReadAllText(AppPaths.CacheFile, Encoding.UTF8);
                    List<AccountQuotaRecord> list = Json.Deserialize<List<AccountQuotaRecord>>(raw);
                    return list ?? new List<AccountQuotaRecord>();
                }
                catch
                {
                    return new List<AccountQuotaRecord>();
                }
            }
        }

        public static void SaveCache(List<AccountQuotaRecord> records)
        {
            lock (SyncLock)
            {
                try
                {
                    string jsonStr = Json.Serialize(records);
                    File.WriteAllText(AppPaths.CacheFile, jsonStr, Encoding.UTF8);
                }
                catch { }
            }
        }

        public static List<AccountQuotaRecord> RefreshAllLive()
        {
            lock (RefreshLock)
            {
                List<AccountQuotaRecord> cachedBefore = LoadCache();
                HashSet<string> initialEmails = new HashSet<string>(
                    cachedBefore.Where(c => !string.IsNullOrWhiteSpace(c.Email)).Select(c => c.Email),
                    StringComparer.OrdinalIgnoreCase);

                List<LocalEndpoint> eps = DiscoverLocalEndpoints();
                List<AccountQuotaRecord> liveRecords = new List<AccountQuotaRecord>();
                foreach (LocalEndpoint ep in eps)
                {
                    AccountQuotaRecord live = QueryEndpoint(ep);
                    if (live != null) liveRecords.Add(live);
                }

                // Re-read cache right before merging so concurrent deletions or manual syncs are respected
                List<AccountQuotaRecord> latestCache = LoadCache();
                Dictionary<string, AccountQuotaRecord> byEmail = new Dictionary<string, AccountQuotaRecord>(StringComparer.OrdinalIgnoreCase);
                foreach (AccountQuotaRecord c in latestCache)
                {
                    if (string.IsNullOrWhiteSpace(c.Email)) continue;
                    c.IsLive = false;
                    c.Port = 0;
                    byEmail[c.Email] = c;
                }

                foreach (AccountQuotaRecord live in liveRecords)
                {
                    if (byEmail.ContainsKey(live.Email))
                    {
                        AccountQuotaRecord existing = byEmail[live.Email];
                        if (string.IsNullOrEmpty(live.ProfileDir) && !string.IsNullOrEmpty(existing.ProfileDir))
                        {
                            live.ProfileDir = existing.ProfileDir;
                        }
                        if (!string.IsNullOrEmpty(existing.LastManualSyncUtc))
                        {
                            live.LastManualSyncUtc = existing.LastManualSyncUtc;
                        }
                    }
                    byEmail[live.Email] = live;
                }

                List<AccountQuotaRecord> result = byEmail.Values
                    .OrderByDescending(x => x.IsLive)
                    .ThenBy(x => x.Email, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                SaveCache(result);
                return result;
            }
        }

        public static void RemoveCachedAccount(string email)
        {
            List<AccountQuotaRecord> cached = LoadCache();
            List<AccountQuotaRecord> kept = cached.Where(x => !string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase)).ToList();
            SaveCache(kept);
        }

        public static string RunInteractiveAddAccount(CancellationToken cancelToken, Action<int> onRemainingSeconds, out string errorMessage)
        {
            errorMessage = null;
            string agyExe = FindAgyExecutable();
            if (string.IsNullOrEmpty(agyExe))
            {
                errorMessage = L10n.T("err_no_agy");
                return null;
            }

            if (!Directory.Exists(AppPaths.ProfilesDir))
            {
                Directory.CreateDirectory(AppPaths.ProfilesDir);
            }

            string profileDir = Path.Combine(AppPaths.ProfilesDir, "acc_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(profileDir);

            // Step 1: Run official `agy.exe acp --gemini-dir <profileDir> --app-data-dir antigravity-acp --login`
            // Show native official console window so user can paste the OAuth code directly (no interception).
            // Wait up to 180 seconds (3 minutes); auto-cancel and clean up if uncompleted.
            ProcessStartInfo loginPsi = new ProcessStartInfo(agyExe,
                string.Format("acp --gemini-dir \"{0}\" --app-data-dir antigravity-acp --login", profileDir))
            {
                UseShellExecute = false,
                CreateNoWindow = false
            };

            bool timedOut = false;
            bool userCancelled = false;
            using (Process loginProc = Process.Start(loginPsi))
            {
                DateTime deadline = DateTime.UtcNow.AddSeconds(180);
                int lastReported = -1;
                while (loginProc != null && !loginProc.HasExited)
                {
                    if (cancelToken.IsCancellationRequested)
                    {
                        userCancelled = true;
                        try { loginProc.Kill(); } catch { }
                        break;
                    }
                    double rem = (deadline - DateTime.UtcNow).TotalSeconds;
                    if (rem <= 0)
                    {
                        timedOut = true;
                        try { loginProc.Kill(); } catch { }
                        break;
                    }
                    int sec = (int)Math.Ceiling(rem);
                    if (sec != lastReported && onRemainingSeconds != null)
                    {
                        lastReported = sec;
                        onRemainingSeconds(sec);
                    }
                    Thread.Sleep(400);
                }
            }

            if (userCancelled)
            {
                try { Directory.Delete(profileDir, true); } catch { }
                errorMessage = L10n.T("err_login_cancel");
                return null;
            }

            if (timedOut)
            {
                try { Directory.Delete(profileDir, true); } catch { }
                errorMessage = L10n.T("err_login_timeout");
                return null;
            }

            string tokenFile = Path.Combine(profileDir, "antigravity-acp\\antigravity-oauth-token");
            if (!File.Exists(tokenFile))
            {
                try { Directory.Delete(profileDir, true); } catch { }
                errorMessage = L10n.T("err_no_token");
                return null;
            }

            // Step 2: Briefly sync quota via official local agy acp process and shut it down cleanly
            AccountQuotaRecord synced = FetchProfileOnceAndStop(agyExe, profileDir, out errorMessage);
            if (synced == null)
            {
                return null;
            }
            return synced.Email;
        }

        public static AccountQuotaRecord SyncManagedProfileWithCooldown(string email, string profileDir, out string message)
        {
            message = "";
            if (string.IsNullOrEmpty(profileDir) || !Directory.Exists(profileDir))
            {
                message = L10n.T("err_no_profile");
                return null;
            }

            List<AccountQuotaRecord> cached = LoadCache();
            AccountQuotaRecord target = cached.FirstOrDefault(x => string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase));
            if (target != null && !string.IsNullOrEmpty(target.LastManualSyncUtc))
            {
                DateTime lastSync;
                if (DateTime.TryParse(target.LastManualSyncUtc, out lastSync))
                {
                    TimeSpan elapsed = DateTime.UtcNow - lastSync.ToUniversalTime();
                    if (elapsed.TotalSeconds < 300)
                    {
                        int remainSec = (int)Math.Ceiling(300 - elapsed.TotalSeconds);
                        int mins = remainSec / 60;
                        int secs = remainSec % 60;
                        message = L10n.T("err_cooldown", mins, secs);
                        return null;
                    }
                }
            }

            string agyExe = FindAgyExecutable();
            if (string.IsNullOrEmpty(agyExe))
            {
                message = L10n.T("err_no_agy_short");
                return null;
            }

            string err;
            AccountQuotaRecord rec = FetchProfileOnceAndStop(agyExe, profileDir, out err);
            if (rec == null)
            {
                message = err ?? L10n.T("err_refresh_fail");
                return null;
            }
            message = L10n.T("msg_sync_ok", rec.Email);
            return rec;
        }

        private static AccountQuotaRecord FetchProfileOnceAndStop(string agyExe, string profileDir, out string errorMessage)
        {
            errorMessage = null;
            HashSet<int> beforePorts = new HashSet<int>(DiscoverLocalEndpoints().Select(e => e.Port));

            ProcessStartInfo acpPsi = new ProcessStartInfo(agyExe,
                string.Format("acp --gemini-dir \"{0}\" --app-data-dir antigravity-acp", profileDir))
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            Process proc = null;
            try
            {
                proc = Process.Start(acpPsi);
                AccountQuotaRecord found = null;
                DateTime deadline = DateTime.UtcNow.AddSeconds(20);

                while (DateTime.UtcNow < deadline && proc != null && !proc.HasExited)
                {
                    Thread.Sleep(700);
                    List<LocalEndpoint> current = DiscoverLocalEndpoints();
                    foreach (LocalEndpoint ep in current)
                    {
                        if (beforePorts.Contains(ep.Port)) continue;
                        AccountQuotaRecord q = QueryEndpoint(ep);
                        if (q != null && (q.Gemini.HasData || q.ThirdParty.HasData))
                        {
                            found = q;
                            break;
                        }
                    }
                    if (found != null) break;
                }

                if (found == null)
                {
                    errorMessage = L10n.T("err_wait_quota_timeout");
                    return null;
                }

                found.ProfileDir = profileDir;
                found.IsLive = false;
                found.Port = 0;
                found.LastUpdatedUtc = DateTime.UtcNow.ToString("o");
                found.LastManualSyncUtc = DateTime.UtcNow.ToString("o");

                List<AccountQuotaRecord> all = LoadCache();
                all.RemoveAll(x => string.Equals(x.Email, found.Email, StringComparison.OrdinalIgnoreCase));
                all.Add(found);
                SaveCache(all);

                return found;
            }
            catch (Exception ex)
            {
                errorMessage = L10n.T("err_temp_sync", ex.Message);
                return null;
            }
            finally
            {
                if (proc != null)
                {
                    try
                    {
                        if (!proc.HasExited) proc.Kill();
                        proc.Dispose();
                    }
                    catch { }
                }
            }
        }

        public static string FormatResetCountdown(string utcStr)
        {
            if (string.IsNullOrWhiteSpace(utcStr)) return "";
            DateTime dt;
            if (!DateTime.TryParse(utcStr, out dt)) return "";
            TimeSpan diff = dt.ToUniversalTime() - DateTime.UtcNow;
            if (diff.TotalSeconds <= 0) return L10n.T("cd_soon");
            if (diff.TotalDays >= 1)
            {
                return L10n.T("cd_days", (int)diff.TotalDays, diff.Hours);
            }
            if (diff.TotalHours >= 1)
            {
                return L10n.T("cd_hours", (int)diff.TotalHours, diff.Minutes);
            }
            return L10n.T("cd_mins", Math.Max(1, (int)diff.TotalMinutes));
        }

        public static string FormatLocalTimeShort(string utcStr)
        {
            if (string.IsNullOrWhiteSpace(utcStr)) return "";
            DateTime dt;
            if (!DateTime.TryParse(utcStr, out dt)) return "";
            return dt.ToLocalTime().ToString("HH:mm");
        }

        public static string FormatLocalDateTime(string utcStr)
        {
            if (string.IsNullOrWhiteSpace(utcStr)) return "";
            DateTime dt;
            if (!DateTime.TryParse(utcStr, out dt)) return "";
            return dt.ToLocalTime().ToString("MM-dd HH:mm");
        }
    }

    public static class ConfigStore
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        private const string AutoStartRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "AntigravityQuotaFloat";

        public static AppConfig Load()
        {
            try
            {
                if (!File.Exists(AppPaths.ConfigFile)) return new AppConfig();
                string raw = File.ReadAllText(AppPaths.ConfigFile, Encoding.UTF8);
                AppConfig cfg = Json.Deserialize<AppConfig>(raw);
                if (cfg == null) return new AppConfig();
                if (string.IsNullOrEmpty(cfg.BarEffectStyle)) cfg.BarEffectStyle = "kof";
                if (cfg.RefreshIntervalSeconds < 0) cfg.RefreshIntervalSeconds = 30;
                if (cfg.RefreshIntervalSeconds > 0 && cfg.RefreshIntervalSeconds < 5) cfg.RefreshIntervalSeconds = 5;
                cfg.Language = L10n.NormalizeLang(cfg.Language);
                if (cfg.AccountColors == null)
                {
                    cfg.AccountColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    cfg.AccountColors = new Dictionary<string, string>(cfg.AccountColors, StringComparer.OrdinalIgnoreCase);
                }
                if (cfg.AccountOrder == null)
                {
                    cfg.AccountOrder = new List<string>();
                }
                return cfg;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public static void Save(AppConfig cfg)
        {
            try
            {
                File.WriteAllText(AppPaths.ConfigFile, Json.Serialize(cfg), Encoding.UTF8);
            }
            catch { }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AutoStartValueName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exePath = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue(AutoStartValueName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(AutoStartValueName, false);
                    }
                }
            }
            catch { }
        }
    }

    public class FloatingWindow : Window
    {
        private AppConfig _config;
        private List<AccountQuotaRecord> _accounts = new List<AccountQuotaRecord>();
        private DispatcherTimer _refreshTimer;
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ToolStripMenuItem _topmostMenu;
        private WinForms.ToolStripMenuItem _autoStartMenu;

        private Border _rootBorder;
        private StackPanel _rootStack;
        private Grid _pillHeader;
        private TextBlock _pillSummaryText;
        private System.Windows.Shapes.Ellipse _pillStatusDot;
        private TextBlock _chevronText;
        private StackPanel _expandedContainer;
        private ScrollViewer _cardsScrollViewer;
        private StackPanel _cardsPanel;
        private TextBlock _footerText;
        private TextBlock _toastText;
        private string _lastRenderSignature = "";

        private bool _isDragging = false;
        private System.Windows.Point _dragStartScreen;
        private double _startLeft;
        private double _startTop;
        private bool _movedDuringDrag = false;
        private bool _isAddingAccount = false;
        private Button _addBtn;
        private Button _effectBtn;
        private Button _refreshIntervalBtn;
        private Button _langBtn;
        private Button _refreshBtn;
        private Button _hideBtn;
        private StackPanel _addModePanel;
        private StackPanel _refreshPanel;
        private StackPanel _langPanel;
        private TextBox _customRefreshBox;
        private CancellationTokenSource _loginCts;
        private DispatcherTimer _toastTimer;
        private string _openPaletteEmail = "";
        private WinForms.ToolStripMenuItem _trayRefreshMenu;
        private WinForms.ToolStripMenuItem _trayEffectMenu;
        private WinForms.ToolStripMenuItem _trayLangMenu;

        private static readonly string[] PresetColorHexes = new string[]
        {
            "#34D399", "#60A5FA", "#A78BFA", "#FBBF24",
            "#F472B6", "#22D3EE", "#FB7185", "#E2E8F0"
        };

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        public FloatingWindow()
        {
            _config = ConfigStore.Load();
            L10n.SetLanguage(_config.Language);

            Title = L10n.T("win_title");
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Topmost = _config.Topmost;

            BuildUi();
            ApplyPositionOrDefault();
            SetupTray();

            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        private void BuildUi()
        {
            LinearGradientBrush rootBg = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            rootBg.GradientStops.Add(new GradientStop(Color.FromArgb(244, 9, 13, 24), 0.0));
            rootBg.GradientStops.Add(new GradientStop(Color.FromArgb(240, 17, 24, 39), 0.55));
            rootBg.GradientStops.Add(new GradientStop(Color.FromArgb(244, 11, 15, 28), 1.0));

            LinearGradientBrush rootFrameBrush = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            rootFrameBrush.GradientStops.Add(new GradientStop(Color.FromArgb(190, 250, 204, 21), 0.0));
            rootFrameBrush.GradientStops.Add(new GradientStop(Color.FromArgb(130, 56, 189, 248), 0.45));
            rootFrameBrush.GradientStops.Add(new GradientStop(Color.FromArgb(120, 71, 85, 105), 1.0));

            _rootBorder = new Border
            {
                Background = rootBg,
                BorderBrush = rootFrameBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 9, 12, 9),
                MinWidth = 265,
                MaxWidth = 350,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 18,
                    ShadowDepth = 3,
                    Opacity = 0.55
                }
            };

            _rootStack = new StackPanel { Orientation = Orientation.Vertical };

            // --- Collapsed Pill / Top KOF Arcade Header ---
            _pillHeader = new Grid { Cursor = Cursors.SizeAll, Background = Brushes.Transparent };
            _pillHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _pillHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _pillHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border orbShell = new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(95, 253, 224, 71)),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1.5, 8, 0)
            };
            _pillStatusDot = new System.Windows.Shapes.Ellipse
            {
                Width = 7.5,
                Height = 7.5,
                Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(52, 211, 153),
                    BlurRadius = 7,
                    ShadowDepth = 0,
                    Opacity = 0.9
                }
            };
            DoubleAnimation orbPulse = new DoubleAnimation(1.0, 0.45, TimeSpan.FromSeconds(1.3))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            _pillStatusDot.BeginAnimation(UIElement.OpacityProperty, orbPulse);
            orbShell.Child = _pillStatusDot;
            Grid.SetColumn(orbShell, 0);
            _pillHeader.Children.Add(orbShell);

            // KOF Arcade Metallic Skewed Hero Title: AntigravityQuotaFloat
            Grid titleStage = new Grid
            {
                VerticalAlignment = VerticalAlignment.Center
            };

            LinearGradientBrush heroTitleGrad = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            heroTitleGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 255), 0.0));
            heroTitleGrad.GradientStops.Add(new GradientStop(Color.FromRgb(254, 240, 138), 0.48));
            heroTitleGrad.GradientStops.Add(new GradientStop(Color.FromRgb(251, 191, 36), 0.72));
            heroTitleGrad.GradientStops.Add(new GradientStop(Color.FromRgb(226, 232, 240), 1.0));

            _pillSummaryText = new TextBlock
            {
                Text = "AntigravityQuotaFloat",
                Foreground = heroTitleGrad,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 13.5,
                FontWeight = FontWeights.ExtraBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5, 0, 8, 2),
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = new SkewTransform(-10, 0),
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(245, 158, 11),
                    BlurRadius = 7,
                    ShadowDepth = 0,
                    Opacity = 0.48
                }
            };
            titleStage.Children.Add(_pillSummaryText);

            // Glyph-masked metallic glint with smooth fade-in and fade-out (never draws a box)
            TranslateTransform titleSheenTt = new TranslateTransform(-0.85, 0);
            LinearGradientBrush titleSheen = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 0.18),
                RelativeTransform = titleSheenTt
            };
            titleSheen.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.0));
            titleSheen.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.34));
            titleSheen.GradientStops.Add(new GradientStop(Color.FromArgb(235, 255, 255, 255), 0.50));
            titleSheen.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.66));
            titleSheen.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

            TextBlock titleSheenText = new TextBlock
            {
                Text = "AntigravityQuotaFloat",
                Foreground = titleSheen,
                FontFamily = _pillSummaryText.FontFamily,
                FontSize = _pillSummaryText.FontSize,
                FontWeight = _pillSummaryText.FontWeight,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = _pillSummaryText.Margin,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = new SkewTransform(-10, 0),
                IsHitTestVisible = false,
                Opacity = 0.0
            };

            DoubleAnimationUsingKeyFrames sheenAnim = new DoubleAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            sheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-0.85, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            sheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.85, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.25))));
            sheenAnim.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.85, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4.6))));
            titleSheenTt.BeginAnimation(TranslateTransform.XProperty, sheenAnim);

            DoubleAnimationUsingKeyFrames sheenFade = new DoubleAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            sheenFade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            sheenFade.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.25))));
            sheenFade.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.85))));
            sheenFade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.20))));
            sheenFade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4.6))));
            titleSheenText.BeginAnimation(UIElement.OpacityProperty, sheenFade);

            titleStage.Children.Add(titleSheenText);

            Grid.SetColumn(titleStage, 1);
            _pillHeader.Children.Add(titleStage);

            StackPanel headerBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            _hideBtn = MakeMiniIconButton("✕", L10n.T("hide_tip"), delegate { HideWindow(); });
            _chevronText = new TextBlock
            {
                Text = _config.Expanded ? "▴" : "▾",
                Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0),
                Padding = new Thickness(2, 0, 2, 0),
                Cursor = Cursors.Hand
            };
            _chevronText.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                ToggleExpand();
            };
            headerBtns.Children.Add(_chevronText);
            headerBtns.Children.Add(_hideBtn);
            Grid.SetColumn(headerBtns, 2);
            _pillHeader.Children.Add(headerBtns);

            _pillHeader.PreviewMouseLeftButtonDown += Header_MouseDown;
            _pillHeader.PreviewMouseMove += Header_MouseMove;
            _pillHeader.PreviewMouseLeftButtonUp += Header_MouseUp;
            _pillHeader.MouseRightButtonUp += delegate { HideWindow(); };

            _rootStack.Children.Add(_pillHeader);

            // --- Expanded Multi-Account Dashboard ---
            _expandedContainer = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = _config.Expanded ? Visibility.Visible : Visibility.Collapsed,
                Margin = new Thickness(0, 8, 0, 2)
            };

            // KOF Arcade glowing accent divider
            LinearGradientBrush dividerGrad = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0.5),
                EndPoint = new System.Windows.Point(1, 0.5)
            };
            dividerGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 253, 224, 71), 0.0));
            dividerGrad.GradientStops.Add(new GradientStop(Color.FromArgb(145, 253, 224, 71), 0.25));
            dividerGrad.GradientStops.Add(new GradientStop(Color.FromArgb(115, 56, 189, 248), 0.75));
            dividerGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 56, 189, 248), 1.0));
            _expandedContainer.Children.Add(new Border
            {
                Height = 1,
                Margin = new Thickness(0, 0, 0, 8),
                Background = dividerGrad
            });

            // Action toolbar
            Grid toolbar = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _addBtn = MakePillActionButton(L10n.T("btn_add"), new SolidColorBrush(Color.FromArgb(60, 59, 130, 246)), new SolidColorBrush(Color.FromRgb(147, 197, 253)));
            _addBtn.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
            _addBtn.Click += delegate
            {
                if (_isAddingAccount)
                {
                    if (_loginCts != null) _loginCts.Cancel();
                }
                else
                {
                    ToggleInlinePanel(_addModePanel);
                }
            };
            Grid.SetColumn(_addBtn, 0);
            toolbar.Children.Add(_addBtn);

            _effectBtn = MakePillActionButton(GetEffectButtonLabel(), new SolidColorBrush(Color.FromArgb(65, 245, 158, 11)), new SolidColorBrush(Color.FromRgb(253, 224, 71)));
            _effectBtn.Margin = new Thickness(4, 0, 0, 0);
            _effectBtn.ToolTip = L10n.T("tip_effect");
            _effectBtn.Click += delegate { CycleBarEffect(); };
            Grid.SetColumn(_effectBtn, 1);
            toolbar.Children.Add(_effectBtn);

            _refreshIntervalBtn = MakePillActionButton(GetRefreshButtonLabel(), new SolidColorBrush(Color.FromArgb(50, 148, 163, 184)), new SolidColorBrush(Color.FromRgb(203, 213, 225)));
            _refreshIntervalBtn.Margin = new Thickness(4, 0, 0, 0);
            _refreshIntervalBtn.ToolTip = L10n.T("tip_refresh_cfg");
            _refreshIntervalBtn.Click += delegate { ToggleInlinePanel(_refreshPanel); };
            Grid.SetColumn(_refreshIntervalBtn, 2);
            toolbar.Children.Add(_refreshIntervalBtn);

            _langBtn = MakePillActionButton("", new SolidColorBrush(Color.FromArgb(50, 148, 163, 184)), new SolidColorBrush(Color.FromRgb(203, 213, 225)));
            _langBtn.Content = BuildLangButtonContent();
            _langBtn.Margin = new Thickness(4, 0, 0, 0);
            _langBtn.Padding = new Thickness(6, 3, 6, 3);
            _langBtn.ToolTip = L10n.T("tip_lang");
            _langBtn.Click += delegate { ToggleInlinePanel(_langPanel); };
            Grid.SetColumn(_langBtn, 3);
            toolbar.Children.Add(_langBtn);

            _refreshBtn = MakePillActionButton("↻", new SolidColorBrush(Color.FromArgb(50, 148, 163, 184)), new SolidColorBrush(Color.FromRgb(203, 213, 225)));
            _refreshBtn.Margin = new Thickness(4, 0, 0, 0);
            _refreshBtn.Padding = new Thickness(7, 3, 7, 3);
            _refreshBtn.ToolTip = L10n.T("tip_refresh_now");
            _refreshBtn.Click += delegate { TriggerRefreshAsync(false); };
            Grid.SetColumn(_refreshBtn, 4);
            toolbar.Children.Add(_refreshBtn);

            _expandedContainer.Children.Add(toolbar);

            // Inline two-mode Add Account panel (CLI auth code vs. no-code local detection)
            _addModePanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 8)
            };
            PopulateAddModePanel();
            _expandedContainer.Children.Add(_addModePanel);

            // Inline custom refresh interval settings bar
            _refreshPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 8)
            };
            PopulateRefreshSettingsPanel();
            _expandedContainer.Children.Add(_refreshPanel);

            // Inline language selector bar
            _langPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 8)
            };
            PopulateLanguageSettingsPanel();
            _expandedContainer.Children.Add(_langPanel);

            // Toast notification line
            _toastText = new TextBlock
            {
                Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 6)
            };
            _expandedContainer.Children.Add(_toastText);

            // Scrollable cards area with sleek thin dark scrollbar
            _cardsScrollViewer = new ScrollViewer
            {
                MaxHeight = 420,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            string sbXaml = @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
              <Setter Property='Width' Value='5'/>
              <Setter Property='MinWidth' Value='5'/>
              <Setter Property='Margin' Value='4,0,0,0'/>
              <Setter Property='Template'>
                <Setter.Value>
                  <ControlTemplate TargetType='ScrollBar'>
                    <Track Name='PART_Track' IsDirectionReversed='True'>
                      <Track.Thumb>
                        <Thumb>
                          <Thumb.Template>
                            <ControlTemplate TargetType='Thumb'>
                              <Border Background='#6694A3B8' CornerRadius='2.5'/>
                            </ControlTemplate>
                          </Thumb.Template>
                        </Thumb>
                      </Track.Thumb>
                    </Track>
                  </ControlTemplate>
                </Setter.Value>
              </Setter>
            </Style>";
            _cardsScrollViewer.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), (Style)System.Windows.Markup.XamlReader.Parse(sbXaml));
            _cardsPanel = new StackPanel { Orientation = Orientation.Vertical };
            _cardsScrollViewer.Content = _cardsPanel;
            _expandedContainer.Children.Add(_cardsScrollViewer);

            // Footer
            _footerText = new TextBlock
            {
                Text = L10n.T("footer_init"),
                Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10.5,
                Margin = new Thickness(0, 6, 0, 0)
            };
            _expandedContainer.Children.Add(_footerText);

            _rootStack.Children.Add(_expandedContainer);
            _rootBorder.Child = _rootStack;
            Content = _rootBorder;
        }

        private static ControlTemplate BuildArcadeButtonTemplate(CornerRadius cornerRadius, Color hoverBorderColor)
        {
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, cornerRadius);
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(hoverBorderColor), "bd"));
            hover.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, "bd"));
            tpl.Triggers.Add(hover);

            Trigger pressed = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
            pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.72, "bd"));
            tpl.Triggers.Add(pressed);

            return tpl;
        }

        private Button MakeMiniIconButton(string text, string tooltip, Action onClick)
        {
            Button btn = new Button
            {
                Content = text,
                ToolTip = tooltip,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                FontSize = 11,
                Padding = new Thickness(5, 1, 5, 1),
                Opacity = 0.88,
                Cursor = Cursors.Hand,
                Template = BuildArcadeButtonTemplate(new CornerRadius(4), Color.FromArgb(160, 253, 224, 71))
            };
            btn.Click += delegate { onClick(); };
            return btn;
        }

        private Button MakePillActionButton(string text, Brush bg, Brush fg)
        {
            Button btn = new Button
            {
                Content = text,
                Background = bg,
                Foreground = fg,
                BorderBrush = new SolidColorBrush(Color.FromArgb(85, 148, 163, 184)),
                BorderThickness = new Thickness(1),
                FontFamily = L10n.GetUiFont(),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(9, 3, 9, 3),
                Opacity = 0.92,
                Cursor = Cursors.Hand,
                Template = BuildArcadeButtonTemplate(new CornerRadius(5), Color.FromArgb(215, 253, 224, 71))
            };
            return btn;
        }

        private bool IsInsideHeaderControl(DependencyObject source)
        {
            DependencyObject cur = source;
            while (cur != null && cur != _pillHeader)
            {
                if (cur is System.Windows.Controls.Primitives.ButtonBase || cur == _chevronText)
                {
                    return true;
                }
                cur = VisualTreeHelper.GetParent(cur);
            }
            return false;
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (IsInsideHeaderControl(e.OriginalSource as DependencyObject)) return;
            _isDragging = true;
            _movedDuringDrag = false;
            _dragStartScreen = PointToScreen(e.GetPosition(this));
            _startLeft = Left;
            _startTop = Top;
            _pillHeader.CaptureMouse();
        }

        private void Header_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_isDragging) return;
            System.Windows.Point cur = PointToScreen(e.GetPosition(this));
            double dxPhys = cur.X - _dragStartScreen.X;
            double dyPhys = cur.Y - _dragStartScreen.Y;
            if (Math.Abs(dxPhys) > 3 || Math.Abs(dyPhys) > 3)
            {
                _movedDuringDrag = true;
                Vector deltaDip = new Vector(dxPhys, dyPhys);
                PresentationSource pSrc = PresentationSource.FromVisual(this);
                if (pSrc != null && pSrc.CompositionTarget != null)
                {
                    deltaDip = pSrc.CompositionTarget.TransformFromDevice.Transform(deltaDip);
                }
                Left = _startLeft + deltaDip.X;
                Top = _startTop + deltaDip.Y;
            }
        }

        private void Header_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _pillHeader.ReleaseMouseCapture();
            if (_movedDuringDrag)
            {
                ClampToScreen();
                _config.Left = Left;
                _config.Top = Top;
                ConfigStore.Save(_config);
            }
            else
            {
                if (!IsInsideHeaderControl(e.OriginalSource as DependencyObject))
                {
                    ToggleExpand();
                }
            }
        }

        private void ToggleExpand()
        {
            _config.Expanded = !_config.Expanded;
            _expandedContainer.Visibility = _config.Expanded ? Visibility.Visible : Visibility.Collapsed;
            _chevronText.Text = _config.Expanded ? "▴" : "▾";
            ConfigStore.Save(_config);
            Dispatcher.BeginInvoke(new Action(ClampToScreen), DispatcherPriority.Loaded);
        }

        private void ApplyPositionOrDefault()
        {
            Rect work = SystemParameters.WorkArea;
            if (_config.Left >= 0 && _config.Top >= 0)
            {
                Left = _config.Left;
                Top = _config.Top;
                ClampToScreen();
            }
            else
            {
                Left = work.Right - 270;
                Top = work.Top + 18;
            }
        }

        private void ResetPosition()
        {
            Rect work = SystemParameters.WorkArea;
            Left = work.Right - Math.Max(260, ActualWidth + 16);
            Top = work.Top + 18;
            _config.Left = Left;
            _config.Top = Top;
            ConfigStore.Save(_config);
        }

        private void ClampToScreen()
        {
            double minX = SystemParameters.VirtualScreenLeft;
            double minY = SystemParameters.VirtualScreenTop;
            double maxX = minX + SystemParameters.VirtualScreenWidth - Math.Max(120, ActualWidth);
            double maxY = minY + SystemParameters.VirtualScreenHeight - Math.Max(40, ActualHeight);
            if (Left < minX) Left = minX;
            if (Top < minY) Top = minY;
            if (Left > maxX) Left = maxX;
            if (Top > maxY) Top = maxY;
        }

        private void SetupTray()
        {
            _trayIcon = new WinForms.NotifyIcon();
            _trayIcon.Text = L10n.T("tray_title");
            _trayIcon.Icon = CreateTrayIcon(System.Drawing.Color.FromArgb(52, 211, 153));
            _trayIcon.Visible = true;

            _trayIcon.MouseClick += delegate(object s, WinForms.MouseEventArgs e)
            {
                if (e.Button == WinForms.MouseButtons.Left)
                {
                    if (Visibility == Visibility.Visible) HideWindow();
                    else ShowWindow();
                }
            };

            RebuildTrayMenu();
        }

        private void RebuildTrayMenu()
        {
            if (_trayIcon == null) return;
            WinForms.ContextMenuStrip oldMenu = _trayIcon.ContextMenuStrip;
            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
            menu.Items.Add(L10n.T("tray_toggle"), null, delegate
            {
                if (Visibility == Visibility.Visible) HideWindow();
                else ShowWindow();
            });
            menu.Items.Add(L10n.T("tray_refresh_now"), null, delegate { TriggerRefreshAsync(false); });
            menu.Items.Add(L10n.T("tray_add"), null, delegate
            {
                ShowWindow();
                if (!_config.Expanded) ToggleExpand();
                if (!_isAddingAccount && _addModePanel != null)
                {
                    if (_refreshPanel != null) _refreshPanel.Visibility = Visibility.Collapsed;
                    if (_langPanel != null) _langPanel.Visibility = Visibility.Collapsed;
                    _addModePanel.Visibility = Visibility.Visible;
                }
            });
            menu.Items.Add(new WinForms.ToolStripSeparator());

            _trayRefreshMenu = new WinForms.ToolStripMenuItem(L10n.T("tray_ref_menu"));
            AddRefreshTrayOption(L10n.T("tray_ref_10s"), 10);
            AddRefreshTrayOption(L10n.T("tray_ref_30s"), 30);
            AddRefreshTrayOption(L10n.T("tray_ref_1m"), 60);
            AddRefreshTrayOption(L10n.T("tray_ref_5m"), 300);
            AddRefreshTrayOption(L10n.T("tray_ref_man"), 0);
            menu.Items.Add(_trayRefreshMenu);

            _trayEffectMenu = new WinForms.ToolStripMenuItem(L10n.T("tray_eff_menu"));
            AddEffectTrayOption(L10n.T("tray_eff_kof"), "kof");
            AddEffectTrayOption(L10n.T("tray_eff_shimmer"), "shimmer");
            AddEffectTrayOption(L10n.T("tray_eff_cells"), "cells");
            AddEffectTrayOption(L10n.T("tray_eff_spark"), "spark");
            menu.Items.Add(_trayEffectMenu);

            _trayLangMenu = new WinForms.ToolStripMenuItem(L10n.T("tray_lang_menu"));
            for (int i = 0; i < L10n.SupportedCodes.Length; i++)
            {
                string code = L10n.SupportedCodes[i];
                WinForms.ToolStripMenuItem langItem = new WinForms.ToolStripMenuItem(L10n.LanguageLabels[i]) { Tag = code };
                langItem.Click += delegate { SetLanguage(code); };
                _trayLangMenu.DropDownItems.Add(langItem);
            }
            menu.Items.Add(_trayLangMenu);
            SyncTrayOptionChecks();

            menu.Items.Add(new WinForms.ToolStripSeparator());

            _topmostMenu = new WinForms.ToolStripMenuItem(L10n.T("tray_topmost")) { Checked = _config.Topmost, CheckOnClick = true };
            _topmostMenu.CheckedChanged += delegate
            {
                _config.Topmost = _topmostMenu.Checked;
                Topmost = _config.Topmost;
                ConfigStore.Save(_config);
            };
            menu.Items.Add(_topmostMenu);

            _autoStartMenu = new WinForms.ToolStripMenuItem(L10n.T("tray_autostart"))
            {
                Checked = ConfigStore.IsAutoStartEnabled(),
                CheckOnClick = true
            };
            _autoStartMenu.CheckedChanged += delegate
            {
                ConfigStore.SetAutoStart(_autoStartMenu.Checked);
            };
            menu.Items.Add(_autoStartMenu);

            menu.Items.Add(L10n.T("tray_reset_pos"), null, delegate
            {
                ShowWindow();
                ResetPosition();
            });
            menu.Items.Add(L10n.T("tray_open_dir"), null, delegate
            {
                Process.Start("explorer.exe", AppPaths.BaseDir);
            });
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(L10n.T("tray_exit"), null, delegate { Close(); });

            _trayIcon.ContextMenuStrip = menu;
            if (oldMenu != null)
            {
                try { oldMenu.Dispose(); } catch { }
            }
        }

        private System.Drawing.Icon CreateTrayIcon(System.Drawing.Color ringColor)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);
                using (System.Drawing.Brush bg = new SolidBrush(System.Drawing.Color.FromArgb(17, 24, 39)))
                {
                    g.FillEllipse(bg, 2, 2, 28, 28);
                }
                using (System.Drawing.Pen pen = new System.Drawing.Pen(ringColor, 3f))
                {
                    g.DrawEllipse(pen, 3, 3, 26, 26);
                }
                using (Font f = new Font("Segoe UI", 12, System.Drawing.FontStyle.Bold))
                using (System.Drawing.Brush fg = new SolidBrush(System.Drawing.Color.White))
                {
                    StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("A", f, fg, new RectangleF(2, 2, 28, 29), sf);
                }
                IntPtr hIcon = bmp.GetHicon();
                System.Drawing.Icon clone = (System.Drawing.Icon)System.Drawing.Icon.FromHandle(hIcon).Clone();
                DestroyIcon(hIcon);
                return clone;
            }
        }

        private void ShowWindow()
        {
            Show();
            Activate();
            ClampToScreen();
            RenderUi();
        }

        private void HideWindow()
        {
            Hide();
            _lastRenderSignature = "";
            if (_cardsPanel != null)
            {
                _cardsPanel.Children.Clear();
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _accounts = SortAccountsByConfig(QuotaEngine.LoadCache());
            RenderUi();
            TriggerRefreshAsync(false);

            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Tick += delegate { TriggerRefreshAsync(true); };
            ApplyRefreshIntervalTimer();
        }

        private void ApplyRefreshIntervalTimer()
        {
            if (_refreshTimer != null)
            {
                _refreshTimer.Stop();
                if (_config.RefreshIntervalSeconds > 0)
                {
                    int secs = Math.Max(5, _config.RefreshIntervalSeconds);
                    _refreshTimer.Interval = TimeSpan.FromSeconds(secs);
                    _refreshTimer.Start();
                }
            }
            if (_refreshIntervalBtn != null)
            {
                _refreshIntervalBtn.Content = GetRefreshButtonLabel();
            }
            SyncTrayOptionChecks();
        }

        private string GetRefreshButtonLabel()
        {
            if (_config.RefreshIntervalSeconds <= 0) return L10n.T("ref_manual");
            if (_config.RefreshIntervalSeconds >= 60 && _config.RefreshIntervalSeconds % 60 == 0)
            {
                return L10n.T("ref_min", _config.RefreshIntervalSeconds / 60);
            }
            return L10n.T("ref_sec", _config.RefreshIntervalSeconds);
        }

        private string GetEffectButtonLabel()
        {
            if (_config.BarEffectStyle == "shimmer") return L10n.T("eff_shimmer");
            if (_config.BarEffectStyle == "cells") return L10n.T("eff_cells");
            if (_config.BarEffectStyle == "spark") return L10n.T("eff_spark");
            return L10n.T("eff_kof");
        }

        private void AddRefreshTrayOption(string title, int seconds)
        {
            WinForms.ToolStripMenuItem item = new WinForms.ToolStripMenuItem(title) { Tag = seconds };
            item.Click += delegate { SetRefreshIntervalSeconds(seconds); };
            _trayRefreshMenu.DropDownItems.Add(item);
        }

        private void AddEffectTrayOption(string title, string style)
        {
            WinForms.ToolStripMenuItem item = new WinForms.ToolStripMenuItem(title) { Tag = style };
            item.Click += delegate { SetBarEffect(style); };
            _trayEffectMenu.DropDownItems.Add(item);
        }

        private void SyncTrayOptionChecks()
        {
            if (_trayRefreshMenu != null)
            {
                foreach (WinForms.ToolStripItem obj in _trayRefreshMenu.DropDownItems)
                {
                    WinForms.ToolStripMenuItem item = obj as WinForms.ToolStripMenuItem;
                    if (item != null && item.Tag is int)
                    {
                        item.Checked = ((int)item.Tag == _config.RefreshIntervalSeconds);
                    }
                }
            }
            if (_trayEffectMenu != null)
            {
                foreach (WinForms.ToolStripItem obj in _trayEffectMenu.DropDownItems)
                {
                    WinForms.ToolStripMenuItem item = obj as WinForms.ToolStripMenuItem;
                    if (item != null && item.Tag is string)
                    {
                        item.Checked = string.Equals((string)item.Tag, _config.BarEffectStyle, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            if (_trayLangMenu != null)
            {
                foreach (WinForms.ToolStripItem obj in _trayLangMenu.DropDownItems)
                {
                    WinForms.ToolStripMenuItem item = obj as WinForms.ToolStripMenuItem;
                    if (item != null && item.Tag is string)
                    {
                        item.Checked = string.Equals((string)item.Tag, L10n.CurrentLang, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
        }

        private void SetRefreshIntervalSeconds(int seconds)
        {
            if (seconds > 0 && seconds < 5) seconds = 5;
            _config.RefreshIntervalSeconds = seconds;
            ConfigStore.Save(_config);
            ApplyRefreshIntervalTimer();
            if (_refreshPanel != null) _refreshPanel.Visibility = Visibility.Collapsed;
            ShowToast(seconds <= 0 ? L10n.T("toast_ref_manual") : L10n.T("toast_ref_set", seconds), 4);
        }

        private void SetLanguage(string lang)
        {
            string norm = L10n.NormalizeLang(lang);
            _config.Language = norm;
            L10n.SetLanguage(norm);
            ConfigStore.Save(_config);

            Title = L10n.T("win_title");
            System.Windows.Media.FontFamily uiFont = L10n.GetUiFont();
            if (_hideBtn != null) _hideBtn.ToolTip = L10n.T("hide_tip");
            if (_addBtn != null)
            {
                _addBtn.FontFamily = uiFont;
                _addBtn.Content = _isAddingAccount ? L10n.T("btn_cancel_login") : L10n.T("btn_add");
            }
            if (_effectBtn != null)
            {
                _effectBtn.FontFamily = uiFont;
                _effectBtn.Content = GetEffectButtonLabel();
                _effectBtn.ToolTip = L10n.T("tip_effect");
            }
            if (_refreshIntervalBtn != null)
            {
                _refreshIntervalBtn.FontFamily = uiFont;
                _refreshIntervalBtn.Content = GetRefreshButtonLabel();
                _refreshIntervalBtn.ToolTip = L10n.T("tip_refresh_cfg");
            }
            if (_langBtn != null)
            {
                _langBtn.FontFamily = uiFont;
                _langBtn.Content = BuildLangButtonContent();
                _langBtn.ToolTip = L10n.T("tip_lang");
            }
            if (_refreshBtn != null)
            {
                _refreshBtn.FontFamily = uiFont;
                _refreshBtn.ToolTip = L10n.T("tip_refresh_now");
            }
            if (_toastText != null) _toastText.FontFamily = uiFont;
            if (_footerText != null) _footerText.FontFamily = uiFont;

            PopulateAddModePanel();
            PopulateRefreshSettingsPanel();
            PopulateLanguageSettingsPanel();
            if (_langPanel != null) _langPanel.Visibility = Visibility.Collapsed;

            RebuildTrayMenu();
            _lastRenderSignature = "";
            RenderUi();
            ShowToast(L10n.T("lang_switched"), 4);
        }

        private void ToggleInlinePanel(StackPanel target)
        {
            if (target == null) return;
            bool show = target.Visibility != Visibility.Visible;
            foreach (StackPanel p in new[] { _addModePanel, _refreshPanel, _langPanel })
            {
                if (p != null) p.Visibility = Visibility.Collapsed;
            }
            if (show) target.Visibility = Visibility.Visible;
        }

        private void PopulateAddModePanel()
        {
            if (_addModePanel == null) return;
            _addModePanel.Children.Clear();

            Border box = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(170, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6)
            };

            StackPanel inner = new StackPanel { Orientation = Orientation.Vertical };
            TextBlock title = new TextBlock
            {
                Text = L10n.T("add_panel_title"),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10,
                Margin = new Thickness(0, 0, 0, 5)
            };
            inner.Children.Add(title);

            // Option 1: Official CLI Terminal Login (Paste Auth Code)
            Button cliBtn = MakePillActionButton(L10n.T("add_cli_btn"), new SolidColorBrush(Color.FromArgb(70, 59, 130, 246)), new SolidColorBrush(Color.FromRgb(191, 219, 254)));
            cliBtn.FontSize = 10.5;
            cliBtn.Padding = new Thickness(8, 3, 8, 3);
            cliBtn.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
            cliBtn.Click += delegate
            {
                _addModePanel.Visibility = Visibility.Collapsed;
                StartAddAccountFlow();
            };
            inner.Children.Add(cliBtn);
            inner.Children.Add(new TextBlock
            {
                Text = L10n.T("add_cli_desc"),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 9.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(1, 2, 0, 6)
            });

            // Option 2: No Auth Code (Auto-detect running Antigravity / T3 Code)
            Button noCodeBtn = MakePillActionButton(L10n.T("add_nocode_btn"), new SolidColorBrush(Color.FromArgb(65, 16, 185, 129)), new SolidColorBrush(Color.FromRgb(167, 243, 208)));
            noCodeBtn.FontSize = 10.5;
            noCodeBtn.Padding = new Thickness(8, 3, 8, 3);
            noCodeBtn.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
            noCodeBtn.Click += delegate
            {
                _addModePanel.Visibility = Visibility.Collapsed;
                DetectLocalAccountsNow();
            };
            inner.Children.Add(noCodeBtn);
            inner.Children.Add(new TextBlock
            {
                Text = L10n.T("add_nocode_desc"),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 9.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(1, 2, 0, 0)
            });

            box.Child = inner;
            _addModePanel.Children.Add(box);
        }

        private void DetectLocalAccountsNow()
        {
            Task.Run(delegate
            {
                List<AccountQuotaRecord> latest = QuotaEngine.RefreshAllLive();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _accounts = SortAccountsByConfig(latest);
                    RenderUi();
                    int liveCount = _accounts.Count(a => a.IsLive);
                    if (liveCount > 0)
                    {
                        ShowToast(L10n.T("toast_nocode_found", liveCount), 5);
                    }
                    else
                    {
                        ShowToast(L10n.T("toast_nocode_none"), 6);
                    }
                }));
            });
        }

        private UIElement BuildLangButtonContent()
        {
            Brush stroke = new SolidColorBrush(Color.FromRgb(203, 213, 225));
            Grid globe = new Grid { Width = 11, Height = 11, VerticalAlignment = VerticalAlignment.Center };
            globe.Children.Add(new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, Stroke = stroke, StrokeThickness = 1.1 });
            globe.Children.Add(new System.Windows.Shapes.Ellipse { Width = 5.5, Height = 11, Stroke = stroke, StrokeThickness = 0.9, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            globe.Children.Add(new System.Windows.Shapes.Line { X1 = 0.8, X2 = 10.2, Y1 = 5.5, Y2 = 5.5, Stroke = stroke, StrokeThickness = 0.9 });

            string shortCode = "中";
            if (L10n.CurrentLang == "ja") shortCode = "日";
            else if (L10n.CurrentLang == "ko") shortCode = "한";
            else if (L10n.CurrentLang == "en") shortCode = "EN";

            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(globe);
            sp.Children.Add(new TextBlock
            {
                Text = shortCode,
                FontFamily = L10n.GetUiFont(),
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = stroke,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(3.5, 0, 0, 0)
            });
            return sp;
        }

        private void CycleBarEffect()
        {
            string next = "kof";
            if (_config.BarEffectStyle == "kof") next = "shimmer";
            else if (_config.BarEffectStyle == "shimmer") next = "cells";
            else if (_config.BarEffectStyle == "cells") next = "spark";
            SetBarEffect(next);
        }

        private void SetBarEffect(string style)
        {
            _config.BarEffectStyle = style;
            ConfigStore.Save(_config);
            if (_effectBtn != null) _effectBtn.Content = GetEffectButtonLabel();
            SyncTrayOptionChecks();
            RenderUi();
        }

        private void PopulateRefreshSettingsPanel()
        {
            if (_refreshPanel == null) return;
            _refreshPanel.Children.Clear();

            Border box = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(170, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6)
            };

            StackPanel inner = new StackPanel { Orientation = Orientation.Vertical };
            TextBlock title = new TextBlock
            {
                Text = L10n.T("ref_panel_title"),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 5)
            };
            inner.Children.Add(title);

            WrapPanel presets = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 5) };
            int[] secs = new int[] { 10, 30, 60, 300, 0 };
            string[] names = new string[] { L10n.T("ref_10s"), L10n.T("ref_30s"), L10n.T("ref_1m"), L10n.T("ref_5m"), L10n.T("ref_man") };
            for (int i = 0; i < secs.Length; i++)
            {
                int val = secs[i];
                Button b = MakePillActionButton(names[i], new SolidColorBrush(Color.FromArgb(55, 71, 85, 105)), new SolidColorBrush(Color.FromRgb(226, 232, 240)));
                b.FontSize = 10.5;
                b.Padding = new Thickness(7, 2, 7, 2);
                b.Margin = new Thickness(0, 0, 4, 3);
                b.Click += delegate { SetRefreshIntervalSeconds(val); };
                presets.Children.Add(b);
            }
            inner.Children.Add(presets);

            StackPanel customRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _customRefreshBox = new TextBox
            {
                Text = _config.RefreshIntervalSeconds > 0 ? _config.RefreshIntervalSeconds.ToString() : "30",
                Width = 48,
                Height = 22,
                Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                FontSize = 11,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(4, 0, 4, 0)
            };
            TextBlock unitTxt = new TextBlock
            {
                Text = L10n.T("ref_unit"),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 6, 0)
            };
            Button applyBtn = MakePillActionButton(L10n.T("btn_apply"), new SolidColorBrush(Color.FromArgb(80, 52, 211, 153)), new SolidColorBrush(Color.FromRgb(236, 253, 245)));
            applyBtn.FontSize = 10.5;
            applyBtn.Padding = new Thickness(8, 2, 8, 2);
            applyBtn.Click += delegate
            {
                int parsed;
                if (int.TryParse(_customRefreshBox.Text.Trim(), out parsed))
                {
                    if (parsed < 0) parsed = 0;
                    if (parsed > 0 && parsed < 5) parsed = 5;
                    SetRefreshIntervalSeconds(parsed);
                }
                else
                {
                    ShowToast(L10n.T("toast_ref_invalid"), 4);
                }
            };
            customRow.Children.Add(_customRefreshBox);
            customRow.Children.Add(unitTxt);
            customRow.Children.Add(applyBtn);
            inner.Children.Add(customRow);

            box.Child = inner;
            _refreshPanel.Children.Add(box);
        }

        private void PopulateLanguageSettingsPanel()
        {
            if (_langPanel == null) return;
            _langPanel.Children.Clear();

            Border box = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(170, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6)
            };

            StackPanel inner = new StackPanel { Orientation = Orientation.Vertical };
            TextBlock title = new TextBlock
            {
                Text = L10n.T("lang_panel_title"),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10,
                Margin = new Thickness(0, 0, 0, 5)
            };
            inner.Children.Add(title);

            WrapPanel langBtns = new WrapPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < L10n.SupportedCodes.Length; i++)
            {
                string code = L10n.SupportedCodes[i];
                bool selected = string.Equals(code, L10n.CurrentLang, StringComparison.OrdinalIgnoreCase);
                Brush bg = new SolidColorBrush(selected ? Color.FromArgb(85, 56, 189, 248) : Color.FromArgb(55, 71, 85, 105));
                Brush fg = new SolidColorBrush(selected ? Color.FromRgb(224, 242, 254) : Color.FromRgb(226, 232, 240));
                Button b = MakePillActionButton(L10n.LanguageLabels[i], bg, fg);
                if (selected)
                {
                    b.BorderBrush = new SolidColorBrush(Color.FromArgb(200, 56, 189, 248));
                }
                b.FontFamily = code == "ja"
                    ? new System.Windows.Media.FontFamily("Yu Gothic UI, Meiryo UI, Segoe UI")
                    : (code == "ko"
                        ? new System.Windows.Media.FontFamily("Malgun Gothic, Segoe UI")
                        : new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI"));
                b.FontSize = 10.5;
                b.Padding = new Thickness(8, 2, 8, 2);
                b.Margin = new Thickness(0, 0, 5, 2);
                b.Click += delegate { SetLanguage(code); };
                langBtns.Children.Add(b);
            }
            inner.Children.Add(langBtns);

            box.Child = inner;
            _langPanel.Children.Add(box);
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_loginCts != null)
            {
                try { _loginCts.Cancel(); } catch { }
            }
            if (_refreshTimer != null) _refreshTimer.Stop();
            if (_toastTimer != null) _toastTimer.Stop();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }

        private void ShowToast(string msg, int autoHideSeconds)
        {
            if (_toastTimer != null)
            {
                _toastTimer.Stop();
            }
            _toastText.Text = msg;
            _toastText.Visibility = string.IsNullOrEmpty(msg) ? Visibility.Collapsed : Visibility.Visible;

            if (!string.IsNullOrEmpty(msg) && autoHideSeconds > 0)
            {
                if (_toastTimer == null)
                {
                    _toastTimer = new DispatcherTimer();
                    _toastTimer.Tick += delegate
                    {
                        _toastTimer.Stop();
                        _toastText.Visibility = Visibility.Collapsed;
                        _toastText.Text = "";
                    };
                }
                _toastTimer.Interval = TimeSpan.FromSeconds(autoHideSeconds);
                _toastTimer.Start();
            }
        }

        private void TriggerRefreshAsync(bool isBackgroundTick)
        {
            Task.Run(delegate
            {
                List<AccountQuotaRecord> latest = QuotaEngine.RefreshAllLive();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _accounts = SortAccountsByConfig(latest);
                    if (isBackgroundTick && (!string.IsNullOrEmpty(_openPaletteEmail) || (_addModePanel != null && _addModePanel.Visibility == Visibility.Visible) || (_refreshPanel != null && _refreshPanel.Visibility == Visibility.Visible) || (_langPanel != null && _langPanel.Visibility == Visibility.Visible)))
                    {
                        UpdateSummaryAndFooterOnly();
                    }
                    else
                    {
                        RenderUi();
                    }
                }));
            });
        }

        private void StartAddAccountFlow()
        {
            if (_isAddingAccount) return;
            _isAddingAccount = true;
            _loginCts = new CancellationTokenSource();
            if (_addBtn != null)
            {
                _addBtn.Content = L10n.T("btn_cancel_login");
            }
            ShowToast(L10n.T("toast_login_wait"), 0);

            CancellationToken token = _loginCts.Token;
            Task.Run(delegate
            {
                string err;
                string addedEmail = QuotaEngine.RunInteractiveAddAccount(
                    token,
                    delegate(int remainSec)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            if (_isAddingAccount)
                            {
                                ShowToast(L10n.T("toast_login_rem", remainSec), 0);
                            }
                        }));
                    },
                    out err
                );
                List<AccountQuotaRecord> latest = QuotaEngine.RefreshAllLive();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _isAddingAccount = false;
                    if (_loginCts != null)
                    {
                        _loginCts.Dispose();
                        _loginCts = null;
                    }
                    if (_addBtn != null)
                    {
                        _addBtn.Content = L10n.T("btn_add");
                    }
                    _accounts = SortAccountsByConfig(latest);
                    RenderUi();
                    if (!string.IsNullOrEmpty(addedEmail))
                    {
                        ShowToast(L10n.T("toast_add_ok", addedEmail), 6);
                    }
                    else
                    {
                        ShowToast(err ?? L10n.T("toast_add_fail"), 6);
                    }
                }));
            });
        }

        private void SyncOfflineAccount(AccountQuotaRecord rec)
        {
            ShowToast(L10n.T("toast_syncing", rec.Email), 0);
            Task.Run(delegate
            {
                string msg;
                QuotaEngine.SyncManagedProfileWithCooldown(rec.Email, rec.ProfileDir, out msg);
                List<AccountQuotaRecord> latest = QuotaEngine.RefreshAllLive();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _accounts = SortAccountsByConfig(latest);
                    RenderUi();
                    ShowToast(msg, 6);
                }));
            });
        }

        private List<AccountQuotaRecord> SortAccountsByConfig(List<AccountQuotaRecord> raw)
        {
            if (raw == null) return new List<AccountQuotaRecord>();
            Dictionary<string, int> orderMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (_config.AccountOrder != null)
            {
                for (int i = 0; i < _config.AccountOrder.Count; i++)
                {
                    string em = _config.AccountOrder[i];
                    if (!string.IsNullOrWhiteSpace(em) && !orderMap.ContainsKey(em))
                    {
                        orderMap[em] = i;
                    }
                }
            }
            return raw
                .OrderBy(a => orderMap.ContainsKey(a.Email ?? "") ? 0 : 1)
                .ThenBy(a => orderMap.ContainsKey(a.Email ?? "") ? orderMap[a.Email ?? ""] : int.MaxValue)
                .ThenByDescending(a => a.IsLive)
                .ThenBy(a => a.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void MoveAccountToIndex(int fromIndex, int toIndex)
        {
            if (_accounts == null || fromIndex < 0 || fromIndex >= _accounts.Count) return;
            if (toIndex < 0) toIndex = 0;
            if (toIndex >= _accounts.Count) toIndex = _accounts.Count - 1;
            if (fromIndex == toIndex) return;

            AccountQuotaRecord item = _accounts[fromIndex];
            _accounts.RemoveAt(fromIndex);
            _accounts.Insert(toIndex, item);

            _config.AccountOrder = _accounts
                .Where(a => !string.IsNullOrWhiteSpace(a.Email))
                .Select(a => a.Email)
                .ToList();
            ConfigStore.Save(_config);
            _lastRenderSignature = "";
            RenderUi();
        }

        private static bool IsInsideInteractiveChild(DependencyObject source, DependencyObject stopAt)
        {
            DependencyObject cur = source;
            while (cur != null && cur != stopAt)
            {
                if (cur is System.Windows.Controls.Primitives.ButtonBase || cur is TextBox)
                {
                    return true;
                }
                cur = VisualTreeHelper.GetParent(cur);
            }
            return false;
        }

        private Color ParseHexColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return fallback;
                string normalized = hex.Trim();
                if (!normalized.StartsWith("#")) normalized = "#" + normalized;
                object parsed = System.Windows.Media.ColorConverter.ConvertFromString(normalized);
                if (parsed is Color) return (Color)parsed;
            }
            catch { }
            return fallback;
        }

        private string GetAccountColorHex(string email, int accountIndex)
        {
            if (_config.AccountColors != null && _config.AccountColors.ContainsKey(email))
            {
                string saved = _config.AccountColors[email];
                if (!string.IsNullOrWhiteSpace(saved)) return saved;
            }
            return PresetColorHexes[accountIndex % PresetColorHexes.Length];
        }

        private Color GetAccountThemeColor(string email, int accountIndex)
        {
            string hex = GetAccountColorHex(email, accountIndex);
            return ParseHexColor(hex, Color.FromRgb(52, 211, 153));
        }

        private void SetAccountColor(string email, string hex)
        {
            if (_config.AccountColors == null)
            {
                _config.AccountColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            _config.AccountColors[email] = hex;
            ConfigStore.Save(_config);
            _openPaletteEmail = "";
            RenderUi();
        }

        private static double GetDisplayPct(QuotaPoolInfo pool)
        {
            if (pool == null) return -1;
            return pool.FiveHourPct >= 0 ? pool.FiveHourPct : pool.WeeklyPct;
        }

        private static double ClampPct(double rawPct)
        {
            if (double.IsNaN(rawPct) || double.IsInfinity(rawPct) || rawPct <= 0) return 0.0;
            return rawPct > 100.0 ? 100.0 : rawPct;
        }

        private Color GetQuotaColor(double pct, Color healthyBaseColor)
        {
            if (double.IsNaN(pct) || double.IsInfinity(pct) || pct < 0) return Color.FromRgb(148, 163, 184);
            if (pct >= 50) return healthyBaseColor;
            if (pct >= 20) return Color.FromRgb(251, 191, 36);
            return Color.FromRgb(248, 113, 113);
        }

        private void UpdateSummaryAndFooterOnly()
        {
            int liveCount = _accounts.Count(a => a.IsLive);
            AccountQuotaRecord primary = _accounts.FirstOrDefault();

            _pillSummaryText.Text = "AntigravityQuotaFloat";

            Color dotColor = Color.FromRgb(148, 163, 184);
            if (primary != null && liveCount > 0)
            {
                double minPct = primary.Gemini.HasData ? GetDisplayPct(primary.Gemini) : 100;
                Color primaryColor = GetAccountThemeColor(primary.Email, 0);
                dotColor = GetQuotaColor(minPct, primaryColor);
            }
            _pillStatusDot.Fill = new SolidColorBrush(dotColor);
            DropShadowEffect dotGlow = _pillStatusDot.Effect as DropShadowEffect;
            if (dotGlow != null)
            {
                dotGlow.Color = dotColor;
                dotGlow.Opacity = liveCount > 0 ? 0.92 : 0.35;
            }

            if (_trayIcon != null)
            {
                string tip = primary != null
                    ? L10n.T("tray_tip_fmt",
                        _accounts.Count,
                        ClampPct(GetDisplayPct(primary.Gemini)),
                        ClampPct(GetDisplayPct(primary.ThirdParty)))
                    : L10n.T("tray_tip_empty");
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                _trayIcon.Text = tip;
            }

            _footerText.Text = L10n.T("footer_fmt",
                liveCount, _accounts.Count, DateTime.Now.ToString("HH:mm:ss"));
        }

        private string BuildRenderSignature()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(L10n.CurrentLang).Append('|').Append(_config.BarEffectStyle ?? "kof").Append('|').Append(_openPaletteEmail ?? "");
            for (int i = 0; i < _accounts.Count; i++)
            {
                AccountQuotaRecord a = _accounts[i];
                sb.Append(';').Append(a.Email)
                  .Append('|').Append(a.IsLive ? '1' : '0')
                  .Append('|').Append(a.Tier)
                  .Append('|').Append(GetAccountColorHex(a.Email, i))
                  .Append('|').Append(QuotaEngine.FormatLocalTimeShort(a.LastUpdatedUtc))
                  .Append('|').Append(a.Gemini.FiveHourPct.ToString("0.#"))
                  .Append('|').Append(a.Gemini.WeeklyPct.ToString("0.#"))
                  .Append('|').Append(QuotaEngine.FormatResetCountdown(a.Gemini.FiveHourResetUtc))
                  .Append('|').Append(QuotaEngine.FormatResetCountdown(a.Gemini.WeeklyResetUtc))
                  .Append('|').Append(a.ThirdParty.FiveHourPct.ToString("0.#"))
                  .Append('|').Append(a.ThirdParty.WeeklyPct.ToString("0.#"))
                  .Append('|').Append(QuotaEngine.FormatResetCountdown(a.ThirdParty.FiveHourResetUtc))
                  .Append('|').Append(QuotaEngine.FormatResetCountdown(a.ThirdParty.WeeklyResetUtc));
            }
            return sb.ToString();
        }

        private void RenderUi()
        {
            UpdateSummaryAndFooterOnly();

            if (Visibility != Visibility.Visible) return;

            string sig = BuildRenderSignature();
            if (sig == _lastRenderSignature && _cardsPanel.Children.Count > 0)
            {
                return;
            }

            double savedOffset = _cardsScrollViewer != null ? _cardsScrollViewer.VerticalOffset : 0;
            _cardsPanel.Children.Clear();
            _lastRenderSignature = sig;

            if (_accounts.Count == 0)
            {
                TextBlock empty = new TextBlock
                {
                    Text = L10n.T("empty_msg"),
                    Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                    FontFamily = L10n.GetUiFont(),
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 6, 2, 6)
                };
                _cardsPanel.Children.Add(empty);
            }
            else
            {
                for (int i = 0; i < _accounts.Count; i++)
                {
                    _cardsPanel.Children.Add(BuildAccountCard(_accounts[i], i));
                }
            }

            if (_cardsScrollViewer != null && savedOffset > 0)
            {
                _cardsScrollViewer.ScrollToVerticalOffset(savedOffset);
            }
        }

        private Border BuildAccountCard(AccountQuotaRecord acc, int index)
        {
            bool isLive = acc.IsLive;
            Color acctColor = GetAccountThemeColor(acc.Email, index);
            string acctHex = GetAccountColorHex(acc.Email, index);

            LinearGradientBrush cardBg = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            cardBg.GradientStops.Add(new GradientStop(
                isLive ? Color.FromArgb(205, 19, 28, 46) : Color.FromArgb(165, 16, 22, 32), 0.0));
            cardBg.GradientStops.Add(new GradientStop(
                isLive ? Color.FromArgb(215, 13, 19, 34) : Color.FromArgb(180, 12, 16, 25), 1.0));

            Border card = new Border
            {
                Background = cardBg,
                BorderBrush = new SolidColorBrush(isLive
                    ? Color.FromArgb(145, acctColor.R, acctColor.G, acctColor.B)
                    : Color.FromArgb(55, 100, 116, 139)),
                BorderThickness = new Thickness(1.1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 7)
            };

            StackPanel sp = new StackPanel { Orientation = Orientation.Vertical };

            // Card Top Row: KOF skewed energy pillar + Email + Status/Tier badge + Color Swatch & Actions
            Grid top = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border accentPill = new Border
            {
                Width = 4,
                Height = 25,
                CornerRadius = new CornerRadius(1.5),
                Background = new SolidColorBrush(isLive ? acctColor : Color.FromRgb(71, 85, 105)),
                Margin = new Thickness(1, 1, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = new SkewTransform(-12, 0)
            };
            if (isLive)
            {
                accentPill.Effect = new DropShadowEffect
                {
                    Color = acctColor,
                    BlurRadius = 7,
                    ShadowDepth = 0,
                    Opacity = 0.75
                };
            }
            Grid.SetColumn(accentPill, 0);
            top.Children.Add(accentPill);

            StackPanel titleRow = new StackPanel { Orientation = Orientation.Vertical };
            TextBlock emailTxt = new TextBlock
            {
                Text = acc.Email,
                Foreground = new SolidColorBrush(isLive ? Color.FromRgb(248, 250, 252) : Color.FromRgb(148, 163, 184)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            StackPanel statusRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            string stateLabel = isLive
                ? L10n.T("state_live")
                : L10n.T("state_cached", QuotaEngine.FormatLocalTimeShort(acc.LastUpdatedUtc));
            TextBlock subTxt = new TextBlock
            {
                Text = stateLabel,
                Foreground = new SolidColorBrush(isLive ? acctColor : Color.FromRgb(100, 116, 139)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center
            };
            statusRow.Children.Add(subTxt);

            if (!string.IsNullOrWhiteSpace(acc.Tier))
            {
                bool isPro = acc.Tier.IndexOf("Pro", StringComparison.OrdinalIgnoreCase) >= 0
                          || acc.Tier.IndexOf("Ultra", StringComparison.OrdinalIgnoreCase) >= 0;
                Color badgeBg = !isLive
                    ? Color.FromArgb(28, 100, 116, 139)
                    : (isPro ? Color.FromArgb(45, 250, 204, 21) : Color.FromArgb(40, 148, 163, 184));
                Color badgeBorder = !isLive
                    ? Color.FromArgb(65, 100, 116, 139)
                    : (isPro ? Color.FromArgb(140, 253, 224, 71) : Color.FromArgb(90, 148, 163, 184));
                Color badgeFg = !isLive
                    ? Color.FromRgb(148, 163, 184)
                    : (isPro ? Color.FromRgb(254, 240, 138) : Color.FromRgb(203, 213, 225));
                Border tierBadge = new Border
                {
                    Background = new SolidColorBrush(badgeBg),
                    BorderBrush = new SolidColorBrush(badgeBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(2.5),
                    Padding = new Thickness(4, 0, 4, 0),
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    RenderTransform = new SkewTransform(-10, 0)
                };
                tierBadge.Child = new TextBlock
                {
                    Text = acc.Tier,
                    Foreground = new SolidColorBrush(badgeFg),
                    FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                    FontSize = 8.5,
                    FontWeight = FontWeights.Bold
                };
                statusRow.Children.Add(tierBadge);
            }

            titleRow.Children.Add(emailTxt);
            titleRow.Children.Add(statusRow);
            Grid.SetColumn(titleRow, 1);
            top.Children.Add(titleRow);

            StackPanel cardActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };

            // Live Activity Beacon / Custom Color Swatch Button
            string capturedEmail = acc.Email;
            System.Windows.Shapes.Ellipse dotEllipse = new System.Windows.Shapes.Ellipse
            {
                Width = 11,
                Height = 11,
                Fill = new SolidColorBrush(isLive ? acctColor : Color.FromRgb(82, 96, 115)),
                Stroke = new SolidColorBrush(isLive ? Color.FromArgb(185, 255, 255, 255) : Color.FromArgb(90, 148, 163, 184)),
                StrokeThickness = 1
            };
            if (isLive)
            {
                DropShadowEffect dotGlow = new DropShadowEffect
                {
                    Color = acctColor,
                    BlurRadius = 11,
                    ShadowDepth = 0,
                    Opacity = 0.95
                };
                dotEllipse.Effect = dotGlow;

                SineEase ease = new SineEase { EasingMode = EasingMode.EaseInOut };
                DoubleAnimation glowPulse = new DoubleAnimation(0.95, 0.20, TimeSpan.FromSeconds(1.5))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = ease
                };
                dotGlow.BeginAnimation(DropShadowEffect.OpacityProperty, glowPulse);

                DoubleAnimation dotPulse = new DoubleAnimation(1.0, 0.56, TimeSpan.FromSeconds(1.5))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = ease
                };
                dotEllipse.BeginAnimation(UIElement.OpacityProperty, dotPulse);
            }
            Button colorBtn = new Button
            {
                Width = 17,
                Height = 17,
                Margin = new Thickness(4, 1, 2, 0),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                ToolTip = isLive ? L10n.T("tip_dot_live") : L10n.T("tip_dot_off"),
                Template = BuildArcadeButtonTemplate(new CornerRadius(8.5), Color.FromArgb(180, 253, 224, 71)),
                Content = dotEllipse
            };
            colorBtn.Click += delegate
            {
                _openPaletteEmail = string.Equals(_openPaletteEmail, capturedEmail, StringComparison.OrdinalIgnoreCase)
                    ? ""
                    : capturedEmail;
                RenderUi();
            };
            cardActions.Children.Add(colorBtn);

            if (!isLive && !string.IsNullOrEmpty(acc.ProfileDir))
            {
                AccountQuotaRecord captured = acc;
                Button syncBtn = MakeMiniIconButton("↻", L10n.T("tip_sync"), delegate { SyncOfflineAccount(captured); });
                cardActions.Children.Add(syncBtn);
            }
            if (!isLive)
            {
                AccountQuotaRecord captured = acc;
                Button delBtn = MakeMiniIconButton("×", L10n.T("tip_del"), delegate
                {
                    QuotaEngine.RemoveCachedAccount(captured.Email);
                    if (_config.AccountOrder != null)
                    {
                        _config.AccountOrder.RemoveAll(e => string.Equals(e, captured.Email, StringComparison.OrdinalIgnoreCase));
                        ConfigStore.Save(_config);
                    }
                    _accounts = SortAccountsByConfig(QuotaEngine.LoadCache());
                    RenderUi();
                });
                cardActions.Children.Add(delBtn);
            }
            Grid.SetColumn(cardActions, 2);
            top.Children.Add(cardActions);

            if (_accounts.Count > 1)
            {
                AttachCardDragReorder(card, index);
            }

            sp.Children.Add(top);

            // Inline Color Palette Picker when opened for this account
            if (string.Equals(_openPaletteEmail, acc.Email, StringComparison.OrdinalIgnoreCase))
            {
                sp.Children.Add(BuildColorPaletteRow(acc.Email, acctHex));
            }

            // Pool Rows
            sp.Children.Add(BuildPoolRow("Gemini", acc.Gemini, acctColor, isLive));
            sp.Children.Add(BuildPoolRow("Claude/GPT", acc.ThirdParty, acctColor, isLive));

            card.Child = sp;
            return card;
        }

        private void AttachCardDragReorder(Border card, int cardIndex)
        {
            card.Tag = card.BorderBrush;
            card.Cursor = Cursors.SizeAll;
            TranslateTransform dragTt = new TranslateTransform(0, 0);
            card.RenderTransform = dragTt;

            bool isPressed = false;
            bool isDragging = false;
            System.Windows.Point startInPanel = new System.Windows.Point();
            int hoverTarget = cardIndex;

            Func<double, int> findTargetIndex = delegate(double yInPanel)
            {
                int count = _cardsPanel.Children.Count;
                for (int i = 0; i < count; i++)
                {
                    FrameworkElement fe = _cardsPanel.Children[i] as FrameworkElement;
                    if (fe == null) continue;
                    Rect slot = System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(fe);
                    if (yInPanel <= slot.Bottom || i == count - 1) return i;
                }
                return cardIndex;
            };

            Action<int, bool> refreshHighlights = delegate(int targetIdx, bool active)
            {
                for (int i = 0; i < _cardsPanel.Children.Count; i++)
                {
                    Border b = _cardsPanel.Children[i] as Border;
                    if (b == null) continue;
                    if (!active)
                    {
                        Panel.SetZIndex(b, 0);
                        b.BorderBrush = (b.Tag as Brush) ?? b.BorderBrush;
                        b.BorderThickness = new Thickness(1.1);
                        b.Opacity = 1.0;
                    }
                    else if (i == cardIndex)
                    {
                        Panel.SetZIndex(b, 99);
                        b.BorderBrush = new SolidColorBrush(Color.FromRgb(253, 224, 71));
                        b.BorderThickness = new Thickness(1.5);
                        b.Opacity = 0.92;
                    }
                    else if (i == targetIdx)
                    {
                        Panel.SetZIndex(b, 0);
                        b.BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                        b.BorderThickness = new Thickness(1.8);
                        b.Opacity = 1.0;
                    }
                    else
                    {
                        Panel.SetZIndex(b, 0);
                        b.BorderBrush = (b.Tag as Brush) ?? b.BorderBrush;
                        b.BorderThickness = new Thickness(1.1);
                        b.Opacity = 0.72;
                    }
                }
            };

            Action finishDrag = delegate
            {
                if (!isDragging && !isPressed) return;
                bool didDrag = isDragging;
                int dropTo = hoverTarget;
                isPressed = false;
                isDragging = false;
                dragTt.Y = 0;
                refreshHighlights(-1, false);
                if (card.IsMouseCaptured) card.ReleaseMouseCapture();
                if (didDrag && dropTo >= 0 && dropTo != cardIndex)
                {
                    MoveAccountToIndex(cardIndex, dropTo);
                }
            };

            card.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (!IsInsideInteractiveChild(e.OriginalSource as DependencyObject, card))
                {
                    isPressed = true;
                    startInPanel = e.GetPosition(_cardsPanel);
                    hoverTarget = cardIndex;
                }
            };
            card.PreviewMouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!isPressed || e.LeftButton != MouseButtonState.Pressed) return;
                System.Windows.Point cur = e.GetPosition(_cardsPanel);
                double dy = cur.Y - startInPanel.Y;
                if (!isDragging && (Math.Abs(dy) > 5 || Math.Abs(cur.X - startInPanel.X) > 5))
                {
                    isDragging = true;
                    card.CaptureMouse();
                }
                if (isDragging)
                {
                    dragTt.Y = dy;
                    hoverTarget = findTargetIndex(cur.Y);
                    refreshHighlights(hoverTarget, true);
                    e.Handled = true;
                }
            };
            card.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (isDragging) e.Handled = true;
                finishDrag();
            };
            card.LostMouseCapture += delegate { finishDrag(); };
        }

        private Border BuildColorPaletteRow(string email, string currentHex)
        {
            Border wrap = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(180, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(70, 148, 163, 184)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(7, 5, 7, 5),
                Margin = new Thickness(0, 0, 0, 6)
            };

            StackPanel col = new StackPanel { Orientation = Orientation.Vertical };
            WrapPanel swatches = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            for (int i = 0; i < PresetColorHexes.Length; i++)
            {
                string hex = PresetColorHexes[i];
                Color c = ParseHexColor(hex, Colors.SpringGreen);
                bool selected = string.Equals(hex, currentHex, StringComparison.OrdinalIgnoreCase);

                Button swBtn = new Button
                {
                    Width = 18,
                    Height = 18,
                    Margin = new Thickness(0, 0, 5, 2),
                    Background = Brushes.Transparent,
                    BorderBrush = Brushes.Transparent,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(0),
                    Cursor = Cursors.Hand,
                    ToolTip = hex,
                    Template = BuildArcadeButtonTemplate(new CornerRadius(9), Color.FromArgb(180, 253, 224, 71)),
                    Content = new System.Windows.Shapes.Ellipse
                    {
                        Width = 14,
                        Height = 14,
                        Fill = new SolidColorBrush(c),
                        Stroke = new SolidColorBrush(selected ? Colors.White : Color.FromArgb(90, 255, 255, 255)),
                        StrokeThickness = selected ? 2 : 1
                    }
                };
                swBtn.Click += delegate { SetAccountColor(email, hex); };
                swatches.Children.Add(swBtn);
            }
            col.Children.Add(swatches);

            StackPanel hexRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBox hexInput = new TextBox
            {
                Text = currentHex,
                Width = 76,
                Height = 20,
                Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(110, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                FontSize = 10.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(4, 0, 4, 0)
            };
            Button okBtn = MakePillActionButton(L10n.T("btn_ok"), new SolidColorBrush(Color.FromArgb(70, 59, 130, 246)), new SolidColorBrush(Color.FromRgb(191, 219, 254)));
            okBtn.FontSize = 10;
            okBtn.Padding = new Thickness(7, 1, 7, 1);
            okBtn.Margin = new Thickness(5, 0, 0, 0);
            okBtn.Click += delegate
            {
                string raw = hexInput.Text.Trim();
                if (!raw.StartsWith("#")) raw = "#" + raw;
                try
                {
                    object parsed = System.Windows.Media.ColorConverter.ConvertFromString(raw);
                    if (parsed is Color)
                    {
                        SetAccountColor(email, raw.ToUpperInvariant());
                        return;
                    }
                }
                catch { }
                ShowToast(L10n.T("toast_hex_bad"), 4);
            };
            hexRow.Children.Add(hexInput);
            hexRow.Children.Add(okBtn);
            col.Children.Add(hexRow);

            wrap.Child = col;
            return wrap;
        }

        private StackPanel BuildPoolRow(string label, QuotaPoolInfo pool, Color healthyBaseColor, bool isActive)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 2, 0, 2) };

            Grid top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            bool isWeeklyOnly = pool.FiveHourPct < 0 && pool.WeeklyPct >= 0;
            double displayPct = GetDisplayPct(pool);
            string resetTxt = QuotaEngine.FormatResetCountdown(pool.FiveHourResetUtc);
            string weekTxt = pool.WeeklyPct >= 0 ? L10n.T("week_pct", pool.WeeklyPct) : "";
            string meta = isWeeklyOnly
                ? L10n.T("week_only")
                : string.Join(" · ", new[] { weekTxt, resetTxt }.Where(s => !string.IsNullOrEmpty(s)).ToArray());

            TextBlock leftTxt = new TextBlock
            {
                Text = string.IsNullOrEmpty(meta) ? label : string.Format("{0} ({1})", label, meta),
                Foreground = new SolidColorBrush(isActive ? Color.FromRgb(203, 213, 225) : Color.FromRgb(115, 128, 148)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 10.5,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(leftTxt, 0);
            top.Children.Add(leftTxt);

            Color mutedGray = Color.FromRgb(100, 116, 139);
            Color barColor = isActive ? GetQuotaColor(displayPct, healthyBaseColor) : mutedGray;
            string style = _config.BarEffectStyle ?? "kof";

            StackPanel rightPctStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            UIElement stageBadge = BuildPowerStageBadge(style, displayPct, isActive);
            if (stageBadge != null)
            {
                rightPctStack.Children.Add(stageBadge);
            }

            TextBlock pctTxt = new TextBlock
            {
                Text = displayPct >= 0 ? string.Format("{0:0.#}%", displayPct) : "--",
                Foreground = new SolidColorBrush(isActive ? barColor : Color.FromRgb(120, 132, 150)),
                FontFamily = L10n.GetUiFont(),
                FontSize = 11,
                FontWeight = FontWeights.Bold
            };
            rightPctStack.Children.Add(pctTxt);
            Grid.SetColumn(rightPctStack, 1);
            top.Children.Add(rightPctStack);
            row.Children.Add(top);

            if (style == "kof")
            {
                row.Children.Add(BuildKofPowerProgressBar(displayPct, healthyBaseColor, isActive));
            }
            else if (style == "cells")
            {
                row.Children.Add(BuildCellsProgressBar(displayPct, barColor, isActive));
            }
            else if (style == "spark")
            {
                row.Children.Add(BuildSparkProgressBar(displayPct, barColor, isActive));
            }
            else
            {
                row.Children.Add(BuildShimmerProgressBar(displayPct, barColor, isActive));
            }

            string weeklyCd = QuotaEngine.FormatResetCountdown(pool.WeeklyResetUtc);
            if (!string.IsNullOrEmpty(weeklyCd))
            {
                bool isWeeklyDepleted = pool.WeeklyPct >= 0 && pool.WeeklyPct <= 0.05;
                Color cdColor = isWeeklyDepleted
                    ? (isActive ? Color.FromRgb(251, 191, 36) : Color.FromRgb(190, 150, 82))
                    : (isActive ? Color.FromRgb(148, 163, 184) : Color.FromRgb(100, 116, 139));
                string exactLocal = QuotaEngine.FormatLocalDateTime(pool.WeeklyResetUtc);
                TextBlock weeklyCdTxt = new TextBlock
                {
                    Text = isWeeklyDepleted ? L10n.T("week_depleted_cd", weeklyCd) : L10n.T("week_reset_cd", weeklyCd),
                    Foreground = new SolidColorBrush(cdColor),
                    FontFamily = L10n.GetUiFont(),
                    FontSize = 9.5,
                    FontWeight = isWeeklyDepleted ? FontWeights.SemiBold : FontWeights.Normal,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(1, 2, 0, 1),
                    ToolTip = string.IsNullOrEmpty(exactLocal) ? null : L10n.T("week_reset_tip", exactLocal)
                };
                row.Children.Add(weeklyCdTxt);
            }

            return row;
        }

        private static readonly Color[] StageBgColors = new[]
        {
            Color.FromArgb(140, 202, 138, 4),
            Color.FromArgb(115, 180, 110, 10),
            Color.FromArgb(95, 14, 116, 144),
            Color.FromArgb(85, 17, 94, 89),
            Color.FromArgb(95, 146, 64, 14),
            Color.FromArgb(115, 154, 52, 18),
            Color.FromArgb(125, 127, 29, 29),
            Color.FromArgb(150, 69, 10, 10)
        };

        private static readonly Color[] StageBorderColors = new[]
        {
            Color.FromRgb(253, 224, 71),
            Color.FromRgb(245, 185, 65),
            Color.FromRgb(56, 189, 248),
            Color.FromRgb(52, 211, 153),
            Color.FromRgb(251, 146, 60),
            Color.FromRgb(248, 113, 113),
            Color.FromRgb(239, 68, 68),
            Color.FromRgb(185, 28, 28)
        };

        private static readonly Color[] StageFgColors = new[]
        {
            Color.FromRgb(254, 240, 138),
            Color.FromRgb(253, 224, 130),
            Color.FromRgb(186, 230, 253),
            Color.FromRgb(167, 243, 208),
            Color.FromRgb(254, 215, 170),
            Color.FromRgb(254, 202, 202),
            Color.FromRgb(254, 202, 202),
            Color.FromRgb(248, 113, 113)
        };

        private UIElement BuildPowerStageBadge(string style, double displayPct, bool isActive)
        {
            if (double.IsNaN(displayPct) || double.IsInfinity(displayPct) || displayPct < 0) return null;

            string theme = (style == "kof" || style == "cells" || style == "spark") ? style : "shimmer";
            int idx = displayPct >= 85 ? 0
                : displayPct >= 70 ? 1
                : displayPct >= 55 ? 2
                : displayPct >= 40 ? 3
                : displayPct >= 25 ? 4
                : displayPct >= 12 ? 5
                : displayPct > 0.05 ? 6
                : 7;

            double radius = theme == "shimmer" ? 7 : (theme == "cells" ? 1 : (theme == "spark" ? 2 : 3));
            double skew = theme == "kof" ? -12 : (theme == "spark" ? -8 : 0);
            bool useAsciiFont = (idx == 0) || (idx == 7 && theme == "kof");

            Grid badge = new Grid
            {
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true
            };
            Border bgBorder = new Border
            {
                Background = new SolidColorBrush(isActive ? StageBgColors[idx] : Color.FromArgb(35, 100, 116, 139)),
                BorderBrush = new SolidColorBrush(isActive ? StageBorderColors[idx] : Color.FromArgb(95, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(radius),
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = skew != 0 ? new SkewTransform(skew, 0) : null
            };
            TextBlock txt = new TextBlock
            {
                Text = L10n.T("stage_" + theme + "_" + idx),
                Foreground = new SolidColorBrush(isActive ? StageFgColors[idx] : Color.FromRgb(148, 163, 184)),
                FontFamily = useAsciiFont ? new System.Windows.Media.FontFamily("Segoe UI") : L10n.GetUiFont(),
                FontSize = useAsciiFont ? 9.5 : 10.0,
                FontWeight = useAsciiFont ? FontWeights.ExtraBold : FontWeights.SemiBold,
                Padding = new Thickness(6, 0.5, 6, 1),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            TextOptions.SetTextFormattingMode(txt, TextFormattingMode.Display);
            badge.Children.Add(bgBorder);
            badge.Children.Add(txt);
            if (isActive && (idx == 0 || idx == 7))
            {
                double pulseTo = idx == 0 ? 0.55 : 0.65;
                DoubleAnimation pulse = new DoubleAnimation(1.0, pulseTo, TimeSpan.FromSeconds(0.45))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                badge.BeginAnimation(UIElement.OpacityProperty, pulse);
            }
            return badge;
        }

        private UIElement BuildKofPowerProgressBar(double rawPct, Color healthyBaseColor, bool isActive)
        {
            double clamped = ClampPct(rawPct);
            bool isMax = isActive && clamped >= 80;
            bool isStrong = isActive && clamped >= 50 && clamped < 80;
            bool isFading = isActive && clamped >= 20 && clamped < 50;

            Color frameBorderColor = !isActive
                ? Color.FromArgb(55, 100, 116, 139)
                : (isMax
                    ? Color.FromRgb(253, 224, 71)
                    : (isStrong ? Color.FromArgb(150, healthyBaseColor.R, healthyBaseColor.G, healthyBaseColor.B) : Color.FromArgb(80, 100, 116, 139)));

            Border arcadeFrame = new Border
            {
                Height = 10,
                Margin = new Thickness(3, 3, 3, 2),
                Background = new SolidColorBrush(isActive ? Color.FromArgb(145, 15, 23, 42) : Color.FromArgb(115, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(frameBorderColor),
                BorderThickness = new Thickness(isMax ? 1.3 : 1.0),
                CornerRadius = new CornerRadius(2),
                ClipToBounds = true,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = new SkewTransform(-14, 0)
            };

            if (isMax)
            {
                arcadeFrame.Effect = new DropShadowEffect
                {
                    Color = healthyBaseColor,
                    BlurRadius = 14,
                    ShadowDepth = 0,
                    Opacity = 0.92
                };
            }
            else if (isStrong)
            {
                arcadeFrame.Effect = new DropShadowEffect
                {
                    Color = healthyBaseColor,
                    BlurRadius = 6,
                    ShadowDepth = 0,
                    Opacity = 0.5
                };
            }

            if (clamped <= 0) return arcadeFrame;

            Grid fillGrid = new Grid();
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(clamped, GridUnitType.Star) });
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0, 100.0 - clamped), GridUnitType.Star) });

            LinearGradientBrush powerGrad = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(0, 1)
            };

            if (!isActive)
            {
                // Inactive / offline: flat muted slate gray, zero animations
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(92, 106, 126), 0.0));
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(65, 76, 92), 1.0));
            }
            else if (isMax)
            {
                // Fiery KOF MAX Overdrive gradient: incandescent white-gold top -> vivid account core -> saturated base
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(254, 249, 195), 0.0));
                powerGrad.GradientStops.Add(new GradientStop(healthyBaseColor, 0.45));
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb((byte)(healthyBaseColor.R * 0.7), (byte)(healthyBaseColor.G * 0.7), (byte)(healthyBaseColor.B * 0.7)), 1.0));
            }
            else if (isStrong)
            {
                Color topBright = Color.FromRgb(
                    (byte)Math.Min(255, healthyBaseColor.R + 45),
                    (byte)Math.Min(255, healthyBaseColor.G + 45),
                    (byte)Math.Min(255, healthyBaseColor.B + 45)
                );
                powerGrad.GradientStops.Add(new GradientStop(topBright, 0.0));
                powerGrad.GradientStops.Add(new GradientStop(healthyBaseColor, 1.0));
            }
            else if (isFading)
            {
                // Fading tired rust-amber gradient
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(217, 119, 6), 0.0));
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(146, 64, 14), 1.0));
            }
            else
            {
                // Depleted burnt-ash crimson (NO POWER)
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(127, 29, 29), 0.0));
                powerGrad.GradientStops.Add(new GradientStop(Color.FromRgb(69, 10, 10), 1.0));
            }

            Border barClip = new Border
            {
                Background = powerGrad,
                ClipToBounds = true
            };

            if (!isActive)
            {
                Grid.SetColumn(barClip, 0);
                fillGrid.Children.Add(barClip);
                arcadeFrame.Child = fillGrid;
                return arcadeFrame;
            }

            Grid fxLayer = new Grid();

            if (isMax)
            {
                // Wave 1: High-speed wide plasma shockwave
                LinearGradientBrush arc1Brush = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0.0);
                arc1Brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.0));
                arc1Brush.GradientStops.Add(new GradientStop(Color.FromArgb(215, 254, 240, 138), 0.45));
                arc1Brush.GradientStops.Add(new GradientStop(Color.FromArgb(240, 255, 255, 255), 0.55));
                arc1Brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

                TranslateTransform tt1 = new TranslateTransform(-60, 0);
                Border arc1 = new Border
                {
                    Width = 56,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                    Background = arc1Brush,
                    RenderTransform = tt1
                };
                DoubleAnimation anim1 = new DoubleAnimation(-60, 300, TimeSpan.FromSeconds(0.58))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                tt1.BeginAnimation(TranslateTransform.XProperty, anim1);
                fxLayer.Children.Add(arc1);

                // Wave 2: Secondary sharp electric laser streak
                LinearGradientBrush arc2Brush = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0.0);
                arc2Brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.0));
                arc2Brush.GradientStops.Add(new GradientStop(Color.FromArgb(245, 255, 255, 255), 0.5));
                arc2Brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

                TranslateTransform tt2 = new TranslateTransform(-30, 0);
                Border arc2 = new Border
                {
                    Width = 18,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                    Background = arc2Brush,
                    RenderTransform = tt2
                };
                DoubleAnimation anim2 = new DoubleAnimation(-30, 300, TimeSpan.FromSeconds(0.92))
                {
                    BeginTime = TimeSpan.FromSeconds(0.25),
                    RepeatBehavior = RepeatBehavior.Forever
                };
                tt2.BeginAnimation(TranslateTransform.XProperty, anim2);
                fxLayer.Children.Add(arc2);

                // Dancing spark burst at right edge
                System.Windows.Shapes.Ellipse burst = new System.Windows.Shapes.Ellipse
                {
                    Width = 7,
                    Height = 9,
                    Fill = new SolidColorBrush(Color.FromRgb(254, 249, 195)),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, -2, 0),
                    Effect = new DropShadowEffect { Color = Colors.White, BlurRadius = 8, ShadowDepth = 0, Opacity = 1.0 }
                };
                DoubleAnimation sparkFlicker = new DoubleAnimation(1.0, 0.35, TimeSpan.FromSeconds(0.22))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                burst.BeginAnimation(UIElement.OpacityProperty, sparkFlicker);
                fxLayer.Children.Add(burst);
            }
            else if (isStrong)
            {
                LinearGradientBrush arcBrush = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0.0);
                arcBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.0));
                arcBrush.GradientStops.Add(new GradientStop(Color.FromArgb(145, 255, 255, 255), 0.5));
                arcBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

                TranslateTransform tt = new TranslateTransform(-45, 0);
                Border arc = new Border
                {
                    Width = 40,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                    Background = arcBrush,
                    RenderTransform = tt
                };
                DoubleAnimation anim = new DoubleAnimation(-45, 290, TimeSpan.FromSeconds(1.35))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                tt.BeginAnimation(TranslateTransform.XProperty, anim);
                fxLayer.Children.Add(arc);
            }
            else if (isFading)
            {
                // Dim slow residual pulse + unstable flicker
                LinearGradientBrush dimBrush = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0.0);
                dimBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.0));
                dimBrush.GradientStops.Add(new GradientStop(Color.FromArgb(65, 253, 224, 71), 0.5));
                dimBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

                TranslateTransform tt = new TranslateTransform(-40, 0);
                Border dimArc = new Border
                {
                    Width = 34,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                    Background = dimBrush,
                    RenderTransform = tt
                };
                DoubleAnimation slowAnim = new DoubleAnimation(-40, 280, TimeSpan.FromSeconds(2.8))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                tt.BeginAnimation(TranslateTransform.XProperty, slowAnim);
                fxLayer.Children.Add(dimArc);

                DoubleAnimation dip = new DoubleAnimation(0.92, 0.60, TimeSpan.FromSeconds(1.2))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                barClip.BeginAnimation(UIElement.OpacityProperty, dip);
            }
            else
            {
                // Depleted NO POWER state: zero shimmer, sluggish dying fade
                DoubleAnimation dying = new DoubleAnimation(0.62, 0.20, TimeSpan.FromSeconds(1.8))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                barClip.BeginAnimation(UIElement.OpacityProperty, dying);
            }

            barClip.Child = fxLayer;
            Grid.SetColumn(barClip, 0);
            fillGrid.Children.Add(barClip);
            arcadeFrame.Child = fillGrid;
            return arcadeFrame;
        }

        private UIElement BuildShimmerProgressBar(double rawPct, Color barColor, bool isActive)
        {
            double clamped = ClampPct(rawPct);
            Border clipHost = new Border
            {
                Height = 6,
                Margin = new Thickness(0, 3, 0, 2),
                Background = new SolidColorBrush(Color.FromArgb(isActive ? (byte)80 : (byte)50, 51, 65, 85)),
                CornerRadius = new CornerRadius(3),
                ClipToBounds = true
            };

            if (clamped <= 0) return clipHost;

            Grid fillGrid = new Grid();
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(clamped, GridUnitType.Star) });
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0, 100.0 - clamped), GridUnitType.Star) });

            Border fillClip = new Border
            {
                CornerRadius = new CornerRadius(3),
                ClipToBounds = true,
                Background = new SolidColorBrush(isActive ? barColor : Color.FromRgb(82, 96, 115))
            };
            if (!isActive)
            {
                Grid.SetColumn(fillClip, 0);
                fillGrid.Children.Add(fillClip);
                clipHost.Child = fillGrid;
                return clipHost;
            }
            if (rawPct < 20)
            {
                fillClip.Effect = new DropShadowEffect { Color = barColor, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.85 };
                DoubleAnimation pulse = new DoubleAnimation(1.0, 0.42, TimeSpan.FromSeconds(0.65))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                fillClip.BeginAnimation(UIElement.OpacityProperty, pulse);
            }
            else if (rawPct < 50)
            {
                fillClip.Effect = new DropShadowEffect { Color = barColor, BlurRadius = 5, ShadowDepth = 0, Opacity = 0.55 };
            }

            // Moving energy shimmer sweep
            LinearGradientBrush shimmerBrush = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0.5),
                EndPoint = new System.Windows.Point(1, 0.5)
            };
            shimmerBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.0));
            shimmerBrush.GradientStops.Add(new GradientStop(Color.FromArgb(180, 255, 255, 255), 0.5));
            shimmerBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

            TranslateTransform tt = new TranslateTransform(-45, 0);
            Border shimmerBar = new Border
            {
                Width = 42,
                Height = 6,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                Background = shimmerBrush,
                RenderTransform = tt
            };
            double sweepDuration = rawPct < 20 ? 0.75 : (rawPct < 50 ? 1.35 : 2.5);
            DoubleAnimation sweep = new DoubleAnimation(-45, 285, TimeSpan.FromSeconds(sweepDuration))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            tt.BeginAnimation(TranslateTransform.XProperty, sweep);

            fillClip.Child = shimmerBar;
            Grid.SetColumn(fillClip, 0);
            fillGrid.Children.Add(fillClip);
            clipHost.Child = fillGrid;
            return clipHost;
        }

        private UIElement BuildCellsProgressBar(double rawPct, Color barColor, bool isActive)
        {
            const int totalCells = 20;
            double clamped = ClampPct(rawPct);
            Grid grid = new Grid { Height = 7, Margin = new Thickness(0, 3, 0, 2) };
            for (int i = 0; i < totalCells; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            int litCells = clamped > 0 ? (int)Math.Ceiling(clamped / (100.0 / totalCells)) : 0;
            Color activeFill = isActive ? barColor : Color.FromRgb(82, 96, 115);
            Color emptyFill = Color.FromArgb(isActive ? (byte)65 : (byte)42, 51, 65, 85);
            for (int i = 0; i < totalCells; i++)
            {
                bool lit = i < litCells;
                Border cell = new Border
                {
                    Margin = new Thickness(0.8, 0, 0.8, 0),
                    CornerRadius = new CornerRadius(1.5),
                    Background = new SolidColorBrush(lit ? activeFill : emptyFill)
                };

                if (lit && isActive)
                {
                    if (rawPct < 20)
                    {
                        cell.Effect = new DropShadowEffect { Color = barColor, BlurRadius = 6, ShadowDepth = 0, Opacity = 0.8 };
                        DoubleAnimation urgentBlink = new DoubleAnimation(1.0, 0.25, TimeSpan.FromSeconds(0.42))
                        {
                            AutoReverse = true,
                            RepeatBehavior = RepeatBehavior.Forever
                        };
                        cell.BeginAnimation(UIElement.OpacityProperty, urgentBlink);
                    }
                    else if (rawPct < 50 && i >= litCells - 2)
                    {
                        DoubleAnimation warnBlink = new DoubleAnimation(1.0, 0.35, TimeSpan.FromSeconds(0.75))
                        {
                            AutoReverse = true,
                            RepeatBehavior = RepeatBehavior.Forever
                        };
                        cell.BeginAnimation(UIElement.OpacityProperty, warnBlink);
                    }
                    else if (i == litCells - 1)
                    {
                        DoubleAnimation tipBreathe = new DoubleAnimation(1.0, 0.45, TimeSpan.FromSeconds(1.4))
                        {
                            AutoReverse = true,
                            RepeatBehavior = RepeatBehavior.Forever
                        };
                        cell.BeginAnimation(UIElement.OpacityProperty, tipBreathe);
                    }
                }

                Grid.SetColumn(cell, i);
                grid.Children.Add(cell);
            }
            return grid;
        }

        private UIElement BuildSparkProgressBar(double rawPct, Color barColor, bool isActive)
        {
            Grid host = new Grid { Height = 10, Margin = new Thickness(0, 1, 0, 1) };
            double clamped = ClampPct(rawPct);
            Border track = new Border
            {
                Height = 5,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromArgb(isActive ? (byte)80 : (byte)48, 51, 65, 85)),
                CornerRadius = new CornerRadius(2.5)
            };
            host.Children.Add(track);

            if (clamped <= 0) return host;

            Grid fillGrid = new Grid { VerticalAlignment = VerticalAlignment.Center };
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(clamped, GridUnitType.Star) });
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0, 100.0 - clamped), GridUnitType.Star) });

            Color fillColor = isActive ? barColor : Color.FromRgb(82, 96, 115);
            Color darkStart = Color.FromArgb(200, (byte)(fillColor.R * 0.6), (byte)(fillColor.G * 0.6), (byte)(fillColor.B * 0.6));
            LinearGradientBrush grad = new LinearGradientBrush(darkStart, fillColor, 0.0);

            Border fill = new Border
            {
                Height = 5,
                Background = grad,
                CornerRadius = new CornerRadius(2.5),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (isActive && rawPct < 20)
            {
                DoubleAnimation barWarn = new DoubleAnimation(1.0, 0.4, TimeSpan.FromSeconds(0.5))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                fill.BeginAnimation(UIElement.OpacityProperty, barWarn);
            }
            Grid.SetColumn(fill, 0);
            fillGrid.Children.Add(fill);

            if (isActive)
            {
                double tipSize = rawPct < 20 ? 9.5 : (rawPct < 50 ? 8.5 : 7.5);
                Color tipCore = rawPct < 20 ? Color.FromRgb(254, 202, 202) : Colors.White;
                System.Windows.Shapes.Ellipse spark = new System.Windows.Shapes.Ellipse
                {
                    Width = tipSize,
                    Height = tipSize,
                    Fill = new SolidColorBrush(tipCore),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, clamped > 96 ? -1 : -tipSize / 2.0, 0),
                    Effect = new DropShadowEffect
                    {
                        Color = barColor,
                        BlurRadius = rawPct < 20 ? 11 : 7,
                        ShadowDepth = 0,
                        Opacity = 0.95
                    }
                };
                double sparkPeriod = rawPct < 20 ? 0.4 : (rawPct < 50 ? 0.85 : 1.7);
                DoubleAnimation sparkAnim = new DoubleAnimation(1.0, 0.45, TimeSpan.FromSeconds(sparkPeriod))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                spark.BeginAnimation(UIElement.OpacityProperty, sparkAnim);

                Grid.SetColumn(spark, 0);
                fillGrid.Children.Add(spark);
            }
            host.Children.Add(fillGrid);
            return host;
        }
    }

    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Any(a => a == "--probe"))
            {
                List<AccountQuotaRecord> records = QuotaEngine.RefreshAllLive();
                JavaScriptSerializer jss = new JavaScriptSerializer();
                try { Console.OutputEncoding = Encoding.UTF8; } catch { }
                try { Console.WriteLine(jss.Serialize(records)); } catch { }
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "AntigravityQuotaFloat_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                System.Windows.Application app = new System.Windows.Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                FloatingWindow win = new FloatingWindow();
                app.MainWindow = win;
                win.Show();
                app.Run();
            }
        }
    }
}
