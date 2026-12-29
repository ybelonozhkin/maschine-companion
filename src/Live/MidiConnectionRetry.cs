using System;

// Keep acquisition retries separate from input/HID errors and live MIDI output.
public sealed class MidiConnectionRetry {
 readonly Action create;readonly Func<bool> open,ready;readonly Action<string> log;
 long nextAttempt;int failures;string error="";
 public bool RetryAvailable {get;private set;}
 public string Error {get{return error;}}
 public MidiConnectionRetry(Action createPort,Func<bool> openPort,Func<bool> isReady,Action<string> logger){create=createPort;open=openPort;ready=isReady;log=logger;}
 public void Tick(long now){
  if(ready() || RetryAvailable || now<nextAttempt)return;
  try{
   create();
   if(!open()){nextAttempt=now+500;return;}
   if(!ready())throw new InvalidOperationException("MIDI output did not become ready");
   if(error.Length>0)log("Ableton MIDI connection restored");
   error="";failures=0;nextAttempt=0;
  }catch(Exception ex){
   if(error!=ex.Message)log("Ableton MIDI setup: "+ex.Message);
   error=ex.Message;failures++;
   RetryAvailable=failures>=6 || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException;
   nextAttempt=now+Math.Min(5000,500*(1<<Math.Min(4,failures-1)));
   if(RetryAvailable)log("Automatic MIDI retries stopped; use Retry MIDI to retry");
  }
 }
 public void Resume(long now){failures=0;RetryAvailable=false;nextAttempt=now;}
}
