[CmdletBinding()]
param(
    [string]$ProjectRoot = 'C:\DEAD-EARTH',
    [switch]$InstallAndroidModule,
    [switch]$InstallPipeline,
    [switch]$InstallCodex,
    [ValidateRange(80, 1000)][int]$MinimumFreeSpaceGB = 120
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$RepositoryUrl = 'https://github.com/mamarzas/DEAD-EARTH.git'
$RepositoryBranch = 'feature/cloud-unity-workstation-refresh-2026-12-29'
# AssetStaging is quarantined intake; only canonical Assets/** LFS objects are hydrated.
$UnityVersion = '6000.7.1f1'
$UrpVersion = '17.7.0'

function Invoke-Native {
    param([string]$File, [string[]]$Arguments, [string]$WorkingDirectory)
    if ($WorkingDirectory) { Push-Location $WorkingDirectory }
    try {
        & $File @Arguments
        if ($LASTEXITCODE -ne 0) { throw "Command failed ($LASTEXITCODE): $File $($Arguments -join ' ')" }
    }
    finally { if ($WorkingDirectory) { Pop-Location } }
}

function Install-WingetPackage {
    param([string]$Id)
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
        throw 'winget is unavailable. Install or update Microsoft App Installer, reopen PowerShell and retry.'
    }
    Invoke-Native -File 'winget' -Arguments @('install', '--id', $Id, '--exact', '--accept-source-agreements', '--accept-package-agreements')
    $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    $env:Path = @($machinePath, $userPath, $env:Path) -join ';'
}

function Test-LfsPointer {
    param([string]$Path)
    $Stream = [System.IO.File]::OpenRead($Path)
    try {
        $Buffer = New-Object byte[] 96
        $Read = $Stream.Read($Buffer, 0, $Buffer.Length)
        $Header = [System.Text.Encoding]::ASCII.GetString($Buffer, 0, $Read)
        return $Header.StartsWith('version https://git-lfs.github.com/spec/v1')
    }
    finally { $Stream.Dispose() }
}

function Get-JsonObjects {
    param([object]$Node, [string[]]$Keys)
    if ($null -eq $Node) { return }
    if ($Node -is [System.Collections.IDictionary]) {
        $Names = @($Node.Keys | ForEach-Object { [string]$_ })
        if (@($Keys | Where-Object { $Names -notcontains $_ }).Count -eq 0) { Write-Output -NoEnumerate $Node }
        foreach ($Value in $Node.Values) { Get-JsonObjects -Node $Value -Keys $Keys }
    }
    elseif ($Node -is [System.Management.Automation.PSCustomObject]) {
        $Names = @($Node.PSObject.Properties.Name)
        if (@($Keys | Where-Object { $Names -notcontains $_ }).Count -eq 0) { Write-Output -NoEnumerate $Node }
        foreach ($Property in $Node.PSObject.Properties) { Get-JsonObjects -Node $Property.Value -Keys $Keys }
    }
    elseif (($Node -is [System.Collections.IEnumerable]) -and -not ($Node -is [string])) {
        foreach ($Item in $Node) { Get-JsonObjects -Node $Item -Keys $Keys }
    }
}

function Get-Value {
    param([object]$Object, [string]$Name)
    if ($null -eq $Object) { return $null }
    if ($Object -is [System.Collections.IDictionary]) { return $Object[$Name] }
    $Property = $Object.PSObject.Properties[$Name]
    if ($null -ne $Property) { return $Property.Value }
    return $null
}

function Assert-LoopbackOnly {
    param([object]$EditorRow)
    $Server = Get-Value $EditorRow 'pipelineServer'
    $Endpoints = @(Get-Value $Server 'endpoints')
    if ($Endpoints.Count -eq 0) { throw 'Unity CLI did not expose pipelineServer.endpoints; refusing to assume a safe network binding.' }
    foreach ($Endpoint in $Endpoints) {
        $HostName = [string](Get-Value $Endpoint 'host')
        if ([string]::IsNullOrWhiteSpace($HostName)) {
            $Address = [string]$Endpoint
            if ($Endpoint -isnot [string]) {
                foreach ($Field in @('url', 'uri', 'address', 'endpoint')) {
                    $Candidate = [string](Get-Value $Endpoint $Field)
                    if ($Candidate) { $Address = $Candidate; break }
                }
            }
            if ($Address -match '(?i)^https?://(?<host>\[[^\]]+\]|[^/:]+)(?::\d+)?') { $HostName = $Matches.host.Trim('[', ']') }
        }
        if ($HostName -notin @('127.0.0.1', 'localhost', '::1')) {
            throw "Unity Pipeline endpoint is not verifiably loopback-only ('$HostName'). Do not expose it or continue setup."
        }
    }
}

