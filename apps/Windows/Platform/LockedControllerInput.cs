using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

// Raw Input belongs to a desktop. Read the same controller collection directly
// while the Windows input desktop is unavailable and the user permits playing.
sealed class LockedControllerInput : IDisposable {
 readonly Stream stream;
 readonly SafeFileHandle nativeHandle;
 readonly Action<byte[]> received;
 readonly Action<string> failed;
 readonly int reportLength;
 readonly CancellationTokenSource cancellation=new CancellationTokenSource();
 readonly Task worker;
 int disposed;
 public bool Finished {get{return worker.IsCompleted;}}

 public LockedControllerInput(string path,Action<byte[]> received,Action<string> failed){
  this.received=received;this.failed=failed;
  var handle=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
  try{
   if(handle.IsInvalid)throw new Win32Exception(Marshal.GetLastWin32Error());
   IntPtr descriptor;
   if(!HidD_GetPreparsedData(handle,out descriptor))throw new Win32Exception(Marshal.GetLastWin32Error());
   try{
    var caps=new byte[64];
    if(HidP_GetCaps(descriptor,caps)!=0x110000)throw new IOException("Controller input descriptor unavailable");
    reportLength=BitConverter.ToUInt16(caps,4);
    if(reportLength!=64&&reportLength!=128)throw new IOException("Unsupported controller input report length "+reportLength);
   }finally{HidD_FreePreparsedData(descriptor);}
   stream=new FileStream(handle,FileAccess.Read,reportLength,true);
   nativeHandle=handle;
  }catch{handle.Dispose();cancellation.Dispose();throw;}
  worker=Task.Run(ReadLoop);
 }
 internal LockedControllerInput(Stream stream,int reportLength,Action<byte[]> received,Action<string> failed){
  this.stream=stream;this.reportLength=reportLength;this.received=received;this.failed=failed;
  worker=Task.Run(ReadLoop);
 }
 async Task ReadLoop(){
  try{
   while(!cancellation.IsCancellationRequested){
    var report=new byte[reportLength];
    int count=await stream.ReadAsync(report,0,report.Length,cancellation.Token).ConfigureAwait(false);
    if(count==0)throw new EndOfStreamException("Controller input ended");
    if(count!=report.Length)throw new IOException("Incomplete controller input report");
    if(!cancellation.IsCancellationRequested)received(report);
   }
  }catch(Exception error){if(!cancellation.IsCancellationRequested)failed(error.Message);}
 }
 public void Dispose(){
  if(Interlocked.Exchange(ref disposed,1)!=0)return;
  cancellation.Cancel();
  if(nativeHandle!=null&&!nativeHandle.IsClosed)CancelIoEx(nativeHandle,IntPtr.Zero);
  stream.Dispose();
  worker.ContinueWith(task=>cancellation.Dispose(),TaskScheduler.Default);
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool CancelIoEx(SafeFileHandle handle,IntPtr overlapped);
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_GetPreparsedData(SafeFileHandle handle,out IntPtr data);
 [DllImport("hid.dll")]static extern bool HidD_FreePreparsedData(IntPtr data);
 [DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr data,[Out]byte[] caps);
}
