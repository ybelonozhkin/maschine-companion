using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using DeluxeMikroManager.WindowsShell;

// The real self-contained WinUI executable talks to an isolated fixture manager.
// No user settings, startup registration or physical controller are modified.
static class WindowSmokeTests {
 public static int Run(string output,bool verifyLists=true,string package=null){
  string root=Path.GetFullPath(package??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));
  string executable=Path.Combine(root,"DeluxeMikroManager.Settings.exe");
  if(package==null&&!File.Exists(executable))executable=Path.Combine(root,"artifacts","bin","DeluxeMikroManager.Settings","net10.0-windows10.0.26100.0","win-x64","DeluxeMikroManager.Settings.exe");
  if(!File.Exists(executable))throw new FileNotFoundException("Build the WinUI settings application",executable);
  string directory=Path.GetFullPath(Path.HasExtension(output)?Path.ChangeExtension(output,null):output);Directory.CreateDirectory(directory);
  var state=new SettingsState{ConnectedController="Maschine Mikro MK3 · TEST0123",ControllerAvailable=true,CanIdentify=true,StartupAvailable=true,HoldMilliseconds=350,Version=DeluxeMikroManager.Diagnostics.BuildIdentity.Version,Build=DeluxeMikroManager.Diagnostics.BuildIdentity.Id,BuildChannel=DeluxeMikroManager.Diagnostics.BuildIdentity.Channel,ManagerPid=Process.GetCurrentProcess().Id};
  state.Language="en"; // English assertion fixture, independent of the host UI language.
  int mutations=0;
  using(var server=new SettingsPipeServer(directory,request=>{
   if(request.Command==SettingsCommand.Channel&&request.Value=="99")return Task.FromResult(new SettingsResponse{State=state,Error="Choose a MIDI channel from 1 to 16."});
   switch(request.Command){case SettingsCommand.Read:break;case SettingsCommand.Pause:state.Paused=bool.Parse(request.Value);mutations++;break;case SettingsCommand.Standby:state.Standby=bool.Parse(request.Value);mutations++;break;case SettingsCommand.Channel:state.Channel=int.Parse(request.Value);mutations++;break;case SettingsCommand.PadColor:state.PadColor=int.Parse(request.Value);mutations++;break;case SettingsCommand.KeyboardArpNoteLength:state.KeyboardArpNoteMilliseconds=int.Parse(request.Value);mutations++;break;case SettingsCommand.BlockWhenLocked:state.BlockWhenLocked=bool.Parse(request.Value);mutations++;break;case SettingsCommand.Dim:state.Dim=bool.Parse(request.Value);mutations++;break;case SettingsCommand.AutoLive:state.AutoLive=bool.Parse(request.Value);mutations++;break;case SettingsCommand.Language:state.Language=request.Value;mutations++;break;default:throw new Exception("Unexpected smoke command");}
   return Task.FromResult(new SettingsResponse{State=state});
  },Console.WriteLine)){
   using(var process=Process.Start(new ProcessStartInfo(executable,"--pipe "+server.Name+" --assets \""+root+"\" --smoke-dir \""+directory+"\""){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(executable)})){
    if(!process.WaitForExit(60000)){process.Kill();throw new Exception("WinUI smoke timed out");}
    string result=Path.Combine(directory,"result.json");if(!File.Exists(result))throw new Exception("WinUI did not write its smoke result, exit="+process.ExitCode);
    string text=File.ReadAllText(result);if(!text.Contains("\"passed\":true")||mutations<8)throw new Exception("WinUI smoke failed: "+text+" commands="+mutations);
   }
   using(var early=Process.Start(new ProcessStartInfo(executable,"--pipe "+server.Name+" --manager-pid 2147483647 --assets \""+root+"\""){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(executable)})){
    if(!early.WaitForExit(15000)){early.Kill();throw new Exception("Settings outlives a manager that exited before its first snapshot");}if(early.ExitCode!=0)throw new Exception("Early manager exit crashes Settings");
   }
  }
  Console.WriteLine("PASS real WinUI 3 window, settings IPC, native controls, pending language, light/dark and native help: "+directory);return 0;
 }
}
