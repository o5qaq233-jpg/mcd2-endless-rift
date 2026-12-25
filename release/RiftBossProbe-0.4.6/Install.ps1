# Rift Boss Probe 0.4.6 deployment manager. Manages only ~mods\RiftBossProbe.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('Install','Uninstall','Verify')][string]$Action,
 [string]$GameDir='C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$files=[ordered]@{
 'RiftBossProbe_P.pak'='eae572c201db3bffc7aa2be74ae6c598f61b94f1ba0efa9d4c6a8ed9b56b5209'
 'RiftBossProbe_P.ucas'='0af064e347757faed9be172d718f50135eb04cb5f3b29336107f949c4fd6a346'
 'RiftBossProbe_P.utoc'='d670aca08c219166c19cb3f4f00e88f89de8c28053c8993d2f08d941beb68612'
}
$payload=Join-Path $PSScriptRoot 'payload'
$bin=Join-Path $GameDir 'Dungeons\Binaries\WinGDK'
if(!(Test-Path -LiteralPath "$bin\Dungeons-WinGDK-Shipping.exe" -PathType Leaf)){throw 'Game missing'}
$base=(Get-Item -LiteralPath "$GameDir\Dungeons\Content\Paks").FullName
$mods=Join-Path $base '~mods'
$dir=Join-Path $mods 'RiftBossProbe'
$receipt=Join-Path $dir 'RiftBossProbe.receipt.json'
$kind='RiftBossProbe-0.4.6'
function Assert-NotLink([string]$Path){
 if((Test-Path -LiteralPath $Path) -and ((Get-Item -LiteralPath $Path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Link/reparse point refused: $Path"}
}
function Hash-File([string]$Path){
 if(!(Test-Path -LiteralPath $Path -PathType Leaf)){throw "Missing file: $Path"}
 (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}
function Assert-Set([string]$Folder,[System.Collections.IDictionary]$Set,[string]$Label){
 foreach($n in $Set.Keys){ $h=Hash-File (Join-Path $Folder $n); if($h -ne $Set[$n]){throw "$Label hash mismatch: $n ($h)"} }
}
function Assert-SafeSet {
 if(!(Test-Path -LiteralPath $dir -PathType Container)){throw 'Rift Boss Probe is not installed'}
 Assert-Set $dir $files 'Rift Boss Probe'
 if(!(Test-Path -LiteralPath $receipt -PathType Leaf)){throw 'Rift Boss Probe receipt missing'}
 $r=Get-Content -LiteralPath $receipt -Raw -Encoding UTF8 | ConvertFrom-Json
 if($r.kind -ne $kind){throw 'Unexpected probe receipt kind'}
 foreach($n in $files.Keys){if($r.files.$n -ne $files[$n]){throw "Probe receipt mismatch: $n"}}
}
foreach($p in @($base,$mods,$dir,$receipt)+@($files.Keys|ForEach-Object{Join-Path $dir $_})){Assert-NotLink $p}

if($Action -eq 'Verify'){
 Assert-SafeSet
 'Rift Boss Probe 0.4.6 verified: three pure native Mod payload SHA256 values and receipt match.'
 return
}
$running=@(Get-Process -Name 'Dungeons-WinGDK-Shipping','Dungeons' -ErrorAction SilentlyContinue)
if($running.Count -gt 0){throw 'Close Dungeons first; this script never closes or kills it.'}
Assert-Set $payload $files 'probe payload'

if($Action -eq 'Install'){
 if(Test-Path -LiteralPath $dir){throw 'RiftBossProbe folder already exists; kept unchanged'}
 try{
  New-Item -Path $dir -ItemType Directory -ErrorAction Stop | Out-Null
  foreach($n in $files.Keys){[IO.File]::Copy((Join-Path $payload $n),(Join-Path $dir $n),$false)}
  $obj=[pscustomobject]@{kind=$kind;testOnly=$true;permanentRewards=$false;files=$files}|ConvertTo-Json -Depth 4
  Set-Content -LiteralPath $receipt -Value $obj -Encoding UTF8
  Assert-SafeSet
 }catch{
  if(Test-Path -LiteralPath $dir){foreach($n in @($files.Keys)+'RiftBossProbe.receipt.json'){if(Test-Path (Join-Path $dir $n)){[IO.File]::Delete((Join-Path $dir $n))}}
   if(!(Get-ChildItem -LiteralPath $dir -Force)){[IO.Directory]::Delete($dir,$false)}}
  throw
 }
 'Installed Rift Boss Probe 0.4.6 alongside existing mods; no other mod was modified.'
 return
}
if($Action -eq 'Uninstall'){
 Assert-SafeSet
 $names=@($files.Keys)+'RiftBossProbe.receipt.json'
 foreach($n in $names){[IO.File]::Delete((Join-Path $dir $n))}
 if(Get-ChildItem -LiteralPath $dir -Force){throw 'probe folder contains unexpected user files; folder kept'}
 [IO.Directory]::Delete($dir,$false)
 'Removed Rift Boss Probe 0.4.6; other mods were not modified.'
 return
}