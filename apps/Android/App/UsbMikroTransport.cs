using System;
using System.Collections.Concurrent;
using System.Threading;
using Android.Hardware.Usb;
using Java.Nio;

namespace DeluxeMikroManager.AndroidApp;

// Standard Android USB Host APIs; only the Mikro HID interface, never DFU.
sealed class UsbMikroTransport : IDisposable {
 sealed class Write : IDisposable {
  public readonly ByteBuffer Buffer;
  public readonly UsbRequest Request=new UsbRequest();
  public readonly ManualResetEventSlim Done=new ManualResetEventSlim();
  public int Result=-1;
  public Write(byte[] bytes){Buffer=ByteBuffer.AllocateDirect(bytes.Length);Buffer.Put(bytes);Buffer.Flip();}
  public void Dispose(){Request.Dispose();Buffer.Dispose();Done.Dispose();}
 }
 readonly UsbDeviceConnection connection;
 readonly UsbEndpoint input,output;
 readonly int interfaceId;
 readonly Action<byte[]> received;
 readonly Action<string> ended;
 readonly ConcurrentDictionary<int,Write> writes=new();
 readonly Thread reader;
 volatile UsbRequest readRequest;
 volatile bool running=true;
 int nextId,closed;
 public long Reports,Outputs,NullWaits;
 public long ControlReports,PadReports,RejectedReports;
 public string LastControlReport="";
 readonly ConcurrentDictionary<string,long> inputLengths=new();
 public string InputLengths=>string.Join(", ",inputLengths);
 public readonly string Serial;
 public bool Connected=>running&&Volatile.Read(ref closed)==0;
 public UsbMikroTransport(UsbManager manager,UsbDevice device,Action<byte[]> onInput,Action<string> onEnd){
  if(device.VendorId!=6092||device.ProductId!=5888||!manager.HasPermission(device))throw new InvalidOperationException("Mikro USB permission is required");
  UsbInterface hid=null;
  for(int n=0;n<device.InterfaceCount;n++){var candidate=device.GetInterface(n);if((int)candidate.InterfaceClass!=3)continue;
   for(int i=0;i<candidate.EndpointCount;i++){var ep=candidate.GetEndpoint(i);if((int)ep.Type!=3)continue;if((int)ep.Direction==128){hid=candidate;input=ep;}else output=ep;}if(hid!=null)break;
  }
  if(hid==null||input==null||output==null)throw new InvalidOperationException("Mikro HID endpoints are unavailable");
  interfaceId=hid.Id;connection=manager.OpenDevice(device)??throw new InvalidOperationException("Cannot open Mikro; release it from the probe first");
  if(!connection.ClaimInterface(hid,true)){connection.Close();throw new InvalidOperationException("Mikro is in use by another app");}
  try{Serial=device.SerialNumber??"";}catch{Serial="";}
  received=onInput;ended=onEnd;reader=new Thread(Read){IsBackground=true,Name="Mikro USB input"};reader.Start();
 }
 void Read(){
  using var request=new UsbRequest();using var buffer=ByteBuffer.AllocateDirect(Math.Max(64,input.MaxPacketSize));
  readRequest=request;
  string reason="Mikro disconnected";int waitErrors=0;
  try{
   if(!request.Initialize(connection,input)||!request.Queue(buffer))throw new InvalidOperationException("Cannot queue USB input");
   while(running){
    UsbRequest completed;
    // The blocking public overload retries interrupted native reap operations.
    // Cancel the input request explicitly on shutdown to wake this wait.
    completed=connection.RequestWait();
    // A failed wait need not cancel the queued requests (for example an interrupted
    // native wait). Retry briefly without requeueing or dropping any MIDI input.
    // Persistent errors still close the transport; detach also closes it directly.
    if(completed==null){Interlocked.Increment(ref NullWaits);if(!running)break;if(++waitErrors>=3)throw new InvalidOperationException("USB input ended after repeated wait errors");Thread.Sleep(10);continue;}
    waitErrors=0;
    string key=completed.ClientData?.ToString();
    if(key!=null&&int.TryParse(key,out int id)){
     if(writes.TryRemove(id,out var write)){write.Result=write.Buffer.Position();completed.Close();Interlocked.Increment(ref Outputs);try{write.Done.Set();}catch(ObjectDisposedException){}}
     continue;
    }
    int count=buffer.Position();buffer.Flip();var bytes=new byte[count];buffer.Get(bytes);Interlocked.Increment(ref Reports);
    if(count>0){string kind=bytes[0]+":"+count;inputLengths.AddOrUpdate(kind,1,(_,n)=>n+1);}
    var normalized=MikroUsbReport.Normalize(bytes);
    if(normalized!=null){if(bytes[0]==1){Interlocked.Increment(ref ControlReports);LastControlReport=BitConverter.ToString(bytes);}else if(bytes[0]==2)Interlocked.Increment(ref PadReports);received(normalized);}
    else Interlocked.Increment(ref RejectedReports);
    buffer.Clear();if(running&&!request.Queue(buffer))throw new InvalidOperationException("Cannot requeue USB input");
   }
  }catch(Exception error){if(running)reason=error.Message;}
  finally{running=false;readRequest=null;try{request.Cancel();request.Close();}catch{}foreach(var pair in writes)try{pair.Value.Done.Set();}catch(ObjectDisposedException){}if(Volatile.Read(ref closed)==0)ended(reason);}
 }
 public bool Send(byte[] bytes){
  if(!Connected)return false;
  using var write=new Write(bytes);int id=Interlocked.Increment(ref nextId);
  try{
   if(!write.Request.Initialize(connection,output))return false;
   write.Request.ClientData=new Java.Lang.String(id.ToString());writes[id]=write;
   if(!write.Request.Queue(write.Buffer))return false;
   return write.Done.Wait(750)&&write.Result==bytes.Length;
  }catch{return false;}
  finally{if(writes.TryRemove(id,out _))try{write.Request.Cancel();write.Request.Close();}catch{}}
 }
 public bool SetDim(bool dim){
  if(!Connected)return false;var bytes=MikroDisplayContrast.Report(dim);
  try{return connection.ControlTransfer((UsbAddressing)0x21,9,0x300|bytes[0],interfaceId,bytes,bytes.Length,500)==bytes.Length;}catch{return false;}
 }
 public void Dispose(){
  if(Interlocked.Exchange(ref closed,1)!=0)return;running=false;
  try{readRequest?.Cancel();}catch{}
  foreach(var pair in writes)try{pair.Value.Request.Cancel();}catch{}
  foreach(var pair in writes)try{pair.Value.Done.Set();}catch(ObjectDisposedException){}
  if(Thread.CurrentThread!=reader&&!reader.Join(1000)){try{connection.Close();}catch{}reader.Join(500);}
  try{connection.Close();}catch{}
  connection.Dispose();
 }
}
