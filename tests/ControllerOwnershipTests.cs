using System;
using System.IO;
using System.Threading;

class ControllerOwnershipTests {
 sealed class Owner : INiOwnership,INiDeviceIdentity,INiOwnershipRecovery {
  public bool Granted {get;set;}public bool Busy {get;set;}public bool RetryAvailable {get;set;}public string Serial {get;set;}
  public string Status {get{return "test ownership";}}public int Requests,Resets,Disposals;
  public void Request(bool value,long revision){Requests++;if(!value)Granted=false;}
  public void Reset(){Resets++;Granted=false;RetryAvailable=false;}public void Dispose(){Disposals++;Granted=false;}
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void PeriodicScan(){
  var settings=new Settings();int calls=0,caller=Thread.CurrentThread.ManagedThreadId;
  using(var started=new ManualResetEventSlim())
  using(var release=new ManualResetEventSlim()){
   var monitor=new ProcessMonitor((path,pause,rules,allow)=>{
    int call=Interlocked.Increment(ref calls);
    if(call==2){
     Check(Thread.CurrentThread.ManagedThreadId!=caller,"periodic scan runs outside input loop");
     started.Set();Check(release.Wait(3000),"scan released");
    }
    return new ProcessSnapshot{NativeRequired=call==2};
   });
   Check(monitor.Poll(settings,0,false)!=null&&!monitor.Blocked(0),"initial application check");
   try{
    Check(monitor.Poll(settings,400,false)==null&&started.Wait(3000),"asynchronous refresh");
    Check(monitor.Poll(settings,450,false)==null&&!monitor.Blocked(450)&&calls==2,"no duplicate scan while pending");
   }finally{release.Set();}
   Check(SpinWait.SpinUntil(()=>monitor.Poll(settings,460,false)!=null,3000)&&monitor.Blocked(460),"ownership sees latest result");
   Check(monitor.Poll(settings,461,true)!=null&&!monitor.Blocked(461)&&calls==3,"explicit retry checks immediately");
   Check(monitor.Poll(settings,1500,false)!=null&&calls==4,"stale observations expire");
   var kk=new ProcessSnapshot{KompleteRunning=true};
   Check(kk.BlocksController(false)&&!kk.BlocksController(true),"current service policy applies to cached names");
  }
 }
 static void Main(){
  PeriodicScan();
  string config=Path.GetTempFileName();
  try{
   File.WriteAllText(config,"EnableAbleton=true\n");Check(Path.IsPathRooted(Settings.Load(config).Executable),"musical modes start without a launcher target in the config");
   File.WriteAllText(config,"EnableAbleton=true\nControllerStandby=true\nAutomaticallyConnectLive=false\n");
   Check(Settings.Load(config).ControllerStandby&&!Settings.Load(config).AutomaticallyConnectLive,"new standby preference takes precedence over legacy On and Live defaults off");
   File.WriteAllText(config,"ControllerStandby=false\nEnableAbleton=false\nAutomaticallyConnectLive=true\n");
   Check(!Settings.Load(config).ControllerStandby&&Settings.Load(config).AutomaticallyConnectLive,"standby and Live preference are independent in either config order");
   string missing=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".exe");
   File.WriteAllText(config,"Executable="+missing+"\nEnableAbleton=false\n");Check(Settings.Load(config).Executable==missing&&!File.Exists(missing),"missing Maschine does not prevent opening the tray and choosing Basic");
   File.WriteAllText(config,"Executable=relative.exe\n");bool rejected=false;try{Settings.Load(config);}catch{rejected=true;}Check(rejected,"relative launch targets remain invalid");
  }finally{File.Delete(config);}
  foreach(uint host in new uint[]{0,1})foreach(uint hardware in new uint[]{0,1})Check(WindowsControllerEnvironment.Classify(host,hardware,false).Mode==ControllerAccessMode.Standalone,"absent or stopped services permit standalone");
  bool oldKk=WindowsLivePlatform.KompleteIntegrationEnabled,oldService=WindowsLivePlatform.KompleteServiceAvailable;
  try{
   WindowsLivePlatform.KompleteIntegrationEnabled=true;WindowsLivePlatform.KompleteServiceAvailable=false;
   Check(!WindowsLivePlatform.AllowKomplete&&WindowsControllerEnvironment.Classify(0,0,NativeControllerApplications.Blocks("Komplete Kontrol",WindowsLivePlatform.AllowKomplete)).Mode==ControllerAccessMode.Blocked,"KK without NI coordination must never select raw standalone access");
   WindowsLivePlatform.KompleteServiceAvailable=true;
   Check(WindowsControllerEnvironment.Classify(4,4,NativeControllerApplications.Blocks("Komplete Kontrol",WindowsLivePlatform.AllowKomplete),123).Mode==ControllerAccessMode.Blocked,"Release KK policy preserves native-app handoff even with legacy opt-in");
   Check(WindowsControllerEnvironment.Classify(4,4,NativeControllerApplications.Blocks("Maschine 3",WindowsLivePlatform.AllowKomplete),123).Mode==ControllerAccessMode.Blocked,"Maschine still wins during KK integration");
  }finally{WindowsLivePlatform.KompleteIntegrationEnabled=oldKk;WindowsLivePlatform.KompleteServiceAvailable=oldService;}
  Check(WindowsControllerEnvironment.Classify(4,4,false,123).ServiceProcess==123,"running NI service selects coordination and records its process");
  Check(WindowsControllerEnvironment.Classify(4,4,false).Mode==ControllerAccessMode.Blocked,"running service without a valid process is not usable");
  foreach(uint state in new uint[]{2,3,5,6,7})Check(WindowsControllerEnvironment.Classify(state,0,false).Mode==ControllerAccessMode.Blocked,"pending/paused NI is not absence");
  Check(WindowsControllerEnvironment.Classify(0,4,false).Mode==ControllerAccessMode.Blocked,"hardware service alone does not permit direct takeover");
  Check(WindowsControllerEnvironment.Classify(0,0,true).Mode==ControllerAccessMode.Blocked,"native application blocks standalone");
  Check(ControllerDeviceIdentity.UsbSerial(@"USB\VID_17CC&PID_1700\0001b369")=="0001B369","USB parent serial matches existing NI profile key");
  foreach(string id in new[]{@"USB\VID_17CC&PID_1700&MI_00\0001B369",@"USB\VID_17CC&PID_1700\8&123&0",@"USB\VID_0000&PID_1700\0001B369",@"USB\VID_17CC&PID_1700\..",null})Check(ControllerDeviceIdentity.UsbSerial(id)==null,"generated, wrong-device and invalid serials are rejected");
  var snapshot=new ControllerEnvironment(ControllerAccessMode.Standalone);var ni=new Owner{Serial="TEST0123"};bool idle=true,fail=false;int creates=0;
  using(var automatic=new AutomaticControllerOwnership(s=>{},()=>idle,()=>{if(fail)throw new UnauthorizedAccessException("query denied");return snapshot;},p=>p=="second"?"TEST0456":"TEST0123",()=>{creates++;return ni;})){
   automatic.Poll("first",0);automatic.CompleteTransition(0);automatic.Request(true,1);
   Check(automatic.Granted&&automatic.Serial=="TEST0123"&&creates==0,"clean Windows needs no NI client");
   snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"",10);idle=false;automatic.Poll("first",500);
   Check(!automatic.Granted,"service arrival immediately closes the old input/output gate");automatic.CompleteTransition(500);automatic.Request(true,2);
   Check(creates==0,"new NI client waits for old panel output to drain");idle=true;automatic.CompleteTransition(500);automatic.Request(true,2);
   Check(creates==1&&!automatic.Granted,"NI request is not a grant and cannot fall back to direct access");
   ni.Granted=true;Check(automatic.Granted,"NI grant opens access");ni.Granted=false;Check(!automatic.Granted&&!automatic.Standalone,"lost NI grant is not standalone");
   snapshot=new ControllerEnvironment(ControllerAccessMode.Standalone);ni.Busy=true;automatic.Poll("first",1000);automatic.CompleteTransition(1000);automatic.Request(true,3);
   Check(!automatic.Granted,"standalone waits for NI helper release");ni.Busy=false;automatic.CompleteTransition(1500);automatic.Request(true,3);Check(!automatic.Granted,"NI disappearance has a settling interval");
   automatic.Poll("first",2000);automatic.CompleteTransition(2000);automatic.Request(true,3);Check(automatic.Granted&&creates==1,"confirmed stopped services restore standalone without another client");
   fail=true;automatic.Poll("first",2500);automatic.CompleteTransition(2500);automatic.Request(true,4);Check(!automatic.Granted&&automatic.Status.Contains("query denied"),"query error blocks rather than authorizes direct access");
   fail=false;automatic.Poll("second",3000);automatic.CompleteTransition(3000);automatic.Request(true,5);Check(!automatic.Granted&&automatic.Serial=="TEST0456","new identity does not bypass the post-NI settling interval");
   automatic.Poll("second",4000);automatic.CompleteTransition(4000);automatic.Request(true,5);Check(automatic.Granted,"new controller gets its own Windows identity");
   automatic.Poll(null,4100);automatic.CompleteTransition(4100);automatic.Request(true,5);Check(!automatic.Granted&&automatic.Serial==null,"disconnect clears identity and access");
   snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"",11);automatic.Poll("second",4500);automatic.CompleteTransition(4500);automatic.Request(true,6);ni.Granted=true;automatic.Poll("second",4501);
   Check(!automatic.Granted&&automatic.Status.Contains("identities disagree"),"NI cannot authorize a different Windows controller");
  }
  Check(ni.Disposals==1,"created NI client is disposed exactly once");
  snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"",20);var restarted=new Owner{Serial="TEST0123"};creates=0;
  using(var automatic=new AutomaticControllerOwnership(s=>{},()=>true,()=>snapshot,p=>"TEST0123",()=>{creates++;return restarted;})){
   automatic.Poll("first",0);automatic.CompleteTransition(0);automatic.Request(true,1);restarted.Granted=true;Check(automatic.Granted,"first service process acquired");
   snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"",21);automatic.Poll("first",500);Check(!automatic.Granted,"service restart revokes old ownership");
   automatic.CompleteTransition(500);automatic.Request(true,1);Check(!automatic.Granted&&creates==1,"service restart must obtain a fresh grant without standalone fallback");
   restarted.Granted=true;restarted.Serial="TEST0456";Check(!automatic.Granted,"identity mismatch closes the gate before the next poll");
  }
  int attempts=0;
  using(var automatic=new AutomaticControllerOwnership(s=>{},()=>true,()=>new ControllerEnvironment(ControllerAccessMode.Standalone),p=>{if(++attempts==1)throw new Exception("not ready");return "TEST0123";},()=>{throw new Exception("must not create NI");})){
   automatic.Poll("first",0);automatic.CompleteTransition(0);automatic.Request(true,0);Check(!automatic.Granted&&automatic.Status.Contains("identity unavailable"),"unknown hardware identity cannot authorize access");
   automatic.Poll("first",500);automatic.CompleteTransition(500);automatic.Request(true,0);Check(automatic.Granted,"metadata discovery retries without requiring NI");
  }
  var retryOwner=new Owner{Serial="TEST0123"};
  using(var automatic=new AutomaticControllerOwnership(s=>{},()=>true,()=>new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"",100),p=>"TEST0123",()=>retryOwner)){
   automatic.Poll("retry",0);automatic.CompleteTransition(0);automatic.Request(true,1);retryOwner.RetryAvailable=true;
   Check(automatic.RetryAvailable,"NI failure exposes explicit recovery through automatic ownership");automatic.Reset();Check(!automatic.RetryAvailable,"explicit reset clears the failed NI attempt");
  }
  string retryFolder=Path.Combine(Path.GetTempPath(),"DmmRecovery-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(retryFolder);
  try{var failedOwner=new Owner{Serial="TEST0123",RetryAvailable=true};using(var engine=WindowsLiveController.Create(s=>{},(p,f)=>{},0,ownership:failedOwner,basicDirectory:retryFolder,standby:true)){
   engine.Tick("retry",false,false);Check(engine.ControllerRetryAvailable,"controller failure offers recovery independently of MIDI");engine.RetryController();Check(failedOwner.Resets==1&&!engine.ControllerRetryAvailable,"Reconnect controller explicitly resets failed ownership");
   failedOwner.Granted=true;engine.Tick("retry",false,false);Check(engine.OwnsController&&engine.Standby,"reconnection preserves standby");
  }}finally{foreach(string file in Directory.GetFiles(retryFolder))File.Delete(file);Directory.Delete(retryFolder);}
  Console.WriteLine("PASS automatic standalone/NI selection, query errors, draining, service transitions, identity and refusal gates");
 }
}