if ($env:OS -ne 'Windows_NT') { throw 'Windows-only setup: run this script inside the Shadow Windows workstation.' }
if ($InstallCodex -and -not $InstallPipeline) { throw '-InstallCodex requires -InstallPipeline; the agent must share the local Editor trust boundary.' }
$ProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$Volume = [System.IO.Path]::GetPathRoot($ProjectRoot)
$Drive = [System.IO.DriveInfo]::new($Volume)
if ($Drive.AvailableFreeSpace -lt ([int64]$MinimumFreeSpaceGB * 1GB)) {
    throw "Need $MinimumFreeSpaceGB GB free on $Volume; only $([math]::Round($Drive.AvailableFreeSpace / 1GB, 1)) GB is free."
}

$Computer = Get-CimInstance Win32_ComputerSystem
$GpuNames = @(Get-CimInstance Win32_VideoController | ForEach-Object Name | Where-Object { $_ })
$RamGB = [math]::Round($Computer.TotalPhysicalMemory / 1GB, 1)
Write-Host "Host RAM: $RamGB GB; GPU: $($GpuNames -join ', ')"
if ($RamGB -lt 32) { Write-Warning 'RAM is below the preferred 32 GB target for a large Unity project.' }
if ($GpuNames.Count -eq 0) { Write-Warning 'Windows did not report a GPU adapter. Verify GPU passthrough before opening Unity.' }

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Install-WingetPackage 'Git.Git' }
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'Git was installed but is not yet on PATH; reopen PowerShell and retry.' }
try { & git lfs version | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'missing LFS' } }
catch { Install-WingetPackage 'GitHub.GitLFS'; & git lfs version | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'Git LFS installation failed.' } }
if (-not (Get-Command unity -ErrorAction SilentlyContinue)) { Install-WingetPackage 'Unity.CLI' }
if (-not (Get-Command unity -ErrorAction SilentlyContinue)) { throw 'Unity CLI is not on PATH after installation; reopen PowerShell and retry.' }
$UnityCliVersion = (& unity --version 2>&1 | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($UnityCliVersion)) { throw "Could not read the installed Unity CLI version: $UnityCliVersion" }

