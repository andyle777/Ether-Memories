// Trusted fixture provisioner only. Never compiled into a fixed worker.
using System;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
public sealed class CP06FixtureDesktopProvisioner {
 const string Prefix="EM8CP06-e2609d77f8c14949b591fe4018951e86-";
 const string Operator="S-1-5-21-3074537918-2014470270-1281219890-1001";
 public readonly StringBuilder Evidence=new StringBuilder();
 sealed class Pair {internal string Name;internal IntPtr Station,Desktop;internal bool StationAttempted,DesktopAttempted;}
 readonly Pair[] pairs={new Pair{Name=Prefix+"Broker"},new Pair{Name=Prefix+"Legacy"}};
 bool restored=true;
 [StructLayout(LayoutKind.Sequential)]struct Attributes {internal int Length;internal IntPtr Descriptor;internal int Inherit;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateWindowStationW(string name,uint flags,uint access,ref Attributes attributes);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktopW(string name,IntPtr device,IntPtr mode,uint flags,uint access,ref Attributes attributes);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SetProcessWindowStation(IntPtr handle);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SetThreadDesktop(IntPtr handle);
 [DllImport("user32.dll")]static extern IntPtr GetProcessWindowStation();
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("kernel32.dll")]static extern uint GetCurrentProcessId();
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetProcessTimes(IntPtr p,out long creation,out long exit,out long kernel,out long user);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool ProcessIdToSessionId(uint pid,out uint session);
 public static string CreationUtc(){long c,e,k,u;Need(GetProcessTimes(GetCurrentProcess(),out c,out e,out k,out u),"DESKTOP_CREATOR_TIME_UNVERIFIED");return DateTime.FromFileTimeUtc(c).ToString("o");}
 public static uint Session(){uint session;Need(ProcessIdToSessionId(GetCurrentProcessId(),out session),"DESKTOP_CREATOR_SESSION_UNVERIFIED");return session;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool CloseDesktop(IntPtr handle);
 [DllImport("user32.dll",SetLastError=true)]static extern bool CloseWindowStation(IntPtr handle);
 static void Need(bool value,string reason){if(!value)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),reason);}
 static byte[] Descriptor(string runtime,string actor,bool station){
  uint trusted=station?0xf037fU:0xf01ffU,worker=station?0xf006eU:0xf00cfU;
  string sddl="O:SYG:SYD:P";foreach(string sid in new[]{"S-1-5-18","S-1-5-32-544",Operator,runtime})sddl+="(A;;0x"+trusted.ToString("x")+";;;"+sid+")";
  sddl+="(A;;0x"+worker.ToString("x")+";;;"+actor+")";var sd=new RawSecurityDescriptor(sddl);var bytes=new byte[sd.BinaryLength];sd.GetBinaryForm(bytes,0);return bytes;
 }
 IntPtr Create(Pair pair,byte[] descriptor,bool station){
  IntPtr memory=Marshal.AllocHGlobal(descriptor.Length);try{Marshal.Copy(descriptor,0,memory,descriptor.Length);var attributes=new Attributes{Length=Marshal.SizeOf(typeof(Attributes)),Descriptor=memory,Inherit=0};return station?CreateWindowStationW(pair.Name,1,0xf037f,ref attributes):CreateDesktopW("ProtectedWorker",IntPtr.Zero,IntPtr.Zero,0,0xf01ff,ref attributes);}finally{Marshal.FreeHGlobal(memory);}
 }
 public void Acquire(string runtime,string broker,string legacy){
  foreach(string sid in new[]{runtime,broker,legacy}){new SecurityIdentifier(sid);if(sid==Operator||sid=="S-1-5-18"||sid=="S-1-5-32-544")throw new InvalidOperationException("DESKTOP_DISPOSABLE_IDENTITIES_REQUIRED");}
  if(runtime==broker||runtime==legacy||broker==legacy)throw new InvalidOperationException("DESKTOP_SEPARATE_IDENTITIES_REQUIRED");
  IntPtr previousStation=GetProcessWindowStation(),previousDesktop=GetThreadDesktop(GetCurrentThreadId());Need(previousStation!=IntPtr.Zero&&previousDesktop!=IntPtr.Zero,"PROVISIONER_ORIGINAL_USER_CONTEXT");
  for(int i=0;i<pairs.Length;i++){
   var pair=pairs[i];Need(pair.Station==IntPtr.Zero,"DESKTOP_ONE_SHOT_CREATION");
   var stationDescriptor=Descriptor(runtime,i==0?broker:legacy,true);pair.Station=Create(pair,stationDescriptor,true);Need(pair.Station!=IntPtr.Zero,"CREATE_ONLY_NONINTERACTIVE_STATION");
   bool changed=false;try{
    changed=true;restored=false;Need(SetProcessWindowStation(pair.Station),"PROVISIONER_NEW_STATION_ATTACH");
    pair.Desktop=Create(pair,Descriptor(runtime,i==0?broker:legacy,false),false);Need(pair.Desktop!=IntPtr.Zero,"CREATE_NEW_PROTECTED_WORKER_DESKTOP");
   }finally{
    if(changed){bool stationRestored=SetProcessWindowStation(previousStation);bool threadRestored=GetThreadDesktop(GetCurrentThreadId())==previousDesktop||SetThreadDesktop(previousDesktop);restored=stationRestored&&threadRestored&&GetProcessWindowStation()==previousStation&&GetThreadDesktop(GetCurrentThreadId())==previousDesktop;}
   }
   Need(restored,"PROVISIONER_USER_CONTEXT_RESTORE_UNCONFIRMED");
   Evidence.AppendLine("created="+pair.Name+"\\ProtectedWorker owner=SYSTEM protectedDacl=True inherited=False actorStationMask=000f006e actorDesktopMask=000f00cf restored=True stationSddl="+new RawSecurityDescriptor(stationDescriptor,0).GetSddlForm(AccessControlSections.All));
  }
 }
 public bool TryClose(){
  if(!restored){Evidence.AppendLine("USER_CLOSE_DEFERRED_CONTEXT_UNRESTORED");return false;}
  bool closed=true;foreach(var pair in pairs){
   if(pair.Desktop!=IntPtr.Zero){if(pair.DesktopAttempted)closed=false;else{pair.DesktopAttempted=true;bool result=CloseDesktop(pair.Desktop);Evidence.AppendLine(pair.Name+" CloseDesktop="+result+" error="+(result?0:Marshal.GetLastWin32Error()));if(result)pair.Desktop=IntPtr.Zero;else closed=false;}}
   if(pair.Desktop==IntPtr.Zero&&pair.Station!=IntPtr.Zero){if(pair.StationAttempted)closed=false;else{pair.StationAttempted=true;bool result=CloseWindowStation(pair.Station);Evidence.AppendLine(pair.Name+" CloseWindowStation="+result+" error="+(result?0:Marshal.GetLastWin32Error()));if(result)pair.Station=IntPtr.Zero;else closed=false;}}
  }return closed;
 }
}
