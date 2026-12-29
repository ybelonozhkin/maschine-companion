using System;
using System.Collections.Generic;

static class SequencerPlaybackTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void CountAndRecording(){
  double now=0;var clock=new BasicClock(()=>now);
  var sequence=new BasicSequencer(clock.Read,(n,v,d)=>{});
  Check(sequence.NoteCount==0,"new pattern count");
  sequence.Toggle(60,0,90);sequence.Toggle(64,4,80);
  Check(sequence.NoteCount==2,"step edits update count");
  sequence.Duplicate();Check(sequence.NoteCount==4,"duplicated notes included in count");
  sequence.ErasePitch(60);Check(sequence.NoteCount==2,"erased notes leave count");
  sequence.Undo(false);Check(sequence.NoteCount==4,"undo restores count");
  sequence.Undo(true);Check(sequence.NoteCount==2,"redo restores count");
  sequence.Reset();Check(sequence.NoteCount==0,"reset clears count");
  sequence.ToggleRecord();now=.1;sequence.RecordNote(67,100,true);
  Check(sequence.NoteCount==1&&sequence.Playing&&sequence.Recording,"held recording is counted without ending it");
  now=.4;var snapshot=sequence.Snapshot();
  Check(snapshot.Length==1&&Math.Abs(snapshot[0].Length-.6)<.000001,"snapshot still includes current held duration");
  snapshot[0].Pitch=1;Check(sequence.Snapshot()[0].Pitch==67,"snapshot remains detached from pattern");
  sequence.RecordNote(67,0,false);sequence.Stop();
  Check(sequence.NoteCount==1,"release and stop retain recorded note");
  var countOnly=new BasicSequencer(()=>{throw new Exception("count sampled clock");},(n,v,d)=>{});
  Check(countOnly.NoteCount==0,"count is independent of clock sampling");
 }
 static void ReleaseBeforeRetrigger(){
  var state=new BasicClockState{Available=true,Running=true,Tempo=120};var events=new List<string>();
  var sequence=new BasicSequencer(()=>state,(n,v,d)=>events.Add(n+":"+(d?"on":"off")));
  sequence.Toggle(60,0,90);sequence.Toggle(60,1,80);sequence.Start();sequence.Pump();
  Check(events.Count==1&&events[0]=="60:on","first step emitted once");
  state.Beat=.1;for(int i=0;i<100;i++)sequence.Pump();
  Check(events.Count==1,"intermediate ticks preserve held voice without retrigger");
  state.Beat=.25;sequence.Pump();
  Check(events.Count==3&&events[1]=="60:off"&&events[2]=="60:on","overdue release precedes next note on");
  sequence.Pump();Check(events.Count==3,"same clock position never repeats note");
  sequence.Stop();Check(events.Count==4&&events[3]=="60:off","stop releases remaining voice");
  sequence.Pump();Check(events.Count==4,"stopped pattern emits no extra events");
 }
 static void SimultaneousReleasesAndClockLoss(){
  var state=new BasicClockState{Available=true,Running=true,Tempo=120};var held=new bool[128];int ons=0,offs=0;
  var sequence=new BasicSequencer(()=>state,(n,v,d)=>{Check(held[n]!=d,"balanced note lifetime");held[n]=d;if(d)ons++;else offs++;});
  for(int pitch=0;pitch<128;pitch++)sequence.Toggle(pitch,0,100);
  sequence.Start();sequence.Pump();Check(ons==128&&offs==0,"all simultaneous notes emitted");
  state.Beat=.2;sequence.Pump();Check(offs==128,"all due notes released in one tick");
  state.Beat=4;sequence.Pump();Check(ons==256,"pattern loops without losing simultaneous notes");
  state.Available=false;sequence.Pump();Check(offs==256,"clock loss releases every active note");
  sequence.Pump();sequence.Stop();Check(offs==256,"clock loss cleanup is idempotent");
 }
 static void LiveTake(){
  double now=0;
  var events=new List<string>();
  using(var core=new BasicController(new BasicClock(()=>now),(n,v,d)=>events.Add(n+(d?"+":"-")),v=>{},v=>{},s=>{},now:()=>now)){
   core.Configure(new BasicDeviceSettings{Profile=ControllerProfile.Basic});
   core.Activate();core.Command(MikroTransport.Record);core.Tick();core.Pump();
   now=.1;core.Feed(MikroUsbReport.Normalize(new byte[]{2,12,28,128}));
   now=.101;core.Pump();
   now=.15;core.Feed(MikroUsbReport.Normalize(new byte[]{2,12,48,0}));
   Check(string.Join(",",events)=="36+,36-","one live attack with immediate release during Rec");
   now=2.101;core.Pump();now=2.151;core.Pump();
   Check(string.Join(",",events)=="36+,36-,36+,36-","first replay is on the next loop");
  }
 }
 static void PlaybackWindow(){
  var state=new BasicClockState{Available=true,Running=true,Tempo=120};
  var hits=new List<int>();
  var seq=new BasicSequencer(()=>state,(p,v,d)=>{if(d)hits.Add(p);});
  seq.Toggle(62,1,100);seq.Toggle(60,0,90);seq.Toggle(64,0,80);seq.Start();seq.Pump();
  Check(string.Join(",",hits)=="60,64","simultaneous notes keep insertion order");
  state.Beat=.25;seq.Pump();seq.Pump();
  seq.ToggleRecord();state.Beat=3.98;seq.RecordNote(67,100,true);
  state.Beat=4.01;seq.RecordNote(67,0,false);seq.Pump();
  Check(string.Join(",",hits)=="60,64,62,60,64","crossing loop skips live attack only");
  state.Beat=8.01;seq.Pump();
  Check(string.Join(",",hits)=="60,64,62,60,64,67,60,64","late pump plays tail before head, skips stale events");
  seq.Stop();seq.Quantize();seq.Undo(false);
  Check(Math.Abs(seq.Snapshot()[3].Start-3.98)<.00001,"quantize preserves history");
  seq.EditSteps(60,1,0,5,100,true);seq.EditSteps(60,1,0,5,100,false);
  seq.Undo(false);Check(seq.StepNote(60,0).Velocity==90,"history isolated across grouped edits");
  seq.Undo(true);Check(seq.StepNote(60,0).Velocity==100,"redo retains grouped edit");
 }
 public static void Run(){
  LiveTake();PlaybackWindow();
  CountAndRecording();ReleaseBeforeRetrigger();SimultaneousReleasesAndClockLoss();
  Console.WriteLine("PASS sequencer: count/edit/record/undo, note-off ordering, simultaneous voices and clock-loss cleanup");
 }
}
