using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

static class MidiAutosaveTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static int Number(BinaryReader reader,int count){int result=0;while(count-->0)result=(result<<8)|reader.ReadByte();return result;}
 static long Variable(BinaryReader reader){long result=0;int next;do{next=reader.ReadByte();result=(result<<7)|(uint)(next&127);}while((next&128)!=0);return result;}
 sealed class Midi {public readonly List<string> Notes=new List<string>();public long End;public int Microseconds;}
 static Midi Read(string path){
  var result=new Midi();using(var reader=new BinaryReader(File.OpenRead(path))){
   Check(new string(reader.ReadChars(4))=="MThd"&&Number(reader,4)==6,"SMF header");
   Check(Number(reader,2)==0&&Number(reader,2)==1&&Number(reader,2)==960,"SMF format and resolution");
   Check(new string(reader.ReadChars(4))=="MTrk","SMF track");long end=Number(reader,4)+reader.BaseStream.Position,tick=0;
   while(reader.BaseStream.Position<end){tick+=Variable(reader);int status=reader.ReadByte();if(status==255){int type=reader.ReadByte(),count=(int)Variable(reader);byte[] bytes=reader.ReadBytes(count);if(type==81)result.Microseconds=(bytes[0]<<16)|(bytes[1]<<8)|bytes[2];if(type==47)result.End=tick;}
    else{int pitch=reader.ReadByte(),velocity=reader.ReadByte();result.Notes.Add(status+":"+pitch+":"+velocity+"@"+tick);}}
  }return result;
 }
 public static bool ContainsNoteOn(string path,int pitch,int channel=1){return Read(path).Notes.Any(note=>note.StartsWith((0x90+channel-1)+":"+pitch+":",StringComparison.Ordinal));}
 static void Lifecycle(string root){
  string directory=Path.Combine(root,"lifecycle");double now=0;int channel=7;var clock=new BasicClock(()=>now);var sequence=new BasicSequencer(clock.Read,(n,v,d)=>{});var messages=new List<string>();string first;
  using(var autosave=new MidiPatternAutosave(directory,previousSnapshot=>sequence.CaptureMidi(clock.Read().Tempo,channel,previousSnapshot),messages.Add,scheduled:false)){
   int writes=0;autosave.Saved+=path=>writes++;
   Check(autosave.SaveNow()&&!Directory.Exists(directory),"empty startup creates no file or directory");
   sequence.Toggle(60,0,99);Check(autosave.SaveNow(),"first automatic save");first=autosave.CurrentPath;var midi=Read(first);
   Check(midi.Notes.Contains("150:60:99@0")&&midi.Notes.Contains("134:60:0@192")&&midi.End==3840&&midi.Microseconds==500000,"autosave contains real notes, velocity, duration, channel, tempo and full loop");
   var sentinel=new DateTime(2020,1,1,0,0,0,DateTimeKind.Utc);File.SetLastWriteTimeUtc(first,sentinel);Check(autosave.SaveNow()&&File.GetLastWriteTimeUtc(first)==sentinel&&writes==1,"unchanged playback does not rewrite the file");
   File.Delete(first);Check(autosave.SaveNow()&&File.Exists(first)&&ContainsNoteOn(first,60,7)&&writes==2,"a removed current backup is recreated even if the pattern has not changed");
   sequence.Toggle(64,4,87);clock.SetTempo(100);channel=3;Check(autosave.SaveNow()&&autosave.CurrentPath==first,"edits update the same session file");midi=Read(first);Check(midi.Notes.Contains("146:64:87@960")&&midi.Microseconds==600000,"note edits and clock/channel changes reach the file");
   byte[] previous=File.ReadAllBytes(first);sequence.Reset();Check(autosave.SaveNow()&&File.ReadAllBytes(first).SequenceEqual(previous),"empty pattern preserves the last music");
   autosave.BeginNewPattern();sequence.Toggle(67,0,100);Check(autosave.SaveNow()&&autosave.CurrentPath!=first&&File.ReadAllBytes(first).SequenceEqual(previous),"reset starts another file without overwriting the previous one");
   sequence.Toggle(72,4,77);
  }
  string last=Directory.GetFiles(directory,"*.mid").Single(p=>p!=first);Check(Read(last).Notes.Contains("146:72:77@960"),"normal shutdown flushes the final edit");
  using(var next=new MidiPatternAutosave(directory,()=>sequence.CaptureMidi(100,3),messages.Add,scheduled:false)){Check(next.SaveNow()&&next.CurrentPath!=last,"another app session uses a new filename");}
 }
 static void LiveRecording(string root){
  double now=0;var clock=new BasicClock(()=>now);var sequence=new BasicSequencer(clock.Read,(n,v,d)=>{});sequence.ToggleRecord();now=.1;sequence.RecordNote(60,90,true);
  using(var autosave=new MidiPatternAutosave(Path.Combine(root,"recording"),previous=>sequence.CaptureMidi(120,1,previous),s=>{},scheduled:false)){
   autosave.SaveNow();var first=Read(autosave.CurrentPath);now=.35;autosave.SaveNow();var second=Read(autosave.CurrentPath);
   Check(first.Notes.Contains("128:60:0@202")&&second.Notes.Contains("128:60:0@672"),"held recording durations are refreshed before release");
   Check(sequence.Recording&&sequence.Playing,"automatic snapshots do not stop or finalize recording");
  }sequence.Stop();
 }
 static void FailureAndRetry(string root){
  var clock=new BasicClock(()=>0);var sequence=new BasicSequencer(clock.Read,(n,v,d)=>{});sequence.Toggle(60,0,100);string directory=Path.Combine(root,"retry");var messages=new List<string>();
  using(var autosave=new MidiPatternAutosave(directory,previous=>sequence.CaptureMidi(120,1,previous),messages.Add,scheduled:false)){
   Check(autosave.SaveNow(),"initial retry fixture");string path=autosave.CurrentPath;byte[] original=File.ReadAllBytes(path);sequence.Toggle(64,4,80);
   using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
    Check(!autosave.SaveNow()&&!autosave.SaveNow(),"locked target failures do not escape into playback");
    Check(File.ReadAllBytes(path).SequenceEqual(original),"failed replacement preserves the valid MIDI file");
   }
   Check(messages.Count(s=>s.Contains("failed"))==1,"repeated errors are logged once");
   Check(autosave.SaveNow()&&Read(path).Notes.Contains("144:64:80@960"),"a later tick retries the failed edit");
   Check(Directory.GetFiles(directory,"*.tmp-*").Length==0,"temporary files are cleaned up");
  }
 }
 static void SnapshotReuse(){
  var seq=new BasicSequencer(()=>new BasicClockState(),(n,v,d)=>{});
  seq.Toggle(60,0,100);
  var saved=seq.CaptureMidi(120,1);
  Check(ReferenceEquals(saved,seq.CaptureMidi(120,1,saved)),"unchanged capture skips note copies");
  Check(seq.CaptureMidi(121,1,saved)!=saved&&seq.CaptureMidi(120,2,saved)!=saved,"tempo and channel invalidate cache");
  seq.EditSteps(60,1,0,1,100,true);saved=seq.CaptureMidi(120,1,saved);
  seq.EditSteps(60,1,0,1,100,false);
  Check(seq.CaptureMidi(120,1,saved).Notes[0].Velocity==102,"continuous edits invalidate cache");
  seq.Undo(false);Check(seq.CaptureMidi(120,1,saved).Notes[0].Velocity==100,"undo invalidates cache");
 }
 static void ConcurrentReset(string root){
  var seq=new BasicSequencer(()=>new BasicClockState(),(n,v,d)=>{});
  seq.Toggle(60,0,100);
  using(var entered=new ManualResetEventSlim())
  using(var resume=new ManualResetEventSlim()){
   bool pause=false;
   using(var save=new MidiPatternAutosave(Path.Combine(root,"reset"),()=>{
    if(pause){entered.Set();if(!resume.Wait(5000))throw new TimeoutException();}
    return seq.CaptureMidi(120,1);
   },s=>{},scheduled:false)){
    Check(save.SaveNow(),"initial pattern");var old=save.CurrentPath;
    pause=true;var task=System.Threading.Tasks.Task.Run(()=>save.SaveNow());
    try{
     Check(entered.Wait(5000),"capture started");seq.Reset();seq.Toggle(67,0,100);
    }finally{resume.Set();}
    Check(task.Wait(5000)&&save.SaveNow(),"concurrent reset completes");
    Check(old!=save.CurrentPath&&ContainsNoteOn(old,60)&&ContainsNoteOn(save.CurrentPath,67),"concurrent reset preserves both patterns");
   }
  }
 }
 static void Background(string root){
  string directory=Path.Combine(root,"background");int caller=Thread.CurrentThread.ManagedThreadId,worker=caller;var clock=new BasicClock(()=>0);var sequence=new BasicSequencer(clock.Read,(n,v,d)=>{});sequence.Toggle(60,0,100);
  using(var autosave=new MidiPatternAutosave(directory,()=>{worker=Thread.CurrentThread.ManagedThreadId;return sequence.CaptureMidi(120,1);},s=>{},intervalMs:20)){
   Check(SpinWait.SpinUntil(()=>Directory.Exists(directory)&&Directory.GetFiles(directory,"*.mid").Length==1,3000),"scheduled autosave runs without a manual request");
   Check(worker!=caller,"capture/write scheduling is outside the caller's musical/UI thread");
  }
 }
 public static int Main(){
  string root=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"DmmMidiAutosaveTests-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(root);
  try{SnapshotReuse();ConcurrentReset(root);Lifecycle(root);LiveRecording(root);FailureAndRetry(root);Background(root);Console.WriteLine("PASS MIDI autosave: background writes, unchanged/empty patterns, session/reset retention, held recording, shutdown flush and failed-write recovery");return 0;}
  finally{if(!root.StartsWith(Path.GetFullPath(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unsafe test cleanup path");Directory.Delete(root,true);}
 }
}
