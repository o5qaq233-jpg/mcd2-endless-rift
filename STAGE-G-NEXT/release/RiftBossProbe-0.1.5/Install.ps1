# Rift Boss Probe 0.1.5 deployment manager. Manages only ~mods\RiftBossProbe.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('Install','Uninstall','Verify')][string]$Action,
 [string]$GameDir='C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$files=[ordered]@{
 'RiftBossProbe_P.pak'='564c175ac213af8be49e0e281b9ee60570e8e7a642f9fa3bd0f018f738ae4443'
 'RiftBossProbe_P.ucas'='9dc32b0eb7f77fba659e2240f8a75ab98c1ad5d7786817b19251d3c24e92a14d'
 'RiftBossProbe_P.utoc'='99dd8e2d77134d6ac3564203f98f953d46266004d795b50a3d6b6f5416e3bfd7'
}
$payload=Join-Path $PSScriptRoot 'payload'
$bin=Join-Path $GameDir 'Dungeons\Binaries\WinGDK'
if(!(Test-Path -LiteralPath "$bin\Dungeons-WinGDK-Shipping.exe" -PathType Leaf)){throw 'Game missing'}
$base=(Get-Item -LiteralPath "$GameDir\Dungeons\Content\Paks").FullName
$mods=Join-Path $base '~mods'
$dir=Join-Path $mods 'RiftBossProbe'
$receipt=Join-Path $dir 'RiftBossProbe.receipt.json'
$kind='RiftBossProbe-0.1.5'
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
 'Rift Boss Probe 0.1.5 verified: three payload SHA256 values and receipt match.'
 return
}
$running=@(Get-Process -Name 'Dungeons-WinGDK-Shipping','Dungeons' -ErrorAction SilentlyContinue)
if($running.Count -gt 0){throw 'Close Dungeons first; this script never closes or kills it.'}
Assert-Set $payload $files 'probe payload'

if($Action -eq 'Install'){
 if(Test-Path -LiteralPath $dir){throw 'RiftBossProbe folder already exists; kept unchanged'}
 $made=$false
 try{
  New-Item -Path $dir -ItemType Directory -ErrorAction Stop | Out-Null
  $made=$true
  foreach($n in $files.Keys){[IO.File]::Copy((Join-Path $payload $n),(Join-Path $dir $n),$false)}
  $obj=[pscustomobject]@{kind=$kind;testOnly=$true;permanentRewards=$false;files=$files}|ConvertTo-Json -Depth 4
  Set-Content -LiteralPath $receipt -Value $obj -Encoding UTF8
  Assert-SafeSet
 }catch{
  if(Test-Path -LiteralPath $dir){foreach($n in @($files.Keys)+'RiftBossProbe.receipt.json'){[IO.File]::Delete((Join-Path $dir $n))}
   if(!(Get-ChildItem -LiteralPath $dir -Force)){[IO.Directory]::Delete($dir,$false)}}
  throw
 }
 'Installed Rift Boss Probe 0.1.5 alongside existing mods; no other mod was modified.'
 return
}
if($Action -eq 'Uninstall'){
 Assert-SafeSet
 $names=@($files.Keys)+'RiftBossProbe.receipt.json'
 foreach($n in $names){[IO.File]::Delete((Join-Path $dir $n))}
 if(Get-ChildItem -LiteralPath $dir -Force){throw 'probe folder contains unexpected user files; folder kept'}
 [IO.Directory]::Delete($dir,$false)
 'Removed Rift Boss Probe 0.1.5; other mods were not modified.'
 return
}


