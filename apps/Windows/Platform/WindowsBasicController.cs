using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

sealed class WindowsBasicController : BasicController {
 readonly AutoResetEvent wake=new AutoResetEvent(false);
 readonly ManualResetEvent stop=new ManualResetEvent(false);
 readonly Thread worker;
 readonly Action<string> log;
 int stopping;
 [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint period);
 [DllImport("winmm.dll")]static extern uint timeEndPeriod(uint period);
 public WindowsBasicController(BasicClock source,Action<int,int,bool> notes,Action<int> pitch,Action<int> mod,Action<string> logger,int fixedVelocity=127,Func<double> now=null,bool threaded=true,Action<int,int> polyPressure=null,Action<int> channelPressure=null)
  :base(source,notes,pitch,mod,logger,fixedVelocity,now,polyPressure,channelPressure){
  log=logger;WakeRequested+=Signal;
  if(threaded){worker=new Thread(Run){IsBackground=true,Name="Basic music"};worker.Start();}
 }
 void Signal(){wake.Set();}
 void Run(){bool highResolution=false;
  try{var signals=new WaitHandle[]{stop,wake};for(;;){bool playing=NeedsPumping;
   if(playing&&!highResolution)highResolution=timeBeginPeriod(1)==0;
   else if(!playing&&highResolution){timeEndPeriod(1);highResolution=false;}
   try{if(Enabled)Pump();}catch(Exception error){try{CancelPlaying();}catch{}log("Basic music stopped: "+error.Message);}
   if(WaitHandle.WaitAny(signals,NeedsPumping?1:Timeout.Infinite)==0)return;
  }}finally{if(highResolution)timeEndPeriod(1);}
 }
 public override void Dispose(){
  if(Interlocked.Exchange(ref stopping,1)!=0)return;
  StopInput();stop.Set();var errors=new List<Exception>();bool joined=worker==null||worker.Join(1500);
  if(!joined)errors.Add(new TimeoutException("Basic music did not finish"));
  try{base.Dispose();}catch(Exception error){errors.Add(error);}
  if(joined){WakeRequested-=Signal;wake.Dispose();stop.Dispose();}
  if(errors.Count>0)throw new AggregateException("Basic cleanup failed",errors);
 }
}
