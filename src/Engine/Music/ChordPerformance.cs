using System;
using System.Collections.Generic;

// Called under NoteRepeat's lock, on its existing host music worker.
// A bit in Owners identifies a physical pad, including latched pad snapshots.
internal sealed class ChordPerformance {
 sealed class Group {public int Root,Velocity;public int[] Notes;public bool Physical;public long Order;}
 internal struct Voice {public int Pitch,Root,Velocity,Owners;}
 struct Pending {public Voice Voice;public double Due,Expires;}
 readonly Group[] groups=new Group[16];readonly int[] owners=new int[128];readonly List<Pending> pending=new List<Pending>(128);
 readonly Action<int,int,bool> output;readonly Action<int> generated;long order;int roll;
 public ChordPerformance(Action<int,int,bool> send,Action<int> flash){output=send;generated=flash;}
 public bool Held {get{foreach(var group in groups)if(group!=null)return true;return false;}}
 public bool Physical {get{foreach(var group in groups)if(group!=null&&group.Physical)return true;return false;}}
 public bool PendingNotes {get{return pending.Count>0;}}
 public void StopVoices(){pending.Clear();Exception error=null;for(int n=0;n<128;n++)if(owners[n]!=0){owners[n]=0;try{output(n,0,false);}catch(Exception failure){error=failure;}}if(error!=null)throw error;}
 public void Clear(bool reset=true){try{StopVoices();}finally{Array.Clear(groups,0,16);if(reset)order=roll=0;}}
 public void Unlatch(){for(int p=0;p<16;p++)if(groups[p]!=null&&!groups[p].Physical)Release(p);}
 void Release(int pad){int mask=~(1<<pad);groups[pad]=null;for(int i=pending.Count-1;i>=0;i--){var item=pending[i];item.Voice.Owners&=mask;if(item.Voice.Owners==0)pending.RemoveAt(i);else pending[i]=item;}for(int n=0;n<128;n++)if(owners[n]!=(owners[n]&mask)){owners[n]&=mask;if(owners[n]==0)output(n,0,false);}}
 public bool Note(int pad,int root,int[] notes,int velocity,bool down,bool latch,bool clocked,bool strum,int milliseconds,int direction,double now){
  if(pad<0||pad>=16)throw new ArgumentOutOfRangeException("pad");
  if(!down){if(groups[pad]!=null){groups[pad].Physical=false;if(!latch)Release(pad);}return false;}
  if(notes==null||notes.Length==0)return false;
  if(root<0||root>127||velocity<1||velocity>127||notes.Length>8)throw new ArgumentException("Invalid chord strike");for(int i=0;i<notes.Length;i++)if(notes[i]<0||notes[i]>127||Array.IndexOf(notes,notes[i])!=i)throw new ArgumentException("Chord voices must be unique MIDI pitches");
  if(latch&&!Physical)Clear(false);if(groups[pad]!=null)Release(pad);bool empty=!Held;
  groups[pad]=new Group{Root=root,Notes=(int[])notes.Clone(),Velocity=velocity,Physical=true,Order=++order};
  if(!clocked||strum){var voices=new List<Voice>();foreach(int pitch in notes)voices.Add(new Voice{Pitch=pitch,Root=root,Velocity=velocity,Owners=1<<pad});Schedule(voices,strum?milliseconds/1000.0:0,direction,now,double.PositiveInfinity);}
  return empty;
 }
 void Emit(Voice voice){bool first=owners[voice.Pitch]==0;owners[voice.Pitch]|=voice.Owners;if(first)output(voice.Pitch,voice.Velocity,true);generated(voice.Root);}
 void Schedule(List<Voice> voices,double span,int direction,double now,double expires){
  bool reverse=direction==1||direction==2&&(roll++&1)!=0;if(reverse)voices.Reverse();
  for(int i=0;i<voices.Count;i++){double due=now+(voices.Count<2?0:span*i/(voices.Count-1));if(i==0||span==0)Emit(voices[i]);else pending.Add(new Pending{Voice=voices[i],Due=due,Expires=expires});}
 }
 public void Pump(double now){for(int i=0;i<pending.Count;){var item=pending[i];if(item.Due>now){i++;continue;}pending.RemoveAt(i);if(now<item.Expires&&now-item.Due<=.05)Emit(item.Voice);}}
 public List<Voice> Voices(int type,int octaves){
  var pads=new List<int>();for(int p=0;p<16;p++)if(groups[p]!=null)pads.Add(p);pads.Sort((a,b)=>groups[a].Order.CompareTo(groups[b].Order));
  var result=new List<Voice>();var indices=new int[128];for(int n=0;n<128;n++)indices[n]=-1;
  for(int octave=0;octave<octaves;octave++)foreach(int p in pads){var g=groups[p];foreach(int note in g.Notes){int pitch=note+octave*12;if(pitch>127)continue;
   if(type!=3&&indices[pitch]>=0){int at=indices[pitch];var old=result[at];old.Owners|=1<<p;old.Velocity=Math.Max(old.Velocity,g.Velocity);result[at]=old;continue;}
   indices[pitch]=result.Count;result.Add(new Voice{Pitch=pitch,Root=g.Root,Velocity=g.Velocity,Owners=1<<p});
  }}
  if(type!=3)result.Sort((a,b)=>type==1?b.Pitch.CompareTo(a.Pitch):a.Pitch.CompareTo(b.Pitch));return result;
 }
 public bool Pulse(int type,int octaves,long cursor,int milliseconds,int direction,double now,double end){
  var voices=Voices(type,octaves);if(voices.Count==0)return false;
  if(type==4)Schedule(voices,Math.Min(milliseconds/1000.0,Math.Max(0,end-now-.001)),direction,now,end);
  else{long cycle=type==2&&voices.Count>1?voices.Count*2-2:voices.Count;int at=(int)(cursor%cycle);if(at>=voices.Count)at=(int)cycle-at;Emit(voices[at]);}return true;
 }
}