if (Test-Path -LiteralPath $ProjectRoot) {
    if (-not (Test-Path -LiteralPath (Join-Path $ProjectRoot '.git'))) { throw "Project path exists and is not a Git checkout: $ProjectRoot" }
    $Top = (& git -C $ProjectRoot rev-parse --show-toplevel 2>&1 | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or [System.IO.Path]::GetFullPath($Top).TrimEnd('\') -ne $ProjectRoot.TrimEnd('\')) { throw 'Existing path is not the Git repository root.' }
    $Origin = (& git -C $ProjectRoot remote get-url origin 2>&1 | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $Origin -notmatch '(^|[:/])mamarzas/DEAD-EARTH(\.git)?$') { throw "Wrong repository origin: $Origin" }
    $Branch = (& git -C $ProjectRoot branch --show-current 2>&1 | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $Branch -ne $RepositoryBranch) { throw "Expected branch $RepositoryBranch; found $Branch. No branch switch will be attempted." }
    $DirtyEntries = @(& git -C $ProjectRoot status --porcelain 2>&1)
    if ($LASTEXITCODE -ne 0) { throw 'Could not inspect the existing worktree status.' }
    if ($DirtyEntries.Count -gt 0) { throw 'Existing worktree is dirty. This script never resets, stashes or cleans user changes.' }
}
else {
    $Parent = Split-Path -Parent $ProjectRoot
    if (-not (Test-Path -LiteralPath $Parent)) { New-Item -ItemType Directory -Path $Parent -Force | Out-Null }
    $OldSkipSmudge = $env:GIT_LFS_SKIP_SMUDGE
    try {
        $env:GIT_LFS_SKIP_SMUDGE = '1'
        Invoke-Native -File 'git' -Arguments @('clone', '--single-branch', '--branch', $RepositoryBranch, $RepositoryUrl, $ProjectRoot)
    }
    finally {
        if ($null -eq $OldSkipSmudge) { Remove-Item Env:GIT_LFS_SKIP_SMUDGE -ErrorAction SilentlyContinue } else { $env:GIT_LFS_SKIP_SMUDGE = $OldSkipSmudge }
    }
}

Invoke-Native -File 'git' -Arguments @('-C', $ProjectRoot, 'lfs', 'install', '--local')
Invoke-Native -File 'git' -Arguments @('-C', $ProjectRoot, 'lfs', 'fetch', 'origin', $RepositoryBranch, '--include=Assets/ArtSource/Characters/Ajax/**')
Invoke-Native -File 'git' -Arguments @('-C', $ProjectRoot, 'lfs', 'checkout', '--', 'Assets/ArtSource/Characters/Ajax/AjaxReference.glb', 'Assets/ArtSource/Characters/Ajax/AjaxRigged.glb')

$VersionFile = Join-Path $ProjectRoot 'ProjectSettings\ProjectVersion.txt'
$ManifestFile = Join-Path $ProjectRoot 'Packages\manifest.json'
if (-not (Test-Path $VersionFile) -or -not (Test-Path $ManifestFile) -or -not (Test-Path (Join-Path $ProjectRoot 'Assets'))) { throw 'Unity project root validation failed.' }
$VersionText = Get-Content $VersionFile -Raw
if ($VersionText -notmatch '(?m)^m_EditorVersion:\s*(\S+)' -or $Matches[1] -ne $UnityVersion) { throw "Project Editor must be exactly $UnityVersion." }
$Manifest = Get-Content $ManifestFile -Raw | ConvertFrom-Json
if ($Manifest.dependencies.'com.unity.render-pipelines.universal' -ne $UrpVersion) { throw "Project URP must remain exactly $UrpVersion." }
$Unhydrated = @(Get-ChildItem (Join-Path $ProjectRoot 'Assets') -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Length -lt 1024 } | Where-Object { Test-LfsPointer $_.FullName })
if ($Unhydrated.Count -gt 0) { throw "LFS assets remain pointer files: $($Unhydrated[0].FullName). Stop before opening Unity." }

$Installed = (& unity editors --installed --json 2>&1 | Out-String)
if ($LASTEXITCODE -ne 0) { throw "Could not query installed Unity Editors: $Installed" }
if ($Installed -notmatch [regex]::Escape($UnityVersion)) {
    if ($InstallAndroidModule) { Invoke-Native -File 'unity' -Arguments @('install', $UnityVersion, '-m', 'android', '--cm') }
    else { Invoke-Native -File 'unity' -Arguments @('install', $UnityVersion) }
}
elseif ($InstallAndroidModule) { Invoke-Native -File 'unity' -Arguments @('install-modules', '--editor-version', $UnityVersion, '-m', 'android', '--cm') }

$PipelineVersion = 'not-installed'
$PipelineReport = ''
if ($InstallPipeline) {
    # Authenticate interactively; the user must own this Unity account session.
    Invoke-Native -File 'unity' -Arguments @('auth', 'login')
}

Invoke-Native -File 'unity' -Arguments @('open', $ProjectRoot)
Invoke-Native -File 'unity' -Arguments @('status', '--until-ready', '--project-path', $ProjectRoot, '--timeout', '1200')

if ($InstallPipeline) {
    # Preflight's section success means a status command was read, not that a
    # license/terms are active. Display the exact per-Editor state and require
    # the user to confirm it in Unity Hub before continuing.
    $PreflightRaw = (& unity preflight --format json 2>&1 | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "Unity preflight could not read account/license/Editor terms state: $PreflightRaw" }
    try { $Preflight = $PreflightRaw | ConvertFrom-Json } catch { throw "Unity preflight did not return valid JSON: $PreflightRaw" }
    foreach ($SectionName in @('auth', 'license', 'editors', 'terms')) {
        $Section = Get-Value $Preflight $SectionName
        if ($null -eq $Section -or (Get-Value $Section 'success') -ne $true) {
            throw "Unity preflight could not read '$SectionName'. Review the raw report above and resolve this before continuing."
        }
    }
    Write-Host 'Unity preflight report (verify your signed-in account, active Editor license, and accepted terms for the pinned Editor):' -ForegroundColor Yellow
    Write-Host ($Preflight | ConvertTo-Json -Depth 12)
    $LicenseAndTermsConfirmed = Read-Host 'After verifying Unity Hub > Licenses and the 6000.7.1f1 Editor terms, type YES to continue'
    if ($LicenseAndTermsConfirmed -cne 'YES') { throw 'User did not confirm an active Unity Editor license and accepted terms; stopping without installing Pipeline or starting the Agent.' }
}

if ($InstallPipeline) {
    Invoke-Native -File 'unity' -Arguments @('pipeline', 'install') -WorkingDirectory $ProjectRoot
    Invoke-Native -File 'unity' -Arguments @('wait', 'ready', '--project-path', $ProjectRoot, '--timeout', '1200')
    $PipelineReport = (& unity pipeline editors --json 2>&1 | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "Cannot verify Unity Pipeline: $PipelineReport" }
    try { $PipelineData = $PipelineReport | ConvertFrom-Json } catch { throw "Pipeline Editor listing was not JSON: $PipelineReport" }
    $Rows = @(Get-JsonObjects -Node $PipelineData -Keys @('projectPath', 'pipelineServer'))
    $EditorRow = $null
    foreach ($Row in $Rows) {
        if ([System.IO.Path]::GetFullPath([string](Get-Value $Row 'projectPath')).TrimEnd('\') -ieq $ProjectRoot.TrimEnd('\')) { $EditorRow = $Row; break }
    }
    if ($null -eq $EditorRow) { throw 'Unity Pipeline did not report this exact project path as connected.' }
    Assert-LoopbackOnly $EditorRow
    $Manifest = Get-Content $ManifestFile -Raw | ConvertFrom-Json
    $PipelineVersion = [string]$Manifest.dependencies.'com.unity.pipeline'
    if ($PipelineVersion -notmatch '^(\d+)\.(\d+)\.(\d+)') { throw "Unknown Unity Pipeline version: $PipelineVersion" }
    $SemVer = [version]::new([int]$Matches[1], [int]$Matches[2], [int]$Matches[3])
    if ($SemVer -lt [version]'0.8.0') { throw "Pipeline $PipelineVersion is below the required loopback-safe version 0.8.0." }
    Write-Host "Unity Pipeline $PipelineVersion is connected and loopback-only." -ForegroundColor Green
}
if ($InstallCodex) {
    if (-not (Get-Command codex -ErrorAction SilentlyContinue)) {
        $Installer = Join-Path $env:TEMP 'codex-install.ps1'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://chatgpt.com/codex/install.ps1' -OutFile $Installer
        try { Invoke-Native -File 'powershell.exe' -Arguments @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $Installer) }
        finally { Remove-Item $Installer -Force -ErrorAction SilentlyContinue }
    }
    if (-not (Get-Command codex -ErrorAction SilentlyContinue)) { throw 'Codex CLI installation did not provide a codex command. Reopen PowerShell and retry.' }
    Invoke-Native -File 'codex' -Arguments @('login')
    Invoke-Native -File 'codex' -Arguments @('plugin', 'marketplace', 'add', 'Unity-Technologies/unity-agent-plugin')
    Invoke-Native -File 'codex' -Arguments @('plugin', 'add', 'unity@unity-agent-plugin')
    Invoke-Native -File 'codex' -Arguments @('login', 'status')
    Invoke-Native -File 'codex' -Arguments @('plugin', 'list')
}

$ReportRoot = Join-Path $env:LOCALAPPDATA 'DEAD-EARTH\CloudUnityWorkstation'
New-Item -ItemType Directory -Path $ReportRoot -Force | Out-Null
[ordered]@{
    verifiedAtUtc = [DateTime]::UtcNow.ToString('o')
    repository = 'mamarzas/DEAD-EARTH'
    branch = $RepositoryBranch
    projectRoot = $ProjectRoot
    unityVersion = $UnityVersion
    unityCliVersion = $UnityCliVersion
    urpVersion = $UrpVersion
    pipelineVersion = $PipelineVersion
    ramGB = $RamGB
    gpuAdapters = $GpuNames
    pipelineInstallRequested = [bool]$InstallPipeline
    codexInstallRequested = [bool]$InstallCodex
    note = 'No Git commit, push, branch switch, project reset or cleanup was performed.'
} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $ReportRoot 'workstation-report.json') -Encoding UTF8
Write-Host "Bootstrap complete: $ProjectRoot ($RepositoryBranch)" -ForegroundColor Green
Write-Host 'The Editor import and package changes still require a human review; no Git writes were performed.'
