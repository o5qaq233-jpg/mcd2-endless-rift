[CmdletBinding()]
param(
 [string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",
 [string]$OutputDirectory=(Join-Path $PSScriptRoot 'results'),
 [ValidateRange(0,14400)][int]$WatchSeconds=0
)
$ErrorActionPreference='Stop'
$until=[DateTime]::UtcNow.AddSeconds($WatchSeconds)
function Read-RiftMarker([string]$name){
 $p=[IO.Path]::GetFileNameWithoutExtension($name).Split('_')
 if($p.Length -ne 20 -or $p[0] -cne 'RGP014' -or $p[1] -notmatch '^[a-f0-9-]{32,36}$'){return}
 $id=[guid]::Empty
 if(![guid]::TryParse($p[1],[ref]$id)){return}
 if($p[2] -cnotin ('ready','end','fail','valid','invalid') -or $p[3] -cnotmatch '^[a-z][a-z0-9-]{0,48}$'){return}
 foreach($i in 4,6,7,8,10,11,12){if($p[$i] -cnotmatch '^(x|[0-9]{1,12}([.,][0-9]{1,12})?)$'){return}}
 foreach($i in 5,9,13,19){if($p[$i] -notmatch '^[0-9]{1,9}$'){return}}
 foreach($i in 14,15){if($p[$i] -cnotin ('YES','NO','NA')){return}}
 foreach($i in 17,18){if($p[$i] -cnotin ('NA','ok','unit','asc','attr','missing','invalid')){return}}
 if($p[16] -notin ('0','1') -or [int]$p[9] -gt [int]$p[5] -or [int]$p[13] -gt [int]$p[5]){return}
 [pscustomobject][ordered]@{Run=$id.ToString('N');Phase=$p[2];Reason=$p[3];PreHP=$p[4];Samples=[int]$p[5]
 BossFirst=$p[6];BossMin=$p[7];BossLast=$p[8];BossCount=[int]$p[9]
 HeroFirst=$p[10];HeroMin=$p[11];HeroLast=$p[12];HeroCount=[int]$p[13]
 Targetable=$p[14];Hostile=$p[15];Issued=$p[16];HeroLookup=$p[17];BossLookup=$p[18];DurationMs=[int]$p[19]}
}
$prev=''
do {
 $rows=@(Get-ChildItem -LiteralPath $Folder -File -Filter 'RGP014_*.png' | Sort-Object LastWriteTimeUtc | ForEach-Object {if($_.Length -gt 0){Read-RiftMarker $_.Name}})
 $snapshot=ConvertTo-Json -InputObject $rows -Compress
 if($prev -ne $snapshot){
  $prev=$snapshot
  if(!$rows.Count){'No RGP014 markers yet.'}
  else{
   [IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
   $rows | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'events.csv') -Encoding utf8 -NoTypeInformation
   $summary=foreach($group in ($rows | Group-Object Run)){
    $e=$group.Group | Where-Object Phase -In 'end','fail' | Select-Object -Last 1
    $audit=$group.Group | Where-Object Phase -In 'valid','invalid' | Select-Object -Last 1
    if(!$e){$e=$group.Group[-1]}
    $notes=@()
    if($e.Phase -eq 'ready'){$notes+='仅有预检，缺少结束记录'}
    elseif($e.Phase -eq 'fail'){$notes+="流程受阻 $($e.Reason)，英雄查询 $($e.HeroLookup)"}
    elseif($e.Reason -eq 'self-check'){$notes+='仅自检，未请求生成'}
    else{
     if(!$e.BossCount -or !$e.HeroCount -or $e.BossFirst -match '^0([.,]0+)?$'){$notes+='血量未校准'}
     if($e.Targetable -eq 'NA' -or $e.Hostile -eq 'NA'){$notes+='敌对或可选中未知'}
     if($e.Reason -eq 'hero-drop'){$notes+='测到英雄掉血，来源未证明'}
     if($e.Issued -eq '1' -and !$audit){$notes+='缺少清理复查'}
     if($audit.Phase -eq 'valid'){$notes+='警告：清理后目标仍有效'}
     if($audit.Phase -eq 'invalid'){$notes+='复查目标无效'}
     $notes+='召唤物、击杀和隔离均未验证'
    }
    [pscustomobject]@{Run=$group.Name;End=$e.Reason;Pre=$e.PreHP;Boss="$($e.BossFirst)/$($e.BossMin)/$($e.BossLast)";Hero="$($e.HeroFirst)/$($e.HeroMin)/$($e.HeroLast)";Target=$e.Targetable;Hostile=$e.Hostile;Ms=$e.DurationMs;Finding=($notes -join '，')}
   }
   $summary | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'summary.csv') -Encoding utf8 -NoTypeInformation
   $summary | Select-Object -Last 3 | Format-List
  }
 }
 if([DateTime]::UtcNow -ge $until){break}
 Start-Sleep -Seconds 3
}while($true)
