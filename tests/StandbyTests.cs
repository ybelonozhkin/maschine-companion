using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;

static class StandbyTests {
 sealed class Owner : INiOwnership,INiDeviceIdentity {
  public bool Granted {get;set;}public int Resets;public bool Busy {get{return true;}}public string Status {get{return "test NI session";}}public string Serial {get{return "TEST0123";}}
  public void Request(bool wanted,long revision){Granted=wanted;}public void Reset(){Resets++;Granted=false;}public void Dispose(){}
 }
 static void Check(bool value,string message){if(!value)throw new Exception("FAIL "+message);}
 [STAThread]static void Main(){
  string folder=Path.Combine(Path.GetTempPath(),"MikroStandby-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  try{
   string config=Path.Combine(folder,"companion.ini");File.WriteAllText(config,"EnableAbleton=false\n");
   Check(Settings.Load(config).StandbyAction==StandbyButtonAction.Wake,"default action wakes the controller");
   Check(!Settings.Load(config).BlockControllerWhenLocked,"Windows lock permits playing by default");
   Check(!SessionState.ShouldBlock(true,false,false,false),"optional Windows lock permits controller input");
   Check(SessionState.ShouldBlock(true,false,true,true),"enabled Windows lock blocks controller input");
   Check(SessionState.ShouldBlock(false,true,true,false),"disconnected Windows session remains blocked");
   File.AppendAllText(config,"BlockControllerWhenLocked=true\n");Check(Settings.Load(config).BlockControllerWhenLocked,"Windows lock preference loads");
   File.AppendAllText(config,"StandbyAction=Launch\n");Check(Settings.Load(config).StandbyAction==StandbyButtonAction.Launch,"old launch behavior is configurable");
   File.AppendAllText(config,"StandbyAction=2\n");bool rejected=false;try{Settings.Load(config);}catch{rejected=true;}Check(rejected,"undefined action rejected");
   var store=new BasicDeviceStore(folder);store.Save("TEST0123",new BasicDeviceSettings{Profile=ControllerProfile.Basic,DisplayDim=true});
   var owner=new Owner();var reports=new List<byte[]>();
   using(var engine=WindowsLiveController.Create(s=>{},(p,f)=>{lock(reports)reports.Add((byte[])f.Clone());},0,ownership:owner,basicDirectory:folder,standby:true,nativeApplicationProbe:()=>false)){
    byte[] leds=new byte[81];leds[0]=0x80;leds[1]=124;engine.SetStandbyFrame(leds);
    engine.Tick("test",false,false);
    Check(engine.OwnsController&&!engine.BasicActive&&engine.Standby,"standby acquires panel without starting Basic");
    Check(engine.DeviceSerial=="TEST0123"&&engine.Profile==ControllerProfile.Basic&&engine.DisplayDim,"standby loads the last serial profile and Dim");
    Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"standby panel drains");
    Check(engine.IsWriting&&!engine.PanelWriting,"long-lived NI session is distinct from panel I/O for Dim");
    Check(engine.Detect(),"Detect works before waking");engine.Tick("test",false,false);Check(engine.IdentificationActive,"standby tick retains identification");
    Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"serial display drains");
    lock(reports)Check(reports.Exists(f=>Convert.ToBase64String(f)==Convert.ToBase64String(BankScreen.TextReport(BankScreen.SerialLabel("TEST0123"),true))),"serial is displayed in standby");
    var idle=new byte[64];idle[0]=1;Check(!engine.Feed("test",idle),"standby forwards button input to the hold handler");Check(engine.IdentificationActive,"idle report preserves Detect");
    idle[1]=1;engine.Feed("test",idle);Check(!engine.IdentificationActive,"physical action dismisses Detect in standby");
    engine.SelectDisplayDim(false);Check(store.Load("TEST0123").DisplayDim,"old store remains a snapshot");
    Check(!new BasicDeviceStore(folder).Load("TEST0123").DisplayDim,"Dim updates serial settings in standby");
    long revision=engine.OutputRevision;engine.Pause(false);Check(!engine.OwnsController&&!engine.Detect()&&engine.OutputRevision>revision,"pause releases standby and invalidates display cache");
    engine.Tick("test",false,true);Check(!engine.OwnsController,"blocked standby cannot reacquire");
    engine.Tick("test",false,false);Check(engine.OwnsController,"standby can reacquire after blocker");
    var midiShortcut=new byte[64];midiShortcut[0]=1;midiShortcut[1]=1;midiShortcut[4]=2;engine.Feed("test",midiShortcut);
    Check(engine.PausedForMidiMode&&!engine.OwnsController&&!engine.CanDetect,"standby respects Shift + Maschine MIDI shortcut");
    engine.Resume();engine.Tick("test",false,false);Check(!engine.PausedForMidiMode&&engine.OwnsController,"Resume restores native standby explicitly");
    int resets=owner.Resets;engine.SetStandby(false);Check(!engine.Standby&&engine.Profile==ControllerProfile.Basic,"wake retains last profile");
    Check(owner.Resets==resets&&owner.Granted,"ordinary wake keeps the already granted controller lease");
    engine.SetStandby(true);engine.Tick("test",false,false);Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"transition frame drains");
    lock(reports)Check(reports.FindLast(f=>f[0]==0x80)[1]==124,"transition keeps the power LED at dim brightness");
    Check(leds[1]==124,"transition does not overwrite the cached standby brightness");
    engine.Tick("test",false,false);Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"steady power light drains");
    lock(reports)Check(reports.FindLast(f=>f[0]==0x80)[1]==124,"power light stays steady without a delayed change");
    engine.SelectProfile(ControllerProfile.ControlSurface);engine.SetStandby(true);engine.SetStandby(false);Check(engine.Profile==ControllerProfile.ControlSurface,"standby and wake retain the last Live mode too");
   }
   // Hold one USB write in flight while many new strip positions arrive.
   // Only the final queued position may follow it; stale positions aren't replayed.
   using(var entered=new ManualResetEvent(false))using(var release=new ManualResetEvent(false)){
    var frames=new List<int>();bool hold=false;
    using(var engine=WindowsLiveController.Create(s=>{},(p,f)=>{if(f[0]!=0x80)return;lock(frames)frames.Add(f[80]);if(hold&&f[80]==1){entered.Set();release.WaitOne(2000);}},0,ownership:new Owner(),basicDirectory:folder,standby:true,nativeApplicationProbe:()=>false)){
     engine.Tick("test",false,false);Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"burst baseline drains");
     lock(frames)frames.Clear();hold=true;
     Action<int> position=value=>{var frame=new byte[81];frame[0]=0x80;frame[80]=(byte)value;engine.SetStandbyFrame(frame);engine.Tick("test",false,false);};
     position(1);Check(entered.WaitOne(2000),"first strip write is in flight");
     for(int i=2;i<=25;i++)position(i);
     release.Set();Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"latest strip frame drains");
     lock(frames)Check(frames.Count==2&&frames[0]==1&&frames[1]==25,"24 obsolete positions coalesce into the final strip report");
    }
   }
  }finally{foreach(string file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
  Console.WriteLine("PASS standby ownership, saved mode, Detect, button forwarding and NI-session Dim eligibility");
 }
}
