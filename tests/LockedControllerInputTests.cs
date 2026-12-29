using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

static class LockedControllerInputTests {
 sealed class WaitingStream : MemoryStream {
  public readonly ManualResetEventSlim Reading=new ManualResetEventSlim();
  public override Task<int> ReadAsync(byte[] buffer,int offset,int count,CancellationToken cancellationToken){
   var completion=new TaskCompletionSource<int>();cancellationToken.Register(()=>completion.TrySetCanceled());Reading.Set();return completion.Task;
  }
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static void Main(){
  int reports=0,errors=0;var bytes=new byte[128];bytes[0]=1;
  using(var input=new LockedControllerInput(new MemoryStream(bytes),64,report=>{Check(report.Length==64,"one complete HID report per callback");Interlocked.Increment(ref reports);},error=>Interlocked.Increment(ref errors))){
   Check(SpinWait.SpinUntil(()=>input.Finished,2000),"completed stream reader stops");
   Check(reports==2&&errors==1,"complete reports delivered, disconnect reported once");
  }
  reports=errors=0;
  using(var input=new LockedControllerInput(new MemoryStream(new byte[12]),64,report=>reports++,error=>errors++)){
   Check(SpinWait.SpinUntil(()=>input.Finished,2000)&&reports==0&&errors==1,"partial input is rejected");
  }
  errors=0;var waiting=new WaitingStream();var cancelled=new LockedControllerInput(waiting,64,report=>{},error=>errors++);
  Check(waiting.Reading.Wait(2000),"pending read started");cancelled.Dispose();cancelled.Dispose();
  Check(SpinWait.SpinUntil(()=>cancelled.Finished,2000)&&errors==0,"shutdown cancels pending read without a false failure");waiting.Reading.Dispose();
  Console.WriteLine("PASS locked-desktop HID reader: complete reports, disconnect, partial input rejection and idempotent pending-read cancellation");
 }
}
