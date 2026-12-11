<#
.SYNOPSIS
  Publishes local WebGL builds to an orphan 'gh-pages' branch on origin:
    - Main game  (Builds/WebGL)         -> https://hollowamechan.github.io/Chu2uDungeon/
    - Pixel Lab  (Builds/PixelLabWebGL) -> https://hollowamechan.github.io/Chu2uDungeon/lab/
  Keeps 'main' pure source code, supports independent -Target Lab / Main / All publishing
  (preserving the untouched counterpart from origin/gh-pages), and supports -StageOnlyDir for local browser verification.
#>
param(
    [ValidateSet("All", "Main", "Lab")]
    [string]$Target = "All",
    [string]$Remote = "origin",
    [string]$Branch = "gh-pages",
    [string]$StageOnlyDir = ""
)

$ErrorActionPreference = "Stop"
$RepoRoot     = Resolve-Path (Join-Path $PSScriptRoot "..")
$WebGlDir     = Join-Path $RepoRoot "Builds\WebGL"
$LabWebGlDir  = Join-Path $RepoRoot "Builds\PixelLabWebGL"
$TemplateHtml = Join-Path $RepoRoot "UnityProject\Assets\WebGLTemplates\Chu2uPlay\index.html"

function Apply-MainWrapper([string]$TargetDir) {
    if (-not (Test-Path $TemplateHtml)) { return }
    $html = Get-Content -Path $TemplateHtml -Raw -Encoding UTF8
    $dataFile = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.data*").Name | Select-Object -First 1
    $fwFile   = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.framework.js*").Name | Select-Object -First 1
    $wasmFile = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.wasm*").Name | Select-Object -First 1
    $ldrFile  = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.loader.js").Name | Select-Object -First 1

    $html = $html.Replace("{{{ LOADER_FILENAME }}}", $ldrFile)
    $html = $html.Replace("{{{ DATA_FILENAME }}}", $dataFile)
    $html = $html.Replace("{{{ FRAMEWORK_FILENAME }}}", $fwFile)
    $html = $html.Replace("{{{ CODE_FILENAME }}}", $wasmFile)
    $html = $html.Replace("{{{ COMPANY_NAME }}}", "Chu2uFanProject")
    $html = $html.Replace("{{{ PRODUCT_NAME }}}", "Chu2uDungeon")
    $html = $html.Replace("{{{ PRODUCT_VERSION }}}", "0.4.0-vs")
    [System.IO.File]::WriteAllText((Join-Path $TargetDir "index.html"), $html, [System.Text.UTF8Encoding]::new($false))
}

