using System;
using System.Collections.Generic;
using System.ServiceProcess;
using System.Threading.Tasks;

enum ConnectionTone { Neutral, Ready, Attention, Error }
enum MidiSystemState { Checking, Running, Stopped, Missing, Unsupported, Unavailable }
enum DashboardAction { None, RetryMidi, RetryController, MidiRequirements, Diagnostics }

sealed class DashboardSnapshot {
 public bool ControllerPresent, MidiReady, ControllerOwned, Standby, LiveRunning, LiveScriptConnected, Paused;
 public bool BasicMode=true;public bool LiveControlActive,AutoConnectLive,UserPaused,NativeTrackSelected,ControllerRetryAvailable;
 public string[] Controllers=new string[0];
 public string Serial="", MidiError="", ControllerError="", PauseReason="Paused by you";
 public MidiSystemState MidiSystem;
}

sealed class ConnectionStatus {
 public readonly string Name, Value; public readonly ConnectionTone Tone;
 public ConnectionStatus(string name,string value,ConnectionTone tone){Name=name;Value=value;Tone=tone;}
}

sealed class DashboardStatus {
 static readonly DeluxeMikroManager.Localization.UiText DefaultCopy=new DeluxeMikroManager.Localization.UiText(DeluxeMikroManager.Localization.UiPlatform.Windows);
 public static string[] ControllerList(IEnumerable<KeyValuePair<string,string>> devices){
  var entries=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var device in devices){string serial=device.Value??"";string key=serial.Length>0?"serial:"+serial:"path:"+device.Key;entries[key]="Maschine Mikro MK3"+(serial.Length>0?" · "+serial:"");}
  var result=new string[entries.Count];entries.Values.CopyTo(result,0);return result;
 }
 public string Title, Message; public ConnectionTone Tone; public DashboardAction Action;
 public ConnectionStatus[] Connections;
 public static DashboardStatus From(DashboardSnapshot s,DeluxeMikroManager.Localization.UiText copy=null){
  copy=copy??DefaultCopy;Func<string,string> T=copy.Get;
  string service=s.MidiSystem==MidiSystemState.Running?T("windows.status_running"):s.MidiSystem==MidiSystemState.Stopped?T("windows.status_stopped"):s.MidiSystem==MidiSystemState.Missing?T("windows.status_not_installed"):s.MidiSystem==MidiSystemState.Unsupported?T("windows.status_windows_11_25h2_required"):s.MidiSystem==MidiSystemState.Unavailable?T("windows.message_could_not_check"):T("windows.status_checking");
  var serviceTone=s.MidiSystem==MidiSystemState.Running?ConnectionTone.Ready:s.MidiSystem==MidiSystemState.Unsupported||s.MidiSystem==MidiSystemState.Missing||s.MidiSystem==MidiSystemState.Stopped?ConnectionTone.Attention:ConnectionTone.Neutral;
  bool multiple=s.Controllers.Length>1;
  string app=s.Paused?s.PauseReason:!s.ControllerPresent?T("windows.status_waiting_for_controller"):multiple?T("windows.status_multiple_controllers_detected"):s.ControllerError.Length>0?T("windows.status_connection_unavailable"):s.Standby?T("ui.controller_standby"):s.NativeTrackSelected?T("windows.status_maschine_track_selected"):!s.ControllerOwned?T("windows.status_waiting_for_controller_access"):!s.MidiReady?T("windows.status_preparing_midi"):s.LiveControlActive?T("ui.ableton_live"):T("help.playing.title");
  var result=new DashboardStatus {Connections=new[]{
   new ConnectionStatus(T("ui.connected_controller"),s.ControllerPresent?(s.Controllers.Length>0?string.Join(Environment.NewLine,s.Controllers):s.Serial.Length>0?"Maschine Mikro MK3 · "+s.Serial:"Maschine Mikro MK3 · identifying…"):T("ui.not_connected"),multiple?ConnectionTone.Attention:s.ControllerPresent?ConnectionTone.Ready:ConnectionTone.Neutral),
   new ConnectionStatus(T("windows.status_windows_midi"),service,serviceTone),
   new ConnectionStatus(T("windows.status_midi_output"),s.MidiReady?T("windows.status_ready_deluxe_mikro_manager"):s.MidiError.Length>0?T("windows.status_unavailable"):s.Standby?T("ui.controller_standby"):s.Paused?T("windows.status_paused"):T("windows.status_waiting"),s.MidiReady?ConnectionTone.Ready:s.MidiError.Length>0?ConnectionTone.Attention:ConnectionTone.Neutral),
   new ConnectionStatus(T("ui.ableton_live"),s.LiveScriptConnected?(s.LiveControlActive?T("windows.status_connected"):T("windows.message_observer_connected")):s.LiveRunning?T("windows.status_script_not_connected"):T("ui.not_connected"),s.LiveScriptConnected?ConnectionTone.Ready:ConnectionTone.Neutral),
   new ConnectionStatus(T("windows.status_manager"),app,s.ControllerError.Length>0||s.Paused||multiple?ConnectionTone.Attention:s.ControllerPresent&&s.ControllerOwned&&!s.Standby&&s.MidiReady?ConnectionTone.Ready:ConnectionTone.Neutral)
  }};
  if(s.Paused){result.Title=s.UserPaused?T("windows.status_manager_paused"):T("windows.status_controller_paused");result.Message=s.UserPaused?T("windows.message_clear_pause_manager_to_continue"):s.PauseReason;result.Tone=ConnectionTone.Attention;result.Action=s.UserPaused?DashboardAction.None:DashboardAction.RetryMidi;}
  else if(multiple){result.Title=T("windows.status_multiple_controllers_detected");result.Message=T("windows.status_keep_one_mikro_mk3_connected_to_play");result.Tone=ConnectionTone.Attention;}
  else if(!s.MidiReady&&s.MidiSystem==MidiSystemState.Unsupported){result.Title=T("windows.status_update_windows_for_midi");result.Message=T("windows.status_midi_output_requires_windows_11_25h2_or_later");result.Tone=ConnectionTone.Attention;result.Action=DashboardAction.MidiRequirements;}
  else if(!s.MidiReady&&(s.MidiError.Length>0||s.MidiSystem==MidiSystemState.Missing||s.MidiSystem==MidiSystemState.Stopped)){result.Title=s.MidiSystem==MidiSystemState.Missing?T("windows.midi_missing"):s.MidiSystem==MidiSystemState.Stopped?T("windows.midi_stopped"):T("windows.status_midi_connection_unavailable");result.Message=s.MidiSystem==MidiSystemState.Missing?T("windows.midi_update_action"):T("windows.message_check_windows_midi_then_retry_the_connection");result.Tone=ConnectionTone.Attention;result.Action=s.MidiSystem==MidiSystemState.Missing?DashboardAction.MidiRequirements:DashboardAction.RetryMidi;}
  else if(s.ControllerRetryAvailable){result.Title=T("windows.status_controller_connection_interrupted");result.Message=T("windows.message_try_requesting_controller_access_again");result.Tone=ConnectionTone.Attention;result.Action=DashboardAction.RetryController;}
  else if(s.ControllerError.Length>0){result.Title=T("windows.status_controller_connection_unavailable");result.Message=T("windows.message_check_the_connection_details_for_the_next_step");result.Tone=ConnectionTone.Attention;result.Action=DashboardAction.Diagnostics;}
  else if(!s.ControllerPresent){result.Title=T("windows.status_connect_your_mikro");result.Message=T("windows.message_plug_in_mikro_mk3_using_usb_this_window_updates_automatically");}
  else if(s.Standby){result.Title=T("ui.controller_standby");result.Message=T("windows.message_hold_maschine_or_clear_controller_standby_to_play");}
  else if(s.NativeTrackSelected){result.Title=T("windows.status_maschine_track_selected");result.Message="";}
  else if(!s.ControllerOwned){result.Title=T("windows.status_waiting_for_controller_access");result.Message=T("windows.message_another_app_may_be_using_your_mikro_the_connection_will_recover_auto");}
  else if(!s.MidiReady){result.Title=T("windows.status_preparing_midi");result.Message=T("windows.message_your_midi_connection_will_appear_as_deluxe_mikro_manager");}
  else {result.Title=T("windows.status_ready_to_play");result.Message="";result.Tone=ConnectionTone.Ready;}
  return result;
 }
}

