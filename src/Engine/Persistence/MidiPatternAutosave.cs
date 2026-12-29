using System;
using System.Globalization;
using System.IO;
using System.Threading;

// Capture briefly under the sequencer lock; serialize and write on a background timer.
// Hosts supply the user-data location. No dialogs, platform paths or musical scheduling.
public sealed class MidiPatternAutosave : IDisposable {
 readonly object gate=new object();
 readonly Func<MidiPatternSnapshot,MidiPatternSnapshot> capture;
 MidiPatternSnapshot saved;
 readonly Action<string> log;
 readonly Timer timer;
 readonly string directory;
 string currentPath,lastError="";
 byte[] lastBytes;
 bool disposed;
 int generation,savedGeneration;
 public MidiPatternAutosave(string folder,Func<MidiPatternSnapshot> source,Action<string> logger,bool scheduled=true,int intervalMs=1000)
  :this(folder,source==null?null:new Func<MidiPatternSnapshot,MidiPatternSnapshot>(_=>source()),logger,scheduled,intervalMs){}
 public MidiPatternAutosave(string folder,Func<MidiPatternSnapshot,MidiPatternSnapshot> source,Action<string> logger,bool scheduled=true,int intervalMs=1000){
  if(string.IsNullOrWhiteSpace(folder))throw new ArgumentException("Missing MIDI autosave folder",nameof(folder));
  if(source==null)throw new ArgumentNullException(nameof(source));
  if(intervalMs<1)throw new ArgumentOutOfRangeException(nameof(intervalMs));
  directory=Path.GetFullPath(folder);capture=source;log=logger;
  timer=new Timer(state=>Tick(),null,scheduled?intervalMs:Timeout.Infinite,scheduled?intervalMs:Timeout.Infinite);
 }
 // Subscribers should enqueue work only. A mirror failure must not undo a successful private save.
 public event Action<string> Saved;
 public string DirectoryPath {get{return directory;}}
 public string CurrentPath {get{lock(gate)return currentPath;}}
 // Reset is a new idea: preserve its earlier autosave instead of reusing that file.
 public void BeginNewPattern(){Interlocked.Increment(ref generation);}
 public bool SaveNow(){lock(gate){if(disposed)return true;return SaveCore();}}
 void Tick(){if(!Monitor.TryEnter(gate))return;try{if(!disposed)SaveCore();}finally{Monitor.Exit(gate);}}
 bool SaveCore(bool final=false){
  try{
   var snapshot=capture(saved);
   // Legacy callers may signal a reset during capture. Prefer a new file
   // over writing the new take into an existing backup.
   int nextGeneration=Volatile.Read(ref generation);
   if(snapshot==null||snapshot.Notes.Length==0)return true;
   bool samePattern=currentPath!=null&&savedGeneration==nextGeneration&&saved.PatternId==snapshot.PatternId;
   if(samePattern&&snapshot.PatternId!=null&&ReferenceEquals(snapshot,saved)&&File.Exists(currentPath)){lastError="";return true;}
   byte[] bytes=StandardMidiFile.Encode(snapshot.Notes,snapshot.Length,snapshot.Tempo,snapshot.Channel);
   if(samePattern&&Same(bytes,lastBytes)&&File.Exists(currentPath)){saved=snapshot;lastError="";return true;}
   Directory.CreateDirectory(directory);
   string nextPath=currentPath;
   if(!samePattern)nextPath=Path.Combine(directory,"Step-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".mid");
   StandardMidiFile.SaveBytes(nextPath,bytes);
   bool first=nextPath!=currentPath;currentPath=nextPath;saved=snapshot;lastBytes=bytes;savedGeneration=nextGeneration;lastError="";
   try{Saved?.Invoke(nextPath);}catch(Exception error){Report("MIDI backup notification: "+error.Message);}
   if(first)Report("Local MIDI autosave: "+nextPath);
   return true;
  }catch(Exception error){string key=error.GetType().Name+":"+error.HResult;if(key!=lastError||final){lastError=key;Report((final?"Local MIDI autosave failed on exit: ":"Local MIDI autosave failed; will retry: ")+error.Message);}return false;}
 }
 static bool Same(byte[] left,byte[] right){if(right==null||left.Length!=right.Length)return false;for(int i=0;i<left.Length;i++)if(left[i]!=right[i])return false;return true;}
 void Report(string message){try{if(log!=null)log(message);}catch{}}
 public void Dispose(){
  lock(gate){if(disposed)return;timer.Dispose();SaveCore(final:true);disposed=true;}
 }
}
