using System;
using System.Text;
using System.Reflection;
public static class M8ProfileSchemaTests {
 static MethodInfo Method(){var t=typeof(M8ProfileSchemaTests).Assembly.GetType("EtherMemories.PhaseA.M8.ProfileSchema");if(t==null)throw new Exception("RED_PROFILE_SCHEMA_MISSING");return t.GetMethod("ReadUntrusted",BindingFlags.NonPublic|BindingFlags.Static);}
 static object Parse(string s){try{return Method().Invoke(null,new object[]{Encoding.UTF8.GetBytes(s)});}catch(TargetInvocationException e){throw e.InnerException;}}
 static void Reject(string value){try{Parse(value);}catch(ArgumentException){return;}throw new Exception("PROFILE_BAD_VALUE_ACCEPTED");}
 public static string Run(string value){
  byte[] supplied=Encoding.UTF8.GetBytes(value);var parsed=Method().Invoke(null,new object[]{supplied});var type=parsed.GetType();var raw=type.GetProperty("RawBytes",BindingFlags.NonPublic|BindingFlags.Instance);supplied[0]=0;var copy=(byte[])raw.GetValue(parsed,null);if(copy[0]!=123)throw new Exception("PROFILE_INPUT_MUTATED");copy[0]=0;if(((byte[])raw.GetValue(parsed,null))[0]!=123)throw new Exception("PROFILE_OUTPUT_MUTATED");if((bool)type.GetField("AuthorizationVerified",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(parsed))throw new Exception("PROFILE_AUTHORITY_INVENTED");
  Reject(value.Replace("\"frameworkRelease\":1","\"frameworkRelease\":0"));
  Reject(value.Replace("\"attemptBudgetMs\":1000","\"attemptBudgetMs\":0"));
  Reject(value.Replace("\"maximumFileBytes\":4096","\"maximumFileBytes\":4095"));
  Reject(value.Replace("\"hostBindingId\":\"11111111111111111111111111111111\"","\"hostBindingId\":\"00000000000000000000000000000000\""));
  Reject(value.Replace("\"imageName\":\"PhaseA.FixedWorker.exe\"","\"imageName\":\"Other.exe\""));
  Reject(value.Replace("\"algorithm\":\"RSA3072-SHA256-PSS-MGF1SHA256-SALT32\"","\"algorithm\":\"SHA1\""));
  Reject(value.Replace("\"provider\":\"Microsoft Software Key Storage Provider\"","\"provider\":\"bad\""));
  Reject(value.Replace("\"decisionId\":\"UNTRUSTED_REVIEW_NOT_APPROVAL\"","\"decisionId\":\"NOT_PROVISIONED\""));
  const string authorityStart="\"verificationAuthorities\":[";int authorityIndex=value.IndexOf(authorityStart,StringComparison.Ordinal);int authorityEnd=value.IndexOf(']',authorityIndex+authorityStart.Length);if(authorityIndex<0||authorityEnd<0)throw new Exception("FIXTURE_AUTHORITY_ARRAY_MISSING");Reject(value.Substring(0,authorityIndex+authorityStart.Length)+value.Substring(authorityEnd));
  Reject(value.Replace("\"sha256\":\"2222222222222222222222222222222222222222222222222222222222222222\"","\"sha256\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\""));
  Reject(value.Replace("\"hostBindingId\":","\"unknown\":\"x\",\"hostBindingId\":"));
  Reject(value.Replace("C:\\\\M8-UNTRUSTED-REVIEW\\\\Fixtures","C:\\\\M8-UNTRUSTED-REVIEW\\\\Admission"));
  Reject(value.Replace("\"architecture\":\"AMD64\"","\"architecture\":\"snowman☃\""));
  Reject(value.Replace("UNTRUSTED_REVIEW_NOT_APPROVAL","BAD\u007fID"));
  Reject(value.Replace("UNTRUSTED_REVIEW_VECTOR","BAD\u0085VERSION"));
  Parse(value.Replace("\"frameworkVersion\":\"0.0.0.1\"","\"frameworkVersion\":\"4294967296.0\""));
  Reject(value.Replace("\"frameworkVersion\":\"0.0.0.1\"","\"frameworkVersion\":\"01.0\""));
  Reject(value.Replace("\"frameworkVersion\":\"0.0.0.1\"","\"frameworkVersion\":\"+1.0\""));
  Reject(value.Replace("\"frameworkVersion\":\"0.0.0.1\"","\"frameworkVersion\":\"-1.0\""));
  return "PASS profile schema: fictional and large version inputs, eighteen negative cases, immutable ownership; no authority issued";
 }
}
