param(
    [Parameter(Mandatory=$true)][string]$DotnetRoot,
    [string]$BossModVersion = '7.5.8.15'
)
# Maintainer-only and read-only: compiles tooling/PrintFingerprints.cs with the same pinned Roslyn compiler as
# compile.ps1, runs it against the installed BossMod Reborn build, and writes the result next to this script.
# It does not touch Contracts.json. Review the output before any contract is changed.
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$projectRoot = Join-Path $taskRoot 'AnoBossBridge'
if (-not (Test-Path -LiteralPath $projectRoot)) { $projectRoot = Join-Path $taskRoot 'source' }
$compiler = Join-Path $DotnetRoot 'sdk\10.0.100\Roslyn\bincore\csc.dll'
$runtime = Join-Path $DotnetRoot 'dotnet.exe'
$refs = Join-Path $DotnetRoot 'packs\Microsoft.NETCore.App.Ref\10.0.0\ref\net10.0'
foreach ($required in @($compiler, $runtime, $refs)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "Missing build prerequisite: $required" }
}
$installed = Join-Path $env:APPDATA "XIVLauncher\installedPlugins\BossModReborn\$BossModVersion\BossModReborn.dll"
if (-not (Test-Path -LiteralPath $installed -PathType Leaf)) { throw "BossMod Reborn $BossModVersion is not installed at: $installed" }

$out = Join-Path $PSScriptRoot 'PrintFingerprints.dll'
$rsp = Join-Path $PSScriptRoot 'print-fingerprints.rsp'
$args2 = @('/nologo', '/nostdlib+', '/langversion:14.0', '/nullable:enable', '/optimize+', '/target:exe', ('/out:"' + $out + '"'))
$args2 += Get-ChildItem -LiteralPath $refs -Filter '*.dll' | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$args2 += @((Join-Path $PSScriptRoot 'GlobalUsings.cs'), (Join-Path $projectRoot 'ContractShape.cs'), (Join-Path $PSScriptRoot 'PrintFingerprints.cs')) | ForEach-Object { '"' + $_ + '"' }
$args2 | Set-Content -LiteralPath $rsp -Encoding utf8
& $runtime $compiler "@$rsp"
if ($LASTEXITCODE) { throw 'PrintFingerprints compilation failed' }
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'PrintFingerprints.runtimeconfig.json') -Encoding utf8

$result = Join-Path $PSScriptRoot "fingerprints-$BossModVersion.txt"
& $runtime $out $BossModVersion 2>&1 | Tee-Object -FilePath $result
if ($LASTEXITCODE) { throw 'PrintFingerprints failed' }
Write-Output "Saved: $result"
