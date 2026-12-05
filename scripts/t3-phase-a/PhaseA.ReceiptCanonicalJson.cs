using System;
using System.Text;
using System.Globalization;
using System.Collections.Generic;

// Bounded project-specific canonical JSON, not RFC8785. All values remain
// untrusted data. No producer, authority, filesystem or dispatch integration.
namespace EtherMemories.PhaseA.R16C3B {
 internal enum ReceiptKind {Null,String,UInt,Bool,Object,Array}
 internal sealed class ReceiptValue {
  internal readonly ReceiptKind Kind;
  readonly string text;readonly uint number;readonly bool boolean;readonly string[] names;readonly ReceiptValue[] values;
  internal static readonly ReceiptValue Null=new ReceiptValue(ReceiptKind.Null,null,0,false,null,null);
  ReceiptValue(ReceiptKind kind,string s,uint n,bool b,string[] keys,ReceiptValue[] children){Kind=kind;text=s;number=n;boolean=b;names=keys;values=children;}
  internal static ReceiptValue String(string value){if(value==null||value.Length>ReceiptCanonicalJson.MaxBytes)throw new ArgumentException("RECEIPT_STRING_INVALID");return new ReceiptValue(ReceiptKind.String,value,0,false,null,null);}
  internal static ReceiptValue UInt(uint value){return new ReceiptValue(ReceiptKind.UInt,null,value,false,null,null);}
  internal static ReceiptValue Bool(bool value){return new ReceiptValue(ReceiptKind.Bool,null,0,value,null,null);}
  internal static ReceiptValue Object(string[] keys,params ReceiptValue[] children){
   if(keys==null||children==null||keys.Length!=children.Length||keys.Length>ReceiptCanonicalJson.MaxMembers)throw new ArgumentException("RECEIPT_OBJECT_BOUND");var unique=new HashSet<string>(StringComparer.Ordinal);
   for(int i=0;i<keys.Length;i++)if(System.String.IsNullOrEmpty(keys[i])||keys[i].Length>ReceiptCanonicalJson.MaxBytes||!unique.Add(keys[i])||children[i]==null)throw new ArgumentException("RECEIPT_OBJECT_INVALID");
   return new ReceiptValue(ReceiptKind.Object,null,0,false,(string[])keys.Clone(),(ReceiptValue[])children.Clone());
  }
  internal static ReceiptValue Array(params ReceiptValue[] children){if(children==null||children.Length>ReceiptCanonicalJson.MaxArrayItems)throw new ArgumentException("RECEIPT_ARRAY_BOUND");foreach(var v in children)if(v==null)throw new ArgumentException("RECEIPT_VALUE_MISSING");return new ReceiptValue(ReceiptKind.Array,null,0,false,null,(ReceiptValue[])children.Clone());}
  internal int Count {get{if(values==null)throw new ArgumentException("RECEIPT_CONTAINER_REQUIRED");return values.Length;}}
  internal string Name(int i){if(Kind!=ReceiptKind.Object||i<0||i>=names.Length)throw new ArgumentException("RECEIPT_MEMBER_INVALID");return names[i];}
  internal ReceiptValue Get(int i){if(values==null||i<0||i>=values.Length)throw new ArgumentException("RECEIPT_INDEX_INVALID");return values[i];}
  internal ReceiptValue Get(string name){if(Kind!=ReceiptKind.Object)throw new ArgumentException("RECEIPT_OBJECT_REQUIRED");for(int i=0;i<names.Length;i++)if(names[i]==name)return values[i];throw new ArgumentException("RECEIPT_MEMBER_MISSING");}
  internal string AsString(){if(Kind!=ReceiptKind.String)throw new ArgumentException("RECEIPT_STRING_REQUIRED");return text;}
  internal uint AsUInt(){if(Kind!=ReceiptKind.UInt)throw new ArgumentException("RECEIPT_UINT_REQUIRED");return number;}
  internal bool AsBool(){if(Kind!=ReceiptKind.Bool)throw new ArgumentException("RECEIPT_BOOL_REQUIRED");return boolean;}
 }
 internal static class ReceiptCanonicalJson {
  internal const int MaxBytes=1048576,MaxDepth=16,MaxNodes=4096,MaxMembers=32,MaxArrayItems=8;
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  internal static ReceiptValue DecodeOwned(byte[] bytes,out int nodes){
   if(bytes==null||bytes.Length==0||bytes.Length>MaxBytes)throw new ArgumentException("RECEIPT_SIZE_INVALID");
   if(bytes.Length>=3&&bytes[0]==0xef&&bytes[1]==0xbb&&bytes[2]==0xbf)throw new ArgumentException("RECEIPT_BOM");
   string text;try{text=Utf8.GetString(bytes);}catch(DecoderFallbackException){throw new ArgumentException("RECEIPT_UTF8_INVALID");}
   var reader=new Reader(text);var value=reader.Value(0);reader.End();nodes=reader.Nodes;return value;
  }
  internal static byte[] Encode(ReceiptValue value){if(value==null)throw new ArgumentException("RECEIPT_VALUE_MISSING");var w=new Writer();w.Value(value,0);w.Byte(10);return w.Finish();}
  sealed class Reader {
   readonly string text;int at;internal int Nodes;
   internal Reader(string value){text=value;}
   bool Take(char c){if(at<text.Length&&text[at]==c){at++;return true;}return false;}
   void Require(char c){if(!Take(c))throw new ArgumentException("RECEIPT_JSON_SYNTAX");}
   internal void End(){if(at!=text.Length-1||text[at]!='\n')throw new ArgumentException("RECEIPT_FINAL_LF_REQUIRED");}
   internal ReceiptValue Value(int depth){
    if(depth>MaxDepth||++Nodes>MaxNodes||at>=text.Length)throw new ArgumentException("RECEIPT_STRUCTURE_BOUND");char c=text[at];
    if(c=='"')return ReceiptValue.String(String());
    if(c=='{'){
     at++;var names=new List<string>();var values=new List<ReceiptValue>();var unique=new HashSet<string>(StringComparer.Ordinal);
     if(Take('}'))return ReceiptValue.Object(names.ToArray(),values.ToArray());
     while(true){if(names.Count>=MaxMembers)throw new ArgumentException("RECEIPT_OBJECT_BOUND");string key=String();if(!unique.Add(key))throw new ArgumentException("RECEIPT_DUPLICATE_MEMBER");Require(':');names.Add(key);values.Add(Value(depth+1));if(Take('}'))break;Require(',');}
     return ReceiptValue.Object(names.ToArray(),values.ToArray());
    }
    if(c=='['){at++;var values=new List<ReceiptValue>();if(Take(']'))return ReceiptValue.Array(values.ToArray());while(true){if(values.Count>=MaxArrayItems)throw new ArgumentException("RECEIPT_ARRAY_BOUND");values.Add(Value(depth+1));if(Take(']'))break;Require(',');}return ReceiptValue.Array(values.ToArray());}
    if(c>='0'&&c<='9'){int start=at;ulong n=0;while(at<text.Length&&text[at]>='0'&&text[at]<='9'){if(at>start&&text[start]=='0')throw new ArgumentException("RECEIPT_NONCANONICAL_NUMBER");n=n*10+(uint)(text[at++]-'0');if(n>UInt32.MaxValue)throw new ArgumentException("RECEIPT_UINT_OVERFLOW");}return ReceiptValue.UInt((uint)n);}
    if(Literal("true"))return ReceiptValue.Bool(true);if(Literal("false"))return ReceiptValue.Bool(false);if(Literal("null"))return ReceiptValue.Null;throw new ArgumentException("RECEIPT_JSON_VALUE_INVALID");
   }
   bool Literal(string s){if(at+s.Length>text.Length||System.String.CompareOrdinal(text,at,s,0,s.Length)!=0)return false;at+=s.Length;return true;}
   string String(){
    Require('"');int start=at;StringBuilder builder=null;
    while(at<text.Length){char c=text[at++];if(c=='"'){if(builder==null)return text.Substring(start,at-start-1);builder.Append(text,start,at-start-1);return builder.ToString();}
     if(c<32)throw new ArgumentException("RECEIPT_STRING_CONTROL");
     if(c=='\\'){if(builder==null)builder=new StringBuilder();builder.Append(text,start,at-start-1);if(at==text.Length||(text[at]!='"'&&text[at]!='\\'))throw new ArgumentException("RECEIPT_NONCANONICAL_ESCAPE");builder.Append(text[at++]);start=at;}
    }throw new ArgumentException("RECEIPT_STRING_UNTERMINATED");
   }
  }
  sealed class Writer {
   byte[] buffer=new byte[4096];int used,nodes;
   void Room(int n){if(n<0||n>MaxBytes-used)throw new ArgumentException("RECEIPT_SIZE_INVALID");int need=used+n;if(need>buffer.Length){int size=buffer.Length;while(size<need)size=Math.Min(MaxBytes,size*2);Array.Resize(ref buffer,size);}}
   internal void Byte(byte b){Room(1);buffer[used++]=b;}
   void Raw(byte[] bytes){Room(bytes.Length);Buffer.BlockCopy(bytes,0,buffer,used,bytes.Length);used+=bytes.Length;}
   void String(string s){
    int count;try{count=Utf8.GetByteCount(s);}catch(EncoderFallbackException){throw new ArgumentException("RECEIPT_SURROGATE_INVALID");}int escapes=0;foreach(char c in s){if(c<32)throw new ArgumentException("RECEIPT_STRING_CONTROL");if(c=='"'||c=='\\')escapes++;}Room(count+escapes+2);
    byte[] bytes=Utf8.GetBytes(s);Byte(34);foreach(byte b in bytes){if(b==34||b==92)Byte(92);Byte(b);}Byte(34);
   }
   internal void Value(ReceiptValue v,int depth){
    if(depth>MaxDepth||++nodes>MaxNodes)throw new ArgumentException("RECEIPT_STRUCTURE_BOUND");
    switch(v.Kind){
     case ReceiptKind.Null:Raw(new byte[]{110,117,108,108});return;
     case ReceiptKind.Bool:Raw(v.AsBool()?new byte[]{116,114,117,101}:new byte[]{102,97,108,115,101});return;
     case ReceiptKind.UInt:Raw(Utf8.GetBytes(v.AsUInt().ToString(CultureInfo.InvariantCulture)));return;
     case ReceiptKind.String:String(v.AsString());return;
     case ReceiptKind.Object:case ReceiptKind.Array:
      bool obj=v.Kind==ReceiptKind.Object;Byte(obj?(byte)123:(byte)91);for(int i=0;i<v.Count;i++){if(i>0)Byte(44);if(obj){String(v.Name(i));Byte(58);}Value(v.Get(i),depth+1);}Byte(obj?(byte)125:(byte)93);return;
     default:throw new ArgumentException("RECEIPT_KIND_INVALID");
    }
   }
   internal byte[] Finish(){var bytes=new byte[used];Buffer.BlockCopy(buffer,0,bytes,0,used);return bytes;}
  }
 }
}
