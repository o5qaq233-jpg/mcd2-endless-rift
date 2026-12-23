param([string]$Before='pre016',[string]$After='post016')
$ErrorActionPreference='Stop'
function Compare-RiftNode($a,$b,[string]$path){
 if($a -is [System.Collections.IDictionary] -and $b -is [System.Collections.IDictionary]){
  foreach($k in @($a.Keys)+@($b.Keys) | Sort-Object -Unique){
   $key=if($k -match '^[A-Za-z][A-Za-z0-9_]{0,34}$'){$k}else{'[id]'}
   if(!$a.Contains($k) -or !$b.Contains($k)){"$path.$key membership"}else{Compare-RiftNode $a[$k] $b[$k] "$path.$key"}
  }
 }elseif($a -is [array] -and $b -is [array]){
  if($a.Count -ne $b.Count){"$path count $($a.Count) -> $($b.Count)"}
  for($i=0;$i -lt [math]::Min($a.Count,$b.Count);$i++){Compare-RiftNode $a[$i] $b[$i] "$path[$i]"}
 }elseif(![object]::Equals($a,$b)){"$path changed"}
}
$root="$PSScriptRoot/../stageG017/private"
foreach($s in $Before,$After){if($s -notmatch '^[A-Za-z0-9-]+$'){throw 'invalid snapshot name'}}
$prev=@(Get-ChildItem "$root/$Before/*/SaveGames/Character*/Data")
$now=@(Get-ChildItem "$root/$After/*/SaveGames/Character*/Data")
if(!$prev.Count -or $prev.Count -ne $now.Count){throw 'character count mismatch'}
foreach($f in $prev){
 $p=@($now | Where-Object {$_.Directory.Name -eq $f.Directory.Name})
 if($p.Count -ne 1){throw 'missing character'}
 $a=Get-Content -LiteralPath $f.FullName -Raw|ConvertFrom-Json -AsHashtable -Depth 100 -DateKind String
 $b=Get-Content -LiteralPath $p[0].FullName -Raw|ConvertFrom-Json -AsHashtable -Depth 100 -DateKind String
 $m=$a.CharacterSaveV1.MetaData
 "Level=$($m.Level) online=$($m.IsOnline)"
 if((Get-FileHash $f).Hash -eq (Get-FileHash $p[0]).Hash){'identical';continue}
 Compare-RiftNode $a $b 'save'
}
