using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using EtherMemories.PhaseA.R16C3B;

// Candidate accounting for an explicit shared disposable experiment scope.
// No installation authority, production coordinator, eviction or heap bound.
namespace EtherMemories.PhaseA.M3 {
 internal sealed class M3AccountingSnapshot {
  internal int Active,Seen,PendingAndCompleted;internal long ChargedBytes,EncodedRetainedBytes,CopyBytes,ObservationReservationBytes,OriginalSourceReservationBytes;internal bool ParseBusy;
 }
 internal sealed class M3OfflineAccounting {
  internal const int IndividualBytes=1048576,PairBytes=2097152,CapacityBytes=16777216;
  internal readonly object Gate=new object();readonly Dictionary<object,M3ReceiptTicket> tickets=new Dictionary<object,M3ReceiptTicket>(new References());
  long charged,encoded,copies,observations,sources;int active;bool parsing;
  sealed class References:IEqualityComparer<object>{public new bool Equals(object a,object b){return Object.ReferenceEquals(a,b);}public int GetHashCode(object o){return RuntimeHelpers.GetHashCode(o);}}
  internal M3ReceiptTicket Reserve(object original){lock(Gate){if(original==null||tickets.ContainsKey(original)||active>=32||tickets.Count>=128||charged>CapacityBytes-PairBytes)throw new InvalidOperationException("M3_OFFLINE_CAPACITY_UNAVAILABLE");var t=new M3ReceiptTicket(this);tickets.Add(original,t);charged+=PairBytes;active++;return t;}}
  internal M3AccountingSnapshot Snapshot(){lock(Gate)return new M3AccountingSnapshot{Active=active,Seen=tickets.Count,PendingAndCompleted=tickets.Count,ChargedBytes=charged,EncodedRetainedBytes=encoded,CopyBytes=copies,ObservationReservationBytes=observations,OriginalSourceReservationBytes=sources,ParseBusy=parsing};}
  internal void ChargeSource(int length){long bytes=2L*length+IndividualBytes;Charge(bytes);sources+=bytes;}
  internal void ChargeFixedObservation(){Charge(IndividualBytes);observations+=IndividualBytes;}
  internal void Charge(long bytes){if(bytes<0||bytes>CapacityBytes||charged>CapacityBytes-bytes)throw new InvalidOperationException("M3_OFFLINE_BYTE_CAPACITY_UNAVAILABLE");charged+=bytes;}
  internal void ReturnTransient(long bytes){charged-=bytes;}
  internal void Adopted(int length){charged+=2L*length-PairBytes;encoded+=length;}
  internal void CopyCharge(int n){Charge(n);copies+=n;}internal void CopyReturned(int n){charged-=n;copies-=n;}
  internal void Completed(){active--;}
  internal M3ParseLease BeginParse(M3ReceiptTicket ticket){lock(Gate){if(ticket==null||!Object.ReferenceEquals(ticket.Pool,this)||!ticket.Adopted||parsing)throw new InvalidOperationException("M3_OFFLINE_PARSE_UNAVAILABLE");Charge(3L*IndividualBytes);parsing=true;return new M3ParseLease(this,ticket);}}
  internal void EndParse(){lock(Gate){parsing=false;charged-=3L*IndividualBytes;}}
  internal M3EvidenceWork BeginEvidenceWork(long maximum){lock(Gate){if(parsing||maximum<1)throw new InvalidOperationException("M7_SHARED_PARSE_OR_IO_CAPACITY_UNAVAILABLE");Charge(maximum);parsing=true;return new M3EvidenceWork(this,maximum);}}
  internal void EndEvidenceWork(long reserved,long retained,bool completed){lock(Gate){if(completed){if(retained<0||retained>reserved)throw new InvalidOperationException("M7_RETENTION_ACCOUNTING_INVALID");charged-=reserved-retained;}parsing=false;}}
 }
 internal sealed class M3EvidenceWork:IDisposable {
  readonly M3OfflineAccounting owner;readonly long reserved;long retained;bool completed,disposed;
  internal M3EvidenceWork(M3OfflineAccounting owner,long reserved){this.owner=owner;this.reserved=reserved;}
  internal void Complete(long bytes){if(disposed||completed||bytes<0||bytes>reserved)throw new InvalidOperationException("M7_RETENTION_ACCOUNTING_INVALID");retained=bytes;completed=true;}
  public void Dispose(){if(disposed)return;disposed=true;owner.EndEvidenceWork(reserved,retained,completed);} // Uncertain allocations remain charged.
 }
 internal sealed class M3ReceiptTicket {
  internal readonly M3OfflineAccounting Pool;byte[] fixture,acquisition;bool attempted,complete,fixtureCopy,acquisitionCopy,sourceAttempted;int fixedObservations;
  // Original M3-owned bytes become one immutable source string. Charge a UTF16
  // upper bound plus one fixed reference/result envelope before allocation.
  // Retain the charge on allocation uncertainty and after cleanup; no eviction.
  internal string RetainOriginalSource(){lock(Pool.Gate){if(!Adopted||complete||sourceAttempted)throw new InvalidOperationException("M5_SOURCE_RESERVATION_UNAVAILABLE");sourceAttempted=true;Pool.ChargeSource(acquisition.Length);return System.Text.Encoding.UTF8.GetString(acquisition);}}
  internal void ReserveFixedObservation(){lock(Pool.Gate){if(!Adopted||complete||fixedObservations>=4)throw new InvalidOperationException("M4_OBSERVATION_CAPACITY_UNAVAILABLE");Pool.ChargeFixedObservation();fixedObservations++;}}
  internal bool Adopted{get{return fixture!=null&&acquisition!=null;}}
  internal M3ReceiptTicket(M3OfflineAccounting pool){Pool=pool;}
  internal void Adopt(OfflineReceipt first,OfflineReceipt second){lock(Pool.Gate){if(attempted||first==null||second==null)throw new InvalidOperationException("M3_OFFLINE_RECEIPTS_UNAVAILABLE");attempted=true;
   // Charge the two maximum defensive copies before invoking clone getters.
   // The pair reservation already covers the existing M2 canonical bytes.
   Pool.Charge(M3OfflineAccounting.PairBytes);bool success=false;
   try{fixture=first.CanonicalBytes;acquisition=second.CanonicalBytes;if(fixture.Length<1||acquisition.Length<1||fixture.Length>M3OfflineAccounting.IndividualBytes||acquisition.Length>M3OfflineAccounting.IndividualBytes)throw new InvalidOperationException("M3_OFFLINE_RECEIPT_OVERSIZE");Pool.Adopted(fixture.Length+acquisition.Length);success=true;}
   finally{if(success)Pool.ReturnTransient(M3OfflineAccounting.PairBytes);} // Uncertain failed allocations remain conservatively reserved.
  }}
  internal M3CopyLease CopyFixture(){return Copy(true);}internal M3CopyLease CopyAcquisition(){return Copy(false);}
  M3CopyLease Copy(bool first){lock(Pool.Gate){if(!Adopted||(first?fixtureCopy:acquisitionCopy))throw new InvalidOperationException("M3_OFFLINE_COPY_UNAVAILABLE");byte[] source=first?fixture:acquisition;Pool.CopyCharge(source.Length);try{var owned=(byte[])source.Clone();if(first)fixtureCopy=true;else acquisitionCopy=true;return new M3CopyLease(this,owned,first);}catch{Pool.CopyReturned(source.Length);throw;}}}
  internal void ReturnCopy(bool first,int length){lock(Pool.Gate){if(first)fixtureCopy=false;else acquisitionCopy=false;Pool.CopyReturned(length);}}
  internal bool ValidateFixture(){return OfflineReceiptFormats.Parse(fixture).Schema==OfflineReceiptFormats.FixtureSchema;}
  internal void MarkResourcesComplete(){lock(Pool.Gate){if(complete)return;complete=true;Pool.Completed();}} // Evidence and all charges remain retained.
 }
 internal sealed class M3CopyLease:IDisposable {
  readonly M3ReceiptTicket owner;readonly bool fixture;byte[] bytes;
  internal M3CopyLease(M3ReceiptTicket owner,byte[] bytes,bool fixture){this.owner=owner;this.bytes=bytes;this.fixture=fixture;}
  internal int Length{get{if(bytes==null)throw new ObjectDisposedException("M3CopyLease");return bytes.Length;}}
  public void Dispose(){lock(owner.Pool.Gate){if(bytes==null)return;int length=bytes.Length;bytes=null;owner.ReturnCopy(fixture,length);}}
 }
 internal sealed class M3ParseLease:IDisposable {
  readonly M3OfflineAccounting owner;M3ReceiptTicket ticket;
  internal M3ParseLease(M3OfflineAccounting owner,M3ReceiptTicket ticket){this.owner=owner;this.ticket=ticket;}
  internal bool ValidateFixture(){lock(owner.Gate){if(ticket==null)throw new ObjectDisposedException("M3ParseLease");return ticket.ValidateFixture();}}
  public void Dispose(){lock(owner.Gate){if(ticket==null)return;ticket=null;owner.EndParse();}}
 }
}
