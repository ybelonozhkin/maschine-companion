using System;
using System.Threading.Tasks;

// Owned by the WinForms thread. Only the name scan runs in the background.
// The panel writer still checks for competing applications before every batch.
sealed class ProcessMonitor {
 readonly Func<string,bool,string[],bool,ProcessSnapshot> observe;
 Task<ProcessSnapshot> pending;
 ProcessSnapshot current;
 long sampledAt,requestedAt;
 bool requestedKomplete;
 public ProcessMonitor(Func<string,bool,string[],bool,ProcessSnapshot> scan=null){
  observe=scan??new Func<string,bool,string[],bool,ProcessSnapshot>(Processes.Observe);
 }
 public ProcessSnapshot Poll(Settings settings,long now,bool force){
  bool allow=WindowsLivePlatform.AllowKomplete;
  if(force||current==null||now-sampledAt>=500&&
     (pending==null||!pending.IsCompleted||now-requestedAt>=500)){
   // Startup, wake, explicit retries and missed deadlines require a fresh read.
   pending=null;current=null;
   current=observe(settings.Executable,settings.PauseWhenDawRunning,settings.DawProcesses,allow);
   sampledAt=now;
   return current;
  }
  if(pending!=null){
   if(!pending.IsCompleted)return null;
   var result=pending;pending=null;
   if(allow!=requestedKomplete)return Poll(settings,now,true);
   current=null;
   current=result.GetAwaiter().GetResult();
   sampledAt=requestedAt;
   return current;
  }
  if(now-sampledAt>=400){
   string executable=settings.Executable;
   bool pause=settings.PauseWhenDawRunning;
   string[] rules=settings.DawProcesses;
   requestedAt=now;requestedKomplete=allow;
   pending=Task.Run(()=>observe(executable,pause,rules,allow));
  }
  return null;
 }
 public bool Blocked(long now){
  return current!=null&&now-sampledAt<500
   ?current.BlocksController(WindowsLivePlatform.AllowKomplete)
   :WindowsLivePlatform.NativeBlocked();
 }
}
