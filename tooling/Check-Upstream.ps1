param(
    [Parameter(Mandatory=$true)][string]$DotnetRoot,
    [Parameter(Mandatory=$true)][string]$WorkDirectory
)
# Read-only early warning for upstream updates. Downloads the current BossMod Reborn and AnoMech builds
# from their public Dalamud feeds plus the current stable Dalamud, then runs SimBridge's reviewed
# compatibility contracts against them. It changes nothing in this repository; a failure means
# "review the upstream diff", never "regenerate the fingerprints".
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$feeds = @{
    BossMod = @{ Url = 'https://raw.githubusercontent.com/FFXIV-CombatReborn/CombatRebornRepo/main/pluginmaster.json'; Name = 'BossModReborn'; Dll = 'BossModReborn.dll' }
    AnoMech = @{ Url = 'https://raw.githubusercontent.com/anomek/MyDalamudPlugins/master/pluginmaster.json'; Name = 'AnoMech'; Dll = 'AnoMech.dll' }
}
$compiler = Get-ChildItem -Path (Join-Path $DotnetRoot 'sdk') -Directory | Where-Object { $_.Name -like '10.*' } |
    Sort-Object { [version]($_.Name -replace '-.*$', '') } -Descending | ForEach-Object { Join-Path $_.FullName 'Roslyn\bincore\csc.dll' } |
    Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
$runtime = Join-Path $DotnetRoot 'dotnet.exe'
$refs = Join-Path $DotnetRoot 'packs\Microsoft.NETCore.App.Ref\10.0.0\ref\net10.0'
foreach ($required in @($compiler, $runtime, $refs)) {
    if (-not $required -or -not (Test-Path -LiteralPath $required)) { throw "Missing build prerequisite under ${DotnetRoot}: $required" }
}
$repo = Split-Path $PSScriptRoot -Parent
$source = Join-Path $repo 'source'
New-Item -ItemType Directory -Path $WorkDirectory -Force | Out-Null
$work = (Resolve-Path -LiteralPath $WorkDirectory).Path

function Expand-Download([string]$Url, [string]$Folder) {
    $zip = "$Folder.zip"
    Invoke-WebRequest -Uri $Url -OutFile $zip -UseBasicParsing
    if (Test-Path -LiteralPath $Folder) { Remove-Item -LiteralPath $Folder -Recurse -Force }
    Expand-Archive -LiteralPath $zip -DestinationPath $Folder
}

$found = @{}
foreach ($key in @('BossMod', 'AnoMech')) {
    $feed = $feeds[$key]
    $entry = $null
    foreach ($plugin in (Invoke-RestMethod -Uri $feed.Url -UseBasicParsing)) { if (-not $entry -and $plugin.InternalName -eq $feed.Name) { $entry = $plugin } }
    if (-not $entry) { throw "$($feed.Name) is missing from its feed $($feed.Url)" }
    $folder = Join-Path $work $key
    Expand-Download $entry.DownloadLinkInstall $folder
    $dll = Get-ChildItem -LiteralPath $folder -Recurse -Filter $feed.Dll | Select-Object -First 1
    if (-not $dll) { throw "$($feed.Dll) not found in $($entry.DownloadLinkInstall)" }
    $found[$key] = @{ Version = [string]$entry.AssemblyVersion; Folder = $dll.DirectoryName }
}
$dalamudInfo = Invoke-RestMethod -Uri 'https://kamori.goats.dev/Dalamud/Release/VersionInfo?track=release' -UseBasicParsing
$dalamud = Join-Path $work 'Dalamud'
Expand-Download $dalamudInfo.downloadUrl $dalamud

$tool = Join-Path $work 'CheckUpstream.dll'
$compileArgs = @('/nologo', '/nostdlib+', '/langversion:14.0', '/nullable:enable', '/optimize+', '/target:exe', ('/out:"' + $tool + '"'))
$compileArgs += Get-ChildItem -LiteralPath $refs -Filter '*.dll' | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$compileArgs += @((Join-Path $PSScriptRoot 'GlobalUsings.cs'), (Join-Path $PSScriptRoot 'CheckUpstream.cs')) + (@('Probe', 'Activation', 'Warmup', 'Compatibility', 'ContractShape', 'SimulationGate', 'RoleSync', 'DarklitSync', 'RelativitySync', 'CrystallizeSync', 'NativeDiamondSync', 'NativeLightRampantSync') | ForEach-Object { Join-Path $source "$_.cs" }) | ForEach-Object { '"' + $_ + '"' }
$compileArgs += '/resource:"' + (Join-Path $source 'Contracts.json') + '",SimBridge.Contracts.json'
$response = Join-Path $work 'check-upstream.rsp'
$compileArgs | Set-Content -LiteralPath $response -Encoding utf8
& $runtime $compiler "@$response"
if ($LASTEXITCODE) { throw 'CheckUpstream compilation failed' }
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"},"rollForward":"LatestMajor"}}' |
    Set-Content -LiteralPath (Join-Path $work 'CheckUpstream.runtimeconfig.json') -Encoding utf8

$report = Join-Path $work 'report.md'
& $runtime $tool $found.BossMod.Folder $found.AnoMech.Folder $dalamud $report
$exit = $LASTEXITCODE
if ($exit -gt 1 -or $exit -lt 0) { throw "CheckUpstream failed to run (exit $exit)" }
$global:LASTEXITCODE = 0  # reported issues are a result, not a failed run; the caller reads status below
$status = if ($exit -eq 0) { 'pass' } else { 'issues' }
Write-Output "BossMod $($found.BossMod.Version), AnoMech $($found.AnoMech.Version), Dalamud $($dalamudInfo.assemblyVersion): $status"
if ($env:GITHUB_OUTPUT) {
    "boss=$($found.BossMod.Version)", "ano=$($found.AnoMech.Version)", "dalamud=$($dalamudInfo.assemblyVersion)", "status=$status", "report=$report" |
        Add-Content -LiteralPath $env:GITHUB_OUTPUT -Encoding utf8
}
