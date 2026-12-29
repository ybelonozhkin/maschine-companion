using System;
using System.Diagnostics;
using System.Collections.Generic;

// Portable repeat/Arp state and Pump. Platform hosts own scheduling and timer precision.
public class NoteRepeat : IDisposable {
 public static readonly string[] Labels={"1/1","1/2","1/2T","1/4","1/4T","1/8","1/8T","1/16","1/16T","1/32","1/32T","1/64","1/64T","1/128","1/128T"};
 static readonly double[] Rates={4,2,4.0/3,1,2.0/3,.5,1.0/3,.25,1.0/6,.125,1.0/12,.0625,1.0/24,.03125,1.0/48};
 readonly object gate=new object();readonly int[] held=new int[128];readonly bool[] sounding=new bool[128];
 readonly double[] releaseAt=new double[128];
 int noteLengthMilliseconds;
 bool TimedLength {get{return arpeggiator&&!chords&&noteLengthMilliseconds>0;}}
 public int NoteLengthMilliseconds {get{lock(gate)return noteLengthMilliseconds;}}
 public void SetNoteLength(int milliseconds){
  if(milliseconds<0||milliseconds>2000)throw new ArgumentOutOfRangeException("milliseconds");
  lock(gate){if(noteLengthMilliseconds==milliseconds)return;if(enabled&&arpeggiator&&!chords)StopVoices();noteLengthMilliseconds=milliseconds;}
  Wake();
 }
 readonly int[] physical=new int[128];bool latch;
 readonly int[] source=new int[128];readonly long[] pressOrder=new long[128];long nextOrder,arpCursor;
 static readonly string[] Types={"UP","DOWN","UP-DOWN","PLAYED","CHORD","STRUM"};
 static readonly string[] Parameters={"RATE","TYPE","OCTAVES","GATE","SWING","RHYTHM","STRUM","DIRECTION"};
 readonly ChordPerformance chord;bool chords;int strumMilliseconds,strumDirection;
 // Bit zero is the first step. Authored figures plus even pulse distributions;
 // these are our own bank, not Launchkey presets.
 static readonly byte[] Rhythms={
  // 01-16: original bank; keep these numbers stable.
  255,85,17,1,51,119,221,239,EvenRhythm(3),RotateRhythm(EvenRhythm(5),2),RotateRhythm(EvenRhythm(5),1),RotateRhythm(EvenRhythm(5),3),RotateRhythm(EvenRhythm(3),3),83,39,69,
  // 17-24: sparse pairs, including offbeat starts.
  3,5,9,33,65,129,34,136,
  // 25-40: three-hit figures, from clusters to displaced accents.
  7,11,13,19,21,25,35,37,49,67,81,97,131,133,137,145,
  // 41-56: four-hit figures with varied gaps and clusters.
  15,23,27,29,43,45,53,57,71,75,77,89,99,105,113,153,
  // 57-64: denser figures with short breaks.
  31,47,55,87,95,127,191,253
 };
 public static int RhythmCount {get{return Rhythms.Length;}}
 static byte EvenRhythm(int hits){int mask=0;for(int step=0;step<8;step++)if(step*hits%8<hits)mask|=1<<step;return (byte)mask;}
 static byte RotateRhythm(byte mask,int offset){return (byte)((mask>>offset)|(mask<<(8-offset)));}
 bool arpeggiator;int arpRate=7,arpSwing=50,arpType,arpOctaves=1,arpGate=50,arpPage,arpRhythm;
 public event Action<int> Generated;
 readonly Action<int,int,bool> output;readonly Func<double> time;
 bool enabled,playing,disposed;int rate=7,swing=50;long index;
 double tempo=120,anchorBeat,anchorTime,lastSync,offAt=double.PositiveInfinity,lastPulse=double.NegativeInfinity;
 public NoteRepeat(Action<int,int,bool> send,Action<string> logger,Func<double> clock=null){
  output=send;var stopwatch=Stopwatch.StartNew();time=clock ?? (()=>stopwatch.Elapsed.TotalSeconds);anchorTime=lastSync=time();
  chord=new ChordPerformance(send,n=>{if(Generated!=null)Generated(n);});
 }
 public bool ChordsEnabled {get{lock(gate)return chords;}}
 public bool SingleStrum {get{lock(gate)return chords&&enabled&&arpeggiator&&arpType==5;}}
 public bool StrumSelected {get{lock(gate)return chords&&arpType==5;}}
 public bool RequiresClock {get{lock(gate)return enabled&&!SingleStrum;}}
 public int StrumMilliseconds {get{lock(gate)return strumMilliseconds;}}
 public int StrumDirection {get{lock(gate)return strumDirection;}}
 public void SetChords(bool value,ChordSettings settings){settings.Validate();lock(gate){if(chords==value&&strumMilliseconds==settings.StrumMilliseconds&&strumDirection==settings.StrumDirection)return;if(chords!=value){Reset();chords=value;arpPage=Math.Min(arpPage,value?7:5);if(!value&&arpType==5)arpType=4;}strumMilliseconds=settings.StrumMilliseconds;strumDirection=settings.StrumDirection;}Wake();}
 public void Chord(int pad,int root,int[] notes,int velocity,bool down){lock(gate){if(disposed||!chords)return;if(chord.Note(pad,root,notes,velocity,down,latch,enabled,SingleStrum,strumMilliseconds,strumDirection,time())&&enabled&&!SingleStrum){arpCursor=0;if(!playing){anchorBeat=0;anchorTime=time();index=0;lastPulse=double.NegativeInfinity;}else Regrid();}}Wake();}
 public bool Enabled {get{lock(gate)return enabled;}}
 public bool Arpeggiator {get{lock(gate)return enabled && arpeggiator;}}
 public bool Latch {get{lock(gate)return enabled && arpeggiator && latch;}}
 public void SetLatch(bool value){lock(gate){
  if(!enabled || !arpeggiator || latch==value)return;
  latch=value;
  if(chords){if(!value)chord.Unlatch();Wake();return;}
  if(!value)for(int note=0;note<128;note++)if(physical[note]==0){held[note]=0;pressOrder[note]=0;ReleaseSource(note);}
 }Wake();}
 public bool HasHeldNotes {get{lock(gate){if(chords)return chord.Held;for(int n=0;n<128;n++)if(held[n]>0)return true;return false;}}}
 public string ArpParameter {get{lock(gate)return arpPage==3&&TimedLength?"LENGTH":Parameters[arpPage];}}
 public bool ArpLeft {get{lock(gate)return arpPage>(SingleStrum?1:0);}}
 public bool ArpRight {get{lock(gate)return arpPage<(chords?7:5);}}
 public int ArpRhythmNumber {get{lock(gate)return arpRhythm+1;}}
 public int ArpRhythmMask {get{lock(gate)return Rhythms[arpRhythm];}}
 public string ArpValue {get{lock(gate)return arpPage==0?(SingleStrum?"--":Labels[arpRate]):arpPage==1?Types[arpType]:arpPage==2?(SingleStrum?"--":arpOctaves.ToString()):arpPage==3?(SingleStrum?"--":TimedLength?noteLengthMilliseconds+" ms":arpGate+"%"):arpPage==4?(SingleStrum?"--":arpSwing+"%"):arpPage==5?(SingleStrum?"--":(arpRhythm+1).ToString("00")):arpPage==6?strumMilliseconds+" ms":new[]{"Up","Down","Alternate"}[strumDirection];}}
 public void TurnArp(int delta,bool page){lock(gate){if(page){int next=Math.Max(SingleStrum?1:0,Math.Min(chords?7:5,arpPage+delta));if(SingleStrum&&next>1&&next<6)next=delta>0?6:1;arpPage=next;}else{
  if(arpPage==0){arpRate=Math.Max(0,Math.Min(Rates.Length-1,arpRate+delta));Regrid();}
  else if(arpPage==1){int next=Math.Max(0,Math.Min(chords?5:4,arpType+delta));if(next!=arpType){StopVoices();arpType=next;Regrid();}arpCursor=0;}
  else if(arpPage==2){arpOctaves=Math.Max(1,Math.Min(8,arpOctaves+delta));arpCursor=0;}
  else if(arpPage==3){if(TimedLength)noteLengthMilliseconds=Math.Max(1,Math.Min(2000,noteLengthMilliseconds+delta*10));else arpGate=Math.Max(1,Math.Min(100,arpGate+delta));}
  else if(arpPage==4){arpSwing=Math.Max(50,Math.Min(75,arpSwing+delta));Regrid();}
  else if(arpPage==5)arpRhythm=Math.Max(0,Math.Min(Rhythms.Length-1,arpRhythm+delta));
  else if(arpPage==6)strumMilliseconds=Math.Max(0,Math.Min(100,strumMilliseconds+delta));
  else strumDirection=Math.Max(0,Math.Min(2,strumDirection+delta));
 }}Wake();}
 int CurrentRate {get{return arpeggiator?arpRate:rate;}}
 int CurrentSwing {get{return arpeggiator?arpSwing:swing;}}
 public string Label {get{lock(gate)return "NOTE REPEAT\n"+Labels[rate]+"\nSWING "+swing+"%";}}
 public void Turn(int delta,bool editSwing){lock(gate){if(editSwing)swing=Math.Max(50,Math.Min(75,swing+delta));else rate=Math.Max(0,Math.Min(Rates.Length-1,rate+delta));Regrid();}Wake();}
 double Beat(double now){return anchorBeat+(now-anchorTime)*tempo/60;}
 public static double Grid(long step,double length,int percent,bool triplet){return step*length+(!triplet && (step&1)!=0?length*(percent-50)/50.0:0);}
 double At(long step){return Grid(step,Rates[CurrentRate],CurrentSwing,Labels[CurrentRate].EndsWith("T",StringComparison.Ordinal));}
 void Regrid(){double beat=Beat(time());index=(long)Math.Floor(beat/Rates[CurrentRate]);while(At(index)<beat-0.000001)index++;}
 public void Sync(double bpm,double beat,bool running,double age=0){
  if(bpm<20 || bpm>999 || double.IsNaN(bpm) || double.IsInfinity(bpm) || double.IsNaN(beat) || double.IsInfinity(beat) || double.IsNaN(age) || age<0 || age>.5)return;
  lock(gate){double now=time(),before=Beat(now);lastSync=now;bool transition=playing!=running;
   // The position belongs to the sender's sampling time, not the UI receive tick.
   double observed=beat+age*bpm/60;
   double error=observed-before;
   bool jump=running && Math.Abs(error)>.25;
   // Filter residual audio/UI sampling jitter without restarting the pulse grid.
   double correction=Math.Max(-.002,Math.Min(.002,error*.1));
   anchorBeat=running?(transition || jump || !enabled?observed:before+correction):playing?0:before;
   anchorTime=now;tempo=bpm;playing=running;
   // Manual notes also pass through this module, but belong to the physical
   // pad lifetime. Only generated repeat/Arp voices follow transport resets.
   if(transition || jump){if(enabled&&!SingleStrum)StopVoices();arpCursor=0;lastPulse=double.NegativeInfinity;Regrid();}
  }Wake();
 }
 public void SetEnabled(bool value){lock(gate){if(enabled==value && !arpeggiator)return;StopVoices();arpeggiator=latch=false;enabled=value;lastPulse=double.NegativeInfinity;if(enabled)Regrid();}Wake();}
 public void SetArpeggiator(bool value){lock(gate){StopVoices();latch=false;if(!value){Array.Clear(held,0,128);Array.Clear(physical,0,128);Array.Clear(pressOrder,0,128);nextOrder=0;}arpCursor=0;arpeggiator=value;enabled=value;lastPulse=double.NegativeInfinity;if(value)Regrid();}Wake();}
 public void Note(int note,int velocity,bool down){lock(gate){
  if(disposed)return;
  if(down && latch && arpeggiator){bool released=true;for(int n=0;n<128;n++)if(physical[n]>0){released=false;break;}
   if(released){StopVoices();Array.Clear(held,0,128);Array.Clear(pressOrder,0,128);nextOrder=arpCursor=0;}
  }
  physical[note]=down?velocity:0;
  if(!enabled){if(down && held[note]==0)pressOrder[note]=++nextOrder;held[note]=down?velocity:0;if(down || sounding[note])output(note,velocity,down);sounding[note]=down;return;}
  bool empty=true;for(int n=0;n<128;n++)if(held[n]>0){empty=false;break;}
  if(down && held[note]==0)pressOrder[note]=++nextOrder;
  if(down || !latch)held[note]=down?velocity:0;
  if(!down && !latch)ReleaseSource(note);
  if(down && empty){arpCursor=0;if(!playing){anchorBeat=0;anchorTime=time();index=0;lastPulse=double.NegativeInfinity;}else Regrid();}
 }Wake();}
 public void Pressure(int note,int velocity){
  if(note<0 || note>=128 || velocity<1 || velocity>127)return;
  lock(gate){if(!disposed && enabled && !arpeggiator && physical[note]>0){physical[note]=held[note]=velocity;}}
 }
 void ReleaseSource(int note){for(int n=0;n<128;n++)if(sounding[n] && (arpeggiator?source[n]==note:n==note)){output(n,0,false);sounding[n]=false;}}
 void StopVoices(){Exception error=null;try{chord.StopVoices();}catch(Exception failure){error=failure;}for(int n=0;n<128;n++)if(sounding[n]){sounding[n]=false;try{output(n,0,false);}catch(Exception failure){error=failure;}}offAt=double.PositiveInfinity;if(error!=null)throw error;}
 public void Reset(){lock(gate){try{StopVoices();}finally{chord.Clear();Array.Clear(held,0,128);Array.Clear(physical,0,128);Array.Clear(pressOrder,0,128);enabled=arpeggiator=latch=false;arpCursor=nextOrder=0;lastPulse=double.NegativeInfinity;}}Wake();}
 public void ReleaseHeldNotes(){lock(gate){try{StopVoices();}finally{chord.Clear();Array.Clear(held,0,128);Array.Clear(physical,0,128);Array.Clear(pressOrder,0,128);arpCursor=nextOrder=0;lastPulse=double.NegativeInfinity;}}Wake();}
 struct Voice {public int Pitch,Source;public Voice(int pitch,int origin){Pitch=pitch;Source=origin;}}
 List<Voice> ArpNotes(){
  var bases=new List<int>();for(int n=0;n<128;n++)if(held[n]>0)bases.Add(n);
  if(arpType==3)bases.Sort((a,b)=>pressOrder[a].CompareTo(pressOrder[b]));
  var notes=new List<Voice>();var seen=new bool[128];
  for(int octave=0;octave<arpOctaves;octave++)foreach(int n in bases){int pitch=n+octave*12;if(pitch<=127 && !seen[pitch]){notes.Add(new Voice(pitch,n));seen[pitch]=true;}}
  if(arpType!=3)notes.Sort((a,b)=>arpType==1?b.Pitch.CompareTo(a.Pitch):a.Pitch.CompareTo(b.Pitch));
  return notes;
 }
 void Emit(int pitch,int origin){if(sounding[pitch])output(pitch,0,false);output(pitch,held[origin],true);sounding[pitch]=true;source[pitch]=origin;if(TimedLength)releaseAt[pitch]=time()+noteLengthMilliseconds/1000.0;if(arpeggiator && Generated!=null)Generated(origin);}
 public void Pump(){lock(gate){if(disposed || !enabled)return;double now=time(),beat=Beat(now);
  if(SingleStrum){chord.Pump(now);return;}
  if(now-lastSync>2){Reset();return;}
  if(TimedLength){for(int pitch=0;pitch<128;pitch++)if(sounding[pitch]&&now>=releaseAt[pitch]){sounding[pitch]=false;output(pitch,0,false);}}
  else if(now>=offAt)StopVoices();
  // A delayed thread emits the latest step once, never a catch-up burst.
  if(At(index)<=beat+0.000001){while(At(index+1)<=beat+0.000001)index++;
   long step=index++;double pulse=At(step);
   if(pulse>lastPulse+0.000001){if(!TimedLength)StopVoices();lastPulse=pulse;bool any=false;
    if(chords){if((Rhythms[arpRhythm]&(1<<(int)((step%8+8)%8)))!=0){any=chord.Pulse(arpType,arpOctaves,arpCursor,strumMilliseconds,strumDirection,now,now+Math.Max(.001,(At(index)-pulse)*60/tempo*arpGate/100.0));if(any)arpCursor++;}}
    else if(arpeggiator){var notes=ArpNotes();if(notes.Count>0 && (Rhythms[arpRhythm]&(1<<(int)((step%8+8)%8)))!=0){
     if(arpType==4){foreach(var note in notes)Emit(note.Pitch,note.Source);}else{
      long cycle=arpType==2 && notes.Count>1?notes.Count*2-2:notes.Count;int position=(int)(arpCursor%cycle);
      if(position>=notes.Count)position=(int)cycle-position;
      var note=notes[position];Emit(note.Pitch,note.Source);
     }arpCursor++;any=true;
    }}else for(int n=0;n<128;n++)if(held[n]>0){Emit(n,n);any=true;}
    if(any&&!TimedLength)offAt=now+Math.Max(.001,(At(index)-pulse)*60/tempo*(arpeggiator?arpGate/100.0:.5));
   }
  }
  if(chords)chord.Pump(now);
 }}
 public event Action WakeRequested;
 void Wake(){var changed=WakeRequested;if(changed!=null)changed();}
 protected void StopAfterSchedulerFailure(){lock(gate){enabled=false;try{StopVoices();}catch{}}}
 public bool NeedsPumping {get{lock(gate){if(disposed)return false;if(chords)return enabled&&(SingleStrum?chord.PendingNotes:chord.Held);if(enabled)for(int n=0;n<128;n++)if(held[n]>0||sounding[n])return true;return false;}}}
 public virtual void Dispose(){
  lock(gate){if(disposed)return;disposed=true;}
  Reset();
 }
}
