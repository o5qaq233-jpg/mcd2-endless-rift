param([string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",[string]$OutputDirectory="$PSScriptRoot/results")
$ErrorActionPreference='Stop'
# Reads only RGI045_* / RGL045_* file names (read-only EnhancedInput diagnostics written by RiftBossProbe 0.4.0).
# RGI045_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>_<animAny>_<heroYaw0>_<ctrlYaw0>_<yawDelta>_<pcValAny>_<heroEic>_<pcEic>_<heroInput>_<pcInput>_<actType>_<mappings>_<ctxData>.png
#   keys = QueryKeysMappedToAction count; ctx = AppliedInputContexts count; inst/hasInst = ActionInstanceData state
#   trig0 = TriggerEvent before injection; trigMask = OR of TriggerEvent in the 1s window
#   valAny / pcValAny = GetBoundActionValue true on hero / PlayerController at any sampled frame
#   injAny = LastInjectedActions contained it; montageAny/animAny = montage observed on hero
#   heroYaw0/ctrlYaw0/yawDelta = aiming data; heroEic/pcEic/heroInput/pcInput = input component presence
#   actType = UInputAction.ValueType; mappings/ctxData = EnhancedActionMappings / AppliedInputContextData counts
# RGL045_<session>_<round>_n<total>_p<part>_<name+keys>_<name+keys>_<name+keys>.png
#   names of actions that had ActionInstanceData before injection ('~' = '_', '!' = other, trailing '=' = truncated); keys = mapped key count or x
# RGK045_<session>_<round>_n<total>_p<part>_<name+level+inputID+activeCount+tag>_....png
#   read-only list of hero ActivatableAbilities (no activation, no mutation)
# RGM045_<session>_<round>_s<score>_<name>.png
#   read-only selected melee candidate
# RGN045_<session>_<round>_<0|1>_<name>.png
#   native TryActivateAbility result for the selected candidate
$rows=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGI045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGI045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_(x|[0-9]{1,4})_([0-9]{1,4})_([0-9]{1,3})_([0-9]{1,3})_([0-9]{1,3})_([0-9]{1,5})_([0-9]{1,3})_(x|-?[0-9]{1,4})_(x|-?[0-9]{1,4})_(x|[0-9]{1,4})_([0-9]{1,3})_(x|[0-9]{1,3})_(x|[0-9]{1,3})_(x|[0-9]{1,3})_(x|[0-9]{1,3})_(x|[0-9]{1,3})_(x|[0-9]{1,3})_(x|[0-9]{1,5})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{
  Session=$guid.ToString('N');Round=[int]$Matches[2];MappedKeys=$Matches[3];Contexts=$Matches[4];Instances=$Matches[5];HasMeleeInstance=$Matches[6]
  TrigBefore=$Matches[7];TrigMask=$Matches[8];ValAny=$Matches[9];InjAny=$Matches[10];MontageAny=$Matches[11];Ticks=$Matches[12];AnimAny=$Matches[13];HeroYaw0=$Matches[14];CtrlYaw0=$Matches[15];YawDelta=$Matches[16]
  PcValAny=$Matches[17];HeroEic=$Matches[18];PcEic=$Matches[19];HeroInput=$Matches[20];PcInput=$Matches[21];ActType=$Matches[22];Mappings=$Matches[23];CtxData=$Matches[24]
  File=$file.Name;ModifiedUtc=$file.LastWriteTimeUtc.ToString('o')
 }
})
if($rows.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $rows | Sort-Object Session,Round,ModifiedUtc | Export-Csv (Join-Path $OutputDirectory 'input.csv') -Encoding utf8 -NoTypeInformation
}
$list=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGL045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGL045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_n([0-9]{1,4})_p([0-9]{1,3})((?:_[A-Za-z0-9!~=+-]{1,46}){0,3})$'){continue}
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
$abil=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGK045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGK045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_n([0-9]{1,4})_p([0-9]{1,3})((?:_[A-Za-z0-9!~=+-]{1,80}){0,2})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 $sid=$guid.ToString('N');$round=[int]$Matches[2];$total=[int]$Matches[3];$part=[int]$Matches[4]
 $items=@($Matches[5].TrimStart('_').Split('_') | Where-Object {$_})
 foreach($it in $items){
  if($it -cnotmatch '^([A-Za-z0-9!~=+-]{1,30})\+(-?[0-9]{1,5})\+(-?[0-9]{1,5})\+([0-9]{1,5})\+([A-Za-z0-9!~=+-]{1,20})$'){continue}
  $nm=$Matches[1];$trunc=$false
  if($nm.EndsWith('=')){$trunc=$true;$nm=$nm.Substring(0,$nm.Length-1)}
  $nm=$nm.Replace('~','_').Replace('!','?')
  $tag=$Matches[5].Replace('~','_').Replace('!','?')
  [pscustomobject][ordered]@{Session=$sid;Round=$round;Part=$part;Total=$total;Name=$nm;Level=[int]$Matches[2];InputID=[int]$Matches[3];ActiveCount=[int]$Matches[4];Tag=$tag;Truncated=$trunc;File=$file.Name}
 }
})
if($abil.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $abil | Sort-Object Session,Round,Part,Name | Export-Csv (Join-Path $OutputDirectory 'abilities.csv') -Encoding utf8 -NoTypeInformation
}
$picks=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGM045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGM045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_s([0-9]{1,5})_([A-Za-z0-9!~=+-]{1,35})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 $nm=$Matches[4];$trunc=$false
 if($nm.EndsWith('=')){$trunc=$true;$nm=$nm.Substring(0,$nm.Length-1)}
 $nm=$nm.Replace('~','_').Replace('!','?')
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Round=[int]$Matches[2];Score=[int]$Matches[3];Name=$nm;Truncated=$trunc;File=$file.Name}
})
if($picks.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $picks | Sort-Object Session,Round,Score,Name | Export-Csv (Join-Path $OutputDirectory 'ability_picks.csv') -Encoding utf8 -NoTypeInformation
}
$activations=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGN045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGN045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_([01])_([A-Za-z0-9!~=+-]{1,35})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 $nm=$Matches[4];$trunc=$false
 if($nm.EndsWith('=')){$trunc=$true;$nm=$nm.Substring(0,$nm.Length-1)}
 $nm=$nm.Replace('~','_').Replace('!','?')
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Round=[int]$Matches[2];Activated=($Matches[3] -eq '1');Name=$nm;Truncated=$trunc;File=$file.Name}
})
if($activations.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $activations | Sort-Object Session,Round,Name | Export-Csv (Join-Path $OutputDirectory 'ability_activations.csv') -Encoding utf8 -NoTypeInformation
}
$deaths=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGD045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGD045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_([01])_(none|hp-zero|death-event)_([0-9.,]{1,22}|x)_([0-9.,]{1,22}|x)$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Round=[int]$Matches[2];KillConfirmed=($Matches[3] -eq '1');Source=$Matches[4];BossFirst=$Matches[5];BossLast=$Matches[6];File=$file.Name}
})
if($deaths.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $deaths | Sort-Object Session,Round,Source | Export-Csv (Join-Path $OutputDirectory 'boss_deaths.csv') -Encoding utf8 -NoTypeInformation
}
$summons=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGS045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGS045_([0-9a-fA-F-]{32,36})_([0-9]{1,2})_o([0-9]{1,4})_c([0-9]{1,4})_u([0-9]{1,4})_a([0-9]{1,4})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Round=[int]$Matches[2];Owned=[int]$Matches[3];Cleaned=[int]$Matches[4];UnownedSkipped=[int]$Matches[5];AuditAlive=[int]$Matches[6];File=$file.Name}
})
if($summons.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $summons | Sort-Object Session,Round | Export-Csv (Join-Path $OutputDirectory 'summon_audits.csv') -Encoding utf8 -NoTypeInformation
}
$rooms=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGR045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGR045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_r([0-9]{1,2})_(normal|boss)_([01])_nk([0-9]{1,3})_bk([0-9]{1,3})_s([0-9]{1,6})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Room=[int]$Matches[3];Kind=$Matches[4];Cleared=($Matches[5] -eq '1');NormalKills=[int]$Matches[6];BossKills=[int]$Matches[7];VirtualScore=[int]$Matches[8];File=$file.Name}
})
if($rooms.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $rooms | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_rooms.csv') -Encoding utf8 -NoTypeInformation
}
$maps=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGW045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGW045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_r([0-9]{1,2})_(real|whitebox|overworld)_([01])_([01])$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Room=[int]$Matches[3];MapSource=$Matches[4];MapLoaded=($Matches[5] -eq '1');Teleported=($Matches[6] -eq '1');File=$file.Name}
})
if($maps.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $maps | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_map.csv') -Encoding utf8 -NoTypeInformation
}
$ledgers=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGLD045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGLD045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_m(hero|expedition)_p([a-z]+)_t([01])_sh([0-9]{1,4})_sg([0-9]{1,5})_bg([0-9]{1,3})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Mode=$Matches[3];Preset=$Matches[4];Totem=[int]$Matches[5];Shards=[int]$Matches[6];Sigils=[int]$Matches[7];SealedGroups=[int]$Matches[8];File=$file.Name}
})
if($ledgers.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $ledgers | Sort-Object Session,Run,Shards,Sigils | Export-Csv (Join-Path $OutputDirectory 'rift_ledger.csv') -Encoding utf8 -NoTypeInformation
}
$doors=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGDR045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGDR045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_r([0-9]{1,2})_L([a-z]+)-([a-z]+)_R([a-z]+)-([a-z]+)_c([01])$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Room=[int]$Matches[3];LeftBiome=$Matches[4];LeftMod=$Matches[5];RightBiome=$Matches[6];RightMod=$Matches[7];Chosen=[int]$Matches[8];File=$file.Name}
})
if($doors.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $doors | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_doors.csv') -Encoding utf8 -NoTypeInformation
}
$exch=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGX045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGX045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_([a-z]+)_([0-9]{1,5})_([0-9]{1,3})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Slot=$Matches[3];RemainingSigils=[int]$Matches[4];Count=[int]$Matches[5];File=$file.Name}
})
if($exch.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $exch | Sort-Object Session,Run,Count | Export-Csv (Join-Path $OutputDirectory 'rift_exchanges.csv') -Encoding utf8 -NoTypeInformation
}
$cards=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGC045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGC045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_r([0-9]{1,2})_(normal|boss)_p([0-3])_([A-Za-z0-9]+)_rr([01])$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Room=[int]$Matches[3];OfferKind=$Matches[4];Pick=[int]$Matches[5];CardId=$Matches[6];Rerolled=($Matches[7] -eq '1');File=$file.Name}
})
if($cards.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $cards | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_cards.csv') -Encoding utf8 -NoTypeInformation
}
$endless=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGE045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGE045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_sec([0-9]{1,2})_r([0-9]{1,2})_hp([0-9]{1,4})_dmg([0-9]{1,4})_e([01])$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Sector=[int]$Matches[3];Room=[int]$Matches[4];HpScalePct=[int]$Matches[5];DmgScalePct=[int]$Matches[6];Endless=($Matches[7] -eq '1');File=$file.Name}
})
if($endless.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $endless | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_endless.csv') -Encoding utf8 -NoTypeInformation
}
$rows


