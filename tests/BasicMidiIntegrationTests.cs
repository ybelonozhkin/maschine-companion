using System;
using System.IO;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

partial class NativeMidiTests {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct ClockOutputCaps {public ushort manufacturer,product;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public ushort technology,voices,notes,channelMask;public uint support;}
 [DllImport("winmm.dll")]static extern uint midiOutGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern uint midiOutGetDevCapsW(UIntPtr id,out ClockOutputCaps caps,uint size);
 [DllImport("winmm.dll")]static extern uint midiOutOpen(out IntPtr handle,uint id,IntPtr callback,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")]static extern uint midiOutShortMsg(IntPtr handle,uint message);
 [DllImport("winmm.dll")]static extern uint midiOutClose(IntPtr handle);
 static byte[] BasicPad(int kind){var report=new byte[64];report[0]=2;report[1]=12;report[2]=(byte)(kind|12);report[3]=128;return report;}
 static void BasicProfileTests(){
  string folder=Path.Combine(Path.GetTempPath(),"MikroBasicIntegration-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"companion.ini"),"ClockSource=Internal\n");
  var store=new BasicDeviceStore(folder);store.Save("TEST0123",new BasicDeviceSettings{Profile=ControllerProfile.ControlSurface,Channel=7,FixedVelocity=81});
  var screens=new List<byte[]>();
  try{var owner=new FakeNi{Granted=true};using(var integration=WindowsLiveController.Create(Console.WriteLine,(p,f)=>{if(f.Length==265)lock(screens)screens.Add((byte[])f.Clone());},39477,browserKeyWriter:k=>{},showStartupSplash:false,ownership:owner,basicDirectory:folder))using(var sender=new UdpClient()){
   Action<bool> tick=host=>{owner.Granted=true;integration.Tick("test-device",host,false);};
   Check(SpinWait.SpinUntil(()=>{tick(false);return integration.BasicActive;},8000),"Basic works with no Live process or script");Check(integration.DeviceSerial=="TEST0123"&&integration.MidiChannel==7,"serial configuration is loaded before input");Check(integration.FixedVelocity==81,"per-device Fixed Velocity reaches the Live and Basic engines");
   uint input=uint.MaxValue;for(uint i=0;i<midiInGetNumDevs();i++){Caps caps;if(midiInGetDevCapsW((UIntPtr)i,out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0&&caps.name=="Deluxe Mikro Manager")input=i;}Check(input!=uint.MaxValue,"Basic input port");IntPtr handle;Check(midiInOpen(out handle,input,callback,UIntPtr.Zero,0x30000)==0,"Basic capture open");IntPtr clockOutput=IntPtr.Zero;
   try{Check(midiInStart(handle)==0,"Basic capture start");lock(received)received.Clear();
    Check(integration.Detect()&&integration.IdentificationActive,"Detect is available on the owned controller");
    Check(SpinWait.SpinUntil(()=>{lock(screens)return screens.Count>=2&&Convert.ToBase64String(LatestTop(screens))==Convert.ToBase64String(BankScreen.TextReport(BankScreen.SerialLabel("TEST0123"),false))&&Convert.ToBase64String(LatestBottom(screens))==Convert.ToBase64String(BankScreen.TextReport(BankScreen.SerialLabel("TEST0123"),true));},1000),"Detect sends the correct serial to both OLED halves");
    tick(false);Check(integration.IdentificationActive,"ordinary state updates do not expire Detect");
    integration.Feed("test-device",BasicPad(0x10));Check(SpinWait.SpinUntil(()=>Count()==1,1000),"Basic note delivered");Check(!integration.IdentificationActive,"first strike dismisses identification and still sends its note");lock(received)Check(received[0]==(uint)(0x96|(36<<8)|(100<<16)),"Basic channel and velocity are real MIDI");
    integration.SelectDisplayDim(true);var deviceSettings=new BasicDeviceStore(folder).Load("TEST0123");Check(deviceSettings.DisplayDim&&Count()==1,"per-device Dim is saved without cutting the held Basic note");
    Action live=()=>{byte[] packet=Encoding.ASCII.GetBytes("MC8 65535 0 0 11 36 2 0 0 -1 0 0 1 0 0 0 ready");sender.Send(packet,packet.Length,new IPEndPoint(IPAddress.Loopback,39477));tick(true);};
    live();Thread.Sleep(20);Check(integration.BasicActive&&Count()==1,"Live readiness does not cut a held Basic note");integration.Feed("test-device",BasicPad(0x30));Check(SpinWait.SpinUntil(()=>Count()==2,1000),"held Basic release delivered");live();Check(!integration.BasicActive&&integration.OwnsController,"idle Basic transitions to Live");
    var detectDial=new byte[64];detectDial[0]=1;integration.Feed("test-device",detectDial);lock(received)received.Clear();Check(integration.Detect(),"Detect works in Control surface too");detectDial[7]=1;integration.Feed("test-device",detectDial);Check(!integration.IdentificationActive&&SpinWait.SpinUntil(()=>Count()==1,1000),"first Live encoder movement dismisses Detect and is not swallowed");lock(received)Check(received[0]==(uint)(0xb0|(65<<8)|(1<<16)),"Live encoder keeps its normal bank command");
    integration.SelectProfile(ControllerProfile.Basic);Check(SpinWait.SpinUntil(()=>{live();return integration.BasicActive;},1000),"explicit Basic remains Basic with Live connected");Check(new BasicDeviceStore(folder).Load("TEST0123").Profile==ControllerProfile.Basic,"profile saved by serial");
    lock(received)received.Clear();var plugin=new byte[64];plugin[0]=1;plugin[1]=64;integration.Feed("test-device",plugin);plugin[1]=0;integration.Feed("test-device",plugin);Thread.Sleep(20);Check(Count()==0,"Basic does not emit proprietary Live control CCs");
    var basicIdle=new byte[64];basicIdle[0]=1;integration.Feed("test-device",basicIdle);Check(integration.Detect(),"repeat Detect");integration.Feed("test-device",basicIdle);Check(integration.IdentificationActive,"duplicate idle HID does not dismiss Detect");basicIdle[10]=100;integration.Feed("test-device",basicIdle);Check(!integration.IdentificationActive,"strip contact dismisses Detect");
    integration.SelectChannel(9);integration.Feed("test-device",BasicPad(0x10));integration.Feed("test-device",BasicPad(0x30));Check(SpinWait.SpinUntil(()=>Count()==2,1000),"channel change delivery");lock(received)Check((received[0]&255)==0x98&&(received[1]&255)==0x88,"note on/off use selected channel");
    AftertouchWireTests(integration,tick,live,folder);
    integration.SetStandby(true);tick(false);Check(integration.CanDetect&&!integration.BasicActive,"standby retains panel ownership and Detect");
    DrainMidi(integration);lock(received)received.Clear();
    integration.Feed("test-device",ExpressionReport(13,0x10,3200));DrainMidi(integration);
    lock(received)Check(!received.Exists(v=>(v&0xf0)==0x90),"standby pads send no notes");
    integration.SetStandby(false);integration.Resume();Check(SpinWait.SpinUntil(()=>{tick(false);return integration.BasicActive;},1000),"wake resumes saved Basic mode");
    integration.Feed("test-device",ExpressionReport(13,0x10,3200));DrainMidi(integration);
    lock(received)Check(!received.Exists(v=>(v&0xf0)==0x90),"pad first held in standby cannot retrigger on wake");
    integration.Feed("test-device",ExpressionReport(13,0x30));integration.Feed("test-device",ExpressionReport(13,0x10,3200));integration.Feed("test-device",ExpressionReport(13,0x30));DrainMidi(integration);
    lock(received)Check(received.FindAll(v=>(v&0xf0)==0x90).Count==1&&received.FindAll(v=>(v&0xf0)==0x80).Count==1,"fresh strike after standby has balanced note on/off");
    integration.SelectClock(MidiClockSource.External,"Deluxe Mikro Manager Send");deviceSettings=new BasicDeviceStore(folder).Load("TEST0123");Check(deviceSettings.ClockSource==MidiClockSource.External&&deviceSettings.ClockInput=="Deluxe Mikro Manager Send"&&deviceSettings.DisplayDim,"clock input/source and Dim share the selected serial settings");tick(true);uint output=uint.MaxValue;for(uint i=0;i<midiOutGetNumDevs();i++){ClockOutputCaps caps;if(midiOutGetDevCapsW((UIntPtr)i,out caps,(uint)Marshal.SizeOf(typeof(ClockOutputCaps)))==0&&caps.name=="Deluxe Mikro Manager")output=i;}Check(output!=uint.MaxValue&&midiOutOpen(out clockOutput,output,IntPtr.Zero,UIntPtr.Zero,0)==0,"clock return port open");
    Check(midiOutShortMsg(clockOutput,0xfa)==0,"external Start send");for(int i=0;i<30;i++){Check(midiOutShortMsg(clockOutput,0xf8)==0,"external Clock send");Thread.Sleep(21);tick(true);}
    var clock=(BasicClock)typeof(AbletonIntegration).GetField("basicClock",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(integration);Console.WriteLine("External clock loopback: available="+clock.Read().Available+", tempo="+clock.Tempo);Check(clock.Read().Available&&clock.Tempo>=20&&clock.Tempo<=999,"external clock received through real virtual MIDI return route");
    midiOutShortMsg(clockOutput,0xfc);tick(true);Thread.Sleep(1100);tick(true);Check(!clock.Read().Available,"clock loss detected");lock(received)received.Clear();integration.Feed("test-device",BasicPad(0x10));integration.Feed("test-device",BasicPad(0x30));Check(SpinWait.SpinUntil(()=>Count()==2,1000),"ordinary notes still play while external clock waits");
    Check(integration.Detect(),"Detect before Pause");integration.Pause(true);Check(!integration.OwnsController&&!integration.IdentificationActive&&!integration.Detect(),"Pause cancels Detect and cannot reacquire the controller through identification");
   }finally{if(clockOutput!=IntPtr.Zero)midiOutClose(clockOutput);midiInStop(handle);midiInClose(handle);}
  }}finally{foreach(string file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
  Console.WriteLine("PASS Basic real MIDI channel routing, serial profile, deferred Live transition, external clock return route and clock-loss playing");
 }
 static byte[] ExpressionReport(int pad,int kind,int raw=0){var report=new byte[64];report[0]=2;report[1]=(byte)pad;report[2]=(byte)(kind|(raw>>8));report[3]=(byte)raw;return report;}
 static void AftertouchWireTests(AbletonIntegration integration,Action<bool> tick,Action live,string folder){
  Func<uint,int> count=packed=>{lock(received)return received.FindAll(v=>v==packed).Count;};
  Action clear=()=>{Thread.Sleep(20);lock(received)received.Clear();};
  Action<int,int,int> feed=(pad,kind,raw)=>integration.Feed("test-device",ExpressionReport(pad,kind,raw));
  Func<int,int,int,uint> message=(status,note,value)=>(uint)(status|(note<<8)|(value<<16));
  clear();integration.SelectAftertouch(AftertouchMode.Polyphonic);
  Check(new BasicDeviceStore(folder).Load("TEST0123").Aftertouch==AftertouchMode.Polyphonic,"aftertouch mode persists by serial");
  feed(12,0x40,4095);Thread.Sleep(15);Check(Count()==0,"pressure before Note On is not forwarded");
  feed(12,0x10,3200);feed(12,0x40,4095);
  Check(SpinWait.SpinUntil(()=>count(message(0xa8,36,127))==1,1000),"Basic poly pressure carries the note, channel and full-scale value");
  feed(12,0x40,4095);feed(12,0x40,4080);Thread.Sleep(20);Check(count(message(0xa8,36,127))==1,"duplicate quantized pressure is suppressed on the wire");
  Thread.Sleep(80);tick(true);Check(count(message(0xa8,36,0))==0,"quiet pressure interval retains the held value");
  feed(13,0x10,3200);feed(13,0x40,2048);feed(12,0x30,0);
  Check(SpinWait.SpinUntil(()=>count(message(0xa8,36,0))==1&&count(message(0xa8,37,64))==1,1000),"releasing one pad clears only that note's poly pressure");
  Check(count(message(0xa8,37,0))==0,"other note's pressure remains held");
  integration.SelectAftertouch(AftertouchMode.Channel);
  Check(SpinWait.SpinUntil(()=>count(message(0xa8,37,0))==1&&count(message(0xd8,64,0))==1,1000),"Channel selection clears Poly and applies the retained held value");
  feed(12,0x10,3200);feed(12,0x40,4095);feed(13,0x40,1024);
  Check(SpinWait.SpinUntil(()=>count(message(0xd8,127,0))==1,1000),"channel pressure is maximum, not sum");
  feed(12,0x30,0);Check(SpinWait.SpinUntil(()=>count(message(0xd8,32,0))==1,1000),"channel pressure falls back to the remaining pad");
  feed(13,0x30,0);Check(SpinWait.SpinUntil(()=>count(message(0xd8,0,0))==1,1000),"last release resets channel pressure");
  clear();feed(12,0x10,3200);feed(12,0x40,4095);feed(12,0x40,0);
  Check(SpinWait.SpinUntil(()=>count(message(0xd8,0,0))==1,1000)&&count(message(0x98,36,100))==1&&count(message(0x88,36,0))==0,"zero pressure does not release or retrigger the held note");feed(12,0x30,0);
  integration.SelectAftertouch(AftertouchMode.Polyphonic);clear();feed(12,0x10,3200);feed(12,0x40,4095);
  Check(SpinWait.SpinUntil(()=>count(message(0xa8,36,127))==1,1000),"poly pressure restored");
  integration.SelectChannel(10);Check(SpinWait.SpinUntil(()=>count(message(0xa8,36,0))==1&&count(message(0x88,36,0))==1,1000),"channel change cleans up old-channel pressure and note");
  clear();feed(12,0x40,4095);feed(12,0x10,3200);Thread.Sleep(15);Check(Count()==0,"cancelled held pad cannot send pressure into a new channel");feed(12,0x30,0);
  integration.SelectChannel(9);integration.SelectAftertouch(AftertouchMode.Off);clear();feed(12,0x10,3200);feed(12,0x40,4095);feed(12,0x30,0);Check(SpinWait.SpinUntil(()=>Count()==2,1000),"Off preserves ordinary notes with no expression traffic");
  integration.SelectProfile(ControllerProfile.ControlSurface);Check(SpinWait.SpinUntil(()=>{live();return !integration.BasicActive&&integration.OwnsController;},1000),"aftertouch test enters Live");
  integration.SelectAftertouch(AftertouchMode.Polyphonic);clear();feed(12,0x10,3200);feed(12,0x40,4095);
  Check(SpinWait.SpinUntil(()=>count(message(0xa0,36,127))==1,1000),"Control surface sends ordinary poly pressure on Live's note channel");
  feed(12,0x30,0);Check(SpinWait.SpinUntil(()=>count(message(0xa0,36,0))==1,1000),"Live release resets pressure");
  integration.SelectProfile(ControllerProfile.Basic);Check(SpinWait.SpinUntil(()=>{live();return integration.BasicActive;},1000),"return to Basic");
  clear();feed(12,0x10,3200);feed(12,0x40,4095);Check(SpinWait.SpinUntil(()=>count(message(0xa8,36,127))==1,1000),"Basic pressure before pause");
  integration.Pause(true);Check(SpinWait.SpinUntil(()=>count(message(0xa8,36,0))==1&&count(message(0x88,36,0))==1,1000),"Pause releases pressure and note");
  integration.Resume();Check(SpinWait.SpinUntil(()=>{tick(true);return integration.BasicActive;},1000),"resume after pressure cleanup");
  feed(12,0x30,0);integration.SelectAftertouch(AftertouchMode.Off);clear();
  Console.WriteLine("PASS real MIDI aftertouch modes, normalization, deduplication, independent voices, held mode change, channel cleanup, Live and Pause");
 }
}

partial class NativeMidiTests {
 static void LifecycleWireTests(){
  foreach(ControllerProfile profile in new[]{ControllerProfile.Basic,ControllerProfile.ControlSurface})
   foreach(string interruption in new[]{"blocked","disconnect","path change","ownership loss","pause","standby","Live exit","feedback timeout","dispose"}){
    if(profile==ControllerProfile.Basic&&(interruption=="Live exit"||interruption=="feedback timeout"))continue;
    string label=profile+" / "+interruption;
    string folder=Path.Combine(Path.GetTempPath(),"MikroLifecycle-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
    new BasicDeviceStore(folder).Save("TEST0123",new BasicDeviceSettings{Profile=profile,Channel=7,Aftertouch=AftertouchMode.Polyphonic});
    var owner=new FakeNi{Granted=true};
    try{using(var integration=WindowsLiveController.Create(Console.WriteLine,(p,f)=>{},39478,browserKeyWriter:k=>{},showStartupSplash:false,ownership:owner,basicDirectory:folder))using(var sender=new UdpClient()){
     bool live=profile==ControllerProfile.ControlSurface;string controllerPath="test-device";
     Action heartbeat=()=>{byte[] packet=Encoding.ASCII.GetBytes("MC8 65535 0 0 11 36 2 0 0 -1 0 0 1 0 0 0 ready");sender.Send(packet,packet.Length,new IPEndPoint(IPAddress.Loopback,39478));};
     Action restore=()=>{owner.Granted=true;if(live)heartbeat();integration.Tick(controllerPath,live,false);};
     Check(SpinWait.SpinUntil(()=>{restore();return integration.OwnsController&&integration.BasicActive==!live;},8000),label+" setup");
     uint input=uint.MaxValue;for(uint i=0;i<midiInGetNumDevs();i++){Caps caps;if(midiInGetDevCapsW((UIntPtr)i,out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0&&caps.name=="Deluxe Mikro Manager")input=i;}
     Check(input!=uint.MaxValue,label+" input enumeration");IntPtr handle;Check(midiInOpen(out handle,input,callback,UIntPtr.Zero,0x30000)==0,label+" input open");
     try{Check(midiInStart(handle)==0,label+" capture start");DrainMidi(integration);lock(received)received.Clear();
      int channel=live?0:6;
      uint noteOn=(uint)(0x90|channel|(36<<8)|(100<<16)),noteOff=(uint)(0x80|channel|(36<<8));
      uint pressure=(uint)(0xa0|channel|(36<<8)|(127<<16)),pressureOff=(uint)(0xa0|channel|(36<<8));
      Func<uint,int> count=message=>{lock(received)return received.FindAll(v=>v==message).Count;};
      integration.Feed(controllerPath,ExpressionReport(12,0x10,3200));integration.Feed(controllerPath,ExpressionReport(12,0x40,4095));
      Check(SpinWait.SpinUntil(()=>count(noteOn)==1&&count(pressure)==1,1000),label+" held note and pressure");
      switch(interruption){
       case "blocked":integration.Tick("test-device",live,true);break;
       case "disconnect":integration.Tick(null,live,false);break;
       case "path change":controllerPath="test-device-2";integration.Tick(controllerPath,live,false);break;
       case "ownership loss":owner.Granted=false;integration.Tick("test-device",live,false);break;
       case "pause":integration.Pause(true);break;
       case "standby":integration.SetStandby(true);restore();Check(integration.Standby&&integration.CanDetect&&!integration.BasicActive,label+" standby supports Detect without playing");break;
       case "Live exit":integration.Tick("test-device",false,false);break;
       case "feedback timeout":Thread.Sleep(2100);integration.Tick("test-device",true,false);break;
       case "dispose":integration.Dispose();break;
      }
      Check(SpinWait.SpinUntil(()=>count(noteOff)==1&&count(pressureOff)==1,1000),label+" interruption releases held note and pressure");
      if(interruption!="dispose"){
       if(interruption=="standby")integration.SetStandby(false);
       integration.Resume();Check(SpinWait.SpinUntil(()=>{restore();return integration.OwnsController&&integration.BasicActive==!live;},1000),label+" recovery");
       integration.Feed(controllerPath,ExpressionReport(12,0x40,4095));integration.Feed(controllerPath,ExpressionReport(12,0x10,3200));
       DrainMidi(integration);Check(count(noteOn)==1,label+" held pad cannot retrigger across recovery");
       integration.Feed(controllerPath,ExpressionReport(12,0x30));integration.Feed(controllerPath,ExpressionReport(12,0x10,3200));integration.Feed(controllerPath,ExpressionReport(12,0x30));
       DrainMidi(integration);Check(count(noteOn)==2&&count(noteOff)==2,label+" fresh strike works with balanced releases");
      }
      Console.WriteLine("PASS lifecycle wire "+label);
     }finally{midiInStop(handle);midiInClose(handle);}
    }}finally{foreach(string file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
   }
  Console.WriteLine("PASS lifecycle interruption matrix with real MIDI notes, pressure cleanup and held-pad suppression");
 }
}

partial class NativeMidiTests {
 static void AutomaticOwnershipWireTests(){
  string folder=Path.Combine(Path.GetTempPath(),"MikroAutoOwnership-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  new BasicDeviceStore(folder).Save("TEST0123",new BasicDeviceSettings{Profile=ControllerProfile.ControlSurface,Channel=7,Aftertouch=AftertouchMode.Polyphonic});
  var snapshot=new ControllerEnvironment(ControllerAccessMode.Standalone);var owner=new FakeNi();bool queryFails=false;int creates=0,writes=0;
  AbletonIntegration integration=null;
  Func<bool> idle=()=>integration==null||(bool)typeof(AbletonIntegration).GetProperty("PanelIdle",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(integration,null);
  var automatic=new AutomaticControllerOwnership(Console.WriteLine,idle,()=>{if(queryFails)throw new UnauthorizedAccessException("injected query failure");return snapshot;},p=>"TEST0123",()=>{creates++;return owner;});
  try{using(integration=WindowsLiveController.Create(Console.WriteLine,(p,f)=>Interlocked.Increment(ref writes),39479,browserKeyWriter:k=>{},showStartupSplash:false,ownership:automatic,basicDirectory:folder))using(var sender=new UdpClient()){
   bool host=false;
   Action tick=()=>{if(host){byte[] packet=Encoding.ASCII.GetBytes("MC8 65535 0 0 11 36 2 0 0 -1 0 0 1 0 0 0 ready");sender.Send(packet,packet.Length,new IPEndPoint(IPAddress.Loopback,39479));}integration.Tick("test-device",host,false);};
   Check(SpinWait.SpinUntil(()=>{tick();return integration.BasicActive&&integration.OwnsController;},8000),"automatic standalone Basic starts without NI");
   Check(creates==0&&integration.DeviceSerial=="TEST0123"&&integration.MidiChannel==7,"Windows identity loads the existing profile without NI");
   uint input=uint.MaxValue;for(uint i=0;i<midiInGetNumDevs();i++){Caps caps;if(midiInGetDevCapsW((UIntPtr)i,out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0&&caps.name=="Deluxe Mikro Manager")input=i;}
   Check(input!=uint.MaxValue,"automatic ownership input enumeration");IntPtr handle;Check(midiInOpen(out handle,input,callback,UIntPtr.Zero,0x30000)==0,"automatic ownership input open");
   try{Check(midiInStart(handle)==0,"automatic ownership capture starts");DrainMidi(integration);lock(received)received.Clear();
    Func<uint,int> count=message=>{lock(received)return received.FindAll(v=>v==message).Count;};
    Action<int> pad=kind=>integration.Feed("test-device",ExpressionReport(12,kind,kind==0x10?3200:kind==0x40?4095:0));
    uint on7=0x96u|(36u<<8)|(100u<<16),off7=0x86u|(36u<<8),pressure7=0xa6u|(36u<<8)|(127u<<16),clear7=0xa6u|(36u<<8);
    pad(0x10);pad(0x40);Check(SpinWait.SpinUntil(()=>count(on7)==1&&count(pressure7)==1,1000),"standalone real note and pressure");
    snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"",123);
    Check(SpinWait.SpinUntil(()=>{tick();return creates==1&&!integration.OwnsController;},2000),"NI service arrival waits for ownership");
    Check(SpinWait.SpinUntil(()=>count(off7)==1&&count(clear7)==1,1000),"service arrival releases old Basic note and pressure");
    Check(SpinWait.SpinUntil(()=>!integration.IsWriting,1000),"old standalone output drains");int pausedWrites=writes;
    pad(0x10);pad(0x40);DrainMidi(integration);Check(count(on7)==1&&writes==pausedWrites,"NI refusal suppresses input and panel output");
    owner.Granted=true;Check(SpinWait.SpinUntil(()=>{tick();return integration.BasicActive&&integration.OwnsController;},1000),"NI grant restores Basic");
    pad(0x10);pad(0x40);DrainMidi(integration);Check(count(on7)==1,"held Basic pad is suppressed across service arrival");
    pad(0x30);pad(0x10);pad(0x30);DrainMidi(integration);Check(count(on7)==2&&count(off7)==2,"fresh Basic strike works after handover release");
    host=true;Check(SpinWait.SpinUntil(()=>{tick();return integration.OwnsController&&!integration.BasicActive;},1000),"NI-managed Live starts");
    pad(0x10);pad(0x40);uint on1=0x90u|(36u<<8)|(100u<<16),off1=0x80u|(36u<<8),clear1=0xa0u|(36u<<8);
    Check(SpinWait.SpinUntil(()=>count(on1)==1,1000),"managed Live note delivered");queryFails=true;
    Check(SpinWait.SpinUntil(()=>{tick();return !integration.OwnsController&&integration.Status.Contains("query failure");},2000),"service query error blocks Live instead of selecting standalone");
    Check(SpinWait.SpinUntil(()=>count(off1)==1&&count(clear1)==1,1000),"query error cleans Live notes and pressure");
    queryFails=false;snapshot=new ControllerEnvironment(ControllerAccessMode.Standalone);
    Check(SpinWait.SpinUntil(()=>{tick();return automatic.Standalone&&integration.OwnsController&&!integration.BasicActive;},3000),"confirmed absent services restore standalone Live");
    Check(creates==1&&integration.DeviceSerial=="TEST0123"&&integration.MidiChannel==7,"service transitions preserve Windows identity and saved Basic channel");
    pad(0x10);pad(0x40);DrainMidi(integration);Check(count(on1)==1,"Live held pad remains suppressed across query failure and fallback");
    pad(0x30);pad(0x10);pad(0x30);DrainMidi(integration);Check(count(on1)==2&&count(off1)==2,"standalone Live plays again after physical release");
    Check(new BasicDeviceStore(folder).Load("TEST0123").Channel==7,"same per-device settings survive both ownership routes");
   }finally{midiInStop(handle);midiInClose(handle);}
  }}finally{foreach(string file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
  Console.WriteLine("PASS real MIDI automatic standalone/NI transitions, refusal/query-error gates, voice cleanup and stable settings");
 }
}
