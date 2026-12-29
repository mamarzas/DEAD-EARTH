[CmdletBinding()]
param(
    [string]$ProjectRoot = 'C:\DEAD-EARTH',
    [ValidateRange(5, 120)][int]$FrameAdvanceTimeoutSeconds = 20
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ExpectedBranch = 'feature/cloud-unity-workstation-refresh-2026-12-29'
$ExpectedUnityVersion = '6000.7.1f1'

function Get-Value {
    param([object]$Object, [string]$Name)
    if ($null -eq $Object) { return $null }
    if ($Object -is [System.Collections.IDictionary]) { return $Object[$Name] }
    $Property = $Object.PSObject.Properties[$Name]
    if ($null -ne $Property) { return $Property.Value }
    return $null
}

function Find-JsonObjects {
    param([object]$Node, [string[]]$Keys)
    if ($null -eq $Node) { return }
    if ($Node -is [System.Collections.IDictionary]) {
        $Names = @($Node.Keys | ForEach-Object { [string]$_ })
        if (@($Keys | Where-Object { $Names -notcontains $_ }).Count -eq 0) { Write-Output -NoEnumerate $Node }
        foreach ($Value in $Node.Values) { Find-JsonObjects $Value $Keys }
    }
    elseif ($Node -is [System.Management.Automation.PSCustomObject]) {
        $Names = @($Node.PSObject.Properties.Name)
        if (@($Keys | Where-Object { $Names -notcontains $_ }).Count -eq 0) { Write-Output -NoEnumerate $Node }
        foreach ($Property in $Node.PSObject.Properties) { Find-JsonObjects $Property.Value $Keys }
    }
    elseif (($Node -is [System.Collections.IEnumerable]) -and -not ($Node -is [string])) {
        foreach ($Item in $Node) { Find-JsonObjects $Item $Keys }
    }
}

function Invoke-Unity {
    param([string[]]$Arguments, [switch]$Json)
    $Raw = (& unity @Arguments 2>&1 | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "Unity CLI failed ($LASTEXITCODE): unity $($Arguments -join ' ')`n$Raw" }
    if ($Json) {
        try { return ($Raw | ConvertFrom-Json -ErrorAction Stop) }
        catch { throw "Unity CLI did not return valid JSON: unity $($Arguments -join ' ')`n$Raw" }
    }
    return $Raw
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
        if ($HostName -notin @('127.0.0.1', 'localhost', '::1')) { throw "Unity Pipeline endpoint is not verifiably loopback-only ('$HostName')." }
    }
}

$ProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$VersionFile = Join-Path $ProjectRoot 'ProjectSettings\ProjectVersion.txt'
$ManifestFile = Join-Path $ProjectRoot 'Packages\manifest.json'
if (-not (Test-Path $VersionFile) -or -not (Test-Path $ManifestFile)) { throw "Not the root of the canonical Unity project: $ProjectRoot" }
$Branch = (& git -C $ProjectRoot branch --show-current 2>&1 | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $Branch -ne $ExpectedBranch) { throw "Play Mode helper is restricted to $ExpectedBranch; current branch is '$Branch'." }
$Origin = (& git -C $ProjectRoot remote get-url origin 2>&1 | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $Origin -notmatch '(^|[:/])mamarzas/DEAD-EARTH(\.git)?$') { throw "Unexpected repository origin: $Origin" }
$VersionText = Get-Content $VersionFile -Raw
if ($VersionText -notmatch '(?m)^m_EditorVersion:\s*(\S+)' -or $Matches[1] -ne $ExpectedUnityVersion) { throw "This helper requires Unity $ExpectedUnityVersion." }
$Manifest = Get-Content $ManifestFile -Raw | ConvertFrom-Json
$PipelineVersionText = [string]$Manifest.dependencies.'com.unity.pipeline'
if ($PipelineVersionText -notmatch '^(\d+)\.(\d+)\.(\d+)') { throw "Unity Pipeline is not pinned in Packages/manifest.json: '$PipelineVersionText'." }
$PipelineVersion = [version]::new([int]$Matches[1], [int]$Matches[2], [int]$Matches[3])
if ($PipelineVersion -lt [version]'0.8.0') { throw 'Unity Pipeline must be 0.8.0 or newer for localhost-only binding.' }

