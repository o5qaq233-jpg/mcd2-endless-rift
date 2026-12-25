[CmdletBinding()]
param(
 [string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",
 [string]$OutputDirectory=(Join-Path $PSScriptRoot 'results'),
 [ValidateRange(0,86400)][int]$WatchSeconds=0
)
$ErrorActionPreference='Stop'
$until=[DateTime]::UtcNow.AddSeconds($WatchSeconds)

function Get-RiftSnapshot {
 $items=@()
 if(Test-Path -LiteralPath $Folder -PathType Container){
  foreach($file in @(Get-ChildItem -LiteralPath $Folder -File -Filter 'RGP046_*.png' -ErrorAction SilentlyContinue)){
   if($file.Length -le 0){continue}
   $p=[IO.Path]::GetFileNameWithoutExtension($file.Name).Split('_')
   if($p.Length -ne 28 -or $p[0] -cne 'RGP046' -or $p[1] -notmatch '^[a-f0-9-]{32,36}$'){continue}
   $id=[guid]::Empty
   if(![guid]::TryParse($p[1],[ref]$id)){continue}
   if($p[2] -cnotmatch '^[0-9]{1,2}$' -or [int]$p[2] -gt 99 -or $p[3] -cnotin @('ready','end','valid','invalid','fail','halt','done')){continue}
   if($p[4] -cnotmatch '^[a-z][a-z0-9-]{0,48}$'){continue}
   $bad=$false
   foreach($i in 5,7,8,9,11,12,13,22,23,25,26){if($p[$i] -cnotmatch '^(x|[0-9]{1,12}([.,][0-9]{1,17})?)$'){$bad=$true}}
   foreach($i in 6,10,14,17,20,21){if($p[$i] -cnotmatch '^[0-9]{1,9}$'){$bad=$true}}
   foreach($i in 15,16){if($p[$i] -cnotin @('YES','NO','NA')){$bad=$true}}
   foreach($i in 18,19){if($p[$i] -cnotin @('NA','ok','unit','asc','attr','missing','invalid')){$bad=$true}}
   if($p[24] -cnotmatch '^(x|[0-9]{1,9})$' -or $p[27] -notin '0','1'){continue}
   if(($p[24] -eq 'x') -ne ($p[25] -eq 'x') -or ($p[24] -eq 'x') -ne ($p[26] -eq 'x')){continue}
   if(($p[21] -eq '0') -ne ($p[22] -eq 'x') -or ($p[21] -eq '0') -ne ($p[23] -eq 'x')){continue}
   if($bad){continue}
   $samples=[int]$p[6]; $bc=[int]$p[10]; $hc=[int]$p[14]; $issued=[int]$p[17]
   if($bc -gt $samples -or $hc -gt $samples -or $issued -gt 9){continue}
   $items+=[pscustomobject][ordered]@{
    Session=$id.ToString('N'); Round=[int]$p[2]; Phase=$p[3]; Reason=$p[4]; PreHP=$p[5]; Samples=$samples
    BossFirst=$p[7]; BossMin=$p[8]; BossLast=$p[9]; BossCount=$bc
    HeroFirst=$p[11]; HeroMin=$p[12]; HeroLast=$p[13]; HeroCount=$hc
    Targetable=$p[15]; Hostile=$p[16]; Issued=$issued; HeroLookup=$p[18]; BossLookup=$p[19]; DurationMs=[int]$p[20]
    PostCount=[int]$p[21];PostMin=$p[22];PostLast=$p[23];DropMs=$p[24];DropFrom=$p[25];DropTo=$p[26];Gap=$p[27]
    File=$file.Name; ModifiedUtc=$file.LastWriteTimeUtc.ToString('o')
   }
  }
 }
 $order=@{ready=0;fail=1;end=2;valid=3;invalid=4;halt=5;done=6}
 @($items | Sort-Object Session,Round,@{Expression={$order[$_.Phase]}},Reason,File)
}

function Write-RiftReport([object[]]$Rows){
 [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
 $Rows=@($Rows)
 $Rows | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'events.csv') -Encoding utf8 -NoTypeInformation
 $rounds=@()
 $sessions=@()
 $roundNo=0
 foreach($sg in @($Rows | Group-Object Session)){
  $session=$sg.Name
  $sr=@($sg.Group)
  $started=@{}
  foreach($m in @($sr | Where-Object Phase -eq 'ready')){$started[([int]$m.Round).ToString()]=$true}
  $rrows=@()
  foreach($rg in @($sr | Where-Object {$_.Round -gt 0} | Group-Object Round | Sort-Object {[int]$_.Name})){
   $round=[int]$rg.Name
   $g=@($rg.Group)
   $dup=@($g | Group-Object Phase | Where-Object Count -gt 1).Count
   $ready=@($g | Where-Object Phase -eq 'ready') | Select-Object -Last 1
   $end=@($g | Where-Object Phase -eq 'end') | Select-Object -Last 1
   $fail=@($g | Where-Object Phase -eq 'fail') | Select-Object -Last 1
   $audit=@($g | Where-Object Phase -In @('valid','invalid')) | Select-Object -Last 1
   $halt=@($g | Where-Object Phase -eq 'halt') | Select-Object -Last 1
   $base=$end; if(!$base){$base=$fail}; if(!$base){$base=$ready}; if(!$base){$base=$audit}; if(!$base){$base=$halt}
   $auditName=if($audit){$audit.Phase}else{'missing'}
   $allowed=[bool]($end -and [int]$end.Issued -gt 0 -and $auditName -eq 'invalid' -and $dup -eq 0)
   $next=$false; foreach($k in $started.Keys){if([int]$k -gt $round){$next=$true}}
   $verdict='INFO'; $notes=@()
   if($next -and !$allowed){$verdict='UNSAFE'; $notes+='下一轮未经过无效清理审计'}
   elseif($auditName -eq 'valid'){$verdict='UNSAFE'; $notes+='警告：清理后目标仍有效'}
   elseif($end -and [int]$end.Issued -gt 0 -and !$audit){$verdict='NEEDS-REVIEW'; $notes+='缺少清理复查'}
   elseif($end -and [int]$end.Issued -eq 0){$verdict='STOPPED'; $notes+='未发出清理，不能进入下一轮'}
   elseif($end -and $allowed){$verdict='CLEAN-AUDIT'; $notes+='清理复查目标无效'}
   elseif($fail){$verdict='BLOCKED'; $notes+="流程受阻 $($fail.Reason)"}
   elseif($halt){$verdict='HALTED'; $notes+="会话停止 $($halt.Reason)"}
   elseif($end){$verdict='HALTED'; $notes+='会话终止'}
   elseif($ready -and !$end){$verdict='INCOMPLETE'; $notes+='仅有预检或尚未结束'}
   if($dup -gt 0){$notes+='同轮同阶段重复记录'; if($verdict -eq 'CLEAN-AUDIT'){$verdict='NEEDS-REVIEW'}}
   if($end){
    if($end.BossCount -eq 0 -or $end.HeroCount -eq 0){$notes+='采样未校准'}
    if($end.Targetable -eq 'NA' -or $end.Hostile -eq 'NA'){$notes+='敌对或可选中未知'}
    if($end.Reason -eq 'hero-drop'){$notes+='英雄掉血，来源未证明'}
   }
   if($halt){$notes+="停止原因 $($halt.Reason)"}
   if($fail){$notes+="受阻原因 $($fail.Reason)"}
   $roundNo++
   $row=[pscustomobject][ordered]@{
    Session=$session; Round=$round; Verdict=$verdict; Ready=[bool]$ready; Ended=[bool]$end; Outcome=$(if($end){$end.Reason}elseif($fail){'pre-spawn: '+$fail.Reason}elseif($halt){'halt: '+$halt.Reason}else{'incomplete'})
    Audit=$auditName; CleanAudit=$allowed; NextRoundStarted=$next; Issued=$(if($end){[int]$end.Issued}else{0}); Pre=$(if($base){$base.PreHP}else{'x'}); Samples=$(if($base){[int]$base.Samples}else{0})
    Boss=$(if($base){"$($base.BossFirst)/$($base.BossMin)/$($base.BossLast)"}else{'x/x/x'}); Hero=$(if($base){"$($base.HeroFirst)/$($base.HeroMin)/$($base.HeroLast)"}else{'x/x/x'})
    Target=$(if($base){$base.Targetable}else{'NA'}); Hostile=$(if($base){$base.Hostile}else{'NA'}); Ms=$(if($base){[int]$base.DurationMs}else{0}); Duplicates=$dup; Finding=($notes -join '；')
   }
   $rounds+=$row; $rrows+=$row
  }
  $roundStart=@($rrows | Where-Object Ready).Count
  $roundEnd=@($rrows | Where-Object Ended).Count
  $cleanCount=@($rrows | Where-Object CleanAudit).Count
  $validCount=@($rrows | Where-Object Audit -EQ 'valid').Count
  $missingCount=@($rrows | Where-Object {$_.Ended -and $_.Issued -gt 0 -and $_.Audit -eq 'missing'}).Count
  $violations=@($rrows | Where-Object {$_.NextRoundStarted -and !$_.CleanAudit}).Count
  $done=@($sr | Where-Object Phase -eq 'done') | Select-Object -Last 1
  $halts=@($sr | Where-Object Phase -eq 'halt')
  $halt=if($halts.Count){$halts[-1]}else{$null}
  $fails=@($sr | Where-Object Phase -eq 'fail')
  $lastEnd=@($sr | Where-Object Phase -eq 'end') | Select-Object -Last 1
  $terminal='incomplete'; $reason='none'
  if($done){$terminal='done'; $reason=$done.Reason}
  elseif($halt){$terminal='halt'; $reason=$halt.Reason}
  elseif($lastEnd){$terminal='end'; $reason=$lastEnd.Reason}
  elseif($fails.Count){$terminal='fail'; $reason=$fails[-1].Reason}
  $safe=[bool]($started.Count -gt 0 -and $roundStart -eq $started.Count -and $roundEnd -eq $started.Count -and $cleanCount -eq $started.Count -and $validCount -eq 0 -and $missingCount -eq 0 -and $violations -eq 0)
  $verdict='INCOMPLETE'; $finding='等待更多记录或会话尚未结束'
  if($validCount -gt 0 -or $violations -gt 0){$verdict='UNSAFE'; $finding='发现清理后仍有效或未经审计就开下一轮'}
  elseif($missingCount -gt 0){$verdict='NEEDS-REVIEW'; $finding='已发出清理但缺少复查记录'}
  elseif($done -and $safe){$verdict='COMPLETED'; $finding='自动会话完成；所有轮次均经无效目标审计'}
  elseif($terminal -eq 'halt'){$verdict='HALTED'; $finding="自动会话停止：$reason"}
  elseif($terminal -eq 'fail'){$verdict='BLOCKED'; $finding="预检/生成受阻：$reason"}
  elseif($safe -and $terminal -eq 'end'){$verdict='AWAITING-NEXT'; $finding='本轮已清理并复查无效，等待隔离期或下一轮'}
  $sessions+=[pscustomobject][ordered]@{
   Session=$session; Verdict=$verdict; Terminal=$terminal; Reason=$reason; RoundsStarted=$roundStart; RoundsEnded=$roundEnd; RoundsCleanAudit=$cleanCount
   ValidAudit=$validCount; MissingAudit=$missingCount; GateViolations=$violations; Completed=[bool]($done -and $safe)
   LastModifiedUtc=(@($sr | Sort-Object ModifiedUtc)[-1].ModifiedUtc); Finding=$finding
  }
 }
 $rounds | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'summary.csv') -Encoding utf8 -NoTypeInformation
 $sessions | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'sessions.csv') -Encoding utf8 -NoTypeInformation
 ConvertTo-Json -InputObject @($sessions) -Depth 6 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'analysis.json') -Encoding utf8
 $lines=@('RIFT BOSS PROBE 0.4.6 - 后台只读分析','说明：仅读取 RGP046_*.png 的文件名和元数据；不读图、不连接游戏、不发送输入。','判据：CLEAN 需有 end、Issued>0、同轮 invalid、无重复记录；下一轮只能出现在此之后。','')
 if(!$sessions.Count){$lines+='尚未发现有效 RGP043 标记。'}
 foreach($s in $sessions){
  $lines+="会话 $($s.Session) | $($s.Verdict) | 终止=$($s.Terminal)/$($s.Reason) | 开始=$($s.RoundsStarted) 结束=$($s.RoundsEnded) 清理确认=$($s.RoundsCleanAudit)"
  $lines+="  $($s.Finding)"
  foreach($r in @($rounds | Where-Object Session -eq $s.Session)){
   $lines+="  R$($r.Round) $($r.Verdict) | 结束=$($r.Outcome) | 清理=$($r.Issued) 审计=$($r.Audit) | Boss=$($r.Boss) Hero=$($r.Hero) | 下一轮=$($r.NextRoundStarted) | $($r.Finding)"
  }
  $lines+=''
 }
 $lines+='清理后的首次下降时间为首次测得时刻，无法判定伤害来源。'
 foreach($e in @($Rows | Where-Object { $_.DropMs -ne 'x' -or $_.Gap -eq '1' })){
  $lines+="  $($e.Session) R$($e.Round) $($e.Phase) | +$($e.DropMs) ms | $($e.DropFrom) -> $($e.DropTo) | min=$($e.PostMin) last=$($e.PostLast) gap=$($e.Gap)"
 }
  $lines | Set-Content -LiteralPath (Join-Path $OutputDirectory 'analysis.txt') -Encoding utf8
 [pscustomobject]@{Rounds=@($rounds);Sessions=@($sessions)}
}

