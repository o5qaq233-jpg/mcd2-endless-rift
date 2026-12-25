param([string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",[string]$OutputDirectory="$PSScriptRoot/results")
$ErrorActionPreference='Stop'
$rows=@(foreach($file in Get-ChildItem -LiteralPath $Folder -Filter 'RGFX042_*.png' -File){
 if($file.Length -le 0 -or $file.BaseName -cnotmatch '^RGFX042_([0-9A-Fa-f-]{32,36})_([123])_(pre|end|drop)_([0-9]{1,6})_([0-5])((?:_[A-Za-z0-9!~+-]{1,47}){0,2})$'){continue}
 $guid=[guid]::Empty
 if(![guid]::TryParse($Matches[1],[ref]$guid)){continue}
 $total=[int]$Matches[4];$part=[int]$Matches[5]
 $names=@($Matches[6].Split('_') | Where-Object {$_} | ForEach-Object {$_.Replace('~','_')})
 if($names.Count -ne [math]::Min(2,$total-2*$part) -or ($total -gt 0 -and !$names.Count)){continue}
 [pscustomobject]@{Run=$guid.ToString('N');Round=$Matches[2];Phase=$Matches[3];Total=$total;Part=$part;Names=$names}
})
if(!$rows.Count){return}
$report=foreach($batch in $rows | Group-Object Run,Round){
 $base=@();$known=$false;$added=@();$endOk=$false
 foreach($phase in 'pre','end','drop'){
  $items=@($batch.Group | Where-Object Phase -eq $phase | Sort-Object Part)
  if(!$items.Count){continue}
  $head=$items[0];$total=$head.Total
  $names=@($items | ForEach-Object {$_.Names})
  $ok=($total -le 12 -and $names.Count -eq $total -and @($items.Total | Sort-Object -Unique).Count -eq 1 -and @($items.Part | Sort-Object -Unique).Count -eq $items.Count -and -not ($names -match '[!+]|^unknown$'))
  $new=@();$persist=@()
  if($phase -eq 'pre'){$base=$names;$known=$ok}
  elseif($known -and $ok){
   $new=@($names | Where-Object {$_ -notin $base} | Sort-Object -Unique)
   if($phase -eq 'end'){$added=$new;$endOk=$true}
   if($phase -eq 'drop' -and $endOk){$persist=@($new | Where-Object {$_ -in $added})}
  }
  [pscustomobject]@{Session=$head.Run;Round=$head.Round;Phase=$phase;Total=$total;Complete=$ok;BaselineComparable=($ok -and $known);Classes=('classes '+($names -join '|'));NewClasses=('new '+($new -join '|'));PersistentAtDrop=('overlap '+($persist -join '|'));ComparableAtDrop=($phase -eq 'drop' -and $endOk -and $ok)}
 }
}
[IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
$report | Export-Csv (Join-Path $OutputDirectory 'effects.csv') -NoTypeInformation -Encoding utf8
$report


