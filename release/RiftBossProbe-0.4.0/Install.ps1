# Rift Boss Probe 0.4.0 deployment manager. Manages only ~mods\RiftBossProbe.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('Install','Uninstall','Verify')][string]$Action,
 [string]$GameDir='C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$files=[ordered]@{
 'RiftBossProbe_P.pak'='a5e102c305ed9414eba5b6edd24c062ce6c601293d08018918d4bfb893c6e34b'
 'RiftBossProbe_P.ucas'='902c64c84fe38299f33ebae203800f915934e39c71f137108d48a3e41c2b6fce'
 'RiftBossProbe_P.utoc'='04f97e53b379aba825764d2cd3affcc2a525260b5abff1d7cc594bdb4162a9ec'
 'RiftCircuit8_P.pak'='75e7144577253917f6da7312ef5e585b12fb728226a22b0938323751a6b555cd'
 'RiftCircuit8_P.ucas'='bcdd3f737f6a40392b8f01410d04aa9e2f9c8ce5a50c444e49be0cc98a05ca0e'
 'RiftCircuit8_P.utoc'='89c73e0451e24c788ae803ae35a9d3cd683eba0c01a04555cf30a0adbdd50bf9'
 'RiftCage_P.pak'='75e7144577253917f6da7312ef5e585b12fb728226a22b0938323751a6b555cd'
 'RiftCage_P.ucas'='d0aefa987c8efb11176b8af79a6394c530e66523d989a5a860ea512d7edb70d1'
 'RiftCage_P.utoc'='c3b73044a734beb9b8cab009abdba8d32edec3e47ffb673f6b72f9719982cbbd'
}
$payload=Join-Path $PSScriptRoot 'payload'
$bin=Join-Path $GameDir 'Dungeons\Binaries\WinGDK'
if(!(Test-Path -LiteralPath "$bin\Dungeons-WinGDK-Shipping.exe" -PathType Leaf)){throw 'Game missing'}
$base=(Get-Item -LiteralPath "$GameDir\Dungeons\Content\Paks").FullName
$mods=Join-Path $base '~mods'
$dir=Join-Path $mods 'RiftBossProbe'
$receipt=Join-Path $dir 'RiftBossProbe.receipt.json'
$kind='RiftBossProbe-0.4.0'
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
 'Rift Boss Probe 0.4.0 verified: nine payload SHA256 values (mod + RiftCircuit8 + RiftCage hard walls) and receipt match.'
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
 'Installed Rift Boss Probe 0.4.0 alongside existing mods; no other mod was modified.'
 return
}
if($Action -eq 'Uninstall'){
 Assert-SafeSet
 $names=@($files.Keys)+'RiftBossProbe.receipt.json'
 foreach($n in $names){[IO.File]::Delete((Join-Path $dir $n))}
 if(Get-ChildItem -LiteralPath $dir -Force){throw 'probe folder contains unexpected user files; folder kept'}
 [IO.Directory]::Delete($dir,$false)
 'Removed Rift Boss Probe 0.4.0; other mods were not modified.'
 return
}







