using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

static class CoordinatorTests {
 const string State="MC8 65535 0 0 11 36 2 0 0 -1 0 0 1 0 0 0 ready";
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static byte[] Pad(bool down){var report=new byte[64];report[0]=2;report[1]=12;report[2]=(byte)(down?0x1c:0x30);report[3]=(byte)(down?128:0);return report;}
 static byte[] Controls(ulong buttons=0,int encoder=0,int strip=0){var report=new byte[64];report[0]=1;for(int n=0;n<5;n++)report[n+1]=(byte)(buttons>>(n*8));report[7]=(byte)encoder;report[10]=(byte)strip;report[11]=(byte)(strip>>8);return report;}
 sealed class Rig : IDisposable {
  public readonly CoordinatorTestPlatform Platform=new CoordinatorTestPlatform();
  public readonly string DirectoryPath=Path.Combine(Path.GetTempPath(),"DmmPortableCoordinator-"+Guid.NewGuid().ToString("N"));
  public readonly UdpClient Script=new UdpClient(new IPEndPoint(IPAddress.Loopback,0));
  public readonly AbletonIntegration Core;
  public Rig(bool standby=false,bool browser=false,Action<CoordinatorTestPlatform> configure=null){
   Directory.CreateDirectory(DirectoryPath);new BasicDeviceStore(DirectoryPath).Save("TEST0123",new BasicDeviceSettings{Profile=ControllerProfile.Basic,Channel=7});
   Platform.WithBrowser=browser;if(configure!=null)configure(Platform);
   Core=new AbletonIntegration(Platform,_=>{},statePort:0,basicDirectory:DirectoryPath,showStartupSplash:false,standby:standby,time:Platform.Now);
   Tick();if(!standby)Core.Feed("hid",Controls());
  }
  public void Send(string packet){byte[] data=Encoding.ASCII.GetBytes(packet);Script.Send(data,data.Length,new IPEndPoint(IPAddress.Loopback,Core.FeedbackPort));}
  public void Hello(bool selected=false){Send("MH1 77 2 "+(selected?"1 1":"0 0")+" 0 ready");}
  public void Tick(bool blocked=false,string path="hid",bool hostRunning=false){Core.Tick(path,hostRunning,blocked);}
  public void Activate(){Core.SetAutomaticallyConnectLive(true);Hello();Tick();Send(State);Tick();Check(Core.LiveControlActive,"headless platform activates the shared coordinator through the script");}
  public void DrainPanels(){Check(SpinWait.SpinUntil(()=>!Core.PanelWriting,2000),"portable panel worker finishes");}
  public void Press(int bit){Core.Feed("hid",Controls(1UL<<bit));Core.Feed("hid",Controls());}
  public void Dispose(){try{Core.Dispose();}finally{Script.Dispose();Directory.Delete(DirectoryPath,true);}}
 }
 static void StandaloneAndHandoff(){
  using(var rig=new Rig()){
   var core=rig.Core;var midi=rig.Platform.Output;
   Check(core.BasicActive&&core.MidiChannel==7&&core.OwnsController,"no-script instrument playing uses shared serial preferences");
   Check(core.Detect(),"portable Detect");rig.DrainPanels();Check(rig.Platform.Screen==LiveScreenText.SerialLabel("TEST0123"),"identification goes through the host renderer");
   core.Feed("hid",Pad(true));Check(midi.Count("on:7:36")==1&&!core.IdentificationActive,"pad input dismisses Detect and plays once");
   core.SetAutomaticallyConnectLive(true);rig.Hello();rig.Send(State);rig.Tick();Check(core.BasicActive&&!core.LiveControlActive,"held local input defers automatic Live activation");
   core.Feed("hid",Pad(false));rig.Hello();rig.Send(State);rig.Tick();Check(core.LiveControlActive&&!core.BasicActive,"physical release permits script-driven activation");
   core.Feed("hid",Pad(true));Check(midi.Count("on:1:36")==1,"Live notes use the integration channel");
   core.SetAutomaticallyConnectLive(false);rig.Tick();Check(core.BasicActive&&midi.Count("off:1:36")==1,"leaving Live releases its held voice");
   core.Feed("hid",Pad(true));Check(midi.Count("on:7:36")==1,"held pad is not replayed into standalone playing");
   core.Feed("hid",Pad(false));core.Feed("hid",Pad(true));core.Feed("hid",Pad(false));Check(midi.Count("on:7:36")==2,"new physical strike works after handoff");
   rig.Hello(true);rig.Tick();Check(!core.OwnsController&&!core.BasicActive,"passive observer protects Maschine with integration off");
   rig.Platform.Now.Milliseconds+=2500;rig.Tick();Check(!core.OwnsController,"lost observer cannot revoke an existing native veto");
   rig.Hello();rig.Tick();Check(core.BasicActive,"fresh native metadata permits ordinary playing again");
   core.SelectClock(MidiClockSource.External,"test clock");rig.Tick();core.SelectClock(MidiClockSource.Internal);rig.Tick();
   Check(rig.Platform.ClockInput.Stops>0&&!rig.Platform.ClockInput.Disposed&&core.ControllerError=="","clock endpoint can be stopped and reopened without reusing a disposed adapter");
  }
 }
 static void TimerPluginAndLifecycle(){
  using(var rig=new Rig()){
   rig.Activate();var core=rig.Core;var platform=rig.Platform;
   core.Feed("hid",Controls());core.Feed("hid",Pad(true));core.Feed("hid",Pad(false));rig.DrainPanels();
   Check(core.FastRefreshActive&&(platform.Leds[52]&3)==3,"real coordinator requests temporary flash refresh");
   platform.Now.Milliseconds+=60;platform.Flash.Fire();rig.DrainPanels();Check(!core.FastRefreshActive&&(platform.Leds[52]&3)==2,"host timer restores the selected pad's steady level and stops");
   rig.Send("MDEV2 2 1 1 0 1 1 0 UmFjaw== R2Fpbg== MC4w 127 ready");rig.Tick();
   core.Feed("hid",Controls());core.Feed("hid",Controls(encoder:1,strip:200));rig.DrainPanels();
   Check(platform.Output.Count("cc:83:1")==1&&platform.Output.Count("cc:94:127")==1,"shared Plug-in routes encoder and strip to Live commands");
   Check(platform.Leds[56]==71&&platform.Leds[80]==71&&core.RefreshIntervalMilliseconds==15,"shared Plug-in renders full strip through host output");
   core.Feed("hid",Pad(true));rig.Tick(path:null);Check(!core.OwnsController,"USB detach deactivates shared coordinator");
   rig.Hello();rig.Send(State);rig.Tick();core.Feed("hid",Pad(true));Check(platform.Output.Count("on:1:36")==2,"USB reattach suppresses a still-held pad");
   core.Feed("hid",Pad(false));core.Feed("hid",Pad(true));core.Feed("hid",Pad(false));Check(platform.Output.Count("on:1:36")==3,"fresh input works after reattach");
   platform.Now.Milliseconds+=2500;rig.Tick();Check(core.BasicActive&&!core.LiveControlActive,"script expiry returns standalone controls");
   core.Pause(false);rig.Tick(blocked:true);Check(!core.OwnsController,"host pause/lock blocks all ownership");
   core.Resume();rig.Tick();Check(core.BasicActive,"host resume works without a script");
   core.SetStandby(true);rig.Tick();Check(core.Standby&&!core.BasicActive&&core.OwnsController,"shared standby retains permission");
   rig.Hello();rig.Send(State);rig.Tick();Check(core.Standby&&!core.LiveControlActive,"script cannot wake standby");
   core.SetStandby(false);rig.Hello();rig.Send(State);rig.Tick();Check(core.LiveControlActive,"wake returns ready integration");
   platform.Permission.Available=false;rig.Tick();Check(!core.OwnsController,"NI permission loss closes input on any host");
  }
 }
 static void LocalPlaybackAndBrowser(){
  using(var rig=new Rig()){
   rig.Press(30);rig.Core.Feed("hid",Pad(true));rig.Core.Feed("hid",Pad(false));
   Check(rig.Core.HasLocalPattern&&rig.Platform.Basic.Sequence.Playing,"hardware Step starts the common local sequence");
   rig.Core.SetAutomaticallyConnectLive(true);rig.Hello();rig.Send(State);rig.Tick();Check(rig.Core.BasicActive,"local playback defers Live");
   rig.Press(24);rig.Hello();rig.Send(State);rig.Tick();Check(rig.Core.LiveControlActive,"stopped local playback permits Live");
   rig.Send("MB1 2 1 ready");rig.Send("MBK1 2 37");rig.Tick();Check(rig.Core.LiveControlActive,"optional browser adapter may be unavailable without breaking the coordinator");
  }
  using(var rig=new Rig(browser:true)){
   rig.Activate();rig.Send("MB1 2 1 ready");rig.Send("MBK1 2 37");rig.Send("MBK1 2 19");rig.Tick();
   Check(rig.Platform.BrowserOutput.Commands.Contains(37)&&!rig.Platform.BrowserOutput.Commands.Contains(19),"browser uses validated logical commands through a host capability");
   int previous=rig.Platform.BrowserOutput.Commands.Count;rig.Core.SetAutomaticallyConnectLive(false);rig.Tick();rig.Send("MBK1 2 39");rig.Tick();
   Check(rig.Platform.BrowserOutput.Commands.Count==previous,"passive integration does not navigate the host browser");
  }
 }
 static void ImmediateLightsAndCapture(){
  using(var idle=new Rig(standby:true)){Check(idle.Core.MidiReady && idle.Core.Standby,"standby keeps the MIDI endpoint ready for DAW startup");}
  using(var rig=new Rig()){
   rig.Activate();rig.DrainPanels();
   Check(rig.Platform.Leds[34]==124,"Events remains a Clip View shortcut outside note editing");
   rig.Send("MCA1 2 1 ready");rig.Send("ME1 2 305 ready");rig.Tick();rig.DrainPanels();
   rig.Core.Feed("hid",Controls(1UL<<25));rig.DrainPanels();
   Check(rig.Platform.Leds[52]!=0 && rig.Platform.Leds[48]!=0,"Undo and quantize light in the same local Shift frame");
   rig.Core.Feed("hid",Controls());rig.Press(13);
   Check(rig.Platform.Output.Count("cc:99:127")==1,"Notes sends Capture MIDI once");
   rig.Send("MCA1 2 0 ready");rig.Tick();rig.Press(13);
   Check(rig.Platform.Output.Count("cc:99:127")==1,"unavailable Capture MIDI stays passive");
   rig.Send("MR1 3 120 0 0 ready");rig.Send(State.Replace("36 2 ","36 3 "));rig.Tick();rig.DrainPanels();
   Check(rig.Platform.Leds[18]!=0,"clock before the new track state lights Note Repeat on its first frame");
   rig.Hello(true);rig.Tick();rig.DrainPanels();Check(!rig.Core.OwnsController,"native track handoff still releases ownership");
   int writes=rig.Platform.LedWrites;rig.Platform.Now.Milliseconds+=100;rig.Tick();rig.DrainPanels();Check(rig.Platform.LedWrites==writes,"no trailing LED frames after native handoff");
  }
 }
 static void NativeTrackLightingHandoff(){
  var frames=new List<byte[]>();
  using(var rig=new Rig(configure:platform=>platform.BeforePanelWrite=report=>{if(report[0]==0x80)lock(frames)frames.Add((byte[])report.Clone());})){
   rig.Activate();rig.DrainPanels();
   int writes;lock(frames)writes=frames.Count;
   int releases=rig.Platform.Permission.ReleaseRequests;
   rig.Hello(true);rig.Tick();rig.DrainPanels();
   Check(!rig.Core.OwnsController&&rig.Platform.Permission.ReleaseRequests==releases+1,"Maschine selection releases actual controller ownership");
   lock(frames)Check(frames.Count==writes,"Maschine handoff emits no extra Manager lighting frame");
   rig.Hello();rig.Tick();rig.DrainPanels();
   Check(rig.Core.LiveControlActive,"return from Maschine reacquires Live controls");
   lock(frames)Check(frames.Count>writes&&frames.TrueForAll(frame=>Array.FindIndex(frame,1,value=>value!=0)>=0),"return from Maschine sends populated Manager frames");
  }
 }
 static void ClosedLiveScriptPeer(){
  using(var rig=new Rig()){
   rig.Activate();rig.Tick(hostRunning:true);rig.DrainPanels();
   int releases=rig.Platform.Permission.ReleaseRequests;
   rig.Script.Close();
   for(int tick=0;tick<50;tick++){rig.Platform.Now.Milliseconds+=50;rig.Tick();Thread.Sleep(5);}
   Check(rig.Core.BasicActive&&rig.Core.OwnsController,"closed Live UDP peer returns to Basic");
   using(var restarted=new UdpClient(new IPEndPoint(IPAddress.Loopback,0))){
    foreach(string message in new[]{"MH1 88 3 0 0 0 ready",State.Replace("36 2 ","36 3 ")}){
     byte[] packet=Encoding.ASCII.GetBytes(message);restarted.Send(packet,packet.Length,new IPEndPoint(IPAddress.Loopback,rig.Core.FeedbackPort));
    }
    for(int tick=0;tick<5;tick++){rig.Tick();Thread.Sleep(10);}
    Check(rig.Core.LiveControlActive,"Live can return through a new UDP peer");
   }
   Check(rig.Platform.Permission.ReleaseRequests==releases,"script socket closure and restart retain controller ownership");
  }
 }
 static void LiveExitKeepsControllerAccess(){
  foreach(bool hostStillRunning in new[]{false,true}){
   var frames=new List<byte[]>();
   using(var rig=new Rig(configure:platform=>platform.BeforePanelWrite=report=>{if(report[0]==0x80)lock(frames)frames.Add((byte[])report.Clone());})){
    rig.Activate();rig.Tick(hostRunning:true);rig.DrainPanels();
    rig.Core.Feed("hid",Pad(true));rig.DrainPanels();
    int releases=rig.Platform.Permission.ReleaseRequests;
    lock(frames)frames.Clear();
    // NI ownership metadata expires before the two-second script heartbeat.
    rig.Platform.Now.Milliseconds+=1100;rig.Tick(hostRunning:hostStillRunning);rig.DrainPanels();
    Check(rig.Core.BasicActive&&rig.Core.OwnsController,"expired Live ownership metadata returns directly to Basic");
    Check(rig.Platform.Permission.ReleaseRequests==releases,"Live exit keeps the acquired NI session");
    Check(rig.Platform.Output.Count("off:1:36")==1,"Live exit releases its held note");
    lock(frames)Check(frames.Count>0&&frames.TrueForAll(frame=>Array.FindIndex(frame,1,value=>value!=0)>=0),"Basic replaces Live lighting with a populated frame");
    rig.Core.Feed("hid",Pad(true));Check(rig.Platform.Output.Count("on:7:36")==0,"held Live pad stays suppressed in Basic");
    rig.Core.Feed("hid",Pad(false));rig.Core.Feed("hid",Pad(true));rig.Core.Feed("hid",Pad(false));
    Check(rig.Platform.Output.Count("on:7:36")==1,"new Basic strike works after Live exit");
   }
  }
  using(var rig=new Rig()){
   rig.Activate();rig.Hello(true);rig.Tick(hostRunning:true);rig.DrainPanels();
   rig.Platform.Now.Milliseconds+=1100;rig.Tick(hostRunning:false);rig.DrainPanels();
   Check(!rig.Core.OwnsController&&!rig.Core.BasicActive,"Maschine veto remains during Live shutdown discovery");
   rig.Platform.Now.Milliseconds+=1000;rig.Tick(hostRunning:false);rig.DrainPanels();
   Check(rig.Core.BasicActive,"confirmed Live exit clears its former Maschine veto");
  }
 }
 static void PanelScreenUnderLedUpdates(){
  using(var firstLed=new ManualResetEventSlim())using(var continueWrite=new ManualResetEventSlim()){
   var reports=new List<byte>();int ledCount=0;
   using(var rig=new Rig(configure:platform=>platform.BeforePanelWrite=report=>{
    lock(reports)reports.Add(report[0]);
    if(report[0]==0x80&&Interlocked.Increment(ref ledCount)==1){firstLed.Set();if(!continueWrite.Wait(2000))throw new TimeoutException("test LED gate");}
   })){
    try{Check(firstLed.Wait(2000),"initial LED write starts");rig.Core.Feed("hid",Controls(1UL<<25));}
    finally{continueWrite.Set();}
    rig.DrainPanels();
    lock(reports){int screen=reports.IndexOf(0xe0),secondLed=reports.IndexOf(0x80,1);
     Check(screen>0&&secondLed>screen,"pending LED-only updates allow the current OLED screen to finish");}
   }
  }
 }
 static void PanelOwnerCheck(){
  using(var rig=new Rig()){
   rig.Activate();rig.DrainPanels();
   int written=rig.Platform.PanelAttempts;
   rig.Platform.NativeRunning=true;
   rig.Core.Feed("hid",Controls(1UL<<25));rig.DrainPanels();
   Check(rig.Platform.PanelAttempts==written,"a competing application blocks the next panel batch before the next timer tick");
   rig.Platform.NativeRunning=false;
   rig.Core.Feed("hid",Controls());rig.DrainPanels();
   Check(rig.Platform.PanelAttempts>written,"subsequent updates recheck ownership");
  }
 }
 static void PanelCacheBetweenUpdates(){
  foreach(bool live in new[]{false,true})using(var rig=new Rig()){
   if(live)rig.Activate();rig.DrainPanels();
   int screenWrites=rig.Platform.OledWrites;
   int ledWrites=rig.Platform.LedWrites;
   rig.Core.Feed("hid",Controls(1UL<<25));rig.DrainPanels();
   rig.Core.Feed("hid",Controls());rig.DrainPanels();
   Check(rig.Platform.LedWrites>=ledWrites+2,"modifier lights update across idle panel workers");
   Check(rig.Platform.OledWrites==screenWrites,"unchanged OLED is preserved across idle panel workers: "+screenWrites+" -> "+rig.Platform.OledWrites);
   rig.Tick(blocked:true);rig.DrainPanels();
   if(live){rig.Hello();rig.Send(State);}rig.Tick();rig.DrainPanels();
   Check(rig.Platform.OledWrites==screenWrites+2,"renewed controller ownership sends both OLED halves again");
  }
 }
 static void PanelFailureRecovery(){
  // A failed display must not stop music or require another physical gesture.
  foreach(int mode in new[]{0,1,2})using(var rig=new Rig(standby:mode==1)){
   if(mode==2)rig.Activate();rig.DrainPanels();
   rig.Platform.FailPanelOutput=true;Check(rig.Core.Detect(),"fault test identification");rig.DrainPanels();
   Check(rig.Core.ControllerError.Contains("test HID output timeout"),"output failure reaches connection details");
   int attempts=rig.Platform.PanelAttempts;
   if(mode!=1){rig.Core.Feed("hid",Pad(true));rig.Core.Feed("hid",Pad(false));int channel=mode==2?1:7;
    Check(rig.Platform.Output.Count("on:"+channel+":36")==1&&rig.Platform.Output.Count("off:"+channel+":36")==1,"panel failure preserves note input and release");}
   rig.Platform.Now.Milliseconds+=999;
   if(mode==2){rig.Hello();rig.Send(State);}rig.Tick();rig.DrainPanels();
   Check(rig.Platform.PanelAttempts==attempts,"new input and ticks respect output retry delay");
   rig.Platform.FailPanelOutput=false;rig.Platform.Now.Milliseconds++;
   if(mode==2){rig.Hello();rig.Send(State);}rig.Tick();rig.DrainPanels();
   Check(rig.Platform.PanelAttempts>attempts&&rig.Core.ControllerError=="","retry recovers without another controller gesture");
   Check(mode==1?rig.Platform.Screen==LiveScreenText.SerialLabel("TEST0123"):!rig.Platform.Screen.Contains("TEST0123"),"retry uses the latest screen, including unchanged standby identification");
  }
  using(var rig=new Rig()){
   rig.DrainPanels();rig.Platform.FailPanelOutput=true;rig.Core.Detect();rig.DrainPanels();int attempts=rig.Platform.PanelAttempts;
   rig.Tick(blocked:true);rig.Platform.FailPanelOutput=false;rig.Platform.Now.Milliseconds+=2000;rig.Tick(blocked:true);rig.DrainPanels();
   Check(rig.Platform.PanelAttempts==attempts,"ownership loss cancels deferred output retries");
  }
  using(var rig=new Rig()){
   rig.DrainPanels();int releases=rig.Platform.Permission.ReleaseRequests;
   rig.Platform.FailPanelOutput=true;rig.Core.Detect();rig.DrainPanels();
   for(int i=0;i<8;i++){rig.Platform.Now.Milliseconds+=1000;rig.Tick();rig.DrainPanels();}
   Check(rig.Platform.Permission.ReleaseRequests==releases+1,"persistent panel timeouts reconnect ownership once per failure episode");
   Check(rig.Core.ControllerRetryAvailable,"persistent output failure exposes manual controller recovery");
   rig.Platform.FailPanelOutput=false;rig.Platform.Now.Milliseconds+=1000;rig.Tick();rig.DrainPanels();
   Check(!rig.Core.ControllerRetryAvailable&&rig.Core.ControllerError=="","successful complete output clears recovery state");
  }
 }
 static void ClipNavigationExit(){
  using(var rig=new Rig()){
   rig.Activate();rig.Send("MNAV1 2 1 2 Mi4xLjE= ready");rig.Tick();rig.DrainPanels();
   Check(rig.Platform.Screen.StartsWith("CLIP POSITION")&&rig.Platform.Leds[9]==0&&rig.Platform.Leds[10]==0,"clip position has a distinct screen and no Arrangement marker pages");
   rig.Press(34);Check(rig.Platform.Output.Count("cc:86:127")==1,"plain Variation exits navigation through its normal hardware edge");
   rig.Send("MNAV1 2 0 0 - ready");rig.Tick();rig.Press(34);
   Check(rig.Platform.Output.Count("cc:86:127")==1,"plain Variation outside Navigate leaves the mode unchanged");
  }
  using(var rig=new Rig()){
   rig.Activate();rig.Send("MK2 2 1 1 5 65 65,67,69,70,72,74,76,77,79,81,82,84,86,88,89,91 TWFqb3I= 1 ready");rig.Tick();
   rig.Core.Feed("hid",Controls((1UL<<25)|(1UL<<39)));rig.Core.Feed("hid",Controls());
   Check(rig.Platform.Output.Count("cc:100:127")==1&&rig.Platform.Output.Count("cc:100:0")==1,"Shift encoder hardware edge sends the complete Keyboard reset command");
   rig.Press(39);Check(rig.Platform.Output.Count("cc:36:127")==1,"plain Keyboard reset retains the existing octave command");
  }
 }
 static void StartupAndCleanup(){
  string folder=Path.Combine(Path.GetTempPath(),"DmmCoordinatorStartup-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  try{
   foreach(string stage in new[]{"timer","browser","repeat","activity","clock","basic"}){
    var host=new CoordinatorTestPlatform{FailAt=stage};int port;using(var reserve=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))port=((IPEndPoint)reserve.Client.LocalEndPoint).Port;
    bool failed=false;try{new AbletonIntegration(host,_=>{},statePort:port,basicDirectory:folder);}catch(InvalidOperationException){failed=true;}
    Check(failed&&host.Output.Disposed&&host.Permission.Disposed,"failed startup releases acquired adapters at "+stage);
    Check(host.Flash==null||host.Flash.Disposed,"startup timer cleanup");Check(host.Repeater==null||host.Repeater.Disposed,"startup music cleanup");
    using(var rebound=new UdpClient(new IPEndPoint(IPAddress.Loopback,port))){}
   }
   var platform=new CoordinatorTestPlatform();var core=new AbletonIntegration(platform,_=>{},statePort:0,basicDirectory:folder);int releasedPort=core.FeedbackPort;platform.Output.FailDispose=true;
   bool aggregate=false;try{core.Dispose();}catch(AggregateException){aggregate=true;}
   Check(aggregate&&platform.Permission.Disposed&&platform.ClockInput.Disposed&&platform.Inputs.Disposed&&platform.Flash.Disposed&&platform.Repeater.Disposed,"shutdown continues after an adapter fails");
   using(var rebound=new UdpClient(new IPEndPoint(IPAddress.Loopback,releasedPort))){}
  }finally{Directory.Delete(folder,true);}
 }
 static void ChordPlaying(){
  const string layout="MK2 2 1 1 0 60 60,62,64,65,67,69,71,72,74,76,77,79,81,83,84,86 TWFqb3I= 1 ready";
  const string scale="MKS1 2 0 1 0,2,4,5,7,9,11 TWFqb3I= ready";
  using(var rig=new Rig()){
   rig.Activate();rig.Press(29);Check(rig.Platform.Output.Count("cc:32:127")==1,"Chords requests Live's melodic layout rather than an unknown command");rig.Send(layout);rig.Send(scale);rig.Tick();rig.DrainPanels();Check(rig.Platform.Leds[30]==127&&rig.Platform.Screen.StartsWith("CHORD BANK"),"Live Chords has its own hardware page and light");
   rig.Core.Feed("hid",Pad(true));var second=Pad(true);second[1]=14;rig.Core.Feed("hid",second);Check(rig.Platform.Output.Count("on:1:60")==1&&rig.Platform.Output.Count("on:1:64")==1&&rig.Platform.Output.Count("on:1:67")==1&&rig.Platform.Output.Count("on:1:71")==1,"Live emits expanded chords with shared tones only once");rig.Core.Feed("hid",Pad(false));Check(rig.Platform.Output.Count("off:1:60")==1&&rig.Platform.Output.Count("off:1:64")==0,"Live keeps the other chord's shared voices");second=Pad(false);second[1]=14;rig.Core.Feed("hid",second);Check(rig.Platform.Output.Count("off:1:64")==1&&rig.Platform.Output.Count("off:1:67")==1&&rig.Platform.Output.Count("off:1:71")==1,"Live chord releases are balanced");
   rig.Core.Feed("hid",Pad(true));rig.Hello(true);rig.Tick();Check(!rig.Core.OwnsController&&rig.Platform.Output.Count("off:1:60")==2,"NI handoff releases chord voices");rig.Hello();rig.Send(State);rig.Tick();rig.Core.Feed("hid",Pad(true));Check(rig.Platform.Output.Count("on:1:60")==2,"return from NI does not replay a held chord");rig.Core.Feed("hid",Pad(false));
   rig.Press(28);rig.Core.Feed("hid",Pad(true));Check(rig.Platform.Output.Count("on:1:60")==3&&rig.Platform.Output.Count("on:1:64")==2,"Keyboard returns to single notes after Chords");rig.Core.Feed("hid",Pad(false));
  }
  using(var rig=new Rig()){
   rig.Activate();rig.Press(29);rig.Send(layout);rig.Tick();rig.DrainPanels();Check(rig.Platform.Screen.Contains("Update Live script"),"old script remains usable and explains missing chord-scale data");rig.Core.Feed("hid",Pad(true));Check(rig.Platform.Output.Count("on:1:60")==0,"missing intervals cannot produce a guessed chord");rig.Core.Feed("hid",Pad(false));
   rig.Send(scale.Replace("MKS1 2 ","MKS1 1 "));rig.Tick();rig.Core.Feed("hid",Pad(true));Check(rig.Platform.Output.Count("on:1:60")==0,"wrong track epoch cannot supply chord rules");rig.Core.Feed("hid",Pad(false));rig.Send(scale);rig.Tick();rig.Core.Feed("hid",Pad(true));Check(rig.Platform.Output.Count("on:1:60")==1,"complete matching feedback recovers Chords");rig.Core.Feed("hid",Pad(false));
  }
 }
 public static void Run(){
  StandaloneAndHandoff();TimerPluginAndLifecycle();LocalPlaybackAndBrowser();ImmediateLightsAndCapture();LiveExitKeepsControllerAccess();ClosedLiveScriptPeer();NativeTrackLightingHandoff();PanelOwnerCheck();PanelCacheBetweenUpdates();PanelScreenUnderLedUpdates();PanelFailureRecovery();ClipNavigationExit();ChordPlaying();StartupAndCleanup();
  Console.WriteLine("PASS actual portable coordinator: standalone/Live, held input, passive Maschine, timeout, Step, Plug-in, flash, browser, lifecycle and failed startup/cleanup");
 }
}