// A read-only service query on a worker; never install/start services from the UI.
sealed class WindowsMidiStatusProbe : IDisposable {
 volatile bool disposed; Task<MidiSystemState> pending; DateTime next;
 public MidiSystemState State {get;private set;}
 public static bool SupportsMidi(Version version){return version.Major>10||version.Major==10&&version.Build>=26200;}
 public void Refresh(){
  if(disposed)return;
  if(pending!=null){if(!pending.IsCompleted)return;State=pending.IsFaulted?MidiSystemState.Unavailable:pending.Result;pending=null;next=DateTime.UtcNow.AddSeconds(5);}
  if(DateTime.UtcNow<next)return;
  if(!SupportsMidi(Environment.OSVersion.Version)){State=MidiSystemState.Unsupported;next=DateTime.UtcNow.AddMinutes(1);return;}
  pending=Task.Run(()=>{
   try{using(var service=new ServiceController("MidiSrv")){return service.Status==ServiceControllerStatus.Running?MidiSystemState.Running:MidiSystemState.Stopped;}}
   catch(InvalidOperationException error){var native=error.InnerException as System.ComponentModel.Win32Exception;return native!=null&&native.NativeErrorCode==1060?MidiSystemState.Missing:MidiSystemState.Unavailable;}
   catch(System.ComponentModel.Win32Exception){return MidiSystemState.Unavailable;}
  });
 }
 public void Dispose(){disposed=true;}
}
