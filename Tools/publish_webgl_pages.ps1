<#
.SYNOPSIS
  Publishes the local Builds/WebGL output to an orphan 'gh-pages' branch on origin
  with our dark-slate 16:9 Chu2uPlay web wrapper and .nojekyll — keeping 'main' pure source code!
#>
param(
    [string]$Remote = "origin",
    [string]$Branch = "gh-pages"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$WebGlDir = Join-Path $RepoRoot "Builds\WebGL"
$TemplateHtml = Join-Path $RepoRoot "UnityProject\Assets\WebGLTemplates\Chu2uPlay\index.html"

if (-not (Test-Path (Join-Path $WebGlDir "Build\WebGL.loader.js"))) {
    throw "Builds\WebGL\Build\WebGL.loader.js not found. Run Unity menu 'Chu2uDungeon/M4/Build WebGL Player' first."
}

$StageDir = Join-Path $env:TEMP ("chu2u_gh_pages_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $StageDir | Out-Null

try {
    Copy-Item -Path (Join-Path $WebGlDir "*") -Destination $StageDir -Recurse -Force

    # Apply our dark-slate 16:9 wrapper (with right-click contextmenu disabled for manual map erasing!)
    if (Test-Path $TemplateHtml) {
        $html = Get-Content -Path $TemplateHtml -Raw -Encoding UTF8
        $dataFile = (Get-ChildItem (Join-Path $StageDir "Build") -Filter "*.data*").Name | Select-Object -First 1
        $fwFile   = (Get-ChildItem (Join-Path $StageDir "Build") -Filter "*.framework.js*").Name | Select-Object -First 1
        $wasmFile = (Get-ChildItem (Join-Path $StageDir "Build") -Filter "*.wasm*").Name | Select-Object -First 1
        $ldrFile  = (Get-ChildItem (Join-Path $StageDir "Build") -Filter "*.loader.js").Name | Select-Object -First 1

        $html = $html.Replace("{{{ LOADER_FILENAME }}}", $ldrFile)
        $html = $html.Replace("{{{ DATA_FILENAME }}}", $dataFile)
        $html = $html.Replace("{{{ FRAMEWORK_FILENAME }}}", $fwFile)
        $html = $html.Replace("{{{ CODE_FILENAME }}}", $wasmFile)
        $html = $html.Replace("{{{ COMPANY_NAME }}}", "Chu2uFanProject")
        $html = $html.Replace("{{{ PRODUCT_NAME }}}", "Chu2uDungeon")
        $html = $html.Replace("{{{ PRODUCT_VERSION }}}", "0.4.0-vs")
        [System.IO.File]::WriteAllText((Join-Path $StageDir "index.html"), $html, [System.Text.UTF8Encoding]::new($false))
    }

    # Ensure GitHub Pages serves .unityweb / nested files untouched
    [System.IO.File]::WriteAllText((Join-Path $StageDir ".nojekyll"), "", [System.Text.UTF8Encoding]::new($false))

    $RemoteUrl = (git -C $RepoRoot remote get-url $Remote).Trim()
    $ShortSha  = (git -C $RepoRoot rev-parse --short HEAD).Trim()

    Push-Location $StageDir
    git init -b $Branch | Out-Null
    git add -A
    git commit -m "deploy(webgl): publish Chu2uDungeon WebGL build from main@$ShortSha" | Out-Null
    git remote add $Remote $RemoteUrl
    git push --force $Remote $Branch
    Pop-Location

    Write-Host "Published WebGL build (~10.2 MB) to $Remote/$Branch from main@$ShortSha!"
}
finally {
    if (Test-Path $StageDir) {
        Remove-Item -Path $StageDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