function Apply-MinimalLabWrapper([string]$TargetDir) {
    $dataFile = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.data*").Name | Select-Object -First 1
    $fwFile   = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.framework.js*").Name | Select-Object -First 1
    $wasmFile = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.wasm*").Name | Select-Object -First 1
    $ldrFile  = (Get-ChildItem (Join-Path $TargetDir "Build") -Filter "*.loader.js").Name | Select-Object -First 1

    # Pure full-viewport canvas matching Unity Play Mode 1:1 on desktop and native touch gestures on mobile
    $html = @"
<!DOCTYPE html>
<html lang="zh-CN">
  <head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no, viewport-fit=cover" />
    <title>Chu2uDungeon — Pixel Stability Lab</title>
    <style>
      * { box-sizing: border-box; margin: 0; padding: 0; }
      html, body {
        width: 100%;
        height: 100%;
        height: 100dvh;
        overflow: hidden;
        overscroll-behavior: none;
        touch-action: none;
        background: #0c1018;
        color: #f4f7fa;
        font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", "Microsoft YaHei", sans-serif;
        user-select: none;
        -webkit-user-select: none;
        -webkit-touch-callout: none;
        -webkit-tap-highlight-color: transparent;
      }
      #unity-canvas {
        position: fixed;
        inset: 0;
        width: 100%;
        height: 100%;
        display: block;
        outline: none;
        touch-action: none;
        background: #0c1018;
      }
      #loading-overlay {
        position: fixed;
        inset: 0;
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        background: #0c1018;
        gap: 12px;
        z-index: 20;
      }
      .loading-title {
        color: #d4da7b;
        font-weight: 700;
        font-size: 18px;
      }
      .bar-wrap {
        width: min(72vw, 380px);
        height: 8px;
        background: #1d2535;
        border: 1px solid rgba(92, 118, 158, 0.55);
        border-radius: 99px;
        overflow: hidden;
      }
      #progress-fill {
        width: 0%;
        height: 100%;
        background: #d4da7b;
        transition: width 0.12s ease;
      }
      #loading-text { font-size: 13px; color: #9eb0ca; }
    </style>
  </head>
  <body>
    <canvas id="unity-canvas" tabindex="-1"></canvas>
    <div id="loading-overlay">
      <div class="loading-title">Chu2uDungeon · Pixel Stability Lab</div>
      <div class="bar-wrap"><div id="progress-fill"></div></div>
      <div id="loading-text">0%</div>
    </div>
    <script>
      const canvas = document.querySelector("#unity-canvas");
      canvas.addEventListener("contextmenu", (e) => e.preventDefault());
      document.addEventListener("gesturestart", (e) => e.preventDefault(), { passive: false });
      document.addEventListener("gesturechange", (e) => e.preventDefault(), { passive: false });

      function syncViewportSize() {
        const vv = window.visualViewport;
        const w = vv ? Math.round(vv.width) : window.innerWidth;
        const h = vv ? Math.round(vv.height) : window.innerHeight;
        canvas.style.width = w + "px";
        canvas.style.height = h + "px";
      }
      syncViewportSize();
      window.addEventListener("resize", syncViewportSize);
      window.addEventListener("orientationchange", () => setTimeout(syncViewportSize, 120));
      if (window.visualViewport) window.visualViewport.addEventListener("resize", syncViewportSize);

      const progressFill = document.querySelector("#progress-fill");
      const loadingText = document.querySelector("#loading-text");
      const loadingOverlay = document.querySelector("#loading-overlay");
      const script = document.createElement("script");
      script.src = "Build/$ldrFile";
      script.onload = () => {
        createUnityInstance(canvas, {
          arguments: [],
          dataUrl: "Build/$dataFile",
          frameworkUrl: "Build/$fwFile",
          codeUrl: "Build/$wasmFile",
          streamingAssetsUrl: "StreamingAssets",
          companyName: "Chu2uFanProject",
          productName: "Chu2uDungeon PixelLab",
          productVersion: "1.0.0",
          devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2)
        }, (progress) => {
          const pct = Math.round(progress * 100);
          progressFill.style.width = pct + "%";
          loadingText.textContent = pct + "%";
        }).then(() => {
          loadingOverlay.style.display = "none";
          syncViewportSize();
          canvas.focus();
        }).catch((err) => {
          loadingText.style.color = "#f06a78";
          loadingText.textContent = "加载失败：" + err;
        });
      };
      document.body.appendChild(script);
    </script>
  </body>
</html>
"@
    [System.IO.File]::WriteAllText((Join-Path $TargetDir "index.html"), $html, [System.Text.UTF8Encoding]::new($false))
}