$prev=''
do {
 $rows=@(Get-RiftSnapshot)
 $fx=@(Get-ChildItem -LiteralPath $Folder -Filter "RGFX046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $snapshot=($rows | Select-Object File,ModifiedUtc | ConvertTo-Json -Compress)
 $snapshot=[string]$snapshot+"|"+$fx.Count
 $snapshot += "|"+@(Get-ChildItem -LiteralPath $Folder -Filter "RGA046_*.png" -File | Where-Object Length -gt 0).Count
 $di=@(Get-ChildItem -LiteralPath $Folder -Filter "RGI046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGL046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGK046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGM046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGN046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGD046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGS046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGR046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGW046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGLD046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGDR046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGX046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGC046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGE046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGKZ046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGAR046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGAI046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGDIFF046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGRT046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGSP046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $di+=@(Get-ChildItem -LiteralPath $Folder -Filter "RGNAV046_*.png" -File -ErrorAction SilentlyContinue | Where-Object Length -gt 0)
 $snapshot += "|"+$di.Count
 if($prev -ne $snapshot){
  $actions=@(foreach($f in Get-ChildItem -LiteralPath $Folder -Filter 'RGA046_*.png' -File){
    if($f.Length -gt 0 -and $f.BaseName -cmatch '^RGA046_([0-9a-fA-F-]{32,36})_(not-sent|sent|activated|activated-no-hit|activate-failed|activate-no-candidate|activate-no-asc|lower|killed)_([0-9.,]{1,22}|x)_([0-9.,]{1,22}|x)_([0-9]{1,3})$'){
      [pscustomobject]@{Run=$Matches[1];Result=$Matches[2];Before=$Matches[3];Min=$Matches[4];LowerFrames=$Matches[5]}
    }
  })
  if($actions.Count){
    [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
    $actions | Export-Csv (Join-Path $OutputDirectory 'actions.csv') -Encoding utf8 -NoTypeInformation
  }
  if($fx.Count){ & "$PSScriptRoot/Read-Effects.ps1" -Folder $Folder -OutputDirectory $OutputDirectory | Out-Null }
  if($di.Count){ & "$PSScriptRoot/Read-Input.ps1" -Folder $Folder -OutputDirectory $OutputDirectory | Out-Null }
  $prev=$snapshot
  if(!$rows.Count){'No RGP046 markers yet.'}
  else{
   $report=Write-RiftReport $rows
   $report.Sessions | Select-Object -Last 5 | Format-List Session,Verdict,Terminal,Reason,RoundsStarted,RoundsEnded,RoundsCleanAudit,ValidAudit,MissingAudit,GateViolations,Finding
  }
 }
 if([DateTime]::UtcNow -ge $until){break}
 Start-Sleep -Seconds 3
}while($true)







