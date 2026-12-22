using System;
using System.Globalization;
using System.Security.Principal;
using System.Security.AccessControl;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C2;

// Closed-schema consistency of supplied offline data only. No authentic producer,
// authority lease, coordinator port/bridge, native acquisition or dispatch path.
namespace EtherMemories.PhaseA.R16C3B {
 internal sealed class OfflineReceipt {
  internal readonly string EvidenceClass="OFFLINE_RECEIPT_FORMAT_UNTRUSTED",Schema,ObservationState;
  internal readonly bool AuthorityVerified=false,AuthenticProducerVerified=false,CanDispatch=false;
  internal readonly ReceiptValue Root;
  internal readonly int ParsedNodes;
  readonly byte[] canonical;
  internal byte[] CanonicalBytes {get{return (byte[])canonical.Clone();}}
  private OfflineReceipt(ReceiptValue root,byte[] owned,int nodes){if(root==null||owned==null||owned.Length==0||owned.Length>ReceiptCanonicalJson.MaxBytes||nodes<0||nodes>ReceiptCanonicalJson.MaxNodes)throw new ArgumentException("RECEIPT_REPRESENTATION_BOUND");Root=root;canonical=(byte[])owned.Clone();ParsedNodes=nodes;Schema=root.Get("schema").AsString();ObservationState=root.Get("observationState").AsString();}
  internal static OfflineReceipt FromUntrustedValue(ReceiptValue root){OfflineReceiptFormats.Validate(root);return new OfflineReceipt(root,ReceiptCanonicalJson.Encode(root),0);}
  internal static OfflineReceipt Parse(byte[] input){
   if(input==null||input.Length==0||input.Length>ReceiptCanonicalJson.MaxBytes)throw new ArgumentException("RECEIPT_SIZE_INVALID");
   byte[] snapshot=(byte[])input.Clone();int nodes;var root=ReceiptCanonicalJson.DecodeOwned(snapshot,out nodes);OfflineReceiptFormats.Validate(root);byte[] encoded=ReceiptCanonicalJson.Encode(root);
   if(snapshot.Length!=encoded.Length)throw new ArgumentException("RECEIPT_NONCANONICAL_BYTES");for(int i=0;i<snapshot.Length;i++)if(snapshot[i]!=encoded[i])throw new ArgumentException("RECEIPT_NONCANONICAL_BYTES");return new OfflineReceipt(root,snapshot,nodes);
  }
 }
 internal static class OfflineReceiptFormats {
  internal const string FixtureSchema="phasea.fixture-binding.receipt.v1",AcquisitionSchema="phasea.acquisition-binding.receipt.v1";
  static readonly string[] Inventory={"protected/original.bin","protected/committed.bin","protected/rejected.bin","protected/original.bin.renamed","control/original.bin","protected/witness-authorized.bin","control/witness-permissive.bin","control/original.bin.renamed"};
  internal static OfflineReceipt FromUntrustedValue(ReceiptValue root){return OfflineReceipt.FromUntrustedValue(root);}
  internal static byte[] Serialize(ReceiptValue root){Validate(root);return ReceiptCanonicalJson.Encode(root);}
  internal static OfflineReceipt Parse(byte[] input){return OfflineReceipt.Parse(input);}
  static void Fields(ReceiptValue value,string csv){string[] expected=csv.Split(',');if(value==null||value.Kind!=ReceiptKind.Object||value.Count!=expected.Length)throw new ArgumentException("RECEIPT_FIELDS_INVALID");for(int i=0;i<expected.Length;i++)if(value.Name(i)!=expected[i])throw new ArgumentException("RECEIPT_MEMBER_ORDER_OR_NAME_INVALID");}
  static string Str(ReceiptValue v){return v.AsString();}
  static void Hex(ReceiptValue v,int n,bool nonzero){string s=Str(v);if(s.Length!=n)throw new ArgumentException("RECEIPT_HEX_LENGTH");bool any=false;foreach(char c in s){if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new ArgumentException("RECEIPT_HEX_INVALID");if(c!='0')any=true;}if(nonzero&&!any)throw new ArgumentException("RECEIPT_ZERO_IDENTIFIER");}
  static ulong Decimal(ReceiptValue v,ulong max){string s=Str(v);if(s.Length==0||s.Length>20||(s.Length>1&&s[0]=='0'))throw new ArgumentException("RECEIPT_DECIMAL_INVALID");foreach(char c in s)if(c<'0'||c>'9')throw new ArgumentException("RECEIPT_DECIMAL_INVALID");ulong n;if(!UInt64.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out n)||n>max)throw new ArgumentException("RECEIPT_DECIMAL_OVERFLOW");return n;}
  static void Sid(ReceiptValue v){string s=Str(v);try{if(s.Length>256||new SecurityIdentifier(s).Value!=s)throw new ArgumentException();}catch(ArgumentException){throw new ArgumentException("RECEIPT_SID_INVALID");}}
  static void Utc(ReceiptValue v){string s=Str(v);DateTime t;if(!DateTime.TryParseExact(s,"yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out t)||t.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",CultureInfo.InvariantCulture)!=s)throw new ArgumentException("RECEIPT_UTC_INVALID");}
  static void Sd(ReceiptValue v){
   string s=Str(v);if(s.Length<28||s.Length>87384)throw new ArgumentException("RECEIPT_SD_BOUND");byte[] bytes;try{bytes=Convert.FromBase64String(s);}catch(FormatException){throw new ArgumentException("RECEIPT_SD_BASE64");}
   if(bytes.Length<20||bytes.Length>65536||Convert.ToBase64String(bytes)!=s)throw new ArgumentException("RECEIPT_SD_CANONICAL");
   try{var sd=new RawSecurityDescriptor(bytes,0);if((sd.ControlFlags&ControlFlags.SelfRelative)==0)throw new ArgumentException();}catch(ArgumentException){throw new ArgumentException("RECEIPT_SD_STRUCTURE");}
  }
  static Scenario Association(ReceiptValue a){
   Fields(a,"installation,hostBindingId,experiment,attempt,controllerRun,sessionId,reservationId,scenario,workerSha256,authoritySha256");for(int i=0;i<7;i++)Hex(a.Get(i),32,true);for(int i=8;i<10;i++)Hex(a.Get(i),64,true);
   Scenario scenario;string name=Str(a.Get("scenario"));if(!Enum.TryParse<Scenario>(name,false,out scenario)||scenario.ToString()!=name)throw new ArgumentException("RECEIPT_SCENARIO_INVALID");OperationProtocolV2.OperationOf(scenario);return scenario;
  }
  static bool Clock(ReceiptValue c){
   Fields(c,"domainId,frequency,reservationTick,observationStartTick,observationEndTick,effectiveDeadlineTick");Hex(c.Get(0),32,true);if(Decimal(c.Get(1),Int64.MaxValue)==0)throw new ArgumentException("RECEIPT_CLOCK_FREQUENCY");ulong reserved=Decimal(c.Get(2),Int64.MaxValue);Decimal(c.Get(5),Int64.MaxValue);
   bool start=c.Get(3).Kind!=ReceiptKind.Null,end=c.Get(4).Kind!=ReceiptKind.Null;ulong first=0,last=0;
   if(start){first=Decimal(c.Get(3),Int64.MaxValue);if(first<reserved)throw new ArgumentException("RECEIPT_CLOCK_ORDER");}if(end){last=Decimal(c.Get(4),Int64.MaxValue);if(last<reserved||(start&&last<first))throw new ArgumentException("RECEIPT_CLOCK_ORDER");}return start&&end;
  }
  sealed class Stats {internal int Observed,Missing;}
  static bool Obs(ReceiptValue o,Stats stats,Action<ReceiptValue> validate,bool notApplicable){
   Fields(o,"state,value,win32Error,reason");string state=Str(o.Get(0)),reason=Str(o.Get(3));ReceiptValue value=o.Get(1),error=o.Get(2);if(error.Kind!=ReceiptKind.Null)error.AsUInt();
   if(state=="OBSERVED"){if(value.Kind==ReceiptKind.Null||reason!="NONE")throw new ArgumentException("RECEIPT_OBSERVED_INVALID");validate(value);stats.Observed++;return true;}
   if(value.Kind!=ReceiptKind.Null)throw new ArgumentException("RECEIPT_UNKNOWN_VALUE_FABRICATED");
   if(state=="UNAVAILABLE"){
    if(error.Kind!=ReceiptKind.Null)throw new ArgumentException("RECEIPT_UNAVAILABLE_ERROR");
    if(reason=="NOT_APPLICABLE"){if(!notApplicable)throw new ArgumentException("RECEIPT_INAPPLICABILITY_UNPROVEN");return false;}
    if(reason!="NOT_OBSERVED"&&reason!="DEPENDENCY_MISSING")throw new ArgumentException("RECEIPT_UNAVAILABLE_REASON");
   }else if(state=="FAILED"){if(reason!="API_ERROR"&&reason!="CONTEXT_CHANGED"&&reason!="DEADLINE_EXPIRED"&&reason!="SIZE_LIMIT"&&reason!="UNSUPPORTED_ENTRY")throw new ArgumentException("RECEIPT_FAILED_REASON");}else throw new ArgumentException("RECEIPT_OBSERVATION_STATE");
   stats.Missing++;return false;
  }
  static void Bool(ReceiptValue v){v.AsBool();}static void U32(ReceiptValue v){v.AsUInt();}static void Pid(ReceiptValue v){uint n=v.AsUInt();if(n==0||n>Int32.MaxValue)throw new ArgumentException("RECEIPT_PID_RANGE");}
  static void Identity(ReceiptValue value){Fields(value,"volumeSerial,fileIndex,attributes,links");Hex(value.Get(0),8,false);Hex(value.Get(1),16,false);Hex(value.Get(2),8,false);value.Get(3).AsUInt();}
  static bool Presence(ReceiptValue value,Stats stats){bool observed=Obs(value,stats,Bool,false);return observed&&!value.Get("value").AsBool();}
  static void Directory(ReceiptValue d,Stats stats){Fields(d,"presence,identity,securityDescriptor");bool absent=Presence(d.Get(0),stats);Obs(d.Get(1),stats,Identity,absent);Obs(d.Get(2),stats,Sd,absent);}
  static void Fixture(ReceiptValue facts,Stats stats){
   Fields(facts,"rootPath,rootDirectory,protectedDirectory,controlDirectory,entries");string path=Str(facts.Get(0));if(AuthorityRecordValidator.NormalizeRoot(path)!=path)throw new ArgumentException("RECEIPT_ROOT_NOT_NORMALIZED");for(int i=1;i<4;i++)Directory(facts.Get(i),stats);
   var entries=facts.Get(4);if(entries.Kind!=ReceiptKind.Array||entries.Count!=Inventory.Length)throw new ArgumentException("RECEIPT_INVENTORY_INVALID");
   for(int i=0;i<Inventory.Length;i++){
    var entry=entries.Get(i);Fields(entry,"logicalName,presence,identity,length,verificationReadDigest,securityDescriptor");if(Str(entry.Get(0))!=Inventory[i])throw new ArgumentException("RECEIPT_LOGICAL_NAME_INVALID");bool absent=Presence(entry.Get(1),stats);bool observed=Obs(entry.Get(2),stats,Identity,absent);
    bool directory=observed&&(UInt32.Parse(Str(entry.Get(2).Get("value").Get("attributes")),NumberStyles.HexNumber,CultureInfo.InvariantCulture)&16)!=0;
    Obs(entry.Get(3),stats,v=>{Decimal(v,UInt64.MaxValue);},absent);Obs(entry.Get(4),stats,v=>Hex(v,64,false),absent||directory);Obs(entry.Get(5),stats,Sd,absent);
   }
  }
  static void ChildIdentity(ReceiptValue v,Stats stats){Fields(v,"pid,createdAtUtc");Obs(v.Get(0),stats,Pid,false);Obs(v.Get(1),stats,Utc,false);}
  static void Token(ReceiptValue v,Stats stats,bool child){
   string names="sid,primary,admin,elevated,standard,tokenId,authenticationId,modifiedId";Fields(v,child?"pid,createdAtUtc,"+names:names);int at=0;if(child){Obs(v.Get(at++),stats,Pid,false);Obs(v.Get(at++),stats,Utc,false);}Obs(v.Get(at++),stats,Sid,false);for(int i=0;i<4;i++)Obs(v.Get(at++),stats,Bool,false);for(int i=0;i<3;i++)Obs(v.Get(at++),stats,x=>Hex(x,16,false),false);
  }
  static void Acquisition(ReceiptValue f,Stats stats,Scenario scenario){
   Fields(f,"phase,role,expectedAccountSid,ownerRef,launcherRef,tokenOwnerRef,jobOwnerRef,requestedCreationFlags,resumeInvoked,childIdentity,launchTokenBefore,launchTokenAfter,childTokenFirst,childTokenSecond,childTokenFinal,contained");
   bool broker=scenario==Scenario.READ_PROTECTED_AUTHORIZED||scenario==Scenario.CREATE_COMMITTED_AUTHORIZED||scenario==Scenario.READ_COMMITTED_AUTHORIZED||scenario==Scenario.OVERWRITE_PROTECTED_AUTHORIZED_CONTROL||scenario==Scenario.CREATE_AUTHORIZED_PROBE;
   if(Str(f.Get(0))!="PRE_DISPATCH"||Str(f.Get(1))!=(broker?"broker":"legacy"))throw new ArgumentException("RECEIPT_PHASE_OR_ROLE");Sid(f.Get(2));for(int i=3;i<7;i++)Hex(f.Get(i),32,true);
   Obs(f.Get(7),stats,v=>Hex(v,8,false),false);Obs(f.Get(8),stats,Bool,false);ChildIdentity(f.Get(9),stats);Token(f.Get(10),stats,false);Token(f.Get(11),stats,false);for(int i=12;i<15;i++)Token(f.Get(i),stats,true);Obs(f.Get(15),stats,Bool,false);
  }
  internal static void Validate(ReceiptValue root){
   Fields(root,"schema,receiptId,managerEpoch,association,clock,observationState,facts");string schema=Str(root.Get(0));Hex(root.Get(1),32,true);Hex(root.Get(2),32,true);Scenario scenario=Association(root.Get(3));bool times=Clock(root.Get(4));var stats=new Stats();
   if(schema==FixtureSchema)Fixture(root.Get(6),stats);else if(schema==AcquisitionSchema)Acquisition(root.Get(6),stats,scenario);else throw new ArgumentException("RECEIPT_SCHEMA_UNSUPPORTED");
   string expected=stats.Observed==0?"FAILED":stats.Missing==0&&times?"COMPLETE":"PARTIAL";if(Str(root.Get(5))!=expected)throw new ArgumentException("RECEIPT_DECLARED_STATE_INCONSISTENT");
  }
  static bool Same(ReceiptValue a,ReceiptValue b){if(a.Kind!=b.Kind)return false;switch(a.Kind){case ReceiptKind.Null:return true;case ReceiptKind.String:return a.AsString()==b.AsString();case ReceiptKind.UInt:return a.AsUInt()==b.AsUInt();case ReceiptKind.Bool:return a.AsBool()==b.AsBool();default:if(a.Count!=b.Count)return false;for(int i=0;i<a.Count;i++)if((a.Kind==ReceiptKind.Object&&a.Name(i)!=b.Name(i))||!Same(a.Get(i),b.Get(i)))return false;return true;}}
  internal static void RequireSuppliedAssociation(OfflineReceipt receipt,ReceiptValue association,string managerEpoch,ReceiptValue clock){
   if(receipt==null)throw new ArgumentException("RECEIPT_MISSING");Association(association);Hex(ReceiptValue.String(managerEpoch),32,true);Clock(clock);
   if(!Same(receipt.Root.Get("association"),association)||receipt.Root.Get("managerEpoch").AsString()!=managerEpoch)throw new ArgumentException("RECEIPT_SUPPLIED_ASSOCIATION_MISMATCH");var actual=receipt.Root.Get("clock");foreach(int i in new[]{0,1,2,5})if(!Same(actual.Get(i),clock.Get(i)))throw new ArgumentException("RECEIPT_SUPPLIED_CLOCK_MISMATCH");
  }
  internal static void RequireSameSuppliedContext(OfflineReceipt fixture,OfflineReceipt acquisition){if(fixture==null||acquisition==null||fixture.Schema!=FixtureSchema||acquisition.Schema!=AcquisitionSchema)throw new ArgumentException("RECEIPT_PAIR_INVALID");RequireSuppliedAssociation(acquisition,fixture.Root.Get("association"),fixture.Root.Get("managerEpoch").AsString(),fixture.Root.Get("clock"));}
 }
}
