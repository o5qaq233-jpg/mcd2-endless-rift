[CmdletBinding()]
param(
 [ValidateSet('Run','Install','Status','Uninstall')][string]$Action='Status',
 [string]$RuntimeDir=(Join-Path $env:LOCALAPPDATA 'MCD2MuteGuard'),
 [string]$GameRoot='C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0',
 [string]$RunValueName='MCD2MuteGuard'
)
$ErrorActionPreference='Stop'
$script:RuntimeDir=$RuntimeDir
$script:StatusPath=Join-Path $RuntimeDir 'status.json'
$script:StopPath=Join-Path $RuntimeDir 'stop.flag'
$script:LogPath=Join-Path $RuntimeDir 'guard.log'
$script:ConfigPath=Join-Path $RuntimeDir 'config.json'
$script:RunKey='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$script:RunValueName=$RunValueName
$script:GuardScript=Join-Path $RuntimeDir 'GameAudioGuard.ps1'

$source=@'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MCD2MMDeviceEnumerator {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface MCD2IMMDeviceEnumerator {
 [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, [MarshalAs(UnmanagedType.Interface)] out MCD2IMMDeviceCollection devices);
 [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, [MarshalAs(UnmanagedType.Interface)] out MCD2IMMDevice device);
 [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.Interface)] out MCD2IMMDevice device);
 [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
 [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface MCD2IMMDeviceCollection {
 [PreserveSig] int GetCount(out uint count);
 [PreserveSig] int Item(uint index, [MarshalAs(UnmanagedType.Interface)] out MCD2IMMDevice device);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface MCD2IMMDevice {
 [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.Interface)] out object iface);
 [PreserveSig] int OpenPropertyStore(uint access, out IntPtr props);
 [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
 [PreserveSig] int GetState(out uint state);
}
[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface MCD2IAudioSessionManager2 {
 [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, uint flags, out IntPtr control);
 [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, uint flags, out IntPtr volume);
 [PreserveSig] int GetSessionEnumerator([MarshalAs(UnmanagedType.Interface)] out MCD2IAudioSessionEnumerator enumerator);
 [PreserveSig] int RegisterSessionNotification(IntPtr notification);
 [PreserveSig] int UnregisterSessionNotification(IntPtr notification);
}
[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface MCD2IAudioSessionEnumerator {
 [PreserveSig] int GetCount(out int count);
 [PreserveSig] int GetSession(int index, out IntPtr session);
}

public class MCD2GuardScan {
 public int SessionsSeen = 0;
 public int MatchedSessions = 0;
 public int MutedSessions = 0;
 public int Changed = 0;
 public int Failed = 0;
 public string PidsCsv = "";
}

public static class MCD2MuteGuardNative {
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int GetProcessIdFn(IntPtr self, out int pid);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int GetMuteFn(IntPtr self, [MarshalAs(UnmanagedType.Bool)] out bool mute);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int SetMuteFn(IntPtr self, [MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr eventContext);

 static T Fn<T>(IntPtr obj, int index) where T : class {
  IntPtr vtable = Marshal.ReadIntPtr(obj);
  IntPtr address = Marshal.ReadIntPtr(vtable, index * IntPtr.Size);
  return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
 }

 public static MCD2GuardScan SetTargetMute(int[] wanted, bool mute) {
  var result = new MCD2GuardScan();
  var wantedSet = new HashSet<int>(wanted ?? new int[0]);
  if (wantedSet.Count == 0) return result;
  var seenPids = new HashSet<int>();
  var enumerator = (MCD2IMMDeviceEnumerator)new MCD2MMDeviceEnumerator();
  MCD2IMMDeviceCollection devices;
  int hr = enumerator.EnumAudioEndpoints(0, 1, out devices);
  if (hr != 0 || devices == null) throw new COMException("EnumAudioEndpoints failed", hr);
  uint deviceCount;
  hr = devices.GetCount(out deviceCount);
  if (hr != 0) throw new COMException("GetCount(devices) failed", hr);
  Guid managerIid = typeof(MCD2IAudioSessionManager2).GUID;
  Guid control2Iid = new Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D");
  Guid volumeIid = new Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8");
  for (uint d = 0; d < deviceCount; d++) {
   MCD2IMMDevice device;
   hr = devices.Item(d, out device);
   if (hr != 0 || device == null) continue;
   object managerObject;
   hr = device.Activate(ref managerIid, 23, IntPtr.Zero, out managerObject);
   if (hr != 0 || managerObject == null) continue;
   var manager = (MCD2IAudioSessionManager2)managerObject;
   MCD2IAudioSessionEnumerator sessions;
   hr = manager.GetSessionEnumerator(out sessions);
   if (hr != 0 || sessions == null) continue;
   int count;
   hr = sessions.GetCount(out count);
   if (hr != 0) continue;
   for (int i = 0; i < count; i++) {
    IntPtr rawSession;
    if (sessions.GetSession(i, out rawSession) != 0 || rawSession == IntPtr.Zero) continue;
    result.SessionsSeen++;
    IntPtr control2;
    int qi = Marshal.QueryInterface(rawSession, ref control2Iid, out control2);
    Marshal.Release(rawSession);
    if (qi != 0 || control2 == IntPtr.Zero) { result.Failed++; continue; }
    int pid = 0;
    int pidHr = Fn<GetProcessIdFn>(control2, 14)(control2, out pid);
    if (pidHr != 0 || pid == 0 || !wantedSet.Contains(pid)) { Marshal.Release(control2); continue; }
    result.MatchedSessions++;
    seenPids.Add(pid);
    IntPtr volume;
    int vq = Marshal.QueryInterface(control2, ref volumeIid, out volume);
    Marshal.Release(control2);
    if (vq != 0 || volume == IntPtr.Zero) { result.Failed++; continue; }
    bool oldMute = false;
    int mh = Fn<GetMuteFn>(volume, 6)(volume, out oldMute);
    if (mh != 0) { result.Failed++; Marshal.Release(volume); continue; }
    bool current = oldMute;
    if (oldMute != mute) {
     IntPtr eventContext = Marshal.AllocHGlobal(16);
     for (int b = 0; b < 16; b++) Marshal.WriteByte(eventContext, b, 0);
     int sh = Fn<SetMuteFn>(volume, 5)(volume, mute, eventContext);
     Marshal.FreeHGlobal(eventContext);
     if (sh != 0) { result.Failed++; Marshal.Release(volume); continue; }
     mh = Fn<GetMuteFn>(volume, 6)(volume, out current);
     if (mh != 0) { result.Failed++; Marshal.Release(volume); continue; }
     if (current == mute) result.Changed++;
    }
    if (current) result.MutedSessions++;
    if (current != mute) result.Failed++;
    Marshal.Release(volume);
   }
  }
  var pidList = new List<int>(seenPids);
  pidList.Sort();
  result.PidsCsv = string.Join(",", pidList.ConvertAll<string>(delegate(int p) { return p.ToString(); }).ToArray());
  return result;
 }
}
'@
Add-Type -TypeDefinition $source

function Write-GuardLog([string]$Message){
 try{Add-Content -LiteralPath $script:LogPath -Value ((Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff')+' '+$Message) -Encoding UTF8}catch{}
}
function Read-JsonOrNull([string]$Path){
 if(!(Test-Path -LiteralPath $Path -PathType Leaf)){return $null}
 try{return (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json)}catch{return $null}
}
function Get-TargetProcesses {
 $list=New-Object System.Collections.ArrayList
 foreach($proc in @(Get-Process -ErrorAction SilentlyContinue)){
  # Fast name scan catches every existing/new Dungeons.exe, WinGDK shipping, and launcher helper process.
  # Audio sessions are still matched strictly by each process's real PID inside Core Audio.
  if($proc.ProcessName -like 'Dungeons*' -or $proc.ProcessName -like 'gamelaunchhelper*'){[void]$list.Add($proc)}
 }
 return @($list)
}
function Get-RunningGuards {
 $result=@()
 try{
  $marker='MCD2MuteGuard\\GameAudioGuard\.ps1'
  $rows=Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" -ErrorAction SilentlyContinue
  foreach($row in @($rows)){
   if($row.CommandLine -and $row.CommandLine -match $marker -and $row.CommandLine -match '-Action\s+Run'){
    $result+=[pscustomobject]@{ProcessId=[int]$row.ProcessId;CommandLine=$row.CommandLine}
   }
  }
 }catch{}
 return @($result)
}
function Write-GuardState([string]$Phase,[object[]]$Targets,[object]$Scan,[bool]$ChangedNow){
 $pids=@(); $names=@()
 foreach($t in @($Targets)){$pids+=[int]$t.Id;$names+=$t.ProcessName}
 $state=[ordered]@{
  phase=$Phase; pid=$PID; startedUtc=$script:StartedUtc; updatedUtc=(Get-Date).ToUniversalTime().ToString('o')
  targetPids=@($pids); targetProcesses=@($names); mutedSessions=[int]$Scan.MutedSessions; matchedSessions=[int]$Scan.MatchedSessions
  sessionsSeen=[int]$Scan.SessionsSeen; changedSessions=[int]$Scan.Changed; failed=[int]$Scan.Failed; lastChangeUtc=$script:LastChangeUtc
  gameRoot=$script:GameRoot; intervalMs=$script:ActivePollMs
 }
 try{
  $tmp=Join-Path $script:RuntimeDir 'status.tmp'
  [IO.File]::WriteAllText($tmp,($state|ConvertTo-Json -Depth 5),(New-Object Text.UTF8Encoding($false)))
  Move-Item -LiteralPath $tmp -Destination $script:StatusPath -Force
 }catch{}
}

if($Action -eq 'Run'){
 $created=$false
 $mutex=New-Object System.Threading.Mutex($false,'Local\MCD2MuteGuard',[ref]$created)
 $locked=$false
 try{$locked=$mutex.WaitOne(0)}catch [System.Threading.AbandonedMutexException]{$locked=$true}
 if(!$locked){exit 0}
 $script:StartedUtc=(Get-Date).ToUniversalTime().ToString('o')
 $script:LastChangeUtc=''
 $script:ActivePollMs=250
 $script:IdlePollMs=500
 if(Test-Path -LiteralPath $script:ConfigPath){
  $cfg=Read-JsonOrNull $script:ConfigPath
  if($cfg -and $cfg.GameRoot){$script:GameRoot=[string]$cfg.GameRoot}
 }
 try{
  if(Test-Path -LiteralPath $script:LogPath){$len=(Get-Item -LiteralPath $script:LogPath).Length;if($len -gt 2097152){Move-Item -LiteralPath $script:LogPath -Destination ($script:LogPath+'.old') -Force}}
 }catch{}
 Write-GuardLog ("START pid=$PID gameRoot=$($script:GameRoot)")
 $lastTargetSignature='__none__'
 $lastStateWrite=[DateTime]::MinValue
 $scan=New-Object MCD2GuardScan
 try{
  while(-not (Test-Path -LiteralPath $script:StopPath)){
   $targets=@(Get-TargetProcesses)
   $signature=($targets | ForEach-Object {"$($_.Id):$($_.ProcessName)"}) -join ','
   $targetsChanged=($signature -ne $lastTargetSignature)
   if($targets.Count -gt 0){
    $pids=[int[]]@($targets | ForEach-Object {[int]$_.Id})
    try{$scan=[MCD2MuteGuardNative]::SetTargetMute($pids,$true)}catch{Write-GuardLog ("ERROR "+$_.Exception.Message);$scan=New-Object MCD2GuardScan}
    if($targetsChanged){
     $lastTargetSignature=$signature;$script:LastChangeUtc=(Get-Date).ToUniversalTime().ToString('o')
     Write-GuardLog ("TARGETS "+$signature+" mutedSessions=$($scan.MutedSessions) changed=$($scan.Changed) failed=$($scan.Failed)")
    }elseif($scan.Changed -gt 0){
     $script:LastChangeUtc=(Get-Date).ToUniversalTime().ToString('o')
     Write-GuardLog ("REMUTED changed=$($scan.Changed) mutedSessions=$($scan.MutedSessions) pids=$($scan.PidsCsv)")
    }
    $now=[DateTime]::UtcNow
    if(($now-$lastStateWrite).TotalMilliseconds -ge 750){Write-GuardState 'active' $targets $scan $false;$lastStateWrite=$now}
    Start-Sleep -Milliseconds $script:ActivePollMs
   }else{
    if($lastTargetSignature -ne '__none__'){
     $lastTargetSignature='__none__';$script:LastChangeUtc=(Get-Date).ToUniversalTime().ToString('o')
     Write-GuardLog 'IDLE no Dungeons process; waiting for new process or audio session'
    }
    $scan=New-Object MCD2GuardScan
    $now=[DateTime]::UtcNow
    if(($now-$lastStateWrite).TotalMilliseconds -ge 3000){Write-GuardState 'idle' $targets $scan $false;$lastStateWrite=$now}
    Start-Sleep -Milliseconds $script:IdlePollMs
   }
  }
 }catch{
  Write-GuardLog ("FATAL "+$_.Exception.Message)
  try{$errState=[ordered]@{phase='error';pid=$PID;startedUtc=$script:StartedUtc;updatedUtc=(Get-Date).ToUniversalTime().ToString('o');error=$_.Exception.Message};[IO.File]::WriteAllText($script:StatusPath,($errState|ConvertTo-Json),(New-Object Text.UTF8Encoding($false)))}catch{}
 }finally{
  Write-GuardLog ("STOP pid=$PID")
  try{if(Test-Path -LiteralPath $script:StopPath){Remove-Item -LiteralPath $script:StopPath -Force}}catch{}
  try{$mutex.ReleaseMutex()}catch{}
  try{$mutex.Dispose()}catch{}
 }
 exit 0
}

if($Action -eq 'Install'){
 if(!(Test-Path -LiteralPath (Join-Path $GameRoot 'Dungeons\Binaries\WinGDK\Dungeons-WinGDK-Shipping.exe') -PathType Leaf)){throw "GameRoot invalid: $GameRoot"}
 [IO.Directory]::CreateDirectory($RuntimeDir) | Out-Null
 $self=(Resolve-Path -LiteralPath $PSCommandPath).Path
 if($self -ne (Join-Path (Resolve-Path -LiteralPath $RuntimeDir).Path 'GameAudioGuard.ps1')){
  Copy-Item -LiteralPath $self -Destination $script:GuardScript -Force
 }
 $cfg=[ordered]@{GameRoot=$GameRoot;installedUtc=(Get-Date).ToUniversalTime().ToString('o');source=$self}
 [IO.File]::WriteAllText($script:ConfigPath,($cfg|ConvertTo-Json),(New-Object Text.UTF8Encoding($false)))
 $ps=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
 $runLine='"'+$ps+'" -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "'+$script:GuardScript+'" -Action Run'
 if(!(Test-Path -LiteralPath $script:RunKey)){New-Item -Path $script:RunKey -Force | Out-Null}
 Set-ItemProperty -LiteralPath $script:RunKey -Name $RunValueName -Value $runLine
 $guards=@(Get-RunningGuards)
 if($guards.Count -gt 0){
  "MCD2MuteGuard already running (PID=$($guards[0].ProcessId)); autostart refreshed."
  exit 0
 }
 if(Test-Path -LiteralPath $script:StopPath){Remove-Item -LiteralPath $script:StopPath -Force}
 if(Test-Path -LiteralPath $script:StatusPath){Remove-Item -LiteralPath $script:StatusPath -Force}
 $argLine='-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "'+$script:GuardScript+'" -Action Run'
 $proc=Start-Process -FilePath $ps -ArgumentList $argLine -WindowStyle Hidden -PassThru
 $ready=$false
 for($i=0;$i -lt 100;$i++){
  Start-Sleep -Milliseconds 200
  $state=Read-JsonOrNull $script:StatusPath
  if($state -and [int]$state.pid -eq [int]$proc.Id -and ($state.phase -eq 'active' -or $state.phase -eq 'idle')){$ready=$true;break}
 }
 if(!$ready){throw "Guard did not report ready; check $script:LogPath"}
 "MCD2MuteGuard installed and started. PID=$($proc.Id) phase=$($state.phase) autostart=HKCU Run\$RunValueName"
 exit 0
}

if($Action -eq 'Status'){
 $state=Read-JsonOrNull $script:StatusPath
 $guards=@(Get-RunningGuards)
 $prop=Get-ItemProperty -LiteralPath $script:RunKey -ErrorAction SilentlyContinue
 $auto=$false
 if($prop -and $prop.PSObject.Properties.Name -contains $RunValueName){$auto=[bool]$prop.$RunValueName}
 "MCD2MuteGuard autostart=$auto running=$($guards.Count -gt 0)"
 if($auto){"  autostartCommand=$($prop.$RunValueName)"}
 if($state){
  "  phase=$($state.phase) pid=$($state.pid) updatedUtc=$($state.updatedUtc)"
  "  targets=$(@($state.targetProcesses) -join ',') targetPids=$(@($state.targetPids) -join ',') mutedSessions=$($state.mutedSessions) matchedSessions=$($state.matchedSessions) sessionsSeen=$($state.sessionsSeen) lastChangeUtc=$($state.lastChangeUtc)"
 }else{"  no status file yet at $script:StatusPath"}
 if(@($guards).Count -eq 0 -and $auto){'  WARNING: autostart exists but no guard process was found.'}
 exit 0
}

if($Action -eq 'Uninstall'){
 if(Test-Path -LiteralPath $RuntimeDir){
  [IO.File]::WriteAllText($script:StopPath,'stop',(New-Object Text.UTF8Encoding($false)))
 }
 $guards=@(Get-RunningGuards)
 for($i=0;$i -lt 20;$i++){Start-Sleep -Milliseconds 150;$guards=@(Get-RunningGuards);if($guards.Count -eq 0){break}}
 foreach($g in $guards){try{Stop-Process -Id $g.ProcessId -Force -ErrorAction Stop}catch{}}
 Start-Sleep -Milliseconds 250
 try{Remove-ItemProperty -LiteralPath $script:RunKey -Name $RunValueName -ErrorAction Stop}catch{}
 $targets=@(Get-TargetProcesses)
 if($targets.Count -gt 0){
  $pids=[int[]]@($targets | ForEach-Object {[int]$_.Id})
  $scan=[MCD2MuteGuardNative]::SetTargetMute($pids,$false)
  "Muted sessions released=$($scan.Changed); stillMuted=$($scan.MutedSessions)"
 }
 foreach($f in $script:StopPath,$script:StatusPath){if(Test-Path -LiteralPath $f){Remove-Item -LiteralPath $f -Force}}
 'MCD2MuteGuard stopped and autostart removed. Source script kept in tools\GameAudioGuard.ps1.'
 exit 0
}
