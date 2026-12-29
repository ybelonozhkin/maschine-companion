using System;
using System.Collections.Generic;
using System.Linq;

static class ChordTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static readonly int[] Major={0,2,4,5,7,9,11};
 static void Equal(IEnumerable<int> actual,params int[] expected){Check(string.Join(",",actual)==string.Join(",",expected),"Chord pitches: expected "+string.Join(",",expected)+", got "+string.Join(",",actual));}
 static void Rules(){
  var settings=new ChordSettings();Equal(Chords.Resolve(60,0,settings,false,0,Major),60,64,67);
  settings.ChromaticType=6;Equal(Chords.Resolve(60,0,settings,false,0,Major),60,64,67,71);
  settings.ChromaticType=4;Equal(Chords.Resolve(61,0,settings,false,1,Major),61,64,68);
  settings.Inversion=1;Equal(Chords.Resolve(60,0,settings,false,0,Major),63,67,72);
  settings.Inversion=0;settings.Spread=1;Equal(Chords.Resolve(60,0,settings,false,0,Major),60,67,75);
  settings.Spread=0;Equal(Chords.Resolve(60,0,settings,true,0,Major),60,64,67);Equal(Chords.Resolve(62,1,settings,true,0,Major),62,65,69);
  Equal(Chords.Resolve(60,0,settings,true,0,new[]{0,2,4,7,9}),60,64,69);
  Check(Chords.DegreePitch(60,-1,Major)==59,"negative scale degree uses floor division");
  foreach(ChordBank bank in Enum.GetValues(typeof(ChordBank))){settings.Bank=bank;foreach(int root in new[]{60,62,64,65,67,69,71})Check(Chords.Resolve(root,0,settings,true,0,Major).Length>=2,"every authored rule bank plays in the scale");}
  settings.Bank=ChordBank.Harmonizer;for(int type=0;type<Chords.ChromaticNames.Length;type++){settings.ChromaticType=type;for(int inversion=0;inversion<4;inversion++){settings.Inversion=inversion;var notes=Chords.Resolve(48,0,settings,false,0,Major);Check(notes.Length>=2&&notes.Distinct().Count()==notes.Length,"inverted chord has unique MIDI voices");}}
  settings.ChromaticType=3;settings.Inversion=0;Check(Chords.Resolve(124,0,settings,false,0,Major).Length==0,"invalid upper voicing is entirely unavailable");
  settings.Inversion=2;settings.Spread=1;var sparse=Chords.Resolve(24,0,settings,true,0,new[]{0});Check(sparse.Length>0&&sparse.Distinct().Count()==sparse.Length,"sparse scale and spread collapse duplicate voices");
  settings.Bank=ChordBank.Sevenths;settings.Inversion=3;ChordControls.Turn(settings,0,1,true);Check(settings.Bank==ChordBank.Suspended&&settings.Inversion==2,"mixed-size banks keep valid inversions for all pads");
  var device=new BasicDeviceSettings{Chords=true,Chord=new ChordSettings{Bank=ChordBank.Open,Inversion=2,StrumMilliseconds=37,StrumDirection=2}};var copy=DeviceSettingsCodec.Decode(DeviceSettingsCodec.Encode(device));Check(copy.Chords&&copy.Chord.Bank==ChordBank.Open&&copy.Chord.StrumMilliseconds==37&&copy.Chord.StrumDirection==2,"chord settings round trip");var clone=device.Clone();clone.Chord.Inversion=0;Check(device.Chord.Inversion==2,"settings snapshots own their chord preferences");Check(!DeviceSettingsCodec.Decode("DMM-DEVICE-SETTINGS 1\nKeyboard=true\n").Chords,"old settings start with Chords off");
 }
 sealed class Rig : IDisposable {
  public double Now;public readonly List<string> Events=new List<string>();public readonly HashSet<int> Active=new HashSet<int>();public readonly NoteRepeat Repeat;
  public Rig(int milliseconds=0,int direction=0){Repeat=new NoteRepeat((n,v,d)=>{Events.Add((d?"on:":"off:")+n);Check(d?Active.Add(n):Active.Remove(n),"balanced chord voice "+n);},s=>{},()=>Now);Repeat.SetChords(true,new ChordSettings{StrumMilliseconds=milliseconds,StrumDirection=direction});Repeat.Sync(120,0,false);}
  public void Type(int type){Repeat.SetArpeggiator(true);Repeat.TurnArp(-100,true);Repeat.TurnArp(1,true);Repeat.TurnArp(type,false);}
  public void Down(int pad,int root,params int[] notes){Repeat.Chord(pad,root,notes,100,true);}
  public void Up(int pad){Repeat.Chord(pad,0,null,0,false);}
  public void Pump(double now){Now=now;Repeat.Pump();}
  public void Dispose(){Repeat.Dispose();Check(Active.Count==0,"all voices released on disposal");}
 }
 static void Lifetimes(){
  using(var r=new Rig()){
   r.Down(0,60,60,64,67);r.Down(1,64,64,67,71);Check(r.Active.SetEquals(new[]{60,64,67,71}),"overlapping chords share voices");r.Up(0);Check(r.Active.SetEquals(new[]{64,67,71}),"one release preserves common voices");r.Up(1);Check(r.Active.Count==0&&r.Events.Count==8,"last release balances each note once");
  }
  using(var r=new Rig()){
   r.Type(3);r.Down(0,60,60,64,67);r.Down(1,64,64,67,71);for(int step=0;step<6;step++)r.Pump(step*.125);Equal(r.Events.Where(e=>e.StartsWith("on:")).Select(e=>int.Parse(e.Substring(3))),60,64,67,64,67,71);
   r.Repeat.SetLatch(true);r.Up(0);r.Up(1);r.Pump(.75);Check(r.Active.Count==1,"latch retains released chord groups");r.Down(2,62,62,65,69);r.Pump(.875);Check(r.Events.Last()=="on:62","new latch phrase replaces released groups");r.Repeat.SetLatch(false);r.Up(2);Check(r.Active.Count==0,"unlatch and physical release finish all voices");
  }
  using(var r=new Rig()){
   r.Type(4);r.Down(0,60,60,64,67);r.Down(1,64,64,67,71);r.Pump(0);Check(r.Active.Count==4,"CHORD repeat deduplicates simultaneous common notes");r.Up(0);Check(r.Active.SetEquals(new[]{64,67,71}),"generated shared voices retain their other owner");r.Up(1);
  }
 }
 static void Strum(){
  using(var r=new Rig(20)){
   r.Type(5);r.Repeat.TurnArp(1,true);Check(r.Repeat.ArpParameter=="STRUM","one-shot page navigation skips unused clock settings");r.Repeat.TurnArp(-1,true);Check(r.Repeat.ArpParameter=="TYPE"&&!r.Repeat.ArpLeft,"one-shot settings start at Type");r.Down(0,60,60,64,67);Check(r.Events.Count==1&&r.Active.Contains(60),"strum first note has no added latency");r.Pump(.009);Check(r.Events.Count==1,"second tone waits for its deadline");r.Pump(.01);r.Pump(.02);Equal(r.Active.OrderBy(n=>n),60,64,67);r.Up(0);r.Pump(1);Check(r.Active.Count==0&&r.Events.Count==6,"one-shot strum never repeats");
  }
  using(var r=new Rig(100,1)){r.Type(5);r.Down(0,60,60,64,67);Check(r.Events.Single()=="on:67","down strum begins at the top");r.Up(0);r.Pump(.2);Check(r.Events.Count==2,"release cancels pending notes");}
  using(var r=new Rig(20,2)){r.Type(5);r.Down(0,60,60,64,67);r.Up(0);r.Down(0,60,60,64,67);Check(r.Events.Last()=="on:67","alternate reverses the next strike");r.Repeat.Reset();r.Pump(1);Check(r.Active.Count==0,"reset cancels a strum generation");}
  using(var r=new Rig(100)){
   r.Type(4);r.Repeat.TurnArp(-100,true);r.Repeat.TurnArp(4,false); // 1/64, 120 BPM.
   r.Down(0,60,60,64,67);r.Pump(0);r.Pump(.0074);r.Pump(.0147);Check(r.Active.Count==3,"fast CHORD strum fits inside its gate");r.Pump(.0157);Check(r.Active.Count==0,"all fast rolled voices end before the next step");r.Pump(.03);Check(r.Active.Count==0,"no delayed note escapes the gate");r.Pump(.2);Check(r.Events.Count(e=>e.StartsWith("on:"))==4,"late music worker emits a single current pulse rather than stale strum notes");
  }
  using(var r=new Rig(20)){r.Type(5);r.Down(0,60,60,64,67);r.Repeat.Sync(120,0,true);r.Pump(.02);Check(r.Active.Count==3,"transport start preserves a manual one-shot strum");r.Up(0);}
 }
 static byte[] Controls(ulong buttons=0,int encoder=0){var report=new byte[64];report[0]=1;for(int i=0;i<5;i++)report[i+1]=(byte)(buttons>>(8*i));report[7]=(byte)encoder;return report;}
 static byte[] Pad(int pad,bool down){var report=new byte[64];report[0]=2;report[1]=(byte)pad;report[2]=(byte)(down?0x1c:0x30);report[3]=(byte)(down?128:0);return report;}
 static void HardwarePath(){
  double now=0;var active=new HashSet<int>();var events=new List<int>();var clock=new BasicClock(()=>now);
  using(var core=new BasicController(clock,(n,v,d)=>{if(d){Check(active.Add(n),"Basic chord does not double-send roots");events.Add(n);}else Check(active.Remove(n),"Basic chord off matches on");},v=>{},v=>{},s=>{},now:()=>now)){
   core.Configure(new BasicDeviceSettings{KeyboardStart=60});core.Activate();int encoder=0;Action<int> press=bit=>{core.Feed(Controls(1UL<<bit,encoder));core.Feed(Controls(0,encoder));};core.Feed(Controls());press(29);Check(core.ChordMode&&core.Screen.StartsWith("CHORD BANK"),"hardware Chords enters common controls");
   core.Feed(Controls((1UL<<25)|(1UL<<17)));core.Feed(Controls());Check(core.Screen.StartsWith("CHORD BANK")&&core.Frame()[18]==124,"Shift Repeat in idle Chords keeps the melodic behavior instead of pinning drum repeats");
   core.Feed(Pad(12,true));core.Feed(Pad(14,true));Equal(active.OrderBy(n=>n),60,64,67,71);core.Feed(Pad(12,false));Equal(active.OrderBy(n=>n),64,67,71);core.Feed(Pad(14,false));Check(active.Count==0,"physical group releases reach the shared engine");
   core.Feed(Pad(12,true));press(9);core.Feed(Controls(0,++encoder));core.Feed(Pad(12,false));Check(active.Count==0,"changing a rule retains the original held voicing until release");
   core.Feed(Pad(12,true));core.Deactivate();Check(active.Count==0,"deactivation releases expanded voices");core.Activate(1<<12);core.Feed(Pad(12,true));Check(active.Count==0,"held-pad suppression prevents chord replay after resume");core.Feed(Pad(12,false));core.Feed(Pad(12,true));Check(active.Count>0,"release and fresh strike restore chords");core.Feed(Pad(12,false));
   press(28);Check(!core.ChordMode&&core.Settings.Keyboard,"Keyboard leaves Chords");core.Feed(Pad(12,true));Check(active.Count==1,"Keyboard retains single-note behavior");core.Feed(Pad(12,false));
  }
  using(var core=new BasicController(clock,(n,v,d)=>{if(d)active.Add(n);else active.Remove(n);},v=>{},v=>{},s=>{},now:()=>now)){
   core.Configure(new BasicDeviceSettings{Chords=true,KeyboardStart=60,Chord=new ChordSettings{StrumMilliseconds=20}});core.Activate();core.Feed(Controls());core.SetArpeggiator(true);core.Feed(Controls(1UL<<9));core.Feed(Controls());core.Feed(Controls(0,5)); // Arp Type -> STRUM.
   clock.Configure(MidiClockSource.External,120);core.Tick();core.Feed(Pad(12,true));now=.02;core.Pump();Check(active.Count==3,"one-shot Strum plays without external MIDI clock");core.Feed(Pad(12,false));Check(active.Count==0,"clock-independent Strum still releases on pad up");
  }
  var poly=new List<string>();var aftertouch=new PadAftertouch((n,v)=>poly.Add(n+":"+v),v=>{},()=>true);aftertouch.Mode=AftertouchMode.Polyphonic;aftertouch.HeldGroup(0,new[]{60,64,67});aftertouch.HeldGroup(1,new[]{64,67,71});aftertouch.Pressure(0,4095);aftertouch.Pressure(1,2048);aftertouch.HeldGroup(0,null);Check(poly.Contains("60:0")&&poly.Contains("64:64"),"chord pressure fans out and retains maximum of remaining owners");aftertouch.Clear();
 }
 static void LongPerformance(){
  double now=0;int events=0;var active=new HashSet<int>();
  using(var repeat=new NoteRepeat((n,v,d)=>{if(!(d?active.Add(n):active.Remove(n)))throw new Exception("Long chord performance lost a voice lifetime");events++;},s=>{},()=>now)){
   repeat.SetChords(true,new ChordSettings{StrumMilliseconds=100,StrumDirection=2});repeat.Sync(120,0,true);repeat.SetArpeggiator(true);repeat.TurnArp(4,false);repeat.TurnArp(1,true);repeat.TurnArp(4,false);
   for(int p=0;p<16;p++){int root=24+p*4;repeat.Chord(p,root,new[]{root,root+4,root+7,root+11,root+14,root+17,root+21,root+24},100,true);}
   for(int tick=0;tick<=600000;tick++){now=tick/1000.0;if(tick%100==0)repeat.Sync(120,now*2,true);repeat.Pump();}
   repeat.Reset();Check(active.Count==0&&events>1000000,"ten-minute virtual performance exercises sustained rolled chords without stuck voices");
  }
  Console.WriteLine("PASS Chords 10-minute virtual 1/64 trace: 16 held pads, 8 voices each, balanced MIDI events="+events);
 }
 static void Recording(){
  double now=0;var clock=new BasicClock(()=>now);var sequence=new BasicSequencer(clock.Read,(n,v,d)=>{});sequence.ToggleRecord();
  using(var repeat=new NoteRepeat((n,v,d)=>sequence.RecordNote(n,v,d),s=>{},()=>now)){
   repeat.SetChords(true,new ChordSettings{StrumMilliseconds=20});repeat.Sync(120,0,false);repeat.SetArpeggiator(true);repeat.TurnArp(1,true);repeat.TurnArp(5,false);repeat.Chord(0,60,new[]{60,64,67},90,true);now=.01;repeat.Pump();now=.02;repeat.Pump();now=.2;repeat.Chord(0,60,null,0,false);
   var notes=sequence.Snapshot();Check(notes.Length==3,"recording stores expanded chord notes");Array.Sort(notes,(a,b)=>a.Pitch.CompareTo(b.Pitch));Equal(notes.Select(n=>n.Pitch),60,64,67);Check(notes[0].Start<notes[1].Start&&notes[1].Start<notes[2].Start,"recording preserves actual Strum onset timing");Check(notes.All(n=>n.Length>0&&n.Velocity==90),"recorded voices retain velocity and lifetime");
  }
 }
 static void FailedOutput(){
  int offs=0;using(var repeat=new NoteRepeat((n,v,d)=>{if(!d){offs++;if(n==60)throw new InvalidOperationException("test MIDI failure");}},s=>{},()=>0)){
   repeat.SetChords(true,new ChordSettings());repeat.Chord(0,60,new[]{60,64,67},100,true);bool failed=false;try{repeat.Reset();}catch(InvalidOperationException){failed=true;}Check(failed&&offs==3&&!repeat.HasHeldNotes,"MIDI failure still attempts every chord release and clears snapshots");
  }
 }
 public static void Run(){Rules();Lifetimes();Strum();HardwarePath();Recording();FailedOutput();LongPerformance();Console.WriteLine("PASS Chords: musical rules, shared voices, group Arp/Latch, Strum timing/cancellation, hardware pages and persistent settings");}
}