$kz=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGKZ045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGKZ045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_r([0-9]{1,2})_kz(-?[0-9]{1,7})_cue([0-9]{1,4})_snap([0-9]{1,4})_kv([01])_sp([0-9]{1,4})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Room=[int]$Matches[3];KillZ=[int]$Matches[4];NativeCues=[int]$Matches[5];CameraSnaps=[int]$Matches[6];HasKillVolume=($Matches[7] -eq '1');SafeSeeds=[int]$Matches[8];File=$file.Name}
})
if($kz.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $kz | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_killzone.csv') -Encoding utf8 -NoTypeInformation
}
$ar=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGAR045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGAR045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_m([a-z]+)_orig([0-9]{1,3})_rift([0-9]{1,3})_pets([0-9]{1,2})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Mode=$Matches[3];OrigCount=[int]$Matches[4];RiftCount=[int]$Matches[5];PetTalismans=[int]$Matches[6];File=$file.Name}
})
if($ar.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $ar | Sort-Object Session,Run | Export-Csv (Join-Path $OutputDirectory 'rift_armory.csv') -Encoding utf8 -NoTypeInformation
}

$aiArena=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGAI045_*.png' -File -ErrorAction SilentlyContinue){
 if($file.Length -le 0){continue}
 if($file.BaseName -cnotmatch '^RGAI045_([0-9a-fA-F-]{32,36})_([0-9]{1,3})_r([0-9]{1,2})_nav([01])_void([0-9]{1,3})_obs([0-9]{1,3})_light([01])_aggro([0-9]{1,4})_st([0-9]{1,5})_det([0-9]{1,5})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 [pscustomobject][ordered]@{Session=$guid.ToString('N');Run=[int]$Matches[2];Room=[int]$Matches[3];NavReady=($Matches[4] -eq '1');VoidBlocks=[int]$Matches[5];Obstacles=[int]$Matches[6];LightingActive=($Matches[7] -eq '1');AggroConfigured=[int]$Matches[8];StateTreeTicks=[int]$Matches[9];DetourOrders=[int]$Matches[10];File=$file.Name}
})
if($aiArena.Count){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $aiArena | Sort-Object Session,Run,Room | Export-Csv (Join-Path $OutputDirectory 'rift_ai_arena.csv') -Encoding utf8 -NoTypeInformation
}
