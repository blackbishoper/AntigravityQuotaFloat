$ErrorActionPreference = "Stop"
$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

if (!(Test-Path $csc)) {
    throw "未找到 .NET Framework csc.exe: $csc"
}

$src = Join-Path $baseDir "src\Program.cs"
$outExe = Join-Path $baseDir "AntigravityQuotaFloat.exe"

Write-Output "正在编译原生悬浮窗程序..."
& $csc /nologo /target:winexe /optimize+ /utf8output /codepage:65001 `
    /out:"$outExe" `
    /reference:"$wpfDir\PresentationFramework.dll" `
    /reference:"$wpfDir\PresentationCore.dll" `
    /reference:"$wpfDir\WindowsBase.dll" `
    /reference:"$fxDir\System.Xaml.dll" `
    /reference:"$fxDir\System.Web.Extensions.dll" `
    /reference:"$fxDir\System.Windows.Forms.dll" `
    /reference:"$fxDir\System.Drawing.dll" `
    "$src"

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码：$LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Output ("编译成功: " + $info.FullName + " (" + [math]::Round($info.Length / 1KB, 1) + " KB)")
