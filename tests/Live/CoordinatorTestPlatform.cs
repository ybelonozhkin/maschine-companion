using System;
using System.Collections.Generic;

// Platform-shaped probes for the real coordinator DLL. No Windows assemblies,
// scheduler threads, native MIDI endpoints or actual controller are involved.
sealed class CoordinatorTestPlatform : LivePlatform {
 public sealed class Time : ILiveTime {
  public long Milliseconds;
  public long ElapsedMilliseconds {get{return Milliseconds;}}
  public double TimestampSeconds {get{return Milliseconds/1000.0;}}
 }
 public sealed class Midi : LiveMidiOutput {
  readonly object gate=new object();readonly HashSet<int> held=new HashSet<int>();readonly List<string> events=new List<string>();
  int channel=1;public bool Available=true,Disposed,FailDispose;bool ready;
  public override bool Ready {get{return ready&&!Disposed;}}
  public override int Channel {get{return channel;}set{if(channel!=value){ReleaseAll();channel=value;}}}
  public override void Create(){}
  public override bool TryOpen(){ready=Available;return ready;}
  public override void Note(int note,int velocity,bool down){lock(gate){events.Add((down?"on:":"off:")+Channel+":"+note);if(down)held.Add(note);else held.Remove(note);}}
  public override void PolyPressure(int note,int value){}
  public override void ChannelPressure(int value){}
  public override void ResetAftertouch(){}
  public override void PitchBend(int value){}
  public override void Modulation(int value){}
  public override void ResetExpression(){}
  public override void ReleaseAll(){lock(gate){foreach(int note in held)events.Add("off:"+Channel+":"+note);held.Clear();}}
  protected override void SendControlChange(int controller,int value){lock(gate)events.Add("cc:"+controller+":"+value);}
  public int Count(string value){lock(gate)return events.FindAll(e=>e==value).Count;}
  public override void Dispose(){ReleaseAll();Disposed=true;if(FailDispose)throw new InvalidOperationException("MIDI cleanup test");}
 }
 public sealed class Owner : INiOwnership,INiDeviceIdentity {
  public bool Available=true,Wanted,Disposed;
  public int ReleaseRequests;
  public string Serial {get{return "TEST0123";}}
  public bool Granted {get{return Available&&Wanted&&!Disposed;}}
  public bool Busy {get{return false;}}
  public string Status {get{return "test permission";}}
  public void Request(bool value,long revision){if(Wanted&&!value)ReleaseRequests++;Wanted=value;}
  public void Reset(){Request(false,-1);}
  public void Dispose(){Disposed=true;Wanted=false;}
 }
 public sealed class Timer : ILiveRefreshTimer {
  readonly Action callback;public bool Disposed;
  public Timer(Action refresh){callback=refresh;}
  public bool Enabled {get;private set;}
  public void Start(){Enabled=true;}
  public void Stop(){Enabled=false;}
  public void Fire(){if(Enabled)callback();}
  public void Dispose(){Disposed=true;Stop();}
 }
 public sealed class Clock : ILiveClockInput {
  public bool Disposed;public int Stops,Ticks;
  public void Tick(long now,string name,bool enabled){if(Disposed)throw new ObjectDisposedException("clock adapter");Ticks++;}
  public void Stop(){if(Disposed)throw new ObjectDisposedException("clock adapter");Stops++;}
  public void Dispose(){Disposed=true;}
 }
 public sealed class Activity : ILiveActivityInputs {
  public bool Disposed;public readonly Queue<int> Notes=new Queue<int>();
  public void Tick(long now){}
  public int[] Drain(){var notes=Notes.ToArray();Notes.Clear();return notes;}
  public void Pause(){Notes.Clear();}
  public void Dispose(){Disposed=true;Pause();}
 }
 public sealed class Browser : ILiveBrowserOutput {
  readonly Func<bool> ready;public bool Disposed;public readonly List<int> Commands=new List<int>();
  public Browser(Func<bool> canSend){ready=canSend;}
  public bool Enabled {get;set;}
  public bool Favorite {get{return false;}}
  public void Post(int command){if(ready())Commands.Add(command);}
  public void NewSession(){}
  public bool TryResult(out int result){result=0;return false;}
  public void Dispose(){Disposed=true;}
 }
 public sealed class Repeat : NoteRepeat {
  public bool Disposed;
  public Repeat(Action<int,int,bool> notes,Action<string> log,Func<double> now):base(notes,log,now){}
  public override void Dispose(){Disposed=true;base.Dispose();}
 }
 public readonly Time Now=new Time();public readonly Midi Output=new Midi();public readonly Owner Permission=new Owner();
 public Timer Flash;public Clock ClockInput;public Activity Inputs;public Repeat Repeater;public BasicController Basic;public Browser BrowserOutput;
 public bool NativeRunning,WithBrowser;public string FailAt="";readonly object panelGate=new object();byte[] lastLeds;string screen="";public int LedWrites,OledWrites,PanelAttempts;public volatile bool FailPanelOutput;
 public Action<byte[]> BeforePanelWrite;
 void Fail(string stage){if(FailAt==stage)throw new InvalidOperationException("platform failure: "+stage);}
 public override LiveMidiOutput CreateMidiOutput(){Fail("midi");return Output;}
 public override ILiveRefreshTimer CreateRefreshTimer(Action refresh,int intervalMilliseconds){Fail("timer");if(intervalMilliseconds!=15)throw new Exception("refresh interval");return Flash=new Timer(refresh);}
 public override NoteRepeat CreateNoteRepeat(Action<int,int,bool> notes,Action<string> log,Func<double> now){Fail("repeat");return Repeater=new Repeat(notes,log,now);}
 public override BasicController CreateBasicController(BasicClock clock,Action<int,int,bool> notes,Action<int> pitch,Action<int> modulation,Action<string> log,int fixedVelocity,Func<double> now,Action<int,int> polyPressure,Action<int> channelPressure){Fail("basic");return Basic=new BasicController(clock,notes,pitch,modulation,log,fixedVelocity,now,polyPressure,channelPressure);}
 public override ILiveClockInput CreateClockInput(Action<uint> receive){Fail("clock");return ClockInput=new Clock();}
 public override ILiveActivityInputs CreateActivityInputs(string names,Action<string> log){Fail("activity");return Inputs=new Activity();}
 public override ILiveBrowserOutput CreateBrowserOutput(Func<bool> ready,Action<string> log){Fail("browser");return WithBrowser?(BrowserOutput=new Browser(ready)):base.CreateBrowserOutput(ready,log);}
 public override INiOwnership CreateOwnership(Action<string> log,Func<bool> panelIdle){Fail("owner");return Permission;}
 public override bool NativeApplicationRunning(){return NativeRunning;}
 public override void WritePanel(string path,byte[] report){
  if(BeforePanelWrite!=null)BeforePanelWrite(report);
  lock(panelGate){PanelAttempts++;if(FailPanelOutput)throw new TimeoutException("test HID output timeout");if(report[0]==0xe0)OledWrites++;if(report[0]==0x80){lastLeds=(byte[])report.Clone();LedWrites++;}}
 }
 public override byte[][] RenderScreen(string text){
  lock(panelGate)screen=text;
  byte[] pixels;
  if(!MikroOledRasterizer.TryRender(text,out pixels)){
   // The Windows fallback renders special labels, including large serials.
   // Keep them distinct from an empty screen in this platform-independent fake.
   pixels=new byte[128*32];
   for(int character=0;character<text.Length&&character<128;character++)
    for(int bit=0;bit<8;bit++)pixels[character*8+bit]=(byte)((text[character]>>bit)&1);
  }
  return MikroOledRasterizer.Reports(pixels);
 }
 public byte[] Leds {get{lock(panelGate)return lastLeds==null?null:(byte[])lastLeds.Clone();}}
 public string Screen {get{lock(panelGate)return screen;}}
}
