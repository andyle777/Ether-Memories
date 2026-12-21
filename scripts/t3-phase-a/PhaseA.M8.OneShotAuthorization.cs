using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using EtherMemories.PhaseA.M1;
using EtherMemories.PhaseA.M8;
using EtherMemories.PhaseA.R16C3B;

public sealed partial class PhaseAIndependentControl {
 internal sealed partial class M8Preparation {
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool QueryPerformanceCounter(out long value);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool QueryPerformanceFrequency(out long value);
  internal string authorizationState="AVAILABLE";
  internal string authorizationOutcome="NOT_ATTEMPTED";
  internal string authorizationPayloadSha256;
  internal long authorizationReservedTick,authorizationFinishedTick;
  long authorizationFrequencyValue,authorizationStartTick,authorizationEndTick,authorizationMappingUncertainty;
  long authorizationControllerDeadline;
  Stopwatch authorizationOriginalClock;
  bool authorizationClockCaptured,authorizationClockValid;
  readonly Func<long> authorizationTimestamp=ReadAuthorizationTimestamp;
  internal readonly Func<UntrustedAuthorizationHandoff,CngKey,byte[]> authorizationSigner=AuthorizationHandoffSignature.SignDisposable;
  internal readonly Func<UntrustedAuthorizationHandoff,byte[],RSAParameters,bool> authorizationVerifier=AuthorizationHandoffSignature.VerifyUntrusted;
  internal bool AuthorizationReserved {get{return authorizationState=="RESERVED";}}
  internal bool HasAuthorizationEvidenceReservation {
   get{return suspendedProcessReservation!=null&&!suspendedProcessReservation.Closed&&liveProvenance!=null;}
  }

  static long ReadAuthorizationTimestamp(){
   long value;
   if(!QueryPerformanceCounter(out value)||value<0)throw new InvalidOperationException("QPC_UNAVAILABLE");
   return value;
  }
  void CaptureAuthorizationDeadline(Stopwatch original,long end){
   if(authorizationClockCaptured){authorizationClockValid=false;return;}
   authorizationClockCaptured=true;
   try{
    long frequency;
    if(!Stopwatch.IsHighResolution||!QueryPerformanceFrequency(out frequency)||frequency<=0||
       frequency!=Stopwatch.Frequency||original==null||!original.IsRunning)return;
    long before=authorizationTimestamp();
    long elapsed=original.ElapsedTicks;
    long after=authorizationTimestamp();
    if(after<before||end<=elapsed||owner.reservationTimestamp<=0||owner.reservationTimestamp>before)return;
    long limit=checked(owner.reservationTimestamp+MillisecondsToTicks(Request.BudgetMs,frequency));
    long mapped=checked(before+checked(end-elapsed));
    authorizationStartTick=owner.reservationTimestamp;
    authorizationEndTick=Math.Min(limit,mapped);
    authorizationMappingUncertainty=checked(after-before+1);
    if(authorizationEndTick<=after||authorizationEndTick-after<=authorizationMappingUncertainty)return;
    authorizationFrequencyValue=frequency;
    authorizationOriginalClock=original;
    authorizationControllerDeadline=end;
    authorizationClockValid=true;
   }catch{authorizationClockValid=false;}
  }
  internal bool AuthorizationTimeCurrent(out long now){
   now=0;
   try{
    RequireCurrent();
    if(!authorizationClockValid||authorizationFrequencyValue<=0||authorizationFrequencyValue!=Stopwatch.Frequency||
       !Object.ReferenceEquals(clock,authorizationOriginalClock)||deadline!=authorizationControllerDeadline||
       authorizationStartTick<0||authorizationMappingUncertainty<1)return false;
    now=authorizationTimestamp();
    // A one-tick difference across threads has ambiguous ordering.
    if(AuthorizationReserved&&now<=checked(authorizationReservedTick+1))return false;
    return now>=authorizationStartTick&&checked(now+1)<authorizationEndTick;
   }catch{return false;}
  }
  internal ReceiptValue AuthorizationClock(){
   long now;
   if(!AuthorizationTimeCurrent(out now))return null;
   return ReceiptValue.Object(new[]{"frequency","reservationTick","effectiveDeadlineTick"},
    ReceiptValue.String(authorizationFrequencyValue.ToString(CultureInfo.InvariantCulture)),
    ReceiptValue.String(authorizationStartTick.ToString(CultureInfo.InvariantCulture)),
    ReceiptValue.String(authorizationEndTick.ToString(CultureInfo.InvariantCulture)));
  }
  internal bool MatchesAuthorizationClock(UntrustedAuthorizationHandoff handoff){
   if(handoff==null||handoff.Request.BudgetMs!=Request.BudgetMs)return false;
   var expected=AuthorizationClock();
   return expected!=null&&System.Linq.Enumerable.SequenceEqual(ReceiptCanonicalJson.Encode(expected),
    ReceiptCanonicalJson.Encode(handoff.Root.Get("clock")));
  }
  internal void AbortAvailableAuthorization(){
   if(authorizationState=="AVAILABLE"){authorizationState="ABORTED";authorizationOutcome="RECONCILIATION_STARTED";}
  }
  internal ReceiptValue AuthorizationOutcome(){
   return ReceiptValue.Object(new[]{"state","outcome","payloadSha256","reservedTick","finishedTick","mappingUncertaintyTicks"},
    ReceiptValue.String(authorizationState),ReceiptValue.String(authorizationOutcome),
    authorizationPayloadSha256==null?ReceiptValue.Null:ReceiptValue.String(authorizationPayloadSha256),
    ReceiptValue.String(authorizationReservedTick.ToString(CultureInfo.InvariantCulture)),
    ReceiptValue.String(authorizationFinishedTick.ToString(CultureInfo.InvariantCulture)),
    ReceiptValue.String(authorizationMappingUncertainty.ToString(CultureInfo.InvariantCulture)));
  }
  internal void RecordAuthorizationAbort(){
   authorizationState="ABORTED";
   authorizationOutcome="RESERVED_ATTEMPT_UNRESOLVED";
   try{
    long now=authorizationTimestamp();
    if(now>=authorizationReservedTick)authorizationFinishedTick=now;
   }catch{}
  }
 }
 internal ReceiptValue ReadM8DisposableAuthorizationOutcome(M8Preparation preparation,M1Request request){
  lock(gate){
   if(preparation==null||!preparation.Original(this,request,m8Session)||
      (!m8Preparations.Contains(preparation)&&!m8EvidenceOwners.Contains(preparation)))return null;
   return preparation.AuthorizationOutcome();
  }
 }

