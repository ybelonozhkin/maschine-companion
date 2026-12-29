using System;
using System.Globalization;
using System.Threading.Tasks;
using DeluxeMikroManager.WindowsShell;

namespace DeluxeMikroManager.SettingsApp;

// Intentionally no pipes, registry, device, MIDI, process detection or settings-file access.
sealed class SettingsClient {
 public static readonly SettingsState Model=new SettingsState{Version=DeluxeMikroManager.Diagnostics.BuildIdentity.Version,Build=DeluxeMikroManager.Diagnostics.BuildIdentity.Id,BuildChannel="preview",ConnectedController="Maschine Mikro MK3 · DEMO-001",ControllerAvailable=true,CanIdentify=true,StartupAvailable=true,AutoLive=true,Dim=true,Aftertouch=2,Details="UI preview\nController: simulated\nMIDI: simulated\nAbleton Live: simulated\nAll preferences are held in memory."};
 public static event Action Changed;
 public SettingsClient(string unused){}
 public static void Notify()=>Changed?.Invoke();
 public Task<SettingsResponse> Send(SettingsCommand command=SettingsCommand.Read,string value=""){
  string message="";
  switch(command){
   case SettingsCommand.Standby:Model.Standby=bool.Parse(value);break;
   case SettingsCommand.Pause:Model.Paused=bool.Parse(value);break;
   case SettingsCommand.PadColor:Model.PadColor=int.Parse(value,CultureInfo.InvariantCulture);break;
   case SettingsCommand.KeyboardArpNoteLength:Model.KeyboardArpNoteMilliseconds=int.Parse(value,CultureInfo.InvariantCulture);break;
   case SettingsCommand.BlockWhenLocked:Model.BlockWhenLocked=bool.Parse(value);break;
   case SettingsCommand.KompleteIntegration:Model.KompleteIntegration=bool.Parse(value);break;
   case SettingsCommand.Dim:Model.Dim=bool.Parse(value);break;
   case SettingsCommand.AutoLive:Model.AutoLive=bool.Parse(value);break;
   case SettingsCommand.Startup:Model.Startup=bool.Parse(value);break;
   case SettingsCommand.Channel:Model.Channel=int.Parse(value,CultureInfo.InvariantCulture);break;
   case SettingsCommand.Aftertouch:Model.Aftertouch=int.Parse(value,CultureInfo.InvariantCulture);break;
   case SettingsCommand.WakeAction:Model.WakeAction=int.Parse(value,CultureInfo.InvariantCulture);break;
   case SettingsCommand.HoldMilliseconds:Model.HoldMilliseconds=int.Parse(value,CultureInfo.InvariantCulture);break;
   case SettingsCommand.Language:Model.Language=value;break;
   case SettingsCommand.Launcher:Model.Launcher=value;break;
   case SettingsCommand.Identify:message="The controller would display its serial number.";break;
   case SettingsCommand.Recordings:message="MIDI recordings would open here.";break;
   case SettingsCommand.Logs:message="The logs folder would open here.";break;
   case SettingsCommand.SettingsFolder:message="The settings folder would open here.";break;
   case SettingsCommand.InstallLive:message="Preview complete. The control surface would be installed in:\n"+value+"\\Remote Scripts\\Deluxe Mikro Manager";break;
   case SettingsCommand.Import:message="Previous settings would be imported here.";break;
  }
  if(command!=SettingsCommand.Read)Notify();
  return Task.FromResult(new SettingsResponse{State=Model,Message=message});
 }
}
