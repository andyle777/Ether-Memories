using System;
using System.Text;
using System.Security.Principal;
using EtherMemories.PhaseA.R16B;

// Isolated untrusted format data only. No paths, claim writes, authority lease,
// consumed-attempt registry, canonical-loader registration or dispatch entry.
namespace EtherMemories.PhaseA.R16C3A {
 internal sealed class OfflineClaimBody {
  internal readonly string EvidenceClass="OFFLINE_FORMAT_ONLY_UNTRUSTED";
  internal readonly bool AuthorizationVerified=false,OperationCompleted=false,DurabilityVerified=false,ReplayPreventionVerified=false;
  internal readonly string Installation,Experiment,Attempt,Run,ManagerSid;
  internal readonly Scenario Scenario;
  readonly byte[] raw;
  internal byte[] RawBytes {get{return (byte[])raw.Clone();}}
  internal OfflineClaimBody(string[] fields,Scenario scenario,byte[] bytes){Installation=fields[1];Experiment=fields[2];Attempt=fields[3];Run=fields[4];ManagerSid=fields[5];Scenario=scenario;raw=(byte[])bytes.Clone();}
 }
 internal static class OfflineClaimBodyCodec {
  internal const int MaxBytes=1024;
  static void Id(string value){if(value==null||value.Length!=32)throw new ArgumentException("CLAIM_IDENTIFIER_INVALID");bool any=false;foreach(char c in value){if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new ArgumentException("CLAIM_IDENTIFIER_INVALID");if(c!='0')any=true;}if(!any)throw new ArgumentException("CLAIM_IDENTIFIER_ZERO");}
  static void Common(string installation,string experiment,string attempt,string run,string sid){
   Id(installation);Id(experiment);Id(attempt);Id(run);
   try{if(String.IsNullOrEmpty(sid)||new SecurityIdentifier(sid).Value!=sid)throw new ArgumentException();}catch(ArgumentException){throw new ArgumentException("CLAIM_MANAGER_SID_INVALID");}
  }
  internal static byte[] Serialize(string installation,string experiment,string attempt,string run,string managerSid,Scenario scenario){
   Common(installation,experiment,attempt,run,managerSid);OperationProtocolV2.OperationOf(scenario);
   string text="phasea-production-claim-v1|"+installation+"|"+experiment+"|"+attempt+"|"+run+"|"+managerSid+"|PRODUCTION|"+scenario.ToString()+"|CLAIMED_UNRESOLVED\n";
   byte[] bytes=new UTF8Encoding(false,true).GetBytes(text);if(bytes.Length>MaxBytes)throw new ArgumentException("CLAIM_BODY_SIZE_INVALID");return bytes;
  }
  static string[] Fields(byte[] bytes){
   if(bytes==null||bytes.Length==0||bytes.Length>MaxBytes)throw new ArgumentException("CLAIM_BODY_SIZE_INVALID");
   if(bytes.Length>=3&&bytes[0]==0xef&&bytes[1]==0xbb&&bytes[2]==0xbf)throw new ArgumentException("CLAIM_BODY_BOM");
   string text;try{text=new UTF8Encoding(false,true).GetString(bytes);}catch(DecoderFallbackException){throw new ArgumentException("CLAIM_BODY_UTF8_INVALID");}
   if(text.Length==0||text[text.Length-1]!='\n'||text.IndexOf('\n')!=text.Length-1)throw new ArgumentException("CLAIM_BODY_TERMINATOR_INVALID");
   for(int i=0;i<text.Length-1;i++)if(text[i]<32)throw new ArgumentException("CLAIM_BODY_CONTROL_CHARACTER");
   string[] fields=text.Substring(0,text.Length-1).Split('|');if(fields.Length!=9)throw new ArgumentException("CLAIM_BODY_FIELDS_INVALID");
   foreach(string field in fields)if(field.Length==0)throw new ArgumentException("CLAIM_BODY_FIELD_EMPTY");return fields;
  }
  internal static OfflineClaimBody Parse(byte[] input){
   if(input==null||input.Length>MaxBytes)throw new ArgumentException("CLAIM_BODY_SIZE_INVALID");byte[] bytes=(byte[])input.Clone();string[] f=Fields(bytes);
   if(f[0]!="phasea-production-claim-v1"||f[6]!="PRODUCTION"||f[8]!="CLAIMED_UNRESOLVED")throw new ArgumentException("CLAIM_BODY_LITERALS_INVALID");
   Common(f[1],f[2],f[3],f[4],f[5]);Scenario scenario;
   if(!Enum.TryParse<Scenario>(f[7],false,out scenario)||scenario.ToString()!=f[7])throw new ArgumentException("CLAIM_SCENARIO_INVALID");OperationProtocolV2.OperationOf(scenario);
   return new OfflineClaimBody(f,scenario,bytes);
  }
  internal static bool IsLegacySynthetic(byte[] bytes){
   try{string[] f=Fields(bytes);if(f[0]!="phasea-synthetic-claim-v1"||f[6]!="SYNTHETIC_OFFLINE"||f[7]!="CONTROLLED_WAIT"||f[8]!="CLAIMED_UNRESOLVED")return false;Common(f[1],f[2],f[3],f[4],f[5]);return true;}catch(ArgumentException){return false;}
  }
 }
 internal enum OfflineClaimObjectState {ExistingFile,ExistingOtherObject,UnavailableOrAmbiguous,ReportedAbsent}
 internal enum OfflineClaimRecordKind {UnknownOrMalformed,LegacySynthetic,ProductionFormatOnly}
 internal sealed class OfflineClaimCompatibilityResult {
  internal readonly string EvidenceClass="OFFLINE_COMPATIBILITY_UNTRUSTED",Disposition,OriginalEvidenceMarker;
  internal readonly OfflineClaimRecordKind RecordKind;
  internal readonly int? BodyLength;
  internal readonly bool HasCompleteBodyBytes,AuthorizationVerified=false,OperationCompleted=false,EligibilityRestored=false,CanDispatch=false,DurabilityVerified=false,ReplayPreventionVerified=false,CanCreateProductionClaim=false;
  readonly byte[] raw;
  internal byte[] RawBytes {get{return raw==null?null:(byte[])raw.Clone();}}
  internal OfflineClaimCompatibilityResult(string disposition,OfflineClaimRecordKind kind,string marker,byte[] bytes){Disposition=disposition;RecordKind=kind;OriginalEvidenceMarker=marker;BodyLength=bytes==null?(int?)null:bytes.Length;HasCompleteBodyBytes=bytes!=null&&bytes.Length<=OfflineClaimBodyCodec.MaxBytes;raw=HasCompleteBodyBytes?(byte[])bytes.Clone():null;}
 }
 internal static class OfflineClaimCompatibility {
  // Supplied object state/bytes are not actual store observations. Even reported
  // absence cannot establish eligibility. No existing bytes are rewritten.
  internal static OfflineClaimCompatibilityResult Classify(OfflineClaimObjectState state,byte[] input){
   if(state<OfflineClaimObjectState.ExistingFile||state>OfflineClaimObjectState.ReportedAbsent)throw new ArgumentException("CLAIM_OBJECT_STATE_INVALID");
   // Take one bounded snapshot for parsing and diagnostics. Oversized/absent
   // input remains unknown; do not fabricate a complete empty body or copy it.
   byte[] bytes=input!=null&&input.Length<=OfflineClaimBodyCodec.MaxBytes?(byte[])input.Clone():null;
   var kind=OfflineClaimRecordKind.UnknownOrMalformed;string marker="UNVERIFIED_RECORD";
   if(state==OfflineClaimObjectState.ExistingFile&&bytes!=null){
    try{OfflineClaimBodyCodec.Parse(bytes);kind=OfflineClaimRecordKind.ProductionFormatOnly;marker="PRODUCTION_FORMAT_ONLY_UNTRUSTED";}catch(ArgumentException){if(OfflineClaimBodyCodec.IsLegacySynthetic(bytes)){kind=OfflineClaimRecordKind.LegacySynthetic;marker="SYNTHETIC_OFFLINE";}}
   }
   return new OfflineClaimCompatibilityResult(state==OfflineClaimObjectState.ExistingFile?"ATTEMPT_CONSUMED":"UNVERIFIED",kind,marker,input==null?null:input.Length>OfflineClaimBodyCodec.MaxBytes?input:bytes);
  }
 }
}
