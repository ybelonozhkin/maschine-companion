using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;

static class MidiAutosaveIntegrationTests {
 sealed class Owner : INiOwnership {
  public bool Granted {get{return false;}}public bool Busy {get{return false;}}public string Status {get{return "test";}}
  public void Request(bool wanted,long revision){}public void Reset(){}public void Dispose(){}
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static int Main(){
  string root=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"DmmAutosaveIntegration-"+Guid.NewGuid().ToString("N")));string directory=Path.Combine(root,"Autosave");Directory.CreateDirectory(root);
  try{
   Check(Path.IsPathRooted(Companion.MidiAutosaveDirectory)&&Companion.MidiAutosaveDirectory.EndsWith(Path.Combine("Deluxe Mikro Manager","MIDI Autosave")),"Windows selects a known user-data directory");
   string first,manual=Path.Combine(root,"manual.mid");byte[] manualBytes;
   using(var integration=WindowsLiveController.Create(s=>{},writer:(p,f)=>{},statePort:0,ownership:new Owner(),basicDirectory:root,standby:true,midiAutosaveDirectory:directory)){
    var basic=(BasicController)typeof(AbletonIntegration).GetField("basic",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(integration);
    basic.Sequence.Toggle(60,0,100);integration.SaveLocalMidi(manual);manualBytes=File.ReadAllBytes(manual);
    Check(SpinWait.SpinUntil(()=>Directory.Exists(directory)&&Directory.GetFiles(directory,"*.mid").Length==1,4000),"application host automatically saves its local Step pattern");first=Directory.GetFiles(directory,"*.mid")[0];
    integration.ResetLocalSequencer();basic.Sequence.Toggle(67,0,99);
    Check(SpinWait.SpinUntil(()=>Directory.GetFiles(directory,"*.mid").Length==2,4000),"host reset preserves the previous automatic file");
    basic.Sequence.Toggle(72,4,80);
   }
   Check(File.ReadAllBytes(manual).SequenceEqual(manualBytes),"automatic writes leave the user's manual export untouched");
   string last=Directory.GetFiles(directory,"*.mid").Single(p=>p!=first);Check(MidiAutosaveTests.ContainsNoteOn(last,72),"application cleanup flushes its latest local edit");
   Console.WriteLine("PASS Windows host MIDI autosave, reset retention, manual export and shutdown integration");return 0;
  }finally{if(!root.StartsWith(Path.GetFullPath(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unsafe test cleanup path");Directory.Delete(root,true);}
 }
}
