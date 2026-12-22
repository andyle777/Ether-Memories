using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
// Test provisioning only. No global policy import and no caller-selected rights.
public static class CP06FixtureLsa {
 public static readonly string[] Names={"SeAssignPrimaryTokenPrivilege","SeIncreaseQuotaPrivilege"};
 [StructLayout(LayoutKind.Sequential)]struct Text {public ushort Length,MaximumLength;public IntPtr Buffer;}
 [StructLayout(LayoutKind.Sequential)]struct Attributes {public uint Length;public IntPtr Root,Name;public uint Flags;public IntPtr Descriptor,Qos;}
 [StructLayout(LayoutKind.Sequential)]struct Luid {public uint Low;public int High;}
 [StructLayout(LayoutKind.Sequential)]struct SessionData {public uint Size;public Luid Id;public Text User,Domain,Package;public uint Type,Session;public IntPtr Sid;}
 [DllImport("advapi32.dll")]static extern uint LsaOpenPolicy(IntPtr system,ref Attributes attributes,uint access,out IntPtr policy);
 [DllImport("advapi32.dll")]static extern uint LsaClose(IntPtr policy);
 [DllImport("advapi32.dll")]static extern uint LsaFreeMemory(IntPtr memory);
 [DllImport("advapi32.dll")]static extern uint LsaNtStatusToWinError(uint status);
 [DllImport("advapi32.dll")]static extern uint LsaEnumerateAccountsWithUserRight(IntPtr policy,IntPtr right,out IntPtr buffer,out uint count);
 [DllImport("advapi32.dll")]static extern uint LsaEnumerateAccountRights(IntPtr policy,byte[] sid,out IntPtr buffer,out uint count);
 [DllImport("advapi32.dll")]static extern uint LsaAddAccountRights(IntPtr policy,byte[] sid,[In]Text[] rights,uint count);
 [DllImport("advapi32.dll")]static extern uint LsaRemoveAccountRights(IntPtr policy,byte[] sid,[MarshalAs(UnmanagedType.U1)]bool all,[In]Text[] rights,uint count);
 [DllImport("secur32.dll")]static extern uint LsaEnumerateLogonSessions(out uint count,out IntPtr sessions);
 [DllImport("secur32.dll")]static extern uint LsaGetLogonSessionData(ref Luid session,out IntPtr data);
 [DllImport("secur32.dll")]static extern uint LsaFreeReturnBuffer(IntPtr memory);
 static void Need(uint result){if(result!=0)throw new Win32Exception((int)LsaNtStatusToWinError(result));}
 static byte[] Sid(string value){var sid=new SecurityIdentifier(value);var bytes=new byte[sid.BinaryLength];sid.GetBinaryForm(bytes,0);return bytes;}
 static Text String(string value){return new Text{Buffer=Marshal.StringToHGlobalUni(value),Length=checked((ushort)(value.Length*2)),MaximumLength=checked((ushort)((value.Length+1)*2))};}
 static T Policy<T>(bool write,Func<IntPtr,T> action){IntPtr policy=IntPtr.Zero;var attributes=new Attributes{Length=(uint)Marshal.SizeOf(typeof(Attributes))};Need(LsaOpenPolicy(IntPtr.Zero,ref attributes,write?0x811u:0x801u,out policy));try{return action(policy);}finally{Need(LsaClose(policy));}}
 static string[] Holders(IntPtr policy,string right){
  IntPtr name=IntPtr.Zero,buffer=IntPtr.Zero;Text text=new Text();
  try{
   if(right!=null){text=String(right);name=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Text)));Marshal.StructureToPtr(text,name,false);}
   uint count;uint result=LsaEnumerateAccountsWithUserRight(policy,name,out buffer,out count);
   if(result==0x8000001a)return new string[0];Need(result);if(count>4096)throw new InvalidOperationException("LSA_ACCOUNT_BOUND");
   var values=new string[count];for(int i=0;i<count;i++)values[i]=new SecurityIdentifier(Marshal.ReadIntPtr(buffer,i*IntPtr.Size)).Value;Array.Sort(values,StringComparer.Ordinal);return values;
  }finally{if(buffer!=IntPtr.Zero)Need(LsaFreeMemory(buffer));if(name!=IntPtr.Zero)Marshal.FreeHGlobal(name);if(text.Buffer!=IntPtr.Zero)Marshal.FreeHGlobal(text.Buffer);}
 }
 public static Dictionary<string,string[]> Holders(){return Policy(false,p=>{var result=new Dictionary<string,string[]>();foreach(string name in Names)result.Add(name,Holders(p,name));return result;});}
 public static Dictionary<string,string[]> Snapshot(){return Policy(false,p=>{
  var result=new Dictionary<string,string[]>();foreach(string sid in Holders(p,null)){
   IntPtr buffer=IntPtr.Zero;try{uint count;uint status=LsaEnumerateAccountRights(p,Sid(sid),out buffer,out count);if(status==0xc0000034)continue;Need(status);if(count>256)throw new InvalidOperationException("LSA_RIGHT_BOUND");var rights=new string[count];int size=Marshal.SizeOf(typeof(Text));for(int i=0;i<count;i++){var text=(Text)Marshal.PtrToStructure(IntPtr.Add(buffer,i*size),typeof(Text));rights[i]=Marshal.PtrToStringUni(text.Buffer,text.Length/2);}Array.Sort(rights,StringComparer.Ordinal);if(count!=0)result.Add(sid,rights);}finally{if(buffer!=IntPtr.Zero)Need(LsaFreeMemory(buffer));}
  }return result;
 });}
 public static void Change(string runtimeSid,bool adding){
  // Actual SAM-name/SID and original journal checks precede this narrow API.
  Policy(adding,p=>{var values=new Text[Names.Length];try{for(int i=0;i<values.Length;i++)values[i]=String(Names[i]);uint status=adding?LsaAddAccountRights(p,Sid(runtimeSid),values,2):LsaRemoveAccountRights(p,Sid(runtimeSid),false,values,2);if(!adding&&status==0xc0000034)return true;Need(status);return true;}finally{foreach(var v in values)if(v.Buffer!=IntPtr.Zero)Marshal.FreeHGlobal(v.Buffer);}});
 }
 public static string[] Sessions(string[] ownedSids){
  IntPtr sessions=IntPtr.Zero;try{uint count;Need(LsaEnumerateLogonSessions(out count,out sessions));if(count>4096)throw new InvalidOperationException("LOGON_SESSION_BOUND");var result=new List<string>();
   for(int i=0;i<count;i++){var id=(Luid)Marshal.PtrToStructure(IntPtr.Add(sessions,i*8),typeof(Luid));IntPtr memory=IntPtr.Zero;try{uint status=LsaGetLogonSessionData(ref id,out memory);if(status==0xc000005f)continue;Need(status);if(memory==IntPtr.Zero)continue;var data=(SessionData)Marshal.PtrToStructure(memory,typeof(SessionData));if(data.Size==0)continue;if(data.Size<Marshal.SizeOf(typeof(SessionData)))throw new InvalidOperationException("LOGON_DATA_BOUND");if(data.Sid!=IntPtr.Zero){string sid=new SecurityIdentifier(data.Sid).Value;if(Array.IndexOf(ownedSids,sid)>=0)result.Add(sid+":"+unchecked(((ulong)(uint)id.High<<32)|id.Low).ToString("x16"));}}finally{if(memory!=IntPtr.Zero)Need(LsaFreeReturnBuffer(memory));}}
   return result.ToArray();
  }finally{if(sessions!=IntPtr.Zero)Need(LsaFreeReturnBuffer(sessions));}
 }
}
