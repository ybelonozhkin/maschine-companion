using System;
using System.Runtime.InteropServices;
using System.Threading;

// Windows timing adapter. The same NoteRepeat state/Pump is usable by other hosts.
sealed class WindowsNoteRepeat : NoteRepeat {
 readonly AutoResetEvent wake=new AutoResetEvent(false);
 readonly Thread worker;
 readonly Action<string> log;
 int stopping;
 [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint period);
 [DllImport("winmm.dll")]static extern uint timeEndPeriod(uint period);
 public WindowsNoteRepeat(Action<int,int,bool> send,Action<string> logger,Func<double> clock=null,bool threaded=true)
  :base(send,logger,clock){
  log=logger;WakeRequested+=Signal;
  if(threaded){worker=new Thread(Run){IsBackground=true,Name="Mikro note repeat"};worker.Start();}
 }
 void Signal(){wake.Set();}
 void Run(){bool timerPeriod=false;
  try{while(Volatile.Read(ref stopping)==0){
   bool on=NeedsPumping;
   if(on&&!timerPeriod)timerPeriod=timeBeginPeriod(1)==0;
   else if(!on&&timerPeriod){timeEndPeriod(1);timerPeriod=false;}
   if(on)Pump();
   wake.WaitOne(on?1:Timeout.Infinite);
  }}catch(Exception error){StopAfterSchedulerFailure();log("Note repeat stopped: "+error.Message);}
  finally{if(timerPeriod)timeEndPeriod(1);}
 }
 public override void Dispose(){
  if(Interlocked.Exchange(ref stopping,1)!=0)return;
  try{base.Dispose();}
  finally{wake.Set();if(worker!=null)worker.Join();WakeRequested-=Signal;wake.Dispose();}
 }
}
