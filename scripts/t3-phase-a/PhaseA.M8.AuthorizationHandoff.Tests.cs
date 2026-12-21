using System;
using System.Linq;
using System.Text;
using EtherMemories.PhaseA.R16B;
using EtherMemories.PhaseA.R16C3B;

namespace EtherMemories.PhaseA.M8 {
 public static class AuthorizationHandoffTests {
  static readonly string[] RootFields={"schema","association","child","childChallenge","clock"};
  static readonly string[] AssociationFields={
   "installation","hostBindingId","experiment","attempt","controllerRun","sessionId","reservationId","scenario",
   "workerSha256","authoritySha256","epochId","sourceId","recordId","clockDomainId","nonce","v2ContextDigest",
   "claimSha256","fixtureReceiptSha256","acquisitionReceiptSha256","profileSha256","setupPermitRef","budgetMs"
  };
  static string Id(char value){return new string(value,32);}
  static string Hash(byte value){return new string('0',62)+value.ToString("x2");}
  static byte[] Digest(byte value){var data=new byte[32];data[31]=value;return data;}
  static ReceiptValue Str(string value){return ReceiptValue.String(value);}
  static ReceiptValue B64(byte value){return Str(Convert.ToBase64String(Digest(value)));}
  static ReceiptValue Build(byte worker=1,byte fixture=2,byte acquisition=3,char experiment='b'){
   Scenario scenario=Scenario.READ_PROTECTED_AUTHORIZED;
   byte[] digest=OperationProtocolV2.ComputeContextDigest(scenario,Id('a'),Id(experiment),Id('c'),Id('d'),1000,
    Digest(worker),Digest(fixture),Digest(acquisition),Digest(4));
   string context=BitConverter.ToString(digest).Replace("-","").ToLowerInvariant();
   var association=ReceiptValue.Object(AssociationFields,Str(Id('a')),Str(Id('e')),Str(Id(experiment)),Str(Id('c')),
    Str(Id('d')),Str(Id('f')),Str(Id('1')),Str(scenario.ToString()),Str(Hash(worker)),Str(Hash(5)),
    Str(Id('2')),Str(Id('3')),Str(Id('4')),Str(Id('5')),B64(4),Str(context),Str(Hash(6)),Str(Hash(fixture)),
    Str(Hash(acquisition)),Str(Hash(7)),Str(Id('6')),ReceiptValue.UInt(1000));
   var child=ReceiptValue.Object(new[]{"pid","createdAtUtc","sid","tokenId","authenticationId","modifiedId"},
    ReceiptValue.UInt(120),Str("2026-12-13T00:00:00.0000000Z"),Str("S-1-5-18"),
    Str("0000000000000001"),Str("00000000000003e7"),Str("0000000000000002"));
   var clock=ReceiptValue.Object(new[]{"frequency","reservationTick","effectiveDeadlineTick"},
    Str("10000000"),Str("659483850000"),Str("659493850000"));
   return ReceiptValue.Object(RootFields,Str("phasea.m8.authorization-handoff.v1"),association,child,B64(9),clock);
  }
  static ReceiptValue Replace(ReceiptValue root,string key,ReceiptValue value){
   int[] entries=Enumerable.Range(0,root.Count).ToArray();
   return ReceiptValue.Object(entries.Select(root.Name).ToArray(),entries.Select(i=>root.Name(i)==key?value:root.Get(i)).ToArray());
  }
  static ReceiptValue In(ReceiptValue root,string section,string field,ReceiptValue value){
   return Replace(root,section,Replace(root.Get(section),field,value));
  }
  static void Need(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
  static void Reject(Action attempt,string name){
   try{attempt();}catch(ArgumentException){return;}
   throw new InvalidOperationException("CP01_ACCEPTED_"+name);
  }

  public static void Run(){
   var root=Build();
   byte[] canonical=ReceiptCanonicalJson.Encode(root);
   var expected=UntrustedAuthorizationHandoff.FromUntrustedValue(root);
   var parsed=UntrustedAuthorizationHandoff.Parse(canonical);
   parsed.RequireSameBinding(expected);
   Need(parsed.CanonicalBytes.SequenceEqual(canonical),"CP01_CANONICAL_ROUND_TRIP");
   canonical[0]=0;
   parsed.CanonicalBytes[0]=0;
   Need(parsed.CanonicalBytes[0]=='{',"CP01_CALLER_MUTATED_RETAINED_BYTES");
   canonical=ReceiptCanonicalJson.Encode(root);
   var q=parsed.Request;
   var reference=new WireRequest(Scenario.READ_PROTECTED_AUTHORIZED,Id('a'),Id('b'),Id('c'),Id('d'),
    OperationProtocolV2.ComputeContextDigest(Scenario.READ_PROTECTED_AUTHORIZED,Id('a'),Id('b'),Id('c'),Id('d'),1000,
     Digest(1),Digest(2),Digest(3),Digest(4)),1000);
   Need(OperationProtocolV2.EncodeRequest(q).SequenceEqual(OperationProtocolV2.EncodeRequest(reference)),"CP01_CHANGED_V2_CORRELATION");

   Func<byte[],UntrustedAuthorizationHandoff> parse=UntrustedAuthorizationHandoff.Parse;
   Reject(()=>parse(null),"NULL");
   Reject(()=>parse(new byte[0]),"EMPTY");
   Reject(()=>parse(new byte[4097]),"OVERSIZED");
   for(int size=1;size<canonical.Length;size++){
    int count=size;
    Reject(()=>parse(canonical.Take(count).ToArray()),"TRUNCATED_"+size);
   }
   string json=Encoding.UTF8.GetString(canonical);
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("{\"schema\":","{\"schema\":\"duplicate\",\"schema\":"))),"DUPLICATE_ROOT");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("{\"pid\":","{\"pid\":17,\"pid\":"))),"DUPLICATE_CHILD");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("\"pid\":120","\"pid\":0120"))),"NONCANONICAL_NUMBER");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("phasea.m8.","phasea.\\u006d8."))),"ESCAPED_LITERAL");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("\n","\r\n"))),"CRLF");
   Reject(()=>parse(Encoding.UTF8.GetBytes(" "+json)),"WHITESPACE");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json+"x")),"TRAILING");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("\"schema\"", "\"authorized\":true,\"schema\""))),"APPROVAL_FLAG");
   Reject(()=>parse(Encoding.UTF8.GetBytes(json.Replace("\"schema\"", "\"key\":\"caller-key\",\"schema\""))),"CALLER_KEY");
   var a=root.Get("association");
   int[] reverse=Enumerable.Range(0,a.Count).Reverse().ToArray();
   var reordered=Replace(root,"association",ReceiptValue.Object(reverse.Select(a.Name).ToArray(),reverse.Select(a.Get).ToArray()));
   Reject(()=>parse(ReceiptCanonicalJson.Encode(reordered)),"FIELD_ORDER");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"association","v2ContextDigest",Str(Hash(11))))),"V2_DIGEST_MISMATCH");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"association","workerSha256",Str(Hash(11))))),"INCONSISTENT_WORKER_DIGEST");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"association","budgetMs",ReceiptValue.UInt(60001)))),"BUDGET_RANGE");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"clock","frequency",Str("0")))),"ZERO_CLOCK_FREQUENCY");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"clock","effectiveDeadlineTick",Str("659483850000")))),"ZERO_WINDOW");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"clock","effectiveDeadlineTick",Str("659493850001")))),"EXTENDED_WINDOW");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"clock","reservationTick",Str("9223372036854775808")))),"CLOCK_OVERFLOW");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"clock","reservationTick",Str("0659483850000")))),"PADDED_TICK");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"child","pid",ReceiptValue.UInt(0)))),"PID_ZERO");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"child","createdAtUtc",Str("2026-12-13T00:00:00Z")))),"CREATION_TIME_SHAPE");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(In(root,"child","sid",Str("S-1-5-018")))),"SID_ALIAS");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(Replace(root,"childChallenge",B64(0)))),"ZERO_CHALLENGE");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(Replace(root,"childChallenge",B64(4)))),"NONCE_AS_CHALLENGE");
   Reject(()=>parse(ReceiptCanonicalJson.Encode(Replace(root,"childChallenge",Str(Convert.ToBase64String(Digest(9))+" ")))),"NONCANONICAL_BASE64");

   foreach(string field in new[]{"hostBindingId","sessionId","reservationId","epochId","sourceId","recordId","clockDomainId","setupPermitRef"}){
    var changed=parse(ReceiptCanonicalJson.Encode(In(root,"association",field,Str(Id('9')))));
    Reject(()=>changed.RequireSameBinding(expected),"SUBSTITUTED_"+field);
   }
   foreach(string field in new[]{"authoritySha256","claimSha256","profileSha256"}){
    var changed=parse(ReceiptCanonicalJson.Encode(In(root,"association",field,Str(Hash(11)))));
    Reject(()=>changed.RequireSameBinding(expected),"SUBSTITUTED_"+field);
   }
   foreach(var other in new[]{Build(worker:8),Build(fixture:8),Build(acquisition:8),Build(experiment:'9'),
    In(root,"child","pid",ReceiptValue.UInt(121)),In(root,"child","tokenId",Str("0000000000000004")),
    Replace(root,"childChallenge",B64(10)),In(root,"clock","effectiveDeadlineTick",Str("659493849999"))}){
    var changed=parse(ReceiptCanonicalJson.Encode(other));
    Reject(()=>changed.RequireSameBinding(expected),"SELF_CONSISTENT_SUBSTITUTION");
   }
   Reject(()=>parsed.RequireSameBinding(null),"MISSING_EXPECTED_BINDING");
   Need(UntrustedAuthorizationHandoff.EvidenceClass=="UNTRUSTED_AUTHORIZATION_HANDOFF",
    "CP01_PARSE_PROMOTED_TO_AUTHORITY");
   Console.WriteLine("PASS CP-01 canonical untrusted handoff, v2 correlation, malformed inputs and substituted bindings");
  }
 }
}
