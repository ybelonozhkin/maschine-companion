using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public sealed class BasicNote {
 public int Pitch,Velocity;public double Start,Length;
 public int Chance=100;
 public BasicNote Copy(){return (BasicNote)MemberwiseClone();}
}

public struct BasicStepPosition {
 public int PadCursor,StripStart,StripEnd,StripCursor;
}

// One local pattern. Owns musical data; no Live handles or MIDI port lifetime.
public sealed class BasicSequencer {
 readonly object gate=new object();readonly Func<BasicClockState> clock;readonly Action<int,int,bool> send;
 sealed class PatternSnapshot {public List<BasicNote> Notes;public double Length,Grid;public int Page;}
 List<BasicNote> notes=new List<BasicNote>();readonly Stack<PatternSnapshot> undo=new Stack<PatternSnapshot>(),redo=new Stack<PatternSnapshot>();
 readonly Dictionary<int,double> sounding=new Dictionary<int,double>();readonly Dictionary<int,BasicNote> recording=new Dictionary<int,BasicNote>();readonly Dictionary<int,double> recordStarted=new Dictionary<int,double>();
 double length=4,grid=.25,origin,lastPosition=-.000001;long clockRevision=-1;bool playing,record;int page;
 // Notes stay sorted by onset. Only the sequencer may mutate a note.
 // History shares finalized notes, so edits replace the affected objects.
 readonly Dictionary<BasicNote,double> liveOnsets=new Dictionary<BasicNote,double>();
 readonly List<int> finished=new List<int>(128);
 object patternId=new object();
 long revision;
 readonly Func<double> probability;
 int Bound(double start,bool afterEqual=false){
  int lo=0,hi=notes.Count;
  while(lo<hi){int mid=lo+(hi-lo)/2;if(notes[mid].Start<start||afterEqual&&notes[mid].Start==start)lo=mid+1;else hi=mid;}
  return lo;
 }
 void Insert(BasicNote note){
  if(notes.Count==0||notes[notes.Count-1].Start<=note.Start)notes.Add(note);
  else notes.Insert(Bound(note.Start,true),note);
 }
 public BasicSequencer(Func<BasicClockState> source,Action<int,int,bool> output,Func<double> probability=null){clock=source;send=output;var random=new Random();this.probability=probability??random.NextDouble;}
 public bool Playing {get{lock(gate)return playing;}}
 public bool Recording {get{lock(gate)return record;}}
 public int NoteCount {get{lock(gate)return notes.Count;}}
 public int Page {get{lock(gate)return page;}}
 public int Pages {get{lock(gate)return Math.Max(1,(int)Math.Ceiling(length/(grid*16)));}}
 public double Length {get{lock(gate)return length;}}
 public double Grid {get{lock(gate)return grid;}}
 public bool CanUndo {get{lock(gate)return undo.Count>0;}}public bool CanRedo {get{lock(gate)return redo.Count>0;}}
 BasicNote[] CopyNotes(){
  double beat=clock().Beat;var copied=new BasicNote[notes.Count];int index=0;
  foreach(var note in notes){var copy=note.Copy();BasicNote held;
   if(recording.TryGetValue(note.Pitch,out held)&&ReferenceEquals(note,held))copy.Length=Math.Max(.01,Math.Min(length-note.Start,beat-recordStarted[note.Pitch]));
   copied[index++]=copy;
  }return copied;
 }
 PatternSnapshot Capture(){return new PatternSnapshot{Notes=new List<BasicNote>(notes),Length=length,Grid=grid,Page=page};}
 void Remember(){revision++;undo.Push(Capture());if(undo.Count>64){var values=undo.ToArray();undo.Clear();for(int i=63;i>=0;i--)undo.Push(values[i]);}redo.Clear();}
 public BasicNote[] Snapshot(){lock(gate)return CopyNotes();}
 public void Navigate(int delta){lock(gate)page=Math.Max(0,Math.Min(Pages-1,page+delta));}
 public void SetGrid(double value){if(value<=0||value>4||double.IsNaN(value))throw new ArgumentOutOfRangeException("value");lock(gate){grid=value;page=Math.Min(page,Pages-1);}}
 public void Start(bool restart=false){lock(gate){if(playing&&!restart)return;FinishRecording();liveOnsets.Clear();StopSounding();var state=clock();origin=state.External?0:state.Beat;lastPosition=state.External?Math.Floor(state.Beat/grid)*grid-.000001:-.000001;clockRevision=state.Revision;playing=true;}}
 public void Stop(){lock(gate){FinishRecording();playing=record=false;liveOnsets.Clear();StopSounding();}}
 public void ToggleRecord(){lock(gate){if(record){FinishRecording();record=false;return;}Remember();Start();record=true;}}
 void FinishRecording(){if(recording.Count==0)return;revision++;var state=clock();foreach(var pair in recording){pair.Value.Length=Math.Max(.01,Math.Min(length-pair.Value.Start,state.Beat-recordStarted[pair.Key]));}recording.Clear();recordStarted.Clear();}
 void StopSounding(){Exception error=null;foreach(int pitch in sounding.Keys)try{send(pitch,0,false);}catch(Exception ex){error=ex;}sounding.Clear();if(error!=null)throw error;}
 public void Suspend(){Stop();}
 public void Reset(){lock(gate){Stop();Remember();patternId=new object();notes.Clear();length=4;page=0;}}
 public void Duplicate(){lock(gate){if(length>=256)return;FinishRecording();Remember();var copied=CopyNotes();foreach(var note in copied){note.Start+=length;notes.Add(note);}length*=2;}}
 public void ErasePitch(int pitch){lock(gate){FinishRecording();Remember();notes.RemoveAll(n=>n.Pitch==pitch);StopSounding();}}
 public void Undo(bool forward){lock(gate){FinishRecording();var source=forward?redo:undo;var target=forward?undo:redo;if(source.Count==0)return;revision++;target.Push(Capture());var state=source.Pop();notes=state.Notes;length=state.Length;grid=state.Grid;page=state.Page;StopSounding();}}
 public void Quantize(bool half=false){lock(gate){FinishRecording();Remember();var copies=CopyNotes();foreach(var note in copies){double target=Math.Floor(note.Start/grid+.5)*grid;note.Start=(half?(note.Start+target)/2:target)%length;}notes=copies.OrderBy(n=>n.Start).ToList();StopSounding();}}
 int Cell(BasicNote note){int cell=(int)Math.Floor(note.Start/grid+.5);int count=(int)Math.Ceiling(length/grid);return cell>=count?0:cell;}
 public void Toggle(int pitch,int step,int velocity){if(pitch<0||pitch>127||step<0||step>=16||velocity<1||velocity>127)return;lock(gate){double start=(page*16+step)*grid;if(start>=length)return;FinishRecording();Remember();int cell=page*16+step;int removed=notes.RemoveAll(n=>n.Pitch==pitch&&Cell(n)==cell);if(removed==0)Insert(new BasicNote{Pitch=pitch,Velocity=velocity,Start=start,Length=grid*.8});StopSounding();}}
 public int ValidMask {get{lock(gate){int result=0;for(int i=0;i<16;i++)if((page*16+i)*grid<length)result|=1<<i;return result;}}}
 public int Mask(int pitch){lock(gate){int result=0;foreach(var note in notes)if(note.Pitch==pitch){int cell=Cell(note)-page*16;if(cell>=0&&cell<16)result|=1<<cell;}return result;}}
 public BasicNote StepNote(int pitch,int step){lock(gate){int cell=page*16+step;foreach(var note in notes)if(note.Pitch==pitch&&Cell(note)==cell)return note.Copy();return null;}}
 // One history entry covers the complete held-pad gesture, including multiple selected steps.
 public bool EditSteps(int pitch,int mask,int parameter,int delta,int velocity,bool remember){
  if(pitch<0||pitch>127||parameter<0||parameter>2||delta==0)return false;
  lock(gate){
   mask&=ValidMask;if(mask==0)return false;
   FinishRecording();if(remember)Remember();else revision++;
   for(int step=0;step<16;step++){
    if((mask&(1<<step))==0)continue;
    int cell=page*16+step;bool found=false;
    for(int i=0;i<notes.Count;i++){
     var note=notes[i];if(note.Pitch!=pitch||Cell(note)!=cell)continue;
     var edited=note.Copy();EditStep(edited,parameter,delta);notes[i]=edited;found=true;
    }
    if(found)continue;
    var added=new BasicNote{Pitch=pitch,Velocity=Math.Max(1,Math.Min(127,velocity)),Start=cell*grid,Length=grid*.8};
    EditStep(added,parameter,delta);Insert(added);
   }
   return true;
  }
 }
 void EditStep(BasicNote note,int parameter,int delta){
  if(parameter==0)note.Velocity=Math.Max(1,Math.Min(127,note.Velocity+delta));
  else if(parameter==1)note.Length=Math.Max(.01,Math.Min(length-note.Start,note.Length+delta*grid*.05));
  else note.Chance=Math.Max(0,Math.Min(100,note.Chance+delta));
 }
 public BasicStepPosition Position {get{lock(gate){
  int start=Math.Min(24,(int)(page*16*grid/length*25));
  var result=new BasicStepPosition{PadCursor=-1,StripCursor=-1,StripStart=start,
   StripEnd=Math.Min(25,Math.Max(start+1,(int)Math.Ceiling(Math.Min(length,(page+1)*16*grid)/length*25)))};
  var state=clock();if(!playing||!state.Available||!state.Running)return result;
  double pos=Math.Max(0,state.Beat-origin)%length;int index=(int)(pos/grid)-page*16;
  result.PadCursor=index>=0&&index<16?index:-1;result.StripCursor=Math.Min(24,(int)(pos/length*25));return result;
 }}}
 public int Cursor {get{return Position.PadCursor;}}
 public void RecordNote(int pitch,int velocity,bool down){lock(gate){if(!record||!playing)return;var state=clock();if(!state.Available||!state.Running)return;double position=Math.Max(0,state.Beat-origin);BasicNote note;
  if(recording.TryGetValue(pitch,out note)){revision++;note.Length=Math.Max(.01,Math.Min(length-note.Start,state.Beat-recordStarted[pitch]));recording.Remove(pitch);recordStarted.Remove(pitch);}
  if(down){note=new BasicNote{Pitch=pitch,Velocity=velocity,Start=position%length,Length=grid*.8};revision++;Insert(note);liveOnsets[note]=position;recording[pitch]=note;recordStarted[pitch]=state.Beat;}
 }}
 public void Pump(){lock(gate){if(!playing)return;var state=clock();if(!state.Available||!state.Running){FinishRecording();StopSounding();return;}
  if(clockRevision!=state.Revision){liveOnsets.Clear();StopSounding();origin=state.External?0:state.Beat;lastPosition=state.External?Math.Floor(state.Beat/grid)*grid-.000001:-.000001;clockRevision=state.Revision;}
  double position=state.Beat-origin;if(position<0){origin=state.Beat;position=0;lastPosition=-.000001;liveOnsets.Clear();StopSounding();}
  finished.Clear();
  foreach(var voice in sounding)if(voice.Value<=position)finished.Add(voice.Key);
  foreach(int pitch in finished){send(pitch,0,false);sounding.Remove(pitch);}

  // The maximum late window (50 ms at 999 BPM) is shorter than one loop.
  // Search only the tail and head it covers. Compare in absolute beats so
  // floating point cancellation cannot replay a note on adjacent pumps.
  double earliest=Math.Max(lastPosition,position-Math.Max(.05,state.Tempo/60*.05));
  double cycleStart=Math.Floor(position/length)*length;
  if(cycleStart>0&&earliest<cycleStart)PlayRange(cycleStart-length,earliest,position);
  PlayRange(cycleStart,earliest,position);
  lastPosition=position;
  liveOnsets.Clear();
 }}
 void PlayRange(double start,double earliest,double position){
  for(int i=Bound(earliest-start-1e-9);i<notes.Count;i++){
   var note=notes[i];double at=start+note.Start;
   if(at>position)break;
   if(at<=lastPosition||at<earliest)continue;
   // The live path already emitted this attack. Other notes of the same
   // pitch and the next loop must remain eligible.
   double live;
   if(liveOnsets.TryGetValue(note,out live)&&Math.Abs(at-live)<1e-9)continue;
   if(note.Chance<=0||note.Chance<100&&probability()*100>=note.Chance)continue;
   if(sounding.ContainsKey(note.Pitch))send(note.Pitch,0,false);
   send(note.Pitch,note.Velocity,true);
   sounding[note.Pitch]=at+Math.Max(.01,note.Length);
  }
 }
 public MidiPatternSnapshot CaptureMidi(double tempo,int channel){return CaptureMidi(tempo,channel,null);}
 public MidiPatternSnapshot CaptureMidi(double tempo,int channel,MidiPatternSnapshot previous){
  lock(gate){
   if(recording.Count==0&&previous!=null&&previous.PatternId==patternId&&previous.Revision==revision&&previous.Tempo==tempo&&previous.Channel==channel)return previous;
   return new MidiPatternSnapshot(CopyNotes(),length,tempo,channel,patternId,revision);
  }
 }
 public void SaveMidi(string path,double tempo,int channel){var snapshot=CaptureMidi(tempo,channel);StandardMidiFile.Save(path,snapshot.Notes,snapshot.Length,snapshot.Tempo,snapshot.Channel);}
}

