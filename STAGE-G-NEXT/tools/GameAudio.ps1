[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('Status','Mute','Unmute')][string]$Action,
 [int[]]$ProcessId=@()
)
$ErrorActionPreference='Stop'
$source=@'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumeratorCom {}

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator {
 [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
 [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
 [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
 [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
 [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice {
 [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.Interface)] out object iface);
 [PreserveSig] int OpenPropertyStore(uint access, out IntPtr props);
 [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
 [PreserveSig] int GetState(out uint state);
}
[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionManager2 {
 [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, uint flags, out IntPtr control);
 [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, uint flags, out IntPtr volume);
 [PreserveSig] int GetSessionEnumerator([MarshalAs(UnmanagedType.Interface)] out IAudioSessionEnumerator enumerator);
 [PreserveSig] int RegisterSessionNotification(IntPtr notification);
 [PreserveSig] int UnregisterSessionNotification(IntPtr notification);
}
[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEnumerator {
 [PreserveSig] int GetCount(out int count);
 [PreserveSig] int GetSession(int index, out IntPtr session);
}
public static class GameAudioNative {
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int GetProcessIdFn(IntPtr self, out int pid);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int GetMuteFn(IntPtr self, [MarshalAs(UnmanagedType.Bool)] out bool mute);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int SetMuteFn(IntPtr self, [MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr eventContext);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int GetVolumeFn(IntPtr self, out float level);

 static T Fn<T>(IntPtr obj, int index) where T : class {
  IntPtr vtable = Marshal.ReadIntPtr(obj);
  IntPtr address = Marshal.ReadIntPtr(vtable, index * IntPtr.Size);
  return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
 }

 public static string Run(string action, int[] wanted) {
  var wantedSet = new HashSet<int>(wanted ?? new int[0]);
  var lines = new List<string>();
  var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
  IMMDevice device;
  Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(0, 0, out device));
  Guid iid = typeof(IAudioSessionManager2).GUID;
  object managerObject;
  Marshal.ThrowExceptionForHR(device.Activate(ref iid, 23, IntPtr.Zero, out managerObject));
  var manager = (IAudioSessionManager2)managerObject;
  IAudioSessionEnumerator sessions;
  Marshal.ThrowExceptionForHR(manager.GetSessionEnumerator(out sessions));
  int count;
  Marshal.ThrowExceptionForHR(sessions.GetCount(out count));
  for (int i = 0; i < count; i++) {
   IntPtr rawSession;
   if (sessions.GetSession(i, out rawSession) != 0 || rawSession == IntPtr.Zero) continue;
   Guid control2 = new Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D");
   IntPtr control2Pointer;
   int qi = Marshal.QueryInterface(rawSession, ref control2, out control2Pointer);
   Marshal.Release(rawSession);
   if (qi != 0 || control2Pointer == IntPtr.Zero) { lines.Add("SESSION_WITHOUT_CONTROL2 hr=0x" + qi.ToString("X8")); continue; }
   int pid = 0;
   int pidHr = Fn<GetProcessIdFn>(control2Pointer, 14)(control2Pointer, out pid);
   Guid volumeIid = new Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8");
   IntPtr volumePointer;
   int vq = Marshal.QueryInterface(control2Pointer, ref volumeIid, out volumePointer);
   Marshal.Release(control2Pointer);
   if (pidHr != 0 || vq != 0 || volumePointer == IntPtr.Zero) {
    if (volumePointer != IntPtr.Zero) Marshal.Release(volumePointer);
    continue;
   }
   if (wantedSet.Count > 0 && !wantedSet.Contains(pid)) { Marshal.Release(volumePointer); continue; }
   bool oldMute, newMute;
   float oldVolume;
   int hr = Fn<GetMuteFn>(volumePointer, 6)(volumePointer, out oldMute);
   if (hr != 0) { Marshal.Release(volumePointer); continue; }
   hr = Fn<GetVolumeFn>(volumePointer, 4)(volumePointer, out oldVolume);
   if (hr != 0) { Marshal.Release(volumePointer); continue; }
   newMute = oldMute;
   if (action == "Mute" || action == "Unmute") {
    IntPtr eventContext = Marshal.AllocHGlobal(16);
    for (int b = 0; b < 16; b++) Marshal.WriteByte(eventContext, b, 0);
    hr = Fn<SetMuteFn>(volumePointer, 5)(volumePointer, action == "Mute", eventContext);
    Marshal.FreeHGlobal(eventContext);
    if (hr != 0) { lines.Add("PID=" + pid + " SET_MUTE_HR=0x" + hr.ToString("X8")); Marshal.Release(volumePointer); continue; }
    newMute = action == "Mute";
   }
   lines.Add("PID=" + pid + " MUTE_BEFORE=" + oldMute + " MUTE_AFTER=" + newMute + " VOLUME=" + oldVolume.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
   Marshal.Release(volumePointer);
  }
  if (lines.Count == 0) lines.Add("NO_MATCHING_AUDIO_SESSION");
  return string.Join(Environment.NewLine, lines.ToArray());
 }
}
'@
Add-Type -TypeDefinition $source
if(!$ProcessId.Count){
 $ProcessId=@(Get-Process -Name 'Dungeons-WinGDK-Shipping','Dungeons' -ErrorAction SilentlyContinue | ForEach-Object {$_.Id})
}
if(!$ProcessId.Count){'Game not running; no audio session changed.';return}
[GameAudioNative]::Run($Action,[int[]]$ProcessId)
