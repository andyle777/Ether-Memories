using System;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
public static class M8WindowsAccessTests {
 static MethodInfo Method(){var t=typeof(M8WindowsAccessTests).Assembly.GetType("EtherMemories.PhaseA.M8.WindowsAccess");if(t==null)throw new Exception("WINDOWS_ACCESS_COMPONENT_MISSING");return t.GetMethod("CheckUntrusted",BindingFlags.NonPublic|BindingFlags.Static);}
 static bool Check(byte[] sd,IntPtr token,uint desired){try{return (bool)Method().Invoke(null,new object[]{sd,token,desired});}catch(TargetInvocationException e){throw e.InnerException;}}
 static bool Any(byte[] sd,IntPtr token,uint desired){var t=typeof(M8WindowsAccessTests).Assembly.GetType("EtherMemories.PhaseA.M8.WindowsAccess");var method=t.GetMethod("CheckAnyUntrusted",BindingFlags.NonPublic|BindingFlags.Static);if(method==null)throw new Exception("ANY_RIGHT_CHECK_MISSING");try{return (bool)method.Invoke(null,new object[]{sd,token,desired});}catch(TargetInvocationException e){throw e.InnerException;}}
 static byte[] Descriptor(string s){var sd=new RawSecurityDescriptor(s);var bytes=new byte[sd.BinaryLength];sd.GetBinaryForm(bytes,0);return bytes;}
 public static string Run(){using(var id=WindowsIdentity.GetCurrent()){
  byte[] allow=Descriptor("O:SYG:SYD:P(A;;FA;;;WD)");byte[] deny=Descriptor("O:SYG:SYD:P(D;;FW;;;WD)(A;;FR;;;WD)");
  if(!Check(allow,id.Token,2))throw new Exception("ALLOW_WRITE_DENIED");
  if(Check(deny,id.Token,2))throw new Exception("DENIED_WRITE_ALLOWED");
  if(!Check(deny,id.Token,1))throw new Exception("ALLOWED_READ_DENIED");
  // The manager's exact rights selector is exercised through native AccessCheck.
  // Creating a sibling on an ancestor is distinct from replacing a selected child.
  var selector=typeof(M8WindowsAccessTests).Assembly.GetType("EtherMemories.PhaseA.M8.WindowsAccess").GetMethod("SelectedMutationRights",BindingFlags.NonPublic|BindingFlags.Static);
  uint directoryRights=(uint)selector.Invoke(null,new object[]{true}),fileRights=(uint)selector.Invoke(null,new object[]{false});
  foreach(string create in new[]{"0x00000002","0x00000004","0x00000006"}){
   byte[] createOnly=Descriptor("O:SYG:SYD:P(A;;"+create+";;;WD)");
   if(Any(createOnly,id.Token,directoryRights))throw new Exception("ANCESTOR_SIBLING_CREATE_MISCLASSIFIED_AS_SELECTED_CHILD_MUTATION_"+create);
   if(!Any(createOnly,id.Token,fileRights))throw new Exception("FILE_WRITE_OR_APPEND_MUTATION_MISSED_"+create);
  }
  foreach(uint bit in new uint[]{0x10,0x40,0x100,0x10000,0x40000,0x80000}){
   byte[] replacement=Descriptor("O:SYG:SYD:P(A;;0x"+bit.ToString("x8")+";;;WD)");
   if(!Any(replacement,id.Token,directoryRights))throw new Exception("DIRECTORY_MUTATION_MISSED_"+bit.ToString("x8"));
  }
  byte[] partial=Descriptor("O:SYG:SYD:P(A;;0x00000002;;;WD)");if(!Any(partial,id.Token,0x10002))throw new Exception("PARTIAL_WRITE_ACCESS_MISSED");if(Any(partial,id.Token,0x10000))throw new Exception("UNGRANTED_DELETE_ALLOWED");try{Check(partial,id.Token,0x10002);throw new Exception("COMBINED_MASK_ACCEPTED");}catch(ArgumentException){}
  try{Any(partial,id.Token,0x02000000);throw new Exception("MAXIMUM_ALLOWED_ACCEPTED");}catch(ArgumentException){}
  try{Check(new byte[]{1,2},id.Token,2);throw new Exception("INVALID_DESCRIPTOR_ACCEPTED");}catch(ArgumentException){}
  try{Check(allow,IntPtr.Zero,2);throw new Exception("ZERO_TOKEN_ACCEPTED");}catch(ArgumentException){}
 }return "PASS actual Windows AccessCheck allow/deny and invalid inputs; no production authority";}
}
