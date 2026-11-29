param(
    [string]$Version = "1.0.0",
    [string]$OutDir = ""
)

$ErrorActionPreference = "Stop"
$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $baseDir "dist"
}

$buildScript = Join-Path $baseDir "build.ps1"
if (!(Test-Path $buildScript)) {
    throw "Missing build.ps1 at $buildScript"
}

Write-Output "[1/4] Compiling clean release binary..."
Stop-Process -Name "AntigravityQuotaFloat" -Force -ErrorAction SilentlyContinue
& $buildScript

$githubDir = Join-Path $OutDir "AntigravityQuotaFloat-github"
$releaseStage = Join-Path $OutDir ("AntigravityQuotaFloat-v" + $Version + "-win-x64")
$zipPath = Join-Path $OutDir ("AntigravityQuotaFloat-v" + $Version + "-win-x64.zip")

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
foreach ($p in @($githubDir, $releaseStage, $zipPath)) {
    if (Test-Path $p) {
        Remove-Item -Path $p -Recurse -Force
    }
}

function Copy-Whitelist($items, $destRoot) {
    New-Item -ItemType Directory -Force -Path $destRoot | Out-Null
    foreach ($rel in $items) {
        $src = Join-Path $baseDir $rel
        if (!(Test-Path $src)) {
            throw "Required release asset missing: $src"
        }
        $dst = Join-Path $destRoot $rel
        $parent = Split-Path -Parent $dst
        if (!(Test-Path $parent)) {
            New-Item -ItemType Directory -Force -Path $parent | Out-Null
        }
        if ((Get-Item $src).PSIsContainer) {
            Copy-Item -Path $src -Destination $parent -Recurse -Force
        } else {
            Copy-Item -Path $src -Destination $dst -Force
        }
    }
}

Write-Output "[2/4] Staging sanitized GitHub repository & Release folder..."
$githubWhitelist = @(
    ".gitignore",
    ".gitattributes",
    "LICENSE",
    "README.md",
    "README.zh-CN.md",
    "README.ja.md",
    "README.ko.md",
    "使用说明.md",
    "build.ps1",
    "package_release.ps1",
    "启动额度悬浮窗.bat",
    "src\Program.cs",
    "docs\images"
)
Copy-Whitelist $githubWhitelist $githubDir

$releaseWhitelist = @(
    "AntigravityQuotaFloat.exe",
    "启动额度悬浮窗.bat",
    "LICENSE",
    "README.md",
    "README.zh-CN.md",
    "README.ja.md",
    "README.ko.md",
    "使用说明.md",
    "docs\images"
)
Copy-Whitelist $releaseWhitelist $releaseStage

Write-Output "[3/4] Running automated PII & secret safety gate..."
$forbiddenNames = @("accounts_cache.json", "config.json", "profiles", "antigravity-oauth-token")
foreach ($root in @($githubDir, $releaseStage)) {
    Get-ChildItem -Path $root -Recurse -Force | ForEach-Object {
        $nameLower = $_.Name.ToLowerInvariant()
        foreach ($bad in $forbiddenNames) {
            if ($nameLower -eq $bad -or $nameLower -like "*oauth*" -or $nameLower -like "*.pdb" -or $nameLower -like "*.log") {
                Remove-Item -Path $root -Recurse -Force -ErrorAction SilentlyContinue
                throw "SECURITY GATE BLOCKED: Forbidden file/folder detected: $($_.FullName)"
            }
        }
        if (!$_.PSIsContainer -and $_.Extension -in @(".cs", ".ps1", ".bat", ".md", ".txt", ".json", ".gitignore", ".gitattributes")) {
            $content = [System.IO.File]::ReadAllText($_.FullName, [System.Text.Encoding]::UTF8)
            $emailMatches = [regex]::Matches($content, '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}')
            foreach ($m in $emailMatches) {
                $em = $m.Value.ToLowerInvariant()
                if ($em -notlike "*@example.com") {
                    Remove-Item -Path $root -Recurse -Force -ErrorAction SilentlyContinue
                    throw "SECURITY GATE BLOCKED: Non-demo email '$em' found in $($_.FullName)"
                }
            }
            if ($content -match '(?i)[A-Z]:\\Users\\') {
                Remove-Item -Path $root -Recurse -Force -ErrorAction SilentlyContinue
                throw "SECURITY GATE BLOCKED: Local Windows user path found in $($_.FullName)"
            }
        }
    }
}

Write-Output "[4/4] Creating clean Release ZIP archive..."
Compress-Archive -Path (Join-Path $releaseStage "*") -DestinationPath $zipPath -CompressionLevel Optimal
Remove-Item -Path $releaseStage -Recurse -Force

$zipSizeKB = [math]::Round((Get-Item $zipPath).Length / 1KB, 1)
Write-Output ("RELEASE_READY_DIR=" + $githubDir)
Write-Output ("RELEASE_READY_ZIP=" + $zipPath + " (" + $zipSizeKB + " KB)")
