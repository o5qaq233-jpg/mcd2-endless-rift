[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9-]+$')][string]$Name,[switch]$Rehearse)
$ErrorActionPreference='Stop'
if(Get-Process *Dungeons* -ErrorAction SilentlyContinue){throw 'Close game first'}
$source=Join-Path $env:PUBLIC 'Documents/MicrosoftStore/RUNE/Minecraft Dungeons II [6B9DE498]'
$dest=Join-Path $PSScriptRoot "private/$Name"
if(Test-Path -LiteralPath $dest){throw 'Snapshot exists'}
function Get-RiftManifest([string]$Base){
 if((Get-Item -LiteralPath $Base).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'link'}
 foreach($f in Get-ChildItem -LiteralPath $Base -Recurse -Force | Sort-Object FullName){
  if($f.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'link'}
  $n=[IO.Path]::GetRelativePath($Base,$f.FullName)
  if($f.PSIsContainer){"DIR  $n"}else{"$((Get-FileHash -LiteralPath $f.FullName).Hash)  $n"}
 }
}
$a=@(Get-RiftManifest $source)
if(!($a -match 'Character.*.Data$') -or !($a -match 'GlobalSaveDataDefault.Data$')){throw 'No matching character or global data'}
Copy-Item -LiteralPath $source -Destination $dest -Recurse -Force
if((Compare-Object $a @(Get-RiftManifest $dest)) -or (Compare-Object $a @(Get-RiftManifest $source))){throw 'copy mismatch'}
$a | Set-Content "$dest.sha256"
"Verified $Name, $(@($a -notmatch '^DIR').Count) files"
if($Rehearse){
 $test="$dest-recovery"
 if(Test-Path -LiteralPath $test){throw 'recovery path exists'}
 Copy-Item -LiteralPath $dest -Destination $test -Recurse
 if(Compare-Object $a @(Get-RiftManifest $test)){throw 'recovery mismatch'}
 'PASS recovery to new work directory only'
}
