// Minimal disposable CLR startup probe. No operation core or authority issuer.
using System;
using System.Runtime.InteropServices;
using System.Text;
internal static class M8StartupProbe {
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr GetProcessWindowStation();
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr GetThreadDesktop(uint thread);
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("kernel32.dll")]static extern uint GetCurrentProcessId();
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetUserObjectInformationW(IntPtr handle,int kind,byte[] buffer,uint size,out uint needed);
 static string Name(IntPtr h){uint needed;var bytes=new byte[1024];if(h==IntPtr.Zero||!GetUserObjectInformationW(h,2,bytes,(uint)bytes.Length,out needed)||needed>bytes.Length)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());return Encoding.Unicode.GetString(bytes,0,(int)needed).TrimEnd('\0');}
 internal static int Main(){
  Console.Error.WriteLine("M8_MANAGED_ENTRY");
  try{
   IntPtr station=GetProcessWindowStation();string identity="pid="+GetCurrentProcessId()+" windowStation="+Name(station)+" desktop="+Name(GetThreadDesktop(GetCurrentThreadId()));
   uint size;var flags=new byte[12];if(!GetUserObjectInformationW(station,1,flags,12,out size))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   string report=identity+Environment.NewLine+"windowStationFlags="+BitConverter.ToUInt32(flags,8).ToString("x8");
   if(Encoding.UTF8.GetByteCount(report)>768)throw new InvalidOperationException("PROBE_DIAGNOSTIC_BOUND");
   // The existing stdout limit belongs to the typed operation response.
   // Startup facts use the existing bounded diagnostic endpoint only.
   Console.Error.WriteLine(report);
   Console.Error.WriteLine("M8_MANAGED_COMPLETE");return 37;
  }catch(Exception e){string message=e.Message??"";if(message.Length>128)message=message.Substring(0,128);Console.Error.WriteLine("MANAGED_EXCEPTION type="+e.GetType().FullName+" hresult=0x"+unchecked((uint)e.HResult).ToString("x8")+" message="+message);return 38;}
 }
}