public static class StandardMidiFile {
 sealed class Item {public long Tick;public byte[] Bytes;public int Order;}
 static void Number(Stream stream,int value,int count){for(int i=count-1;i>=0;i--)stream.WriteByte((byte)(value>>(i*8)));}
 static void Variable(Stream stream,long value){if(value<0||value>0x0fffffff)throw new ArgumentOutOfRangeException("value");byte[] data=new byte[4];int index=3;data[index]=(byte)(value&127);while((value>>=7)>0)data[--index]=(byte)((value&127)|128);stream.Write(data,index,4-index);}
 public static void Save(string path,BasicNote[] notes,double length,double tempo,int channel){SaveBytes(path,Encode(notes,length,tempo,channel));}
 internal static void SaveBytes(string path,byte[] bytes){
  string temporary=path+".tmp-"+Guid.NewGuid().ToString("N");try{File.WriteAllBytes(temporary,bytes);if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}
 }
 public static byte[] Encode(BasicNote[] notes,double length,double tempo,int channel){
  if(channel<1||channel>16||tempo<20||tempo>999||double.IsNaN(tempo)||length<=0||length>256)throw new ArgumentOutOfRangeException();const int resolution=960;var events=new List<Item>();int us=(int)Math.Round(60000000/tempo);
  events.Add(new Item{Tick=0,Order=-2,Bytes=new byte[]{255,81,3,(byte)(us>>16),(byte)(us>>8),(byte)us}});
  events.Add(new Item{Tick=0,Order=-1,Bytes=new byte[]{255,88,4,4,2,24,8}});
  foreach(var note in notes){if(note.Pitch<0||note.Pitch>127||note.Velocity<1||note.Velocity>127||note.Start<0||note.Start>=length||note.Length<=0)throw new ArgumentException("Invalid pattern note");long start=(long)Math.Round(note.Start*resolution),finish=Math.Max(start+1,(long)Math.Round(Math.Min(length,note.Start+note.Length)*resolution));events.Add(new Item{Tick=start,Order=1,Bytes=new[]{(byte)(0x90+channel-1),(byte)note.Pitch,(byte)note.Velocity}});events.Add(new Item{Tick=finish,Order=0,Bytes=new[]{(byte)(0x80+channel-1),(byte)note.Pitch,(byte)0}});}
  events.Sort((a,b)=>a.Tick!=b.Tick?a.Tick.CompareTo(b.Tick):a.Order.CompareTo(b.Order));
  using(var track=new MemoryStream())using(var output=new MemoryStream()){
   long previous=0;foreach(var item in events){Variable(track,item.Tick-previous);track.Write(item.Bytes,0,item.Bytes.Length);previous=item.Tick;}Variable(track,Math.Max(previous,(long)Math.Round(length*resolution))-previous);track.Write(new byte[]{255,47,0},0,3);
   var header=Encoding.ASCII.GetBytes("MThd");output.Write(header,0,4);Number(output,6,4);Number(output,0,2);Number(output,1,2);Number(output,resolution,2);header=Encoding.ASCII.GetBytes("MTrk");output.Write(header,0,4);Number(output,(int)track.Length,4);track.Position=0;track.CopyTo(output);
   return output.ToArray();
  }
 }
}
