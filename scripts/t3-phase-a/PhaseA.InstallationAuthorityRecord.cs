using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Principal;

// Isolated supplied-data parsing/validation only. No filesystem loader, authority
// lease, ACL read/write, claim writer, trusted bootstrap, issuer or dispatch API.
namespace EtherMemories.PhaseA.R16C2 {
 internal sealed class ParsedAuthorityRecord {
  internal readonly string Schema,DeploymentScope,HostBindingId,ExpectedInstallationId,CanonicalRoot,VolumeSerial,FileIndex,ProvisionerSid;
  readonly byte[] raw;
  internal byte[] RawBytes {get{return (byte[])raw.Clone();}}
  internal ParsedAuthorityRecord(string schema,string scope,string host,string installation,string root,string volume,string index,string sid,byte[] bytes){Schema=schema;DeploymentScope=scope;HostBindingId=host;ExpectedInstallationId=installation;CanonicalRoot=root;VolumeSerial=volume;FileIndex=index;ProvisionerSid=sid;raw=(byte[])bytes.Clone();}
 }
 internal static class AuthorityRecordParser {
  internal const int MaxBytes=32768;
  internal static ParsedAuthorityRecord Parse(byte[] input){
   if(input==null||input.Length==0||input.Length>MaxBytes)throw new ArgumentException("AUTHORITY_RECORD_SIZE_INVALID");
   byte[] bytes=(byte[])input.Clone();
   if(bytes.Length>=3&&bytes[0]==0xef&&bytes[1]==0xbb&&bytes[2]==0xbf)throw new ArgumentException("AUTHORITY_RECORD_BOM");
   string text;try{text=new UTF8Encoding(false,true).GetString(bytes);}catch(DecoderFallbackException){throw new ArgumentException("AUTHORITY_RECORD_UTF8_INVALID");}
   if(text.IndexOf('\0')>=0)throw new ArgumentException("AUTHORITY_RECORD_NUL");
   var reader=new Reader(text);var top=reader.Object(0);reader.Finish();
   Fields(top,new string[]{"schema","deploymentScope","hostBindingId","expectedInstallationId","storeBinding","provisionerSid"});
   object store;top.TryGetValue("storeBinding",out store);var binding=store as Dictionary<string,object>;
   Fields(binding,new string[]{"canonicalRoot","volumeSerial","fileIndex"});
   return new ParsedAuthorityRecord(Str(top,"schema"),Str(top,"deploymentScope"),Str(top,"hostBindingId"),Str(top,"expectedInstallationId"),Str(binding,"canonicalRoot"),Str(binding,"volumeSerial"),Str(binding,"fileIndex"),Str(top,"provisionerSid"),bytes);
  }
  static void Fields(Dictionary<string,object> value,string[] names){if(value==null||value.Count!=names.Length)throw new ArgumentException("AUTHORITY_RECORD_FIELDS_INVALID");foreach(string name in names)if(!value.ContainsKey(name))throw new ArgumentException("AUTHORITY_RECORD_FIELDS_INVALID");}
  static string Str(Dictionary<string,object> value,string key){string s=value[key] as string;if(s==null)throw new ArgumentException("AUTHORITY_RECORD_TYPE_INVALID");return s;}
  // Only JSON objects and strings are in the closed schema. Unsupported values
  // reject rather than being coerced by a general-purpose JSON converter.
  sealed class Reader {
   readonly string text;int at;
   internal Reader(string value){text=value;}
   void Space(){while(at<text.Length&&(text[at]==' '||text[at]=='\t'||text[at]=='\r'||text[at]=='\n'))at++;}
   bool Take(char c){Space();if(at<text.Length&&text[at]==c){at++;return true;}return false;}
   void Require(char c){if(!Take(c))throw new ArgumentException("AUTHORITY_RECORD_SYNTAX_INVALID");}
   internal void Finish(){Space();if(at!=text.Length)throw new ArgumentException("AUTHORITY_RECORD_TRAILING_DATA");}
   internal Dictionary<string,object> Object(int depth){
    if(depth>1)throw new ArgumentException("AUTHORITY_RECORD_DEPTH_INVALID");Require('{');var result=new Dictionary<string,object>(StringComparer.Ordinal);
    if(Take('}'))return result;
    while(true){string key=String();if(result.ContainsKey(key))throw new ArgumentException("AUTHORITY_RECORD_DUPLICATE");Require(':');Space();
     object value;if(at<text.Length&&text[at]=='{')value=Object(depth+1);else value=String();
     result.Add(key,value);if(Take('}'))return result;Require(',');
    }
   }
   char Unit(){if(at+4>text.Length)throw new ArgumentException("AUTHORITY_RECORD_ESCAPE_INVALID");int n=0;for(int i=0;i<4;i++){char c=text[at++];int d=c>='0'&&c<='9'?c-'0':c>='a'&&c<='f'?c-'a'+10:c>='A'&&c<='F'?c-'A'+10:-1;if(d<0)throw new ArgumentException("AUTHORITY_RECORD_ESCAPE_INVALID");n=n*16+d;}return (char)n;}
   string String(){
    Require('"');var result=new StringBuilder();bool closed=false;
    while(at<text.Length){char c=text[at++];if(c=='"'){closed=true;break;}if(c<32)throw new ArgumentException("AUTHORITY_RECORD_CONTROL_CHARACTER");
     if(c=='\\'){
      if(at==text.Length)throw new ArgumentException("AUTHORITY_RECORD_ESCAPE_INVALID");char e=text[at++];
      switch(e){case '"':c='"';break;case '\\':c='\\';break;case '/':c='/';break;case 'b':c='\b';break;case 'f':c='\f';break;case 'n':c='\n';break;case 'r':c='\r';break;case 't':c='\t';break;case 'u':c=Unit();break;default:throw new ArgumentException("AUTHORITY_RECORD_ESCAPE_INVALID");}
     }
     if(c=='\0')throw new ArgumentException("AUTHORITY_RECORD_NUL");result.Append(c);
    }
    if(!closed)throw new ArgumentException("AUTHORITY_RECORD_STRING_UNTERMINATED");
    string value=result.ToString();for(int i=0;i<value.Length;i++){char c=value[i];if(Char.IsHighSurrogate(c)){if(i+1>=value.Length||!Char.IsLowSurrogate(value[++i]))throw new ArgumentException("AUTHORITY_RECORD_SURROGATE_INVALID");}else if(Char.IsLowSurrogate(c))throw new ArgumentException("AUTHORITY_RECORD_SURROGATE_INVALID");}
    return value;
   }
  }
 }
 // Deliberately caller-supplied offline associations. This is NOT the approved
 // protected deployment profile or an OS-proven host/store/provisioner identity.
 internal sealed class OfflineDeploymentAssociation {
  internal readonly string HostBindingId,ExpectedInstallationId,CanonicalRoot,VolumeSerial,FileIndex,ProvisionerSid;
  internal OfflineDeploymentAssociation(string host,string installation,string root,string volume,string index,string sid){HostBindingId=host;ExpectedInstallationId=installation;CanonicalRoot=root;VolumeSerial=volume;FileIndex=index;ProvisionerSid=sid;}
 }
 internal sealed class OfflineValidatedAuthorityData {
  internal readonly string EvidenceClass="OFFLINE_SUPPLIED_DATA_UNTRUSTED";
  internal readonly bool AuthorizationVerified=false,ProtectionVerified=false,ObjectIdentityVerified=false;
  internal readonly string HostBindingId,ExpectedInstallationId,CanonicalRoot,VolumeSerial,FileIndex,ProvisionerSid;
  readonly byte[] raw;
  internal byte[] RawBytes {get{return (byte[])raw.Clone();}}
  internal OfflineValidatedAuthorityData(ParsedAuthorityRecord record,string root){HostBindingId=record.HostBindingId;ExpectedInstallationId=record.ExpectedInstallationId;CanonicalRoot=root;VolumeSerial=record.VolumeSerial;FileIndex=record.FileIndex;ProvisionerSid=record.ProvisionerSid;raw=record.RawBytes;}
 }
 internal static class AuthorityRecordValidator {
  static void Hex(string value,int length,bool nonzero){if(value==null||value.Length!=length)throw new ArgumentException("AUTHORITY_IDENTIFIER_INVALID");bool any=false;foreach(char c in value){if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))throw new ArgumentException("AUTHORITY_IDENTIFIER_INVALID");if(c!='0')any=true;}if(nonzero&&!any)throw new ArgumentException("AUTHORITY_IDENTIFIER_ZERO");}
  static void Sid(string value){try{if(String.IsNullOrEmpty(value)||new SecurityIdentifier(value).Value!=value)throw new ArgumentException();}catch(ArgumentException){throw new ArgumentException("AUTHORITY_PROVISIONER_SID_INVALID");}}
  internal static string NormalizeRoot(string path){
   if(String.IsNullOrEmpty(path))throw new ArgumentException("AUTHORITY_ROOT_INVALID");string root=path.Replace('/','\\');
   if(root.Length<4||!((root[0]>='a'&&root[0]<='z')||(root[0]>='A'&&root[0]<='Z'))||root[1]!=':'||root[2]!='\\'||root[root.Length-1]=='\\')throw new ArgumentException("AUTHORITY_ROOT_INVALID");
   foreach(char c in root)if(c<32||c=='"'||c=='<'||c=='>'||c=='|'||c=='?'||c=='*')throw new ArgumentException("AUTHORITY_ROOT_INVALID");
   string[] parts=root.Substring(3).Split('\\');foreach(string part in parts){
    if(part.Length==0||part=="."||part==".."||part.IndexOf(':')>=0||part[part.Length-1]=='.'||part[part.Length-1]==' ')throw new ArgumentException("AUTHORITY_ROOT_INVALID");
    string stem=part.Split('.')[0].ToUpperInvariant();if(stem=="CON"||stem=="PRN"||stem=="AUX"||stem=="NUL"||stem=="CLOCK$"||((stem.StartsWith("COM",StringComparison.Ordinal)||stem.StartsWith("LPT",StringComparison.Ordinal))&&stem.Length==4&&((stem[3]>='1'&&stem[3]<='9')||stem[3]=='\u00b9'||stem[3]=='\u00b2'||stem[3]=='\u00b3')))throw new ArgumentException("AUTHORITY_ROOT_RESERVED_NAME");
   }
   string full;try{full=Path.GetFullPath(root);}catch(Exception e){if(!(e is ArgumentException||e is NotSupportedException||e is PathTooLongException))throw;throw new ArgumentException("AUTHORITY_ROOT_INVALID");}
   if(!String.Equals(root,full,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("AUTHORITY_ROOT_ALIAS");return full;
  }
  internal static OfflineValidatedAuthorityData Validate(ParsedAuthorityRecord record,OfflineDeploymentAssociation association){
   if(record==null||association==null)throw new ArgumentException("DEPLOYMENT_ASSOCIATION_MISSING");
   if(record.Schema!="phasea.installation-authority.v1"||record.DeploymentScope!="SINGLE_HOST_LOCAL_WINDOWS")throw new ArgumentException("AUTHORITY_SCHEMA_UNSUPPORTED");
   Hex(record.HostBindingId,32,true);Hex(record.ExpectedInstallationId,32,true);Hex(record.VolumeSerial,8,false);Hex(record.FileIndex,16,false);Sid(record.ProvisionerSid);
   Hex(association.HostBindingId,32,true);Hex(association.ExpectedInstallationId,32,true);Hex(association.VolumeSerial,8,false);Hex(association.FileIndex,16,false);Sid(association.ProvisionerSid);
   string root=NormalizeRoot(record.CanonicalRoot),expectedRoot=NormalizeRoot(association.CanonicalRoot);
   if(record.HostBindingId!=association.HostBindingId||record.ExpectedInstallationId!=association.ExpectedInstallationId||record.VolumeSerial!=association.VolumeSerial||record.FileIndex!=association.FileIndex||record.ProvisionerSid!=association.ProvisionerSid||!String.Equals(root,expectedRoot,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("DEPLOYMENT_ASSOCIATION_MISMATCH");
   return new OfflineValidatedAuthorityData(record,root);
  }
 }
}
