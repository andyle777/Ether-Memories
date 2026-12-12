using System;
using System.Reflection;
public static class M8EvidenceFrameTests {
 static MethodInfo Method(){var t=typeof(M8EvidenceFrameTests).Assembly.GetType("EtherMemories.PhaseA.M8.EvidenceFrame");if(t==null)throw new Exception("RED_EVIDENCE_FRAME_MISSING");return t.GetMethod("ReadUntrusted",BindingFlags.Static|BindingFlags.NonPublic);}
 static object Parse(byte[] a){try{return Method().Invoke(null,new object[]{a});}catch(TargetInvocationException e){throw e.InnerException;}}
 static void Reject(byte[] a){try{Parse(a);}catch(ArgumentException){return;}throw new Exception("INVALID_FRAME_ACCEPTED");}
 public static string Run(byte[] input){
  var original=(byte[])input.Clone();var view=Parse(input);var type=view.GetType();var verified=type.GetField("AuthenticationVerified",BindingFlags.Instance|BindingFlags.NonPublic);if((bool)verified.GetValue(view))throw new Exception("FRAME_GRANTED_AUTHENTICATION");
  var raw=type.GetProperty("RawBytes",BindingFlags.Instance|BindingFlags.NonPublic);input[0]=0;var bytes=(byte[])raw.GetValue(view,null);if(bytes[0]!=original[0])throw new Exception("FRAME_INPUT_MUTATED");bytes[0]=0;if(((byte[])raw.GetValue(view,null))[0]!=original[0])throw new Exception("FRAME_OUTPUT_MUTATED");
  var bad=(byte[])original.Clone();bad[0]^=1;Reject(bad);bad=(byte[])original.Clone();bad[32]=0;bad[33]=0;bad[34]=0;bad[35]=0;Reject(bad);bad=(byte[])original.Clone();bad[35]=255;Reject(bad);Reject(new byte[419]);Reject(new byte[1048577]);bad=new byte[original.Length+1];Buffer.BlockCopy(original,0,bad,0,original.Length);Reject(bad);
  return "PASS untrusted evidence framing, immutable ownership and six malformed frames; authentication unverified";
 }
}
