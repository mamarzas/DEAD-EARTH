[CmdletBinding()]
param([string]$ProjectRoot = 'C:\DEAD-EARTH')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-Value {
    param([object]$Object, [string]$Name)
    if ($null -eq $Object) { return $null }
    if ($Object -is [System.Collections.IDictionary]) { return $Object[$Name] }
    $Property = $Object.PSObject.Properties[$Name]
    if ($null -ne $Property) { return $Property.Value }
    return $null
}

function Find-JsonObject {
    param([object]$Node, [string[]]$Keys)
    if ($null -eq $Node) { return $null }
    if ($Node -is [System.Collections.IDictionary]) {
        $Names = @($Node.Keys | ForEach-Object { [string]$_ })
        if (@($Keys | Where-Object { $Names -notcontains $_ }).Count -eq 0) { return $Node }
        foreach ($Value in $Node.Values) { $Found = Find-JsonObject $Value $Keys; if ($null -ne $Found) { return $Found } }
    }
    elseif ($Node -is [System.Management.Automation.PSCustomObject]) {
        $Names = @($Node.PSObject.Properties.Name)
        if (@($Keys | Where-Object { $Names -notcontains $_ }).Count -eq 0) { return $Node }
        foreach ($Property in $Node.PSObject.Properties) { $Found = Find-JsonObject $Property.Value $Keys; if ($null -ne $Found) { return $Found } }
    }
    elseif (($Node -is [System.Collections.IEnumerable]) -and -not ($Node -is [string])) {
        foreach ($Item in $Node) { $Found = Find-JsonObject $Item $Keys; if ($null -ne $Found) { return $Found } }
    }
    return $null
}

function Invoke-UnityJson {
    param([string[]]$Arguments)
    $Raw = (& unity @Arguments 2>&1 | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "Unity CLI failed ($LASTEXITCODE): unity $($Arguments -join ' ')`n$Raw" }
    try { return ($Raw | ConvertFrom-Json -ErrorAction Stop) }
    catch { throw "Unity CLI returned invalid JSON: $Raw" }
}

$ProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$StatePath = Join-Path $env:LOCALAPPDATA 'DEAD-EARTH\CloudUnityWorkstation\play-session.json'
if (-not (Test-Path -LiteralPath $StatePath)) { throw "No managed Play Mode state exists: $StatePath" }
$State = Get-Content -LiteralPath $StatePath -Raw | ConvertFrom-Json
if (-not [bool](Get-Value $State 'startedByScript')) { throw 'State file does not prove that this helper started the session.' }
if ($null -eq (Get-Value $State 'previousAutoTick')) { throw 'State file lacks previousAutoTick; inspect manually and do not alter Editor settings.' }
if ([System.IO.Path]::GetFullPath([string](Get-Value $State 'projectRoot')).TrimEnd('\') -ne $ProjectRoot.TrimEnd('\')) { throw 'The state belongs to another project root.' }
$Branch = (& git -C $ProjectRoot branch --show-current 2>&1 | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $Branch -ne [string](Get-Value $State 'branch')) { throw 'The worktree branch changed; refusing to operate on an unknown Editor session.' }

$EditorData = Invoke-UnityJson @('command', 'editor', 'status', '--format', 'json', '--project-path', $ProjectRoot)
$EditorRow = Find-JsonObject $EditorData @('playMode')
$PlayMode = [string](Get-Value $EditorRow 'playMode')
if ([string]::IsNullOrWhiteSpace($PlayMode)) { throw 'Editor status omitted playMode; retaining the recovery state file.' }
if ($PlayMode -ne 'stopped') {
    & unity command editor.playmode stop --project-path $ProjectRoot
    if ($LASTEXITCODE -ne 0) { throw 'Unity did not stop the managed Play Mode session; state file retained.' }
    & unity wait ready --project-path $ProjectRoot --timeout 120
    if ($LASTEXITCODE -ne 0) { throw 'Unity did not return to ready after Play Mode stopped; state file retained.' }
}
if (-not [bool](Get-Value $State 'previousAutoTick')) {
    & unity command editor set_auto_tick --project-path $ProjectRoot --enabled false
    if ($LASTEXITCODE -ne 0) { throw 'Play Mode stopped, but the original autoTick=false value was not restored; state file retained.' }
}
Remove-Item -LiteralPath $StatePath -Force
Write-Host 'Managed Play Mode stopped; the previous Editor autoTick value was restored.' -ForegroundColor Green