$PipelineData = Invoke-Unity -Arguments @('pipeline', 'editors', '--json') -Json
$Rows = @(Find-JsonObjects -Node $PipelineData -Keys @('projectPath', 'pipelineServer'))
$EditorRow = $null
foreach ($Row in $Rows) {
    if ([System.IO.Path]::GetFullPath([string](Get-Value $Row 'projectPath')).TrimEnd('\') -ieq $ProjectRoot.TrimEnd('\')) { $EditorRow = $Row; break }
}
if ($null -eq $EditorRow) { throw 'No Pipeline-connected Editor was found for this exact project path.' }
Assert-LoopbackOnly $EditorRow
$SafeModeProperty = $EditorRow.PSObject.Properties['safeMode']
if ($null -eq $SafeModeProperty) { throw 'Unity Pipeline status omitted the safeMode field; refusing to start Play Mode without a Safe Mode check.' }
$SafeModeNode = $SafeModeProperty.Value
if ($null -ne $SafeModeNode) {
    $DetectedProperty = $SafeModeNode.PSObject.Properties['detected']
    if ($null -eq $DetectedProperty) { throw 'Unity Pipeline safeMode payload has an unknown schema; refusing to assume the project is safe.' }
    if ([bool]$DetectedProperty.Value) { throw 'Unity is in Safe Mode. Resolve compilation errors in the Editor before starting Play Mode.' }
}
# Unity documents safeMode=null as the normal (not Safe Mode) state.

$StatusData = Invoke-Unity -Arguments @('command', 'editor', 'status', '--format', 'json', '--project-path', $ProjectRoot) -Json
$EditorStatus = @(Find-JsonObjects -Node $StatusData -Keys @('autoTick', 'playMode')) | Select-Object -First 1
$AutoTick = Get-Value $EditorStatus 'autoTick'
$PlayMode = [string](Get-Value $EditorStatus 'playMode')
if ($null -eq $AutoTick -or [string]::IsNullOrWhiteSpace($PlayMode)) { throw 'Unity Editor status did not expose autoTick and playMode.' }
if ($PlayMode -ne 'stopped') { throw "Unity is already playing or paused ('$PlayMode'); refusing to take over another session." }

$StateRoot = Join-Path $env:LOCALAPPDATA 'DEAD-EARTH\CloudUnityWorkstation'
New-Item -ItemType Directory -Path $StateRoot -Force | Out-Null
$StatePath = Join-Path $StateRoot 'play-session.json'
if (Test-Path $StatePath) { throw "A managed session record already exists: $StatePath. Inspect it before retrying." }
[ordered]@{
    projectRoot = $ProjectRoot
    branch = $Branch
    previousAutoTick = [bool]$AutoTick
    startedAtUtc = [DateTime]::UtcNow.ToString('o')
    startedByScript = $true
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $StatePath -Encoding UTF8

try {
    if (-not [bool]$AutoTick) { Invoke-Unity -Arguments @('command', 'editor', 'set_auto_tick', '--project-path', $ProjectRoot, '--enabled', 'true') | Out-Null }
    Invoke-Unity -Arguments @('command', 'editor.playmode', 'start', '--project-path', $ProjectRoot) | Out-Null
    Invoke-Unity -Arguments @('wait', 'ready', '--project-path', $ProjectRoot, '--timeout', '120') | Out-Null
    # Unity's supported status surface exposes Time.frameCount as frameCount
    # and playerLoopTicking for Play Mode. Poll two independent snapshots;
    # do not misuse detached-job APIs.
    $Deadline = (Get-Date).AddSeconds($FrameAdvanceTimeoutSeconds)
    $PreviousFrameCount = $null
    $FrameAdvanced = $false
    $RuntimeRow = $null
    $LastFrameCount = $null
    $LastTicking = $null
    do {
        $Runtime = Invoke-Unity -Arguments @('status', '--format', 'json', '--project-path', $ProjectRoot) -Json
        $RuntimeRows = @(Find-JsonObjects -Node $Runtime -Keys @('projectPath', 'frameCount'))
        foreach ($Row in $RuntimeRows) {
            $RowPath = [string](Get-Value $Row 'projectPath')
            if (-not [string]::IsNullOrWhiteSpace($RowPath) -and [System.IO.Path]::GetFullPath($RowPath).TrimEnd('\') -ieq $ProjectRoot.TrimEnd('\')) {
                $RuntimeRow = $Row
                break
            }
        }
        if ($null -ne $RuntimeRow) {
            $FrameValue = Get-Value $RuntimeRow 'frameCount'
            $LastTicking = Get-Value $RuntimeRow 'playerLoopTicking'
            if ($null -ne $FrameValue -and $null -ne $LastTicking) {
                $LastFrameCount = [long]$FrameValue
                if ([bool]$LastTicking -and $null -ne $PreviousFrameCount -and $LastFrameCount -gt $PreviousFrameCount) {
                    $FrameAdvanced = $true
                    break
                }
                $PreviousFrameCount = $LastFrameCount
            }
        }
        if (-not $FrameAdvanced) { Start-Sleep -Seconds 1 }
    } while ((Get-Date) -lt $Deadline)
    if (-not $FrameAdvanced) {
        throw "Unity did not prove a live Player Loop within $FrameAdvanceTimeoutSeconds seconds. Last frameCount=$LastFrameCount; playerLoopTicking=$LastTicking."
    }
    $CaptureDirectory = Join-Path $ProjectRoot 'Temp\CloudPlayMode'
    New-Item -ItemType Directory -Path $CaptureDirectory -Force | Out-Null
    $Capture = Join-Path $CaptureDirectory ('game-view-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '.png')
    Invoke-Unity -Arguments @('command', 'capture', 'game_view', '--project-path', $ProjectRoot, '--output-path', $Capture) | Out-Null
    if (-not (Test-Path -LiteralPath $Capture)) { throw "Game View capture command returned, but output is missing: $Capture" }
    Write-Host "Play Mode is active: frameCount advanced to $LastFrameCount and playerLoopTicking=$LastTicking." -ForegroundColor Green
    Write-Host "Game View: $Capture"
    Write-Host "Managed session: $StatePath"
    Write-Host 'The game is left running for interactive review. Use Stop-PlayMode.ps1 to end this managed session.'
}
catch {
    Write-Warning 'Inspect the Editor and session record. If Play Mode started, Stop-PlayMode.ps1 can recover this managed session.'
    throw
}
