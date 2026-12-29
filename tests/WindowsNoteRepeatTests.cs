using System;

class WindowsNoteRepeatTests {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static void CleanupTests(){
  bool fail=false;int sends=0;
  var repeat=new WindowsNoteRepeat((n,v,down)=>{sends++;if(fail && !down)throw new InvalidOperationException("injected note release failure");},Console.WriteLine);
  var thread=(System.Threading.Thread)typeof(WindowsNoteRepeat).GetField("worker",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(repeat);
  repeat.Note(36,100,true);fail=true;
  bool reported=false;try{repeat.Dispose();}catch(InvalidOperationException){reported=true;}
  Check(reported && !thread.IsAlive,"failed note release still stops and joins scheduler");
  int previous=sends;repeat.Note(38,100,true);repeat.Pump();repeat.Dispose();
  Check(sends==previous,"disposed scheduler cannot emit and disposal is idempotent");
 }

 static void SchedulerFailureTests(){
  using(var logged=new System.Threading.ManualResetEvent(false))
  using(var repeat=new WindowsNoteRepeat((n,v,down)=>{if(down)throw new InvalidOperationException("injected worker failure");},message=>logged.Set())){
   repeat.SetEnabled(true);repeat.Sync(120,0,true);repeat.Note(36,100,true);
   Check(logged.WaitOne(3000)&&!repeat.Enabled,"worker failure disables playback and reports the failure");
  }
 }
 public static void Main(){CleanupTests();SchedulerFailureTests();Console.WriteLine("PASS Windows repeat scheduler failure-safe cleanup and worker error state");}
}
