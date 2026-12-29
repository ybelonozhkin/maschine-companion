using System;
using System.Diagnostics;

// Composition only: controller decisions remain in the shared Live assembly.
static class WindowsLiveController {
 public static AbletonIntegration Create(Action<string> logger,Action<string,byte[]> writer=null,int statePort=39473,string activityInputs="",int fixedVelocity=127,Action<int> browserKeyWriter=null,bool showStartupSplash=true,bool nativeHandoff=false,INiOwnership ownership=null,string basicDirectory=null,MidiClockSource basicClockSource=MidiClockSource.Internal,string basicClockInput="Deluxe Mikro Manager Send",double basicTempo=120,bool displayDim=false,bool standby=false,string midiAutosaveDirectory=null,Func<bool> nativeApplicationProbe=null,Func<bool> ownershipProbe=null){
  return new AbletonIntegration(new WindowsLivePlatform(nativeApplicationProbe,ownershipProbe),logger,writer,statePort,activityInputs,fixedVelocity,browserKeyWriter,showStartupSplash,nativeHandoff,ownership,basicDirectory,basicClockSource,basicClockInput,basicTempo,displayDim,standby,midiAutosaveDirectory);
 }
}

sealed class WindowsLivePlatform : LivePlatform {
 readonly Func<bool> nativeApplicationProbe,ownershipProbe;
 public WindowsLivePlatform(Func<bool> nativeApplicationProbe=null,Func<bool> ownershipProbe=null){
  this.nativeApplicationProbe=nativeApplicationProbe??NativeBlocked;
  this.ownershipProbe=ownershipProbe??NativeBlocked;
 }
 public override LiveMidiOutput CreateMidiOutput(){return new NativeMidi();}
 public override ILiveRefreshTimer CreateRefreshTimer(Action refresh,int intervalMilliseconds){return new RefreshTimer(refresh,intervalMilliseconds);}
 public override NoteRepeat CreateNoteRepeat(Action<int,int,bool> notes,Action<string> log,Func<double> now){return new WindowsNoteRepeat(notes,log,now);}
 public override BasicController CreateBasicController(BasicClock clock,Action<int,int,bool> notes,Action<int> pitch,Action<int> modulation,Action<string> log,int fixedVelocity,Func<double> now,Action<int,int> polyPressure,Action<int> channelPressure){return new WindowsBasicController(clock,notes,pitch,modulation,log,fixedVelocity,now,polyPressure:polyPressure,channelPressure:channelPressure);}
 public override ILiveClockInput CreateClockInput(Action<uint> receive){return new MidiClockInput(receive);}
 public override ILiveActivityInputs CreateActivityInputs(string names,Action<string> log){return new MidiActivityInputs(names,log);}
 public override ILiveBrowserOutput CreateBrowserOutput(Func<bool> ready,Action<string> log){return new BrowserKeyOutput(ready,log);}
 public override INiOwnership CreateOwnership(Action<string> log,Func<bool> panelIdle){return new AutomaticControllerOwnership(log,panelIdle,()=>WindowsControllerEnvironment.Observe(ownershipProbe),ControllerDeviceIdentity.ReadSerial,()=>new NiControllerSession(log,panelIdle));}
 public override bool NativeApplicationRunning(){return nativeApplicationProbe();}
 public override void WritePanel(string path,byte[] report){StandbyLight.Frame(path,report);}
 public override byte[][] RenderScreen(string text){return BankScreen.TextReports(text);}
 public static volatile bool KompleteIntegrationEnabled,KompleteServiceAvailable;
 public static bool AllowKomplete {get{return DeluxeMikroManager.WindowsShell.ProductFeatures.KompleteKontrol&&KompleteIntegrationEnabled&&KompleteServiceAvailable;}}
 public static bool NativeBlocked(){
  var processes=Process.GetProcesses();
  try{foreach(var process in processes){string name;try{name=process.ProcessName;}catch(InvalidOperationException){continue;}catch(System.ComponentModel.Win32Exception){continue;}
   if(NativeControllerApplications.Blocks(name,AllowKomplete))return true;
  }return false;}finally{foreach(var process in processes)process.Dispose();}
 }
 sealed class RefreshTimer : ILiveRefreshTimer {
  readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
  public RefreshTimer(Action refresh,int interval){timer.Interval=interval;timer.Start();timer.Stop();timer.Tick+=(s,e)=>refresh();}
  public bool Enabled {get{return timer.Enabled;}}
  public void Start(){timer.Start();}
  public void Stop(){timer.Stop();}
  public void Dispose(){timer.Dispose();}
 }
}
