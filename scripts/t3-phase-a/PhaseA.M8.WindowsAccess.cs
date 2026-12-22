using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.AccessControl;

// Diagnostic primitive only: a caller-supplied descriptor/token cannot establish
// deployment authority. Production must bind actual held descriptors and the
// original retained tokens before interpreting an access-check result.
namespace EtherMemories.PhaseA.M8 {
 internal static class WindowsAccess {
  // Directory WRITE_DATA/APPEND mean add-file/add-subdirectory, not replacement
  // of an existing selected child. Keep DELETE_CHILD and selected-object
  // metadata/ownership rights; file data/append rights remain mutation.
  internal static uint SelectedMutationRights(bool directory){return directory?0x000d0150U:0x000d0116U;}
  [StructLayout(LayoutKind.Sequential)]struct GenericMapping {internal uint Read,Write,Execute,All;}
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool DuplicateToken(IntPtr existing,int level,out IntPtr duplicate);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool AccessCheck(IntPtr descriptor,IntPtr token,uint desired,ref GenericMapping mapping,IntPtr privileges,ref uint privilegeLength,out uint granted,[MarshalAs(UnmanagedType.Bool)]out bool access);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool CloseHandle(IntPtr handle);
  internal static bool CheckUntrusted(byte[] descriptor,IntPtr originalToken,uint desired){
   if(descriptor==null||descriptor.Length<20||descriptor.Length>65536||originalToken==IntPtr.Zero||desired==0||(desired&(desired-1))!=0||(desired&~0x011f01ffU)!=0)throw new ArgumentException("ACCESS_INPUT_INVALID");
   byte[] owned=(byte[])descriptor.Clone();try{var parsed=new RawSecurityDescriptor(owned,0);if(parsed.BinaryLength!=owned.Length)throw new ArgumentException("ACCESS_DESCRIPTOR_INVALID");}catch(ArgumentException){throw new ArgumentException("ACCESS_DESCRIPTOR_INVALID");}
   IntPtr token=IntPtr.Zero,sd=IntPtr.Zero,priv=IntPtr.Zero;
   try{
    if(!DuplicateToken(originalToken,2,out token))throw new Win32Exception(Marshal.GetLastWin32Error(),"ACCESS_TOKEN_UNVERIFIED");
    sd=Marshal.AllocHGlobal(owned.Length);Marshal.Copy(owned,0,sd,owned.Length);uint size=4096;priv=Marshal.AllocHGlobal((int)size);uint granted;bool access;
    var mapping=new GenericMapping{Read=0x00120089,Write=0x00120116,Execute=0x001200a0,All=0x001f01ff};
    if(!AccessCheck(sd,token,desired,ref mapping,priv,ref size,out granted,out access))throw new Win32Exception(Marshal.GetLastWin32Error(),"ACCESS_CHECK_UNVERIFIED");
    return access&&(granted&desired)==desired;
   }finally{if(priv!=IntPtr.Zero)Marshal.FreeHGlobal(priv);if(sd!=IntPtr.Zero)Marshal.FreeHGlobal(sd);if(token!=IntPtr.Zero)CloseHandle(token);}
  }
  // Each bit is an independent AccessCheck. A combined request returning false
  // cannot prove absence of all mutation rights when any individual bit is granted.
  internal static bool CheckAnyUntrusted(byte[] descriptor,IntPtr originalToken,uint rights){
   if(descriptor==null||descriptor.Length<20||descriptor.Length>65536||originalToken==IntPtr.Zero||rights==0||(rights&~0x011f01ffU)!=0)throw new ArgumentException("ACCESS_INPUT_INVALID");
   byte[] owned=(byte[])descriptor.Clone();
   for(uint bit=1;bit!=0&&bit<=0x08000000U;bit<<=1)if((rights&bit)!=0&&CheckUntrusted(owned,originalToken,bit))return true;
   return false;
  }
  // The caller owns the already-impersonation token and is responsible for
  // checked close; this path does not create an untracked duplicate handle.
  internal static bool CheckAnyHeld(byte[] descriptor,IntPtr token,uint rights){
   if(descriptor==null||descriptor.Length<20||descriptor.Length>65536||token==IntPtr.Zero||rights==0||(rights&~0x011f01ffU)!=0)throw new ArgumentException("ACCESS_INPUT_INVALID");
   var parsed=new RawSecurityDescriptor(descriptor,0);if(parsed.BinaryLength!=descriptor.Length)throw new ArgumentException("ACCESS_DESCRIPTOR_INVALID");
   IntPtr sd=IntPtr.Zero,priv=IntPtr.Zero;try{sd=Marshal.AllocHGlobal(descriptor.Length);Marshal.Copy(descriptor,0,sd,descriptor.Length);priv=Marshal.AllocHGlobal(4096);var mapping=new GenericMapping{Read=0x00120089,Write=0x00120116,Execute=0x001200a0,All=0x001f01ff};
    for(uint bit=1;bit!=0&&bit<=0x08000000U;bit<<=1)if((rights&bit)!=0){uint size=4096,granted;bool access;if(!AccessCheck(sd,token,bit,ref mapping,priv,ref size,out granted,out access))throw new Win32Exception(Marshal.GetLastWin32Error(),"ACCESS_CHECK_UNVERIFIED");if(access&&(granted&bit)==bit)return true;}return false;
   }finally{if(priv!=IntPtr.Zero)Marshal.FreeHGlobal(priv);if(sd!=IntPtr.Zero)Marshal.FreeHGlobal(sd);}
  }
 }
}
