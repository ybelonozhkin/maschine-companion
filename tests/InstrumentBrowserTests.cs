using System;
using System.Collections.Generic;

static class InstrumentBrowserTests {
 sealed class Browser : IInstrumentBrowserControls {
  public readonly List<InstrumentBrowserCommand> Commands=new List<InstrumentBrowserCommand>();
  public readonly InstrumentBrowserControl State;
  public Browser(){State=new InstrumentBrowserControl(Commands.Add){Available=true};}
  public bool Enabled {get{return State.Enabled;}set{State.Enabled=value;}}
  public bool Available {get{return State.Available&&Enabled;}}
  public bool Active {get{return State.Engaged;}}
  public bool Left {get{return State.Area>InstrumentBrowserArea.Presets;}}public bool Right {get{return State.Area<InstrumentBrowserArea.Brand;}}
  public string Screen {get{return "KK BROWSER\nPRESETS";}}
  public void Tick(bool allowed,long now){State.Available=allowed;}
  public bool Transport(MikroTransport command){return State.Transport(command);}public bool Turn(int delta,bool shift,bool group){return State.Turn(delta,shift,group);}
  public bool Arrow(int delta,bool group){return State.Arrow(delta,group);}public void Cancel(){State.Cancel();}public void Dispose(){Cancel();}
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static byte[] Buttons(ulong mask,int encoder=0){var report=new byte[64];report[0]=1;for(int i=0;i<5;i++)report[i+1]=(byte)(mask>>(8*i));report[7]=(byte)encoder;return report;}
 static byte[] Pad(bool down){var report=new byte[64];report[0]=2;report[1]=12;report[2]=(byte)(down?0x17:0x30);report[3]=(byte)(down?255:0);return report;}
 public static void Run(){
  foreach(string name in new[]{"Maschine 3","Maschine3","Maschine 2","Maschine2","Controller Editor"})Check(NativeControllerApplications.Blocks(name,true),"KK profile must preserve Maschine/Editor handoff");
  Check(NativeControllerApplications.Blocks("Komplete Kontrol")&&!NativeControllerApplications.Blocks("KOMPLETE KONTROL",true),"KK admission is explicit and case insensitive");
  Check(!NativeControllerApplications.Blocks("Analog Lab")&&!NativeControllerApplications.Blocks(null),"unrelated instruments preserve standalone use");
  double now=0;int on=0,off=0;var browser=new Browser();var clock=new BasicClock(()=>now);
  using(var basic=new BasicController(clock,(n,v,d)=>{if(d)on++;else off++;},v=>{},v=>{},s=>{},now:()=>now)){
   basic.InstrumentBrowser=browser;basic.Activate();basic.Feed(Buttons(0));basic.Feed(Buttons(1UL<<2));basic.Feed(Buttons(0));
   Check(!browser.Active&&browser.Commands.Count==0,"default-off profile keeps Basic unchanged");
   browser.Enabled=true;basic.Feed(Buttons(1UL<<2));basic.Feed(Buttons(0));long opening=browser.State.Epoch;
   Check(browser.State.Opening&&browser.Commands.Count==1&&basic.Screen.Contains("KK BROWSER"),"real Basic HID path opens instrument browser");
   int bank=basic.Settings.PadBase;basic.Feed(Buttons(0,1));Check(basic.Settings.PadBase==bank&&browser.Commands.Count==1,"opening consumes wheel without altering MIDI bank");
   browser.State.CompleteOpen(opening,true);basic.Feed(Buttons(0,2));Check(browser.Commands[1].Delta==1,"wheel routes after async connection");
   basic.Feed(Buttons(1UL<<25,3));basic.Feed(Buttons(0,3));Check(browser.Commands[2].Delta==6,"Shift wheel uses coarse navigation");
   basic.Feed(Pad(true));basic.Feed(Pad(false));Check(on==1&&off==1,"browser leaves actual Basic note-on/off route intact");
   basic.Feed(Buttons(1UL<<9,3));basic.Feed(Buttons(0,3));Check(browser.State.Area==InstrumentBrowserArea.Products,"arrows select browser area");
   basic.Feed(Buttons(1UL<<8,3));basic.Feed(Buttons(0,3));basic.Feed(Buttons(1UL<<39,3));basic.Feed(Buttons(0,3));
   Check(browser.State.Loading,"press requests a preset load");int before=browser.Commands.Count;
   basic.Feed(Buttons(1UL<<39,3));basic.Feed(Buttons(0,3));basic.Feed(Buttons(0,4));Check(browser.Commands.Count==before,"pending load consumes repeats without duplicate load or wheel");
   browser.State.CompleteChoose(opening,true);Check(!browser.Active,"delivered preset load returns to instrument playing");
   basic.Feed(Buttons(1UL<<2,4));basic.Feed(Buttons(0,4));long stale=browser.State.Epoch;browser.Cancel();
   basic.Feed(Buttons(1UL<<2,4));basic.Feed(Buttons(0,4));browser.State.CompleteOpen(stale,true);Check(browser.State.Opening&&!browser.State.Active,"stale worker cannot activate a newer context");
   browser.State.CompleteOpen(browser.State.Epoch,true);basic.Feed(Buttons(1UL<<28,4));basic.Feed(Buttons(0,4));Check(!browser.Active&&basic.Settings.Keyboard,"Keyboard exits browser and still changes Basic mode");
   browser.State.Transport(MikroTransport.Browse);basic.Deactivate();Check(!browser.Active,"controller handoff cancels browser context");
  }
  Console.WriteLine("PASS instrument browser: actual Basic HID route, notes, async epochs, load guard, native ownership policy and mode handoff");
 }
}
