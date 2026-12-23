param([string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",[string]$OutputDirectory="$PSScriptRoot/results")
$ErrorActionPreference='Stop'
# Reads only RGI020_* file names (read-only EnhancedInput diagnostics written by RiftBossProbe 0.2.0).
# Name: RGI020_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>.png
# keys   = QueryKeysMappedToAction count (-1 unknown -> x)
# ctx    = AppliedInputContexts count
# inst   = ActionInstanceData count before injection; hasInst = melee action present in ActionInstanceData before injection
# trig0  = melee TriggerEvent before injection (ETriggerEvent flags); trigMask = OR of TriggerEvent values seen during the 1s window
# valAny = GetBoundActionValue(hero, melee) was true at any sampled frame; injAny = LastInjectedActions contained melee
# montageAny = hero GetCurrentMontage() was non-null at any sampled frame; ticks = frames sampled
$rows=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGI020_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGI020_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_([0-9]{1,4})_([0-9]{1,3})_([0-9]{1,3})_([0-9]{1,3})_([0-9]{1,5})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{
  Session=$guid.ToString('N');Round=[int]$Matches[2];MappedKeys=$Matches[3];Contexts=$Matches[4];Instances=$Matches[5];HasMeleeInstance=$Matches[6]
  TrigBefore=$Matches[7];TrigMask=$Matches[8];ValAny=$Matches[9];InjAny=$Matches[10];MontageAny=$Matches[11];Ticks=$Matches[12]
  File=$file.Name;ModifiedUtc=$file.LastWriteTimeUtc.ToString('o')
 }
})
if(!$rows.Count){return}
[IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
$rows | Sort-Object Session,Round,ModifiedUtc | Export-Csv (Join-Path $OutputDirectory 'input.csv') -Encoding utf8 -NoTypeInformation
$rows