function Invoke-Git([string[]]$GitArgs, [switch]$AllowFailure) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $out = & git @GitArgs 2>&1
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prev
    }
    if (-not $AllowFailure -and $code -ne 0) {
        throw "git $($GitArgs -join ' ') failed (exit $code):`n$($out -join "`n")"
    }
    return ,$out
}

function Populate-FromExistingGhPages([string]$DestDir) {
    Invoke-Git @("-C", $RepoRoot, "fetch", $Remote, $Branch) -AllowFailure | Out-Null
    $refCheck = Invoke-Git @("-C", $RepoRoot, "rev-parse", "--verify", "$Remote/$Branch") -AllowFailure
    if ($LASTEXITCODE -ne 0 -or -not $refCheck) { return }
    $tarPath = Join-Path $env:TEMP ("chu2u_gh_export_" + [Guid]::NewGuid().ToString("N") + ".tar")
    try {
        Invoke-Git @("-C", $RepoRoot, "archive", "--format=tar", "-o", $tarPath, "$Remote/$Branch") | Out-Null
        tar -xf $tarPath -C $DestDir
    }
    finally {
        if (Test-Path $tarPath) { Remove-Item -Force $tarPath }
    }
}

$wantMain = ($Target -eq "All" -or $Target -eq "Main")
$wantLab  = ($Target -eq "All" -or $Target -eq "Lab")

if ($wantMain -and -not (Test-Path (Join-Path $WebGlDir "Build\WebGL.loader.js"))) {
    throw "Builds\WebGL\Build\WebGL.loader.js not found. Run Unity menu 'Chu2uDungeon/M4/Build WebGL Player' first."
}
if ($wantLab -and -not (Test-Path (Join-Path $LabWebGlDir "Build\PixelLabWebGL.loader.js"))) {
    throw "Builds\PixelLabWebGL\Build\PixelLabWebGL.loader.js not found. Run Unity menu 'Chu2u/Pixel World/Build lab WebGL' first."
}

$isDryStage = -not [string]::IsNullOrWhiteSpace($StageOnlyDir)
$StageDir = if ($isDryStage) { $StageOnlyDir } else { Join-Path $env:TEMP ("chu2u_gh_pages_" + [Guid]::NewGuid().ToString("N")) }
if (Test-Path $StageDir) { Remove-Item -Path $StageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $StageDir | Out-Null

try {
    # Preserve untouched counterpart from existing remote gh-pages when publishing only Main or only Lab
    if ($Target -ne "All") {
        Populate-FromExistingGhPages $StageDir
    }

    if ($wantMain) {
        # Clear existing root files while preserving lab/ if present
        Get-ChildItem -Path $StageDir -Force | Where-Object { $_.Name -ne "lab" } | Remove-Item -Recurse -Force
        Copy-Item -Path (Join-Path $WebGlDir "*") -Destination $StageDir -Recurse -Force
        Apply-MainWrapper $StageDir
    }

    if ($wantLab) {
        $LabStage = Join-Path $StageDir "lab"
        if (Test-Path $LabStage) { Remove-Item -Path $LabStage -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $LabStage | Out-Null
        Copy-Item -Path (Join-Path $LabWebGlDir "*") -Destination $LabStage -Recurse -Force
        Apply-MinimalLabWrapper $LabStage
    }

    # Ensure GitHub Pages serves .unityweb / nested files untouched
    [System.IO.File]::WriteAllText((Join-Path $StageDir ".nojekyll"), "", [System.Text.UTF8Encoding]::new($false))

    if ($isDryStage) {
        Write-Host "Staged GitHub Pages output ($Target) to local preview directory: $StageDir"
        return
    }

    $RemoteUrl = ((Invoke-Git @("-C", $RepoRoot, "remote", "get-url", $Remote)) -join "").Trim()
    $ShortSha  = ((Invoke-Git @("-C", $RepoRoot, "rev-parse", "--short", "HEAD")) -join "").Trim()

    Push-Location $StageDir
    try {
        Invoke-Git @("init", "-b", $Branch) | Out-Null
        Invoke-Git @("add", "-A") | Out-Null
        Invoke-Git @("commit", "-m", "deploy(webgl): publish Chu2uDungeon ($Target) from main@$ShortSha") | Out-Null
        Invoke-Git @("remote", "add", $Remote, $RemoteUrl) | Out-Null
        Invoke-Git @("push", "--force", $Remote, $Branch) | Out-Null
    }
    finally {
        Pop-Location
    }

    Write-Host "Published WebGL ($Target) to $Remote/$Branch from main@$ShortSha!"
}
finally {
    if (-not $isDryStage -and (Test-Path $StageDir)) {
        Remove-Item -Path $StageDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