 internal ReceiptValue ReadM8DisposableAuthorizationClock(M8Preparation preparation,M1Request request){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.NativeAcquisitionInProgress)return null;
   return preparation.AuthorizationClock();
  }
 }

 internal byte[] AuthorizeM8DisposableHandoff(M8Preparation preparation,M1Request request,
  UntrustedAuthorizationHandoff handoff,CngKey disposableKey,RSAParameters expectedPublicKey){
  lock(gate){
   if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||preparation.PreparationInProgress||
      preparation.NativeAcquisitionInProgress||!preparation.HasAuthorizationEvidenceReservation||
      preparation.authorizationState!="AVAILABLE")return null;
   long now;
   if(!preparation.AuthorizationTimeCurrent(out now)||!preparation.MatchesAuthorizationClock(handoff)||
      !MatchesM8DisposableProvenance(preparation,request,handoff)||!preparation.AuthorizationTimeCurrent(out now)){
    preparation.authorizationState="REJECTED";preparation.authorizationOutcome="BINDING_OR_DEADLINE_INVALID";
    return null;
   }
   // State and bounded outcome facts fit the existing process-stage envelope
   // and its retained evidence charge. No new resource allocator is involved.
   preparation.authorizationState="RESERVED";
   preparation.authorizationReservedTick=now;
   preparation.authorizationOutcome="RESERVED";
  }
  try{
   byte[] canonical=handoff.CanonicalBytes;
   string digest;
   using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(canonical)).Replace("-","").ToLowerInvariant();
   lock(gate)preparation.authorizationPayloadSha256=digest;
   byte[] signature=preparation.authorizationSigner(handoff,disposableKey);
   long observed;
   if(!preparation.AuthorizationTimeCurrent(out observed))return null;
   if(!preparation.authorizationVerifier(handoff,signature,expectedPublicKey))return null;
   lock(gate){
    if(!OwnsM8Preparation(preparation,request)||m8Closing.Contains(preparation)||
       preparation.authorizationState!="RESERVED"||!preparation.MatchesAuthorizationClock(handoff)||
       !MatchesM8DisposableProvenance(preparation,request,handoff)||
       !preparation.AuthorizationTimeCurrent(out observed))return null;
    preparation.authorizationPayloadSha256=digest;
    preparation.authorizationFinishedTick=observed;
    preparation.authorizationOutcome="SIGNATURE_RELEASED_DISPOSABLE";
    preparation.authorizationState="CONSUMED";
    return signature;
   }
  }catch{return null;}
  finally{
   lock(gate){
    if(preparation.authorizationState=="RESERVED"){
     preparation.RecordAuthorizationAbort();
    }
   }
  }
 }
}
