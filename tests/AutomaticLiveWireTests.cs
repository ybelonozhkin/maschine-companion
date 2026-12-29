using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;

partial class NativeMidiTests {
 static void AutomaticLiveWireTests(){
  string folder=Path.Combine(Path.GetTempPath(),"DmmAutoLive-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  new BasicDeviceStore(folder).Save("TEST0123",new BasicDeviceSettings{Profile=ControllerProfile.Basic,Channel=7});
  var owner=new FakeNi{Granted=true};int writes=0;var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  try{using(var engine=WindowsLiveController.Create(Console.WriteLine,(p,f)=>Interlocked.Increment(ref writes),0,ownership:owner,basicDirectory:folder,showStartupSplash:false))using(var script=new UdpClient(new IPEndPoint(IPAddress.Loopback,0))){
   engine.SetAutomaticallyConnectLive(false);
   var socket=(UdpClient)typeof(AbletonIntegration).GetField("socket",flags).GetValue(engine);var target=(IPEndPoint)socket.Client.LocalEndPoint;
   Action<string> send=packet=>{byte[] bytes=Encoding.ASCII.GetBytes(packet);script.Send(bytes,bytes.Length,target);Check(SpinWait.SpinUntil(()=>socket.Available>0,1000),"automatic Live packet arrives");};
   Action<bool> tick=host=>engine.Tick("test-device",host,false);
   Action<int,int> hello=(selected,count)=>send("MH1 77 2 "+selected+" "+count+" 0 ready");
   Action state=()=>send("MC8 65535 0 0 11 36 2 0 0 -1 0 0 1 0 0 0 ready");
   Func<string> reply=()=>{string last="";while(script.Available>0){IPEndPoint source=null;last=Encoding.ASCII.GetString(script.Receive(ref source));}return last;};
   Check(SpinWait.SpinUntil(()=>{tick(true);return engine.BasicActive&&engine.OwnsController;},8000),"ordinary instrument controls work in Live without any script");
   uint input=uint.MaxValue;for(uint i=0;i<midiInGetNumDevs();i++){Caps caps;if(midiInGetDevCapsW((UIntPtr)i,out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0&&caps.name=="Deluxe Mikro Manager")input=i;}
   Check(input!=uint.MaxValue,"automatic Live MIDI input exists");IntPtr handle;Check(midiInOpen(out handle,input,callback,UIntPtr.Zero,0x30000)==0,"automatic Live capture opens");
   try{
    Check(midiInStart(handle)==0,"automatic Live capture starts");DrainMidi(engine);lock(received)received.Clear();
    uint on7=0x96u|(36u<<8)|(100u<<16),off7=0x86u|(36u<<8),on1=0x90u|(36u<<8)|(100u<<16),off1=0x80u|(36u<<8);
    Func<uint,int> count=m=>{lock(received)return received.FindAll(v=>v==m).Count;};
    engine.Feed("test-device",BasicPad(0x10));Check(SpinWait.SpinUntil(()=>count(on7)==1,1000),"no-script Live receives real pad MIDI");
    engine.SetAutomaticallyConnectLive(true);hello(0,0);tick(false);
    Check(engine.BasicActive&&reply()=="MA1 77 0 ready","held instrument note defers integration even without a matching process name");
    engine.Feed("test-device",BasicPad(0x30));hello(0,0);tick(false);Check(reply()=="MA1 77 1 ready","release permits the script to activate");
    state();tick(false);Check(engine.LiveControlActive&&!engine.BasicActive,"script state connects Live independently of executable detection");
    engine.Feed("test-device",BasicPad(0x10));Check(SpinWait.SpinUntil(()=>count(on1)==1,1000),"script-driven Live input works without process detection");
    engine.SetAutomaticallyConnectLive(false);tick(false);
    Check(engine.BasicActive&&!engine.LiveControlActive&&reply()=="MA1 77 0 ready","disabling integration returns instrument controls and a passive script");
    Check(SpinWait.SpinUntil(()=>count(off1)==1,1000),"return from Live releases its held note");
    engine.Feed("test-device",BasicPad(0x10));DrainMidi(engine);Check(count(on7)==1,"held pad does not replay into instrument controls");
    engine.Feed("test-device",BasicPad(0x30));engine.Feed("test-device",BasicPad(0x10));engine.Feed("test-device",BasicPad(0x30));
    Check(SpinWait.SpinUntil(()=>count(on7)==2&&count(off7)==2,1000),"fresh ordinary MIDI works with the integration disabled");
    hello(1,1);tick(true);Check(!owner.Wanted&&!engine.OwnsController,"passive observer still hands Maschine its controller");
    Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"native handoff output drains");int handedOff=writes;
    typeof(AbletonIntegration).GetField("niOwnerAt",flags).SetValue(engine,-10000L);
    for(int i=0;i<20;i++)tick(true);
    Check(!engine.OwnsController&&writes==handedOff,"expired ownership feedback cannot steal the native panel");
    hello(0,1);owner.Granted=true;tick(true);Check(engine.BasicActive&&engine.OwnsController,"ordinary track restores instrument playing even with Maschine elsewhere in the set");
    var local=(BasicController)typeof(AbletonIntegration).GetField("basic",flags).GetValue(engine);
    foreach(var command in new[]{MikroTransport.Play,MikroTransport.Record}){
     engine.SetAutomaticallyConnectLive(false);tick(true);local.Command(command);engine.SetAutomaticallyConnectLive(true);hello(0,0);tick(false);
     Check(engine.BasicActive&&!engine.LiveControlActive&&reply()!="MA1 77 1 ready","local playback or recording defers automatic Live connection");
     if(command==MikroTransport.Record)local.Command(MikroTransport.Record);local.Command(MikroTransport.Stop);hello(0,0);tick(false);state();tick(false);
     Check(engine.LiveControlActive,"finishing local playback or recording connects Live");engine.SetAutomaticallyConnectLive(false);tick(false);reply();
    }
    engine.SetAutomaticallyConnectLive(true);hello(0,0);engine.Tick(null,false,false);
    Check(!engine.OwnsController&&reply()!="MA1 77 1 ready","an installed script stays passive when the controller is absent");
    owner.Granted=true;hello(0,0);tick(false);
    engine.SetAutomaticallyConnectLive(true);engine.SetStandby(true);hello(0,0);tick(false);
    Check(engine.Standby&&reply()!="MA1 77 1 ready","script presence cannot wake standby");
    engine.SetStandby(false);hello(0,0);tick(false);state();tick(false);Check(engine.LiveControlActive,"wake reconnects the ready script");
    engine.Feed("test-device",BasicPad(0x30));engine.Feed("test-device",BasicPad(0x10));
    Check(SpinWait.SpinUntil(()=>count(on1)==2,1000),"live note before script timeout");
    typeof(AbletonIntegration).GetField("stateAt",flags).SetValue(engine,-10000L);tick(false);
    Check(engine.BasicActive&&!engine.LiveControlActive,"lost state returns instrument functions");
    Check(SpinWait.SpinUntil(()=>count(off1)==2,1000),"script timeout releases Live notes");
    engine.Feed("test-device",BasicPad(0x30));owner.Granted=false;tick(false);Check(!engine.OwnsController&&!engine.BasicActive,"lost NI grant suppresses input with or without Live integration");
   }finally{midiInStop(handle);midiInClose(handle);}
  }}finally{foreach(string file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
  Console.WriteLine("PASS real MIDI no-script playing, script-driven discovery, held-note deferral, passive Maschine protection, standby, timeout cleanup and NI loss");
 }
}
