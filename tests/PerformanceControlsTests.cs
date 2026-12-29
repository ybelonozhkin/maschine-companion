using System;
using System.Collections.Generic;

static class PerformanceControlsTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static byte[] Controls(ulong buttons,int encoder){var data=new byte[64];data[0]=1;for(int i=0;i<5;i++)data[i+1]=(byte)(buttons>>(8*i));data[7]=(byte)(encoder&15);return data;}
 static byte[] Pad(int position,bool down){int raw=MikroInput.PadPosition(position);var data=new byte[64];data[0]=2;data[1]=(byte)raw;data[2]=(byte)(down?0x1c:0x30);data[3]=(byte)(down?128:0);return data;}
 static void HeldStepEditing(){
  double now=0;int encoder=0;var clock=new BasicClock(()=>now);
  using(var core=new BasicController(clock,(n,v,d)=>{},v=>{},v=>{},s=>{},now:()=>now)){
   core.Configure(new BasicDeviceSettings());core.Activate();core.Feed(Controls(0,encoder));
   Action<int> press=bit=>{core.Feed(Controls(1UL<<bit,encoder));core.Feed(Controls(0,encoder));};
   core.Command(MikroTransport.Step);
   core.Feed(Pad(0,true));core.Feed(Pad(0,false));core.Command(MikroTransport.Stop);
   Check(core.Sequence.NoteCount==1,"short tap adds a step");
   core.Feed(Pad(0,true));now+=.5;
   Check(core.Busy&&core.Screen.Contains("VELOCITY"),"holding a step opens its parameter and protects ownership");
   core.Feed(Pad(0,false));Check(core.Sequence.NoteCount==1,"inspecting a held step preserves it");
   core.Feed(Pad(0,true));core.Feed(Controls(0,++encoder));
   Check(core.Sequence.Snapshot()[0].Velocity==101,"held step encoder edits velocity");
   press(9);core.Feed(Controls(0,++encoder));
   Check(Math.Abs(core.Sequence.Snapshot()[0].Length-.2125)<1e-8,"Length adjusts in five percent of a grid cell");
   press(9);core.Feed(Controls(0,--encoder));
   Check(core.Sequence.Snapshot()[0].Chance==99&&core.Screen.Contains("CHANCE"),"arrows select Chance");
   core.Feed(Pad(1,true));core.Feed(Controls(1UL<<25,--encoder));core.Feed(Controls(0,encoder));
   Check(core.Sequence.NoteCount==2&&core.Sequence.StepNote(36,0).Chance==94&&core.Sequence.StepNote(36,1).Chance==95,"multiple held steps edit together with Shift acceleration");
   core.Feed(Pad(1,false));core.Feed(Pad(0,false));
   Check(core.Sequence.NoteCount==2,"edited releases preserve selected steps");
   core.Sequence.Undo(false);Check(core.Sequence.NoteCount==1&&core.Sequence.StepNote(36,0).Velocity==100,"one undo restores the complete gesture");
   core.Sequence.Undo(true);Check(core.Sequence.NoteCount==2&&core.Sequence.StepNote(36,0).Chance==94,"redo restores edited parameters");
   core.Feed(Pad(0,true));core.Command(MikroTransport.PadMode);core.Feed(Pad(0,false));
   Check(core.Sequence.NoteCount==2&&!core.Busy,"mode switch cancels a pending step tap");
   core.Command(MikroTransport.Step);core.Feed(Pad(0,true));press(36);core.Feed(Pad(0,false));
   Check(core.Sequence.NoteCount==2,"Select preview cancels pending toggle");
   core.Feed(Pad(0,true));core.Feed(Pad(0,false));Check(core.Sequence.NoteCount==1,"short tap still removes an existing step");
  }
 }
 static void ColorAndPreferences(){
  var before=DeviceSettingsCodec.Decode("DMM-DEVICE-SETTINGS 1\nMidiChannel=2\n");
  Check(before.PadColor==11&&before.KeyboardArpNoteMilliseconds==0,"old profiles retain blue pads and rhythmic gate");
  var clock=new BasicClock(()=>0);
  using(var core=new BasicController(clock,(n,v,d)=>{},v=>{},v=>{},s=>{},now:()=>0)){
   core.Configure(before);core.Activate();core.SetPadColor(7);
   Check(core.Frame()[40]>>2==7&&core.Dirty,"chosen pad color reaches the HID frame");
   core.SetPadColor(17);core.Command(MikroTransport.KeyboardMode);
   foreach(int color in new[]{7,17}){
    core.SetPadColor(color);
    var frame=core.Frame();
    Check(frame[52]==((color<<2)|2)&&frame[53]==(color<<2),"Keyboard roots use the pad color at a higher idle brightness");
   }
   core.SetKeyboardArpNoteLength(378);var copy=DeviceSettingsCodec.Decode(DeviceSettingsCodec.Encode(core.Settings));
   Check(copy.PadColor==17&&copy.KeyboardArpNoteMilliseconds==378,"color and duration survive profile roundtrip");
   foreach(int bad in new[]{-1,18}){bool rejected=false;try{core.SetPadColor(bad);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"invalid palette entry rejected");}
  }
 }
 static void MillisecondNotes(){
  double now=0;var held=new bool[128];var events=new List<string>();
  using(var repeat=new NoteRepeat((n,v,d)=>{Check(held[n]!=d,"MIDI note lifetimes remain balanced");held[n]=d;events.Add(n+":"+(d?"on":"off"));},s=>{},()=>now)){
   repeat.SetNoteLength(300);repeat.SetArpeggiator(true);repeat.Note(60,100,true);repeat.Note(64,90,true);repeat.Sync(120,0,true);repeat.Pump();
   now=.125;repeat.Pump();Check(held[60]&&held[64],"different pitches overlap beyond the next pulse");
   now=.25;repeat.Pump();Check(events.Count==4&&events[2]=="60:off"&&events[3]=="60:on","same-pitch retrigger releases the old voice first");
   now=.31;repeat.Pump();Check(held[64],"new pulse preserves another pitch's independent deadline");
   repeat.Note(60,0,false);Check(!held[60]&&held[64],"physical release cancels every voice from that key");
   repeat.SetNoteLength(0);Check(!held[64],"returning to Gate releases outstanding fixed-length voices");
   repeat.SetNoteLength(120);repeat.Pump();now=.376;repeat.Pump();now=.497;repeat.Pump();Check(!held[64],"fixed millisecond deadline releases without waiting for another pulse");
   repeat.ReleaseHeldNotes();Check(repeat.Arpeggiator&&!repeat.HasHeldNotes,"input source change releases keys while retaining Arp mode");
  }
 }
 static void FastMillisecondArp(){
  double now=0;var held=new bool[128];int on=0,off=0;
  using(var repeat=new NoteRepeat((n,v,d)=>{Check(held[n]!=d,"fast Arp preserves balanced note lifetimes");held[n]=d;if(d)on++;else off++;},s=>{},()=>now)){
   repeat.SetNoteLength(2000);repeat.SetArpeggiator(true);repeat.TurnArp(4,false);
   for(int n=48;n<64;n++)repeat.Note(n,100,true);
   for(int tick=0;tick<120000;tick++){now=tick*.001;repeat.Sync(240,now*4,true);repeat.Pump();}
   repeat.ReleaseHeldNotes();foreach(bool sounding in held)Check(!sounding,"fast Arp input reset releases every overlapping pitch");
   Check(on>7000&&on==off,"two virtual minutes of fast long notes end balanced");
  }
 }
 static void ChancePlayback(){
  var state=new BasicClockState{Available=true,Running=true,Tempo=120};int notes=0;
  var sequence=new BasicSequencer(()=>state,(n,v,d)=>{if(d)notes++;},()=>.5);
  sequence.Toggle(60,0,100);sequence.EditSteps(60,1,2,-51,100,true);sequence.Start();sequence.Pump();Check(notes==0,"chance rejects this cycle");
  state.Beat=4;sequence.EditSteps(60,1,2,2,100,true);sequence.Pump();Check(notes==1,"chance admits a later cycle");
  sequence.EditSteps(60,1,2,-100,100,true);state.Beat=8;sequence.Pump();Check(notes==1,"zero Chance suppresses the step");
  sequence.Undo(false);Check(sequence.Snapshot()[0].Chance==51,"Chance is included in Undo snapshots");sequence.Stop();
 }
 static void KeyboardReset(){
  var output=new List<int>();
  using(var core=new BasicController(new BasicClock(()=>0),(n,v,d)=>{if(d)output.Add(n);},v=>{},v=>{},s=>{})){
   core.Configure(new BasicDeviceSettings{Keyboard=true,KeyboardStart=89,Root=5,ScaleIndex=2,PadBase=84});
   core.Activate();core.Feed(Controls(0,0));
   core.Feed(Controls(1UL<<39,0));core.Feed(Controls(0,0));
   Check(core.Settings.Root==5&&core.Settings.KeyboardStart==41,"plain encoder press resets octave and retains root");
   core.Feed(Controls((1UL<<25)|(1UL<<39),0));core.Feed(Controls(0,0));
   Check(core.Settings.Root==0&&core.Settings.KeyboardStart==60,"Shift encoder press resets root and starting note to middle C");
   Check(core.Settings.ScaleIndex==2&&core.Settings.PadBase==84,"Keyboard reset preserves scale and pad bank");
   core.Feed(Pad(0,true));core.Feed(Pad(0,false));
   Check(output.Count==1&&output[0]==60,"first Keyboard pad plays MIDI 60 after reset");
  }
 }
 public static void Run(){HeldStepEditing();ColorAndPreferences();MillisecondNotes();FastMillisecondArp();ChancePlayback();KeyboardReset();Console.WriteLine("PASS performance preferences: pad palette, held-step editing/undo/cancellation, Chance, millisecond Arp notes and Keyboard reset");}
}
