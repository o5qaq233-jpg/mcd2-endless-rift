param([string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",[string]$OutputDirectory="$PSScriptRoot/results")
$ErrorActionPreference='Stop'
# Reads only RGI023_* / RGL023_* file names (read-only EnhancedInput diagnostics written by RiftBossProbe 0.2.3).
# RGI023_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>.png
#   keys = QueryKeysMappedToAction count for the injected action (x unknown); ctx = AppliedInputContexts count
#   inst = ActionInstanceData count before injection; hasInst = injected action present in ActionInstanceData before injection
#   trig0 = its TriggerEvent before injection; trigMask = OR of TriggerEvent values seen in the 1s window (ETriggerEvent flags)
#   valAny = GetBoundActionValue(hero, action) true at any sampled frame; injAny = LastInjectedActions contained it
#   montageAny = hero GetCurrentMontage() non-null at any sampled frame; ticks = frames sampled
# RGL023_<session>_<round>_n<total>_p<part>_<name+keys>_<name+keys>_<name+keys>.png
#   names of actions that had ActionInstanceData before injection ('~' = '_', '!' = other, trailing '=' = truncated); keys = mapped key count or x
$rows=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGI023_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGI023_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_([0-9]{1,4})_([0-9]{1,3})_([0-9]{1,3})_([0-9]{1,3})_([0-9]{1,5})_([0-9]{1,3})_(x|-?[0-9]{1,4})_(x|-?[0-9]{1,4})_(x|[0-9]{1,4})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{
  Session=$guid.ToString('N');Round=[int]$Matches[2];MappedKeys=$Matches[3];Contexts=$Matches[4];Instances=$Matches[5];HasMeleeInstance=$Matches[6]
  TrigBefore=$Matches[7];TrigMask=$Matches[8];ValAny=$Matches[9];InjAny=$Matches[10];MontageAny=$Matches[11];Ticks=$Matches[12];AnimAny=$Matches[13];HeroYaw0=$Matches[14];CtrlYaw0=$Matches[15];YawDelta=$Matches[16]
  File=$file.Name;ModifiedUtc=$file.LastWriteTimeUtc.ToString('o')
 }
})
if($rows.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $rows | Sort-Object Session,Round,ModifiedUtc | Export-Csv (Join-Path $OutputDirectory 'input.csv') -Encoding utf8 -NoTypeInformation
}
$list=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGL023_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGL023_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_n([0-9]{1,4})_p([0-9]{1,3})((?:_[A-Za-z0-9!~=+-]{1,46}){0,3})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 $sid=$guid.ToString('N');$round=[int]$Matches[2];$total=[int]$Matches[3];$part=[int]$Matches[4]
 $items=@($Matches[5].TrimStart('_').Split('_') | Where-Object {$_})
 foreach($it in $items){
  if($it -cnotmatch '^([A-Za-z0-9!~=+-]{1,44})\+([0-9]{1,4}|x)$'){continue}
  $nm=$Matches[1];$trunc=$false
  if($nm.EndsWith('=')){$trunc=$true;$nm=$nm.Substring(0,$nm.Length-1)}
  $nm=$nm.Replace('~','_').Replace('!','?')
  [pscustomobject][ordered]@{Session=$sid;Round=$round;Part=$part;Total=$total;Name=$nm;Truncated=$trunc;KeysMapped=$Matches[2];File=$file.Name}
 }
})
if($list.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $list | Sort-Object Session,Round,Part,Name | Export-Csv (Join-Path $OutputDirectory 'actions_available.csv') -Encoding utf8 -NoTypeInformation
}
$rows
