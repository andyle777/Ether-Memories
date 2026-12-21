using System;
using System.Globalization;
using System.Linq;
using System.Security.Principal;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;

namespace EtherMemories.PhaseA.M8 {
 // Canonical payload data. Verification of ownership, signature, challenge
 // freshness, and the live deadline belongs to the authenticated handoff.
 internal sealed class UntrustedAuthorizationHandoff {
  internal const string EvidenceClass="UNTRUSTED_AUTHORIZATION_HANDOFF";
  internal const string Schema="phasea.m8.authorization-handoff.v1";
  internal const int MaxBytes=4096;
  const string UtcFormat="yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";
  static readonly string[] RootFields={"schema","association","child","childChallenge","clock"};
  static readonly string[] AssociationFields={
   "installation","hostBindingId","experiment","attempt","controllerRun","sessionId","reservationId","scenario",
   "workerSha256","authoritySha256","epochId","sourceId","recordId","clockDomainId","nonce","v2ContextDigest",
   "claimSha256","fixtureReceiptSha256","acquisitionReceiptSha256","profileSha256","setupPermitRef","budgetMs"
  };
  static readonly string[] ChildFields={"pid","createdAtUtc","sid","tokenId","authenticationId","modifiedId"};
  static readonly string[] ClockFields={"frequency","reservationTick","effectiveDeadlineTick"};
  readonly byte[] canonical;
  internal ReceiptValue Root {get;private set;}
  internal WireRequest Request {get;private set;}
  internal byte[] CanonicalBytes {get{return (byte[])canonical.Clone();}}

  UntrustedAuthorizationHandoff(ReceiptValue root,WireRequest request,byte[] owned){
   Root=root;
   Request=request;
   canonical=owned;
  }

  internal static UntrustedAuthorizationHandoff FromUntrustedValue(ReceiptValue root){
   WireRequest request=Validate(root);
   byte[] encoded=ReceiptCanonicalJson.Encode(root);
   RequireSize(encoded);
   return new UntrustedAuthorizationHandoff(root,request,encoded);
  }

  internal static UntrustedAuthorizationHandoff Parse(byte[] input){
   RequireSize(input);
   var snapshot=(byte[])input.Clone();
   int nodes;
   ReceiptValue root=ReceiptCanonicalJson.DecodeOwned(snapshot,out nodes);
   WireRequest request=Validate(root);
   if(!snapshot.SequenceEqual(ReceiptCanonicalJson.Encode(root)))
    throw new ArgumentException("HANDOFF_NONCANONICAL_BYTES");
   return new UntrustedAuthorizationHandoff(root,request,snapshot);
  }

  // Compare against a separately obtained expectation. A match provides
  // data consistency only and does not make either representation trusted.
  internal void RequireSameBinding(UntrustedAuthorizationHandoff expected){
   if(expected==null||!canonical.SequenceEqual(expected.canonical))
    throw new ArgumentException("HANDOFF_BINDING_MISMATCH");
  }

  static void RequireSize(byte[] bytes){
   if(bytes==null||bytes.Length==0||bytes.Length>MaxBytes)throw new ArgumentException("HANDOFF_SIZE_INVALID");
  }

  static void RequireFields(ReceiptValue value,string[] names){
   if(value==null||value.Kind!=ReceiptKind.Object||value.Count!=names.Length)
    throw new ArgumentException("HANDOFF_FIELDS_INVALID");
   for(int i=0;i<names.Length;i++)
    if(value.Name(i)!=names[i])throw new ArgumentException("HANDOFF_FIELD_ORDER_OR_NAME_INVALID");
  }

  static WireRequest Validate(ReceiptValue root){
   RequireFields(root,RootFields);
   if(root.Get("schema").AsString()!=Schema)throw new ArgumentException("HANDOFF_SCHEMA_INVALID");
   ReceiptValue association=root.Get("association");
   RequireFields(association,AssociationFields);
   WireRequest request=ReadRequest(association);
   ValidateChild(root.Get("child"));
   ReadNonce(root.Get("childChallenge"));
   if(root.Get("childChallenge").AsString()==association.Get("nonce").AsString())
    throw new ArgumentException("HANDOFF_CHALLENGE_EQUALS_NONCE");
   ValidateClock(root.Get("clock"),request.BudgetMs);
   return request;
  }

