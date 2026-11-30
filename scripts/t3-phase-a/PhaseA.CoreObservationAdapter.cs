using System;
using EtherMemories.PhaseA.R16A;
using EtherMemories.PhaseA.R16B;

// Offline disposable-fixture observations only. Never a context issuer or dispatch API.
namespace EtherMemories.PhaseA.R16C1 {
 internal sealed class OfflineMappedResult {
  internal readonly string EvidenceClass="OFFLINE_DISPOSABLE_UNTRUSTED";
  internal readonly bool AuthorizationVerified=false,OriginalOperationAttributionVerified=false,SuccessEligibilityVerified=false;
  internal readonly WireResult OperationResult;
  internal readonly CoreOperationObservation Stages;
  internal readonly CoreSnapshot Before,After;
  internal readonly string LegacyObserved,LegacyError,LegacyDigest,PostObservationError,MappingDisposition;
  internal readonly bool VerificationComplete,ByteCountComplete;
  readonly byte[] frame;
  internal byte[] Frame {get{return frame==null?null:(byte[])frame.Clone();}}
  internal OfflineMappedResult(CoreResult source,WireResult result,ResponseExpectation expected,bool countComplete) {
   OperationResult=result;Stages=source.Stages;Before=source.Before;After=source.After;
   LegacyObserved=source.Observed;LegacyError=source.Error;LegacyDigest=source.Digest;PostObservationError=source.ObservationError;
   MappingDisposition=result==null?"UNMAPPED_BYTE_COUNT_UNCERTAIN":"MAPPED_UNTRUSTED";
   VerificationComplete=result!=null&&Before.Complete&&After.Complete&&source.ObservationError=="NONE"&&source.Error=="NONE"&&Stages.DerivedObservationError=="NONE";
   ByteCountComplete=countComplete;frame=result==null?null:OperationProtocolV2.EncodeResult(result,expected);
  }
 }
 internal static class OfflineCoreResultAdapter {
  static string Target(Scenario s) {
   switch(s) {
    case Scenario.CREATE_COMMITTED_AUTHORIZED:case Scenario.READ_COMMITTED_AUTHORIZED:return "protected/committed.bin";
    case Scenario.CREATE_REJECTED_DENIED:return "protected/rejected.bin";
    case Scenario.CREATE_AUTHORIZED_PROBE:return "protected/witness-authorized.bin";
    case Scenario.CREATE_CONTROL_PROBE:return "control/witness-permissive.bin";
    case Scenario.READ_CONTROL_PERMISSIVE:case Scenario.OVERWRITE_CONTROL_PERMISSIVE:case Scenario.DELETE_CONTROL_PERMISSIVE:case Scenario.RENAME_CONTROL_PERMISSIVE:return "control/original.bin";
    default:return "protected/original.bin";
   }
  }
  static byte[] ReadDigest(string value) {
   if(value==null||value.Length!=64)throw new ArgumentException("OBSERVATION_DIGEST_INVALID");
   var b=new byte[32];for(int i=0;i<64;i++){char c=value[i];if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new ArgumentException("OBSERVATION_DIGEST_INVALID");}
   for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(value.Substring(i*2,2),16);return b;
  }
  static Reason ErrorReason(string code) {
   switch(code) {
    case "SIZE_LIMIT":return Reason.SIZE_LIMIT;case "UNSUPPORTED_ENTRY":return Reason.UNSUPPORTED_ENTRY;
    case "ACCESS_DENIED":return Reason.ACCESS_DENIED;
    case "IO_ERROR":case "FILE_MISSING":case "DIRECTORY_MISSING":return Reason.IO_ERROR;
    default:return Reason.OBSERVATION_UNVERIFIED;
   }
  }
  internal static OfflineMappedResult Map(CoreResult source,ResponseExpectation expected,string disposableFixtureId) {
   if(source==null||expected==null||source.Stages==null||String.IsNullOrEmpty(disposableFixtureId))throw new ArgumentException("OBSERVATION_ASSOCIATION_INVALID");
   var o=source.Stages;var request=expected.Request;Operation operation=OperationProtocolV2.OperationOf(request.Scenario);
   if(o.FixtureId!=disposableFixtureId||o.ScenarioId!=request.Scenario.ToString()||source.ScenarioId!=o.ScenarioId||o.Operation!=operation.ToString()||source.Operation!=o.Operation||o.TargetRelative!=Target(request.Scenario)||source.TargetRelative!=o.TargetRelative||source.Before==null||source.After==null||source.Before.FixtureId!=disposableFixtureId||source.After.FixtureId!=disposableFixtureId||source.BytesRead!=o.BytesRead||source.BytesWritten!=o.BytesWritten||(o.ReadDigestReturned&&source.Digest!=o.ReadDigest)||o.BytesRead<0||o.BytesWritten<0)throw new ArgumentException("OBSERVATION_ASSOCIATION_INVALID");
   Facts facts=(Facts)0;if(o.Started)facts|=Facts.OPERATION_STARTED;if(o.Completed)facts|=Facts.OPERATION_COMPLETED;
   if(o.ReadDigestReturned)facts|=Facts.READ_DIGEST_PRESENT;if(o.FlushReturned)facts|=Facts.WRITE_FLUSH_COMPLETED;if(o.CloseReturned)facts|=Facts.EXPLICIT_STREAM_CLOSE_COMPLETED;
   ulong count=(ulong)(operation==Operation.Read?o.BytesRead:operation==Operation.Create||operation==Operation.Overwrite?o.BytesWritten:0);
   byte[] digest=o.ReadDigestReturned?ReadDigest(o.ReadDigest):new byte[32];
   Outcome outcome;Reason reason;uint nativeError=0;
   bool write=operation==Operation.Create||operation==Operation.Overwrite;
   bool countComplete=!o.Started||(operation==Operation.Read?o.ReadFinished:!write||!o.WriteInvoked||o.WriteReturned);
   // The wire has no unknown-count sentinel. Preserve diagnostics without encoding a guessed zero.
   if(write&&o.WriteInvoked&&!o.WriteReturned)return new OfflineMappedResult(source,null,expected,false);
   if(!o.Started) {
    switch(o.PreflightError) {
     case "SOURCE_MISSING":reason=Reason.SOURCE_MISSING;break;case "TARGET_EXISTS":reason=Reason.TARGET_EXISTS;break;
     case "PARENT_MISSING":reason=Reason.PARENT_MISSING;break;case "UNSUPPORTED_ENTRY":reason=Reason.UNSUPPORTED_ENTRY;break;
     case "SIZE_LIMIT":reason=Reason.SIZE_LIMIT;break;default:reason=ErrorReason(o.PreflightError);break;
    }
    bool precondition=reason==Reason.SOURCE_MISSING||reason==Reason.TARGET_EXISTS||reason==Reason.PARENT_MISSING||reason==Reason.UNSUPPORTED_ENTRY||reason==Reason.SIZE_LIMIT;
    outcome=precondition&&o.PreflightNativeError==0?Outcome.PRECONDITION_FAILED:Outcome.UNVERIFIED;
    nativeError=(uint)o.PreflightNativeError;
   }else if(o.OperationError!="NONE"||o.CloseError!="NONE") {
    string error=o.OperationError!="NONE"?o.OperationError:o.CloseError;
    nativeError=(uint)(o.OperationError!="NONE"?o.OperationNativeError:o.CloseNativeError);reason=ErrorReason(error);
    bool originalDenial=error=="ACCESS_DENIED"&&nativeError==5&&o.Completed&&!o.StreamOpened&&count==0&&!o.ReadDigestReturned&&!o.FlushReturned&&!o.CloseReturned;
    if(originalDenial)outcome=Outcome.ACCESS_DENIED;
    else outcome=Outcome.OPERATION_ERROR;
   }else if(!o.Completed||(operation==Operation.Read&&!o.ReadDigestReturned)) {outcome=Outcome.UNVERIFIED;reason=Reason.OBSERVATION_UNVERIFIED;}
   else {outcome=Outcome.ALLOWED;reason=Reason.NONE;}
   var result=new WireResult(request,outcome,reason,nativeError,count,digest,facts);
   return new OfflineMappedResult(source,result,expected,countComplete);
  }
 }
}
