# Rift Door Probe 0.1.0 deployment manager. Manages only ~mods\RiftDoorProbe.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('Install','Uninstall','Verify')][string]$Action,
 [string]$GameDir='C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$files=[ordered]@{
 'RiftDoorProbe_P.pak'='d45dde1a4ee296b51aedc10245009fb7276fced6b4782cbf693b548f835a6e1c'
 'RiftDoorProbe_P.ucas'='35a5727ecb91dad816293f151f60978ac3286c0fc558a3276a7b85e06eeb00ad'
 'RiftDoorProbe_P.utoc'='942120689a2a511ad44da1faf97c61723d68cb0f7f52324646eb29101fc01aa3'
}
$payload=Join-Path $PSScriptRoot 'payload'
$bin=Join-Path $GameDir 'Dungeons\Binaries\WinGDK'
if(!(Test-Path -LiteralPath "$bin\Dungeons-WinGDK-Shipping.exe" -PathType Leaf)){throw 'Game missing'}
$base=(Get-Item -LiteralPath "$GameDir\Dungeons\Content\Paks").FullName
$mods=Join-Path $base '~mods'
$dir=Join-Path $mods 'RiftDoorProbe'
$receipt=Join-Path $dir 'RiftDoorProbe.receipt.json'
$kind='RiftDoorProbe-0.1.0'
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
 if(!(Test-Path -LiteralPath $dir -PathType Container)){throw 'Rift Door Probe is not installed'}
 Assert-Set $dir $files 'Rift Door Probe'
 if(!(Test-Path -LiteralPath $receipt -PathType Leaf)){throw 'Rift Door Probe receipt missing'}
 $r=Get-Content -LiteralPath $receipt -Raw -Encoding UTF8 | ConvertFrom-Json
 if($r.kind -ne $kind){throw 'Unexpected probe receipt kind'}
 foreach($n in $files.Keys){if($r.files.$n -ne $files[$n]){throw "Probe receipt mismatch: $n"}}
}
foreach($p in @($base,$mods,$dir,$receipt)+@($files.Keys|ForEach-Object{Join-Path $dir $_})){Assert-NotLink $p}

if($Action -eq 'Verify'){
 Assert-SafeSet
 'Rift Door Probe 0.1.0 verified: three payload SHA256 values and receipt match.'
 return
}
$running=@(Get-Process -Name 'Dungeons-WinGDK-Shipping','Dungeons' -ErrorAction SilentlyContinue)
if($running.Count -gt 0){throw 'Close Dungeons first; this script never closes or kills it.'}
Assert-Set $payload $files 'probe payload'

if($Action -eq 'Install'){
 if(Test-Path -LiteralPath $dir){throw 'RiftDoorProbe folder already exists; kept unchanged'}
 $made=$false
 try{
  New-Item -Path $dir -ItemType Directory -ErrorAction Stop | Out-Null
  $made=$true
  foreach($n in $files.Keys){[IO.File]::Copy((Join-Path $payload $n),(Join-Path $dir $n),$false)}
  $obj=[pscustomobject]@{kind=$kind;testOnly=$true;permanentRewards=$false;files=$files}|ConvertTo-Json -Depth 4
  Set-Content -LiteralPath $receipt -Value $obj -Encoding UTF8
  Assert-SafeSet
 }catch{
  if(Test-Path -LiteralPath $dir){foreach($n in @($files.Keys)+'RiftDoorProbe.receipt.json'){[IO.File]::Delete((Join-Path $dir $n))}
   if(!(Get-ChildItem -LiteralPath $dir -Force)){[IO.Directory]::Delete($dir,$false)}}
  throw
 }
 'Installed Rift Door Probe 0.1.0 alongside existing mods; no other mod was modified.'
 return
}
if($Action -eq 'Uninstall'){
 Assert-SafeSet
 $names=@($files.Keys)+'RiftDoorProbe.receipt.json'
 foreach($n in $names){[IO.File]::Delete((Join-Path $dir $n))}
 if(Get-ChildItem -LiteralPath $dir -Force){throw 'probe folder contains unexpected user files; folder kept'}
 [IO.Directory]::Delete($dir,$false)
 'Removed Rift Door Probe 0.1.0; other mods were not modified.'
 return
}