  static WireRequest ReadRequest(ReceiptValue association){
   foreach(string field in new[]{"hostBindingId","sessionId","reservationId","epochId","sourceId","recordId","clockDomainId","setupPermitRef"})
    RequireHex(association.Get(field),32,true);
   foreach(string field in new[]{"authoritySha256","claimSha256","profileSha256"})
    RequireHex(association.Get(field),64,true);

   string name=association.Get("scenario").AsString();
   Scenario scenario;
   if(name.Length>64||!Enum.TryParse<Scenario>(name,false,out scenario)||name!=scenario.ToString())
    throw new ArgumentException("HANDOFF_SCENARIO_INVALID");
   string installation=association.Get("installation").AsString();
   string experiment=association.Get("experiment").AsString();
   string attempt=association.Get("attempt").AsString();
   string run=association.Get("controllerRun").AsString();
   uint budget=association.Get("budgetMs").AsUInt();
   byte[] contextDigest=ReadDigest(association.Get("v2ContextDigest"));
   byte[] computed=OperationProtocolV2.ComputeContextDigest(scenario,installation,experiment,attempt,run,budget,
    ReadDigest(association.Get("workerSha256")),ReadDigest(association.Get("fixtureReceiptSha256")),
    ReadDigest(association.Get("acquisitionReceiptSha256")),ReadNonce(association.Get("nonce")));
   if(!contextDigest.SequenceEqual(computed))throw new ArgumentException("HANDOFF_CONTEXT_MISMATCH");
   return new WireRequest(scenario,installation,experiment,attempt,run,contextDigest,budget);
  }

  static void ValidateChild(ReceiptValue child){
   RequireFields(child,ChildFields);
   uint pid=child.Get("pid").AsUInt();
   if(pid==0||pid>Int32.MaxValue)throw new ArgumentException("HANDOFF_CHILD_PID_INVALID");
   string created=child.Get("createdAtUtc").AsString();
   DateTime timestamp;
   if(created.Length!=28||!DateTime.TryParseExact(created,UtcFormat,CultureInfo.InvariantCulture,
      DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out timestamp)||
      timestamp.ToString(UtcFormat,CultureInfo.InvariantCulture)!=created)
    throw new ArgumentException("HANDOFF_CHILD_CREATION_INVALID");
   string sid=child.Get("sid").AsString();
   if(sid.Length>256||new SecurityIdentifier(sid).Value!=sid)
    throw new ArgumentException("HANDOFF_CHILD_SID_INVALID");
   RequireHex(child.Get("tokenId"),16,true);
   RequireHex(child.Get("authenticationId"),16,false);
   RequireHex(child.Get("modifiedId"),16,false);
  }

  static void ValidateClock(ReceiptValue clock,uint budget){
   RequireFields(clock,ClockFields);
   long frequency=ReadTick(clock.Get("frequency"));
   long start=ReadTick(clock.Get("reservationTick"));
   long deadline=ReadTick(clock.Get("effectiveDeadlineTick"));
   decimal budgetTicks=decimal.Truncate((decimal)frequency*budget/1000m);
   if(frequency==0||deadline<=start||budgetTicks>Int64.MaxValue||deadline-start>budgetTicks)
    throw new ArgumentException("HANDOFF_DEADLINE_INVALID");
  }

  static long ReadTick(ReceiptValue value){
   string digits=value.AsString();
   long tick;
   if(digits.Length==0||digits.Length>19||!Int64.TryParse(digits,NumberStyles.None,CultureInfo.InvariantCulture,out tick)||
      digits!=tick.ToString(CultureInfo.InvariantCulture))
    throw new ArgumentException("HANDOFF_TICK_INVALID");
   return tick;
  }

  static string RequireHex(ReceiptValue value,int size,bool nonzero){
   string s=value.AsString();
   if(s.Length!=size)throw new ArgumentException("HANDOFF_HEX_INVALID");
   bool any=false;
   foreach(char c in s){
    if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new ArgumentException("HANDOFF_HEX_INVALID");
    if(c!='0')any=true;
   }
   if(nonzero&&!any)throw new ArgumentException("HANDOFF_HEX_ZERO");
   return s;
  }

  static byte[] ReadDigest(ReceiptValue value){
   string hex=RequireHex(value,64,true);
   var bytes=new byte[32];
   for(int i=0;i<bytes.Length;i++)bytes[i]=Convert.ToByte(hex.Substring(i*2,2),16);
   return bytes;
  }

  static byte[] ReadNonce(ReceiptValue value){
   string text=value.AsString();
   if(text.Length!=44)throw new ArgumentException("HANDOFF_NONCE_LENGTH");
   byte[] bytes;
   try{bytes=Convert.FromBase64String(text);}
   catch(FormatException){throw new ArgumentException("HANDOFF_NONCE_INVALID");}
   if(bytes.Length!=32||Convert.ToBase64String(bytes)!=text||!bytes.Any(b=>b!=0))
    throw new ArgumentException("HANDOFF_NONCE_INVALID");
   return bytes;
  }
 }
}
