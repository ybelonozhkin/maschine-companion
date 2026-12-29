using System;
using System.Collections.Generic;
using System.Diagnostics;

// Local playing and pattern editing. The integration owns MIDI and HID sessions.
public class BasicController : IDisposable {
 readonly MikroInput input=new MikroInput();readonly NoteRepeat repeat;readonly BasicSequencer sequence;
 readonly PadAftertouch aftertouch;
 readonly BasicClock clock;readonly Action<int,int,bool> noteOutput;readonly Action<int> pitchOutput,modOutput;readonly Action<string> log;
 readonly Func<double> time;readonly object voicesGate=new object();readonly bool[,] voices=new bool[2,128];
 readonly long[] flashes=new long[128],padFlashes=new long[16];
 volatile bool enabled,disposed;int keyboardPage,chordPage,repeatPage,strip,stripPosition,modPosition;bool tempoView,arpView,pinned,gridView;
 readonly int[][] chordNotes=new int[16][];
 readonly double[] stepPressedAt=new double[16];
 int heldSteps,editedSteps,stepParameter,stepPitch;
 bool stepHistory;
 public bool ChordMode {get{return Settings.Chords&&!input.StepOnly;}}
 long touched;double lastTap=-10;readonly Queue<double> taps=new Queue<double>();bool externalRunning,clockNotice;
 public BasicDeviceSettings Settings {get;private set;}
 public bool Dirty {get;set;}public bool TempoDirty {get;set;}public bool WaitingForLive,LiveReady;
 public IInstrumentBrowserControls InstrumentBrowser;
 public event Action Activity;
 public BasicSequencer Sequence {get{return sequence;}}
 public bool Busy {get{return InstrumentBrowser!=null&&InstrumentBrowser.Active || input.AnyHeld || repeat.HasHeldNotes || sequence.Playing || sequence.Recording;}}
 public bool Enabled {get{return enabled;}}
 public bool StepMode {get{return input.StepOnly;}}
 public bool Arpeggiator {get{return repeat.Arpeggiator;}}
 public void Command(MikroTransport command){Control(command);Wake();}
 public void SetArpeggiator(bool value){
  if(!enabled)return;CancelNotes();
  if(value){Settings.Keyboard=true;Dirty=true;input.StepOnly=false;tempoView=false;Layout();repeat.SetArpeggiator(true);arpView=true;}
  Touch();Wake();
 }
 public int HeldPadMask {get{return input.HeldPadMask;}}
 public BasicController(BasicClock source,Action<int,int,bool> notes,Action<int> pitch,Action<int> mod,Action<string> logger,int fixedVelocity=127,Func<double> now=null,Action<int,int> polyPressure=null,Action<int> channelPressure=null){
  clock=source;noteOutput=notes;pitchOutput=pitch;modOutput=mod;log=logger;time=now ?? (()=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);Settings=new BasicDeviceSettings{FixedVelocity=fixedVelocity};input.FixedValue=fixedVelocity;
  input.Activity+=()=>{if(Activity!=null)Activity();};
  sequence=new BasicSequencer(StepClock,(n,v,d)=>Voice(1,n,v,d));
  repeat=new NoteRepeat((n,v,d)=>{sequence.RecordNote(n,v,d);Voice(0,n,v,d);},logger,time);
  aftertouch=new PadAftertouch(polyPressure ?? ((n,v)=>{}),channelPressure ?? (v=>{}),()=>enabled&&(!repeat.Enabled||repeat.SingleStrum));
  input.PadHeld+=(p,n,d)=>{if(!ChordMode)aftertouch.Held(p,n,d);};input.RawPressure+=aftertouch.Pressure;
  input.PadNote+=(p,n,v,d)=>{if(!enabled||!ChordMode)return;var pitches=chordNotes[MikroInput.PadPosition(p)];repeat.Chord(p,n,pitches,v,d);aftertouch.HeldGroup(p,d?pitches:null);};
  repeat.Generated+=n=>flashes[n]=(long)(time()*1000)+50;
  input.Note+=(n,v,d)=>{if(enabled&&!ChordMode)repeat.Note(n,v,d);};input.Pressure+=(n,v)=>{if(enabled&&!ChordMode)repeat.Pressure(n,v);};
  input.Selected+=n=>Touch();input.Strike+=p=>padFlashes[p]=(long)(time()*1000)+50;
  input.Transport+=Control;input.Encoder+=d=>Turn(d,false);input.RootEncoder+=d=>Turn(d,true);input.Bank+=Navigate;
  input.StepHeld+=StepHeld;input.StepPadsCancelled+=CancelStepEdit;input.Edit+=Edit;
  input.Grid+=held=>{gridView=held;Touch();};input.Repeat+=Repeat;
  input.Strip+=position=>{if(!enabled||input.StepOnly)return;if(strip==1){stripPosition=position;pitchOutput(MidiExpression.StripPitch(position));}else if(strip==2&&position>0){modPosition=position;modOutput((position-1)*127/199);}};
  repeat.WakeRequested+=Wake;
 }
 void Voice(int source,int pitch,int velocity,bool down){lock(voicesGate){if(pitch<0||pitch>127||down&&!enabled)return;bool was=voices[0,pitch]||voices[1,pitch];voices[source,pitch]=down;bool sounding=voices[0,pitch]||voices[1,pitch];if(down){noteOutput(pitch,velocity,true);flashes[pitch]=(long)(time()*1000)+50;}else if(was&&!sounding)noteOutput(pitch,0,false);}}
 public void Configure(BasicDeviceSettings settings){settings.Validate();if(enabled)CancelPlaying();Settings=settings.Clone();input.FixedValue=Settings.FixedVelocity;input.BaseNote=Settings.PadBase;aftertouch.Mode=Settings.Aftertouch;Layout();Dirty=false;}
 public void Activate(int suppressPads=0){enabled=true;input.Reset();input.SuppressPads(suppressPads);Layout();Touch();}
 public void Deactivate(){if(InstrumentBrowser!=null)InstrumentBrowser.Cancel();enabled=false;CancelPlaying();input.Reset();tempoView=gridView=externalRunning=false;}
 public void SetChannel(int value){CancelPlaying();Settings.Channel=value;Settings.Validate();Dirty=true;}
 public int FixedVelocity {set{input.FixedValue=value;}}
 public AftertouchMode Aftertouch {get{return aftertouch.Mode;}set{aftertouch.Mode=value;Settings.Aftertouch=value;}}
 public void SetPadColor(int value){if(value<1||value>17)throw new ArgumentOutOfRangeException("value");Settings.PadColor=value;Dirty=true;}
 public void SetKeyboardArpNoteLength(int value){repeat.SetNoteLength(value);Settings.KeyboardArpNoteMilliseconds=value;Dirty=true;}
 public void Feed(byte[] report){if(!enabled)return;input.Feed(report);Wake();}
 public void CancelPhysicalInput(){try{input.CancelHeldNotes();}finally{try{repeat.ReleaseHeldNotes();}finally{aftertouch.Clear();}}}
 void Touch(){touched=(long)(time()*1000);}
 BasicClockState StepClock(){var state=clock.Read();if(state.External)state.Beat=state.SongBeat;return state;}
 void Layout(){input.BaseNote=Settings.PadBase;input.KeyboardNotes=Settings.Keyboard||Settings.Chords?BasicLayout.Notes(Settings):null;input.PreviewNotes=input.KeyboardNotes;repeat.SetChords(ChordMode,Settings.Chord);repeat.SetNoteLength(Settings.KeyboardArpNoteMilliseconds);if(ChordMode){var intervals=BasicLayout.Intervals(Settings.ScaleIndex);for(int i=0;i<16;i++)chordNotes[i]=Chords.Resolve(input.KeyboardNotes[i],i,Settings.Chord,Settings.Scale,Settings.Root,intervals);}}
 int SelectedPitch {get{return input.SelectedNote>=0?input.SelectedNote:(Settings.Keyboard||Settings.Chords)?FirstPitch:Settings.PadBase;}}
 int FirstPitch {get{foreach(int n in BasicLayout.Notes(Settings))if(n>=0)return n;return 127;}}
 void CancelNotes(){try{input.CancelHeldNotes();}finally{try{repeat.Reset();}finally{aftertouch.Clear();arpView=pinned=false;}}}
 public void CancelPlaying(){Exception failure=null;try{sequence.Stop();}catch(Exception ex){failure=ex;}try{CancelNotes();}catch(Exception ex){failure=ex;}lock(voicesGate){for(int n=0;n<128;n++){if(voices[0,n]||voices[1,n])try{noteOutput(n,0,false);}catch(Exception ex){failure=ex;}voices[0,n]=voices[1,n]=false;}}try{pitchOutput(8192);modOutput(0);}catch(Exception ex){failure=ex;}stripPosition=modPosition=0;if(failure!=null)throw failure;}
 public void Tick(){if(!enabled)return;var state=clock.Read();if(clock.Source==MidiClockSource.External){bool running=state.Available&&state.Running;if(running&&!externalRunning)sequence.Start(true);else if(!running&&externalRunning)sequence.Stop();externalRunning=running;Wake();}if(state.Available)repeat.Sync(state.Tempo,state.Beat,true);else if(repeat.RequiresClock){CancelNotes();Touch();}}
 public void Pump(){repeat.Pump();sequence.Pump();}
 public event Action WakeRequested;
 void Wake(){var wake=WakeRequested;if(wake!=null)wake();}
 public bool NeedsPumping {get{return enabled&&(sequence.Playing||repeat.NeedsPumping);}}
 protected void StopInput(){enabled=false;}
 void Repeat(bool held){if(!enabled)return;aftertouch.Clear();bool focused=arpView&&!tempoView;Touch();tempoView=false;if(held&&!clock.Read().Available&&!repeat.StrumSelected){clockNotice=true;return;}if(repeat.StrumSelected)clockNotice=false;
  if(input.Shift&&held){if(repeat.Arpeggiator)repeat.SetLatch(!repeat.Latch);else if(!Settings.Keyboard&&!ChordMode&&clock.Read().Available){pinned=!pinned;repeat.SetEnabled(pinned);}return;}
  if(repeat.Arpeggiator){if(held){if(focused)CancelNotes();else arpView=true;}return;}
  if(held&&(Settings.Keyboard||ChordMode)&&(clock.Read().Available||repeat.StrumSelected)){repeat.SetArpeggiator(true);arpView=true;return;}
  if(held&&pinned){pinned=false;repeat.SetEnabled(false);return;}
  if(!pinned&&(!held||clock.Read().Available))repeat.SetEnabled(held);
 }
 void Turn(int delta,bool shift){if(!enabled||input.Group)return;Touch();if(InstrumentBrowser!=null&&InstrumentBrowser.Turn(delta,shift,input.Group))return;
  if(heldSteps!=0){if(sequence.EditSteps(stepPitch,heldSteps,stepParameter,delta*(shift?5:1),input.Fixed?input.FixedValue:100,!stepHistory)){stepHistory=true;editedSteps|=heldSteps;}return;}
  if(input.StepOnly&&input.Select){Range(delta,shift);return;}
  if(gridView){double[] grids={1,.5,.25,.125,.0625};int at=Array.IndexOf(grids,sequence.Grid);sequence.SetGrid(grids[Math.Max(0,Math.Min(grids.Length-1,at+delta))]);return;}
  if(tempoView){if(clock.Source==MidiClockSource.Internal){clock.SetTempo(Math.Max(20,Math.Min(999,Math.Round(clock.Tempo)+delta)));TempoDirty=true;}return;}
  if(repeat.Arpeggiator&&arpView){repeat.TurnArp(delta,false);Settings.KeyboardArpNoteMilliseconds=repeat.NoteLengthMilliseconds;Dirty=true;if(ChordMode){Settings.Chord.StrumMilliseconds=repeat.StrumMilliseconds;Settings.Chord.StrumDirection=repeat.StrumDirection;Dirty=true;}return;}
  if(repeat.Enabled&&!repeat.Arpeggiator){repeat.Turn(delta,repeatPage==1||input.SwingHeld);return;}
  if(input.StepOnly){sequence.Navigate(delta);return;}if(ChordMode){TurnChord(delta,shift);return;}Range(delta,shift);
 }
 int StepHighlightColor {get{return Settings.PadColor==17?11:17;}}
 void CancelStepEdit(){heldSteps=editedSteps=0;stepHistory=false;}
 void StepHeld(int step,bool down){
  Touch();
  if(down){
   if((sequence.ValidMask&(1<<step))==0)return;
   if(heldSteps==0){stepPitch=SelectedPitch;editedSteps=0;stepHistory=false;}
   heldSteps|=1<<step;stepPressedAt[step]=time();return;
  }
  if((heldSteps&(1<<step))==0)return;
  bool tap=(editedSteps&(1<<step))==0&&time()-stepPressedAt[step]<.3;
  heldSteps&=~(1<<step);
  if(tap){bool empty=sequence.NoteCount==0;sequence.Toggle(stepPitch,step,input.Fixed?input.FixedValue:100);if(empty&&sequence.NoteCount>0&&clock.Read().Available)sequence.Start();}
  if(heldSteps==0)CancelStepEdit();
 }
 string StepEditScreen(){
  int step=0;while((heldSteps&(1<<step))==0)step++;
  var note=sequence.StepNote(stepPitch,step);
  string value=stepParameter==0?(note==null?(input.Fixed?input.FixedValue:100):note.Velocity).ToString():stepParameter==1?((note==null?sequence.Grid*.8:note.Length)/sequence.Grid*100).ToString("0")+"%":(note==null?100:note.Chance)+"%";
  return "STEP "+(sequence.Page*16+step+1)+" "+new[]{"VELOCITY","LENGTH","CHANCE"}[stepParameter]+"\n"+MikroScreenText.Mark(value);
 }
 void TurnChord(int delta,bool shift){bool diatonic=Settings.Scale&&Settings.ScaleIndex!=BasicLayout.ScaleNames.Length-1;if(!ChordControls.Turn(Settings.Chord,chordPage,delta,diatonic)){if(chordPage==ChordControls.RootPage){Settings.KeyboardStart=Math.Max(0,Math.Min(127,Settings.KeyboardStart+delta*(shift?12:1)));Settings.Root=Settings.KeyboardStart%12;}else if(chordPage==ChordControls.ScalePage)Settings.ScaleIndex=Math.Max(0,Math.Min(BasicLayout.ScaleNames.Length-1,Settings.ScaleIndex+delta));else Settings.Scale=delta>0;}Layout();Dirty=true;}
 void Range(int delta,bool shift){CancelNotes();if(Settings.Keyboard||Settings.Chords){if(input.StepOnly&&input.Select||keyboardPage==0){Settings.KeyboardStart=Math.Max(0,Math.Min(127,Settings.KeyboardStart+delta*(shift?12:1)));Settings.Root=Settings.KeyboardStart%12;}else if(keyboardPage==1)Settings.ScaleIndex=Math.Max(0,Math.Min(BasicLayout.ScaleNames.Length-1,Settings.ScaleIndex+delta));else Settings.Scale=delta>0;}else Settings.PadBase=BasicLayout.Bank(Settings.PadBase,delta);Layout();Dirty=true;}
 void Navigate(int direction){if(enabled&&InstrumentBrowser!=null&&InstrumentBrowser.Arrow(direction,input.Group)){Touch();return;}if(!enabled||input.Group||input.Select||direction==0||tempoView||gridView)return;Touch();if(heldSteps!=0)stepParameter=Math.Max(0,Math.Min(2,stepParameter+direction));else if(repeat.Arpeggiator&&arpView)repeat.TurnArp(direction,true);else if(repeat.Enabled&&!repeat.Arpeggiator)repeatPage=Math.Max(0,Math.Min(1,repeatPage+direction));else if(ChordMode)chordPage=ChordControls.Navigate(Settings.Chord,chordPage,direction);else if(Settings.Keyboard&&!input.StepOnly)keyboardPage=Math.Max(0,Math.Min(2,keyboardPage+direction));}
 void Control(MikroTransport command){if(!enabled)return;Touch();if(InstrumentBrowser!=null&&InstrumentBrowser.Transport(command))return;
  switch(command){
   case MikroTransport.ChordsMode:
    if(ChordMode){arpView=false;tempoView=false;break;}CancelNotes();input.StepOnly=false;input.Sixteen=false;Settings.Chords=true;tempoView=false;chordPage=0;Layout();Dirty=true;break;
   case MikroTransport.PadMode:case MikroTransport.KeyboardMode:
    if(command==MikroTransport.KeyboardMode&&Settings.Keyboard&&!Settings.Chords&&repeat.Arpeggiator){arpView=false;input.StepOnly=false;tempoView=false;break;}
    CancelNotes();input.StepOnly=false;Settings.Chords=false;Settings.Keyboard=command==MikroTransport.KeyboardMode;keyboardPage=0;tempoView=false;Layout();Dirty=true;break;
   case MikroTransport.Step:CancelNotes();input.StepOnly=!input.StepOnly;tempoView=false;Layout();break;
   case MikroTransport.Tempo:tempoView=!tempoView;break;
   case MikroTransport.TapTempo:
    if(clock.Source!=MidiClockSource.Internal)break;double now=time();double interval=now-lastTap;lastTap=now;if(interval<.06||interval>3){taps.Clear();break;}taps.Enqueue(interval);while(taps.Count>4)taps.Dequeue();double sum=0;foreach(double value in taps)sum+=value;clock.SetTempo(Math.Max(20,Math.Min(999,Math.Round(60*taps.Count/sum))));TempoDirty=true;tempoView=true;break;
   case MikroTransport.ScaleToggle:
    if(tempoView)break;if(input.StepOnly&&!input.Select)break;if(ChordMode){TurnChordReset();break;}CancelNotes();
    if(Settings.Keyboard){
     if(input.Shift){Settings.Root=0;Settings.KeyboardStart=60;}
     else Settings.KeyboardStart=BasicLayout.DefaultStart(Settings);
    }else Settings.PadBase=36;
    Layout();Dirty=true;break;
   case MikroTransport.FixedVelocity:CancelNotes();input.Fixed=!input.Fixed;input.Sixteen=false;break;
   case MikroTransport.SixteenVelocity:if(!ChordMode&&input.SelectedNote>=0){CancelNotes();input.Sixteen=!input.Sixteen;input.Fixed=false;}break;
   case MikroTransport.Pitch:case MikroTransport.Mod:if(!input.StepOnly){pitchOutput(8192);modOutput(0);stripPosition=modPosition=0;int next=command==MikroTransport.Pitch?1:2;strip=strip==next?0:next;}break;
   case MikroTransport.Play:if(clock.Read().Available)sequence.Start();else clockNotice=true;break;
   case MikroTransport.Stop:CancelPlaying();break;
   case MikroTransport.Restart:if(clock.Read().Available)sequence.Start(true);else clockNotice=true;break;
   case MikroTransport.Record:if(clock.Read().Available)sequence.ToggleRecord();else clockNotice=true;break;
   case MikroTransport.Duplicate:if(input.StepOnly)sequence.Duplicate();break;
   case MikroTransport.Erase:if(input.StepOnly)sequence.ErasePitch(SelectedPitch);break;
  }
 }
 void TurnChordReset(){if(chordPage==ChordControls.RootPage)Settings.KeyboardStart=BasicLayout.DefaultStart(Settings);else if(chordPage==5)Settings.Chord.Inversion=0;else if(chordPage==6)Settings.Chord.Spread=0;Layout();Dirty=true;}
 void Edit(int command){if(heldSteps!=0)input.CancelHeldNotes();Touch();if(command==1)sequence.Undo(false);else if(command==2)sequence.Undo(true);else if(command==5)sequence.Quantize();else if(command==6)sequence.Quantize(true);else if(command==9)sequence.ErasePitch(SelectedPitch);}
 public string Screen {get{if(InstrumentBrowser!=null&&InstrumentBrowser.Active)return InstrumentBrowser.Screen;
  long now=(long)(time()*1000);var state=clock.Read();if(clockNotice&&!state.Available&&now-touched<3000)return "EXTERNAL CLOCK\nWaiting";if(state.Available)clockNotice=false;if(gridView)return "GRID\n"+MikroScreenText.Mark("1/"+(4/sequence.Grid).ToString("0"));
  if(tempoView)return (clock.Source==MidiClockSource.Internal?"INTERNAL":"EXTERNAL")+"\n"+(state.Available?MikroScreenText.Mark(state.Tempo.ToString("0")+" BPM"):"Waiting");
  if(heldSteps!=0)return StepEditScreen();
  if(input.StepOnly&&input.Select)return Settings.Keyboard||Settings.Chords?"ROOT NOTE\n"+MikroScreenText.Mark(MikroScreenText.NoteName(FirstPitch)):"PAD BANK\n"+MikroScreenText.Mark(MikroScreenText.Range(Settings.PadBase));
  if(repeat.Arpeggiator&&arpView)return repeat.ArpParameter=="RHYTHM"?MikroScreenText.Rhythm(repeat.ArpRhythmNumber,repeat.ArpRhythmMask):"ARP "+repeat.ArpParameter+"\n"+MikroScreenText.Mark(repeat.ArpValue);
  if(repeat.Enabled&&!repeat.Arpeggiator){string[] values=repeat.Label.Split('\n');return repeatPage==0?"RATE\n"+MikroScreenText.Mark(values[1]):"SWING\n"+MikroScreenText.Mark(values[2].Substring(6));}
  if(input.StepOnly)return "STEP PAGE\n"+MikroScreenText.Mark((sequence.Page+1)+"/"+sequence.Pages);
  if(ChordMode)return ChordControls.Screen(Settings.Chord,chordPage,MikroScreenText.NoteName(FirstPitch),BasicLayout.ScaleNames[Settings.ScaleIndex],Settings.Scale&&Settings.ScaleIndex!=BasicLayout.ScaleNames.Length-1,Settings.Scale);
  if(Settings.Keyboard)return keyboardPage==0?"ROOT NOTE\n"+MikroScreenText.Mark(MikroScreenText.NoteName(FirstPitch)):keyboardPage==1?"SCALE\n"+MikroScreenText.Mark(BasicLayout.ScaleNames[Settings.ScaleIndex]):"SCALE MODE\n"+MikroScreenText.Mark(Settings.Scale?"On":"Chromatic");
  return "PAD BANK\n"+MikroScreenText.Mark(MikroScreenText.Range(Settings.PadBase));
 }}
 public byte[] Frame(){var frame=new byte[81];frame[0]=128;long now=(long)(time()*1000);bool preview=input.StepOnly&&input.Select,stepPads=input.StepOnly&&!preview&&!input.Shift;var position=input.StepOnly?sequence.Position:default(BasicStepPosition);int mask=stepPads?sequence.Mask(SelectedPitch):0,validMask=stepPads?sequence.ValidMask:0,cursor=position.PadCursor;bool clockAvailable=clock.Read().Available;
  for(int p=0;p<16;p++){int index=MikroInput.PadPosition(p);if(input.Shift&&!preview){bool allowed=index==0?sequence.CanUndo:index==1?sequence.CanRedo:index==4||index==5||index==8;if(allowed)frame[40+p]=68;continue;}
   if(input.StepOnly&&!preview){if((validMask&(1<<index))!=0)frame[40+p]=(byte)(((cursor==index?StepHighlightColor:Settings.PadColor)<<2)|(cursor==index?3:(mask&(1<<index))!=0?2:0));continue;}
   int n=input.Sixteen?input.SelectedNote:input.Pitch(index);if(n<0||ChordMode&&chordNotes[index].Length==0)continue;bool selected=n==input.SelectedNote,flash=flashes[n]>now;bool pressed=input.Sixteen?input.IsPadHeld(p)||padFlashes[p]>now:input.IsNoteHeld(n)||flash;
   bool root=n%12==Settings.Root;
   int color=ChordMode&&root?StepHighlightColor:Settings.PadColor;
   bool keyboardRoot=Settings.Keyboard&&!ChordMode&&root;
   int brightness=input.Sixteen?(pressed?3:index/4):pressed?(selected||keyboardRoot?3:2):selected||keyboardRoot?2:0;
   frame[40+p]=(byte)((color<<2)|brightness);
  }
  frame[28]=(byte)(!Settings.Keyboard&&!Settings.Chords&&!input.StepOnly?127:124);frame[29]=(byte)(Settings.Keyboard&&!Settings.Chords&&!input.StepOnly?127:124);frame[30]=(byte)(ChordMode?127:124);frame[31]=(byte)(input.StepOnly?127:124);frame[37]=(byte)(input.StepOnly?124:0);frame[36]=(byte)(input.StepOnly&&sequence.Length<256?124:0);frame[20]=(byte)(input.StepOnly?124:0);
  frame[27]=(byte)(input.Fixed||input.Sixteen?127:124);frame[26]=(byte)(input.Shift?127:124);frame[6]=(byte)(tempoView?127:124);frame[21]=(byte)(clock.Source==MidiClockSource.Internal&&!input.Shift?124:0);
  bool repeatAvailable=clockAvailable||repeat.StrumSelected;frame[18]=(byte)(repeatAvailable?(repeat.Enabled?127:124):0);if(input.Shift&&repeatAvailable)frame[18]=(byte)((repeat.Arpeggiator?repeat.Latch:pinned)?127:124);
  frame[23]=(byte)(sequence.Playing?127:124);frame[25]=(byte)(sequence.Playing?127:124);frame[24]=(byte)(sequence.Recording?127:124);
  bool pages=Settings.Keyboard&&!input.StepOnly&&!tempoView;frame[9]=(byte)((repeat.Arpeggiator&&arpView?repeat.ArpLeft:repeat.Enabled?repeatPage>0:pages&&keyboardPage>0)?124:0);frame[10]=(byte)((repeat.Arpeggiator&&arpView?repeat.ArpRight:repeat.Enabled?repeatPage<1:pages&&keyboardPage<2)?124:0);
  if(ChordMode&&!(repeat.Arpeggiator&&arpView)&&!tempoView){frame[9]=(byte)(chordPage>0?124:0);frame[10]=(byte)(chordPage<ChordControls.LastPage?124:0);}
  if(heldSteps!=0){frame[9]=(byte)(stepParameter>0?124:0);frame[10]=(byte)(stepParameter<2?124:0);for(int p=0;p<16;p++)if((heldSteps&(1<<MikroInput.PadPosition(p)))!=0)frame[40+p]=(byte)((StepHighlightColor<<2)|3);}
  frame[22]=(byte)(input.Shift?(gridView?127:124):0);if(tempoView||gridView)frame[9]=frame[10]=0;
  if(input.StepOnly){for(int i=0;i<25;i++){bool page=i>=position.StripStart&&i<position.StripEnd;frame[56+i]=(byte)(((page?17:11)<<2)|(i==position.StripCursor?3:page?1:0));}}
  else{frame[11]=(byte)(strip==1?127:124);frame[12]=(byte)(strip==2?127:124);if(strip!=0){int end=strip==1?(stripPosition==0?12:(stripPosition-1)*24/199):(modPosition==0?0:(modPosition-1)*24/199);for(int i=0;i<25;i++)frame[56+i]=(byte)(i<=end?70:0);}}
  if(preview){for(int i=1;i<40;i++)frame[i]=0;frame[37]=127;frame[Settings.Chords?30:Settings.Keyboard?29:28]=127;}
  if(InstrumentBrowser!=null&&(InstrumentBrowser.Available||InstrumentBrowser.Active)){frame[3]=(byte)(InstrumentBrowser.Active?127:124);if(InstrumentBrowser.Active){frame[9]=(byte)(InstrumentBrowser.Left?124:0);frame[10]=(byte)(InstrumentBrowser.Right?124:0);}}
  return frame;
 }
 public virtual void Dispose(){
  if(disposed)return;disposed=true;enabled=false;var errors=new List<Exception>();
  try{CancelPlaying();}catch(Exception ex){errors.Add(ex);}
  try{repeat.Dispose();}catch(Exception ex){errors.Add(ex);}
  if(errors.Count>0)throw new AggregateException("Basic cleanup failed",errors);
 }
}
