param([string]$Folder="$env:LOCALAPPDATA/Dungeons2/Saved/Logs",[string]$OutDir="$PSScriptRoot/results")
$ErrorActionPreference='Stop'
$files=@(Get-ChildItem -LiteralPath $Folder -Filter 'RGD010_*.png' -File | Where-Object {$_.Length -gt 0 -and $_.BaseName -cmatch '^RGD010_[0-9A-Fa-f-]{32,36}_'})
$doors=@()
$scenes=@()
foreach($group in ($files | Group-Object {$_.BaseName.Split('_')[1]})){
 $expected=-1;$done=-1;$active=-1;$level='unknown';$origin='';$list=@()
 foreach($file in $group.Group){
  $parts=$file.BaseName.Split('_')
  if($file.BaseName -cmatch '_scene_[A-Za-z0-9.!~+-]{1,59}_[0-9]{1,8}_-?[0-9]{1,8}(_-?[0-9]{1,10}){3}$' -and $parts.Count -eq 9){
   $level=$parts[3].Replace('~','_');$expected=[int]$parts[4];$active=[int]$parts[5];$origin=$parts[6..8] -join ','
  }elseif($file.BaseName -cmatch '_done_[0-9]{1,2}$' -and $parts.Count -eq 4){$done=[int]$parts[3]}
  elseif($file.BaseName -cmatch '_door_[0-9]{1,2}_[01]{3}_[A-Za-z0-9.!~+-]{1,39}_[A-Za-z0-9.!~+-]{1,33}(_-?[0-9]{1,10}){3}$' -and $parts.Count -eq 10){
   $to=$parts[5].Replace('~','_');$bits=$parts[4]
   $list+=[pscustomobject]@{Run=$group.Name;Index=[int]$parts[3];Active=$bits[0] -eq '1';Locked=$bits[1] -eq '1';WeeklyLocked=$bits[2] -eq '1';Level=$to;Cluster=$parts[6].Replace('~','_');Position=$parts[7..9] -join ',';Candidate=($bits -eq '100' -and $to -notmatch '^(None|NA)$|[!+]')}
  }
 }
 $doors+=$list
 $scenes+=[pscustomobject]@{Run=$group.Name;Level=$level;Origin=$origin;ActiveQuests=$active;Loaded=$expected;Observed=$list.Count;Complete=($done -eq $expected -and $expected -eq $list.Count -and @($list.Index | Sort-Object -Unique).Count -eq $expected);Candidates=@($list | Where-Object Candidate).Count}
}
if(!$scenes.Count){'No RGD010 markers';return}
[IO.Directory]::CreateDirectory($OutDir) | Out-Null
$doors | Export-Csv "$OutDir/doors.csv" -Encoding utf8 -NoTypeInformation
$scenes | Export-Csv "$OutDir/scenes.csv" -Encoding utf8 -NoTypeInformation
$scenes
