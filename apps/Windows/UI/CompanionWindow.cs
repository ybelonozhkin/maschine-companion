using DeluxeMikroManager.Diagnostics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DeluxeMikroManager.Localization;
using DeluxeMikroManager.WindowsShell;

partial class Companion {
 SettingsPipeServer settingsServer;WindowsMidiStatusProbe settingsProbe;Process settingsWindow;int settingsNavigation;bool settingsExitPending;
 AbletonLibraryLocation liveLibraryDiscovery;
 string settingsPage="controller",settingsDocument="";long nextSettingsStartup;
 void StartSettingsChannel(){settingsProbe=new WindowsMidiStatusProbe();settingsServer=new SettingsPipeServer(root,DispatchSettings,Log);}
 internal void ShowStatus(){ShowDashboardPage("controller");}
 void ShowDashboardPage(string page){ShowSettings(page,"");}
 void ShowSettings(string page,string document){
  settingsPage=page;settingsDocument=document;settingsNavigation++;RefreshStartup();
  if(settingsWindow!=null){if(!settingsWindow.HasExited)return;settingsWindow.Dispose();settingsWindow=null;}
  string executable=Path.Combine(paths.Assets,"DeluxeMikroManager.Settings.exe");
  if(!File.Exists(executable)&&File.Exists(Path.Combine(paths.Assets,"apps","Windows.Settings","DeluxeMikroManager.Settings.csproj")))executable=Path.Combine(paths.Assets,"artifacts","bin","DeluxeMikroManager.Settings","net10.0-windows10.0.26100.0","win-x64","DeluxeMikroManager.Settings.exe");
  if(!File.Exists(executable)){MessageBox.Show("Reinstall Deluxe Mikro Manager to restore its Settings window.","Settings unavailable");return;}
  var info=new ProcessStartInfo(executable,"--pipe "+settingsServer.Name+" --manager-pid "+Process.GetCurrentProcess().Id+" --assets \""+paths.Assets.TrimEnd('\\')+"\" --page "+page){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(executable)};
  settingsWindow=Process.Start(info);
 }
 void OpenDocument(string name,string title=null){ShowSettings("help",name);}
 void OpenFolder(string path){Directory.CreateDirectory(path);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
 DashboardSnapshot DashboardSnapshot(MidiSystemState system){var devices=new List<KeyValuePair<string,string>>();foreach(var c in controllers.Values)devices.Add(new KeyValuePair<string,string>(c.Path,c.Serial));return new DashboardSnapshot{
  Controllers=DashboardStatus.ControllerList(devices),ControllerPresent=controllers.Count>0,Serial=ableton==null?"":ableton.DeviceSerial,
  MidiReady=ableton!=null&&ableton.MidiReady,MidiError=ableton==null?"":ableton.MidiSetupError,MidiSystem=system,
  ControllerOwned=ableton!=null&&ableton.OwnsController,ControllerError=ableton==null?"":ableton.ControllerError,ControllerRetryAvailable=ableton!=null&&ableton.ControllerRetryAvailable,
  Standby=ableton==null||ableton.Standby,BasicMode=ableton==null||!ableton.LiveControlActive,LiveControlActive=ableton!=null&&ableton.LiveControlActive,AutoConnectLive=settings.AutomaticallyConnectLive,UserPaused=pause.Active,NativeTrackSelected=ableton!=null&&ableton.NativeTrackSelected,
  LiveRunning=abletonHost,LiveScriptConnected=ableton!=null&&ableton.LiveScriptConnected,Paused=pause.Active||sessionLocked||suspended||ableton!=null&&ableton.PausedForMidiMode,
  PauseReason=sessionLocked?T("windows.status_unlock_windows_to_resume_controller_access"):suspended?T("windows.status_waiting_for_windows_to_wake"):ableton!=null&&ableton.PausedForMidiMode?T("windows.status_press_shift_maschine_to_return_mikro_to_native_mode"):T("windows.status_manager_paused")
 };}
 internal SettingsState ReadSettingsState(){
  settingsProbe.Refresh();if(clock.ElapsedMilliseconds>=nextSettingsStartup){nextSettingsStartup=clock.ElapsedMilliseconds+5000;RefreshStartup();}
  var snapshot=DashboardSnapshot(settingsProbe.State);var status=DashboardStatus.From(snapshot,Texts);
  string details=BuildIdentity.Summary+"\nPackage: "+PackagePlatform.FullName+"\nSnapshot (UTC): "+DateTime.UtcNow.ToString("u",CultureInfo.InvariantCulture)+"\nWindows: "+Environment.OSVersion.Version+"\nMIDI backend: Windows MIDI Services\n";
  foreach(var item in status.Connections)details+=item.Name+": "+item.Value+"\n";
  details+="Automatic Live connection: "+(settings.AutomaticallyConnectLive?"On":"Off")+"\n";
  if(liveLibraryDiscovery==null)liveLibraryDiscovery=AbletonLibraryDiscovery.Find(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Ableton"));
  details+="\n"+F("windows.live_discovery_report",new TextArgument("version",liveLibraryDiscovery.Detected?liveLibraryDiscovery.VersionName:T("windows.not_found")),new TextArgument("path",liveLibraryDiscovery.UserLibrary.Length>0?liveLibraryDiscovery.UserLibrary:T("windows.not_found")))+"\n";
  if(snapshot.MidiError.Length>0)details+="\nMIDI details: "+snapshot.MidiError;
  if(snapshot.ControllerError.Length>0)details+="\nController details: "+snapshot.ControllerError;
  if(ableton!=null)details+="\nAccess details: "+ableton.Status;
  return new SettingsState{
   ManagerClosing=settingsExitPending,ConnectedController=status.Connections[0].Value,Version=BuildIdentity.Version,Build=BuildIdentity.Id,BuildChannel=BuildIdentity.Channel,Revision=BuildIdentity.Revision,Package=PackagePlatform.FullName,
   Standby=settings.ControllerStandby,Paused=pause.Active,Dim=ControllerDisplayDim,AutoLive=settings.AutomaticallyConnectLive,Startup=startupItem.Checked,StartupAvailable=startupItem.Enabled,
   PadColor=ableton==null?11:ableton.PadColor,KeyboardArpNoteMilliseconds=ableton==null?0:ableton.KeyboardArpNoteMilliseconds,BlockWhenLocked=settings.BlockControllerWhenLocked,KompleteIntegration=DeluxeMikroManager.WindowsShell.ProductFeatures.KompleteKontrol&&settings.KompleteIntegration,
   Channel=ableton==null?1:ableton.MidiChannel,Aftertouch=ableton==null?0:(int)ableton.Aftertouch,HoldMilliseconds=settings.HoldMs,WakeAction=(int)settings.StandbyAction,Language=settings.UiLanguage,Launcher=settings.Executable,
   ControllerAvailable=ableton!=null&&ableton.DeviceSerial.Length>0&&!sessionLocked&&!suspended,CanIdentify=ableton!=null&&ableton.CanDetect&&!snapshot.Paused,CanStandby=snapshot.Controllers.Length<=1,
   NeedsAttention=!snapshot.UserPaused&&(!snapshot.Standby||snapshot.Paused)&&(status.Action!=DashboardAction.None||snapshot.ControllerPresent&&!snapshot.ControllerOwned&&!snapshot.NativeTrackSelected),
   AttentionTitle=status.Title,AttentionMessage=status.Message,Recovery=status.Action.ToString(),Details=details,ManagerPid=Process.GetCurrentProcess().Id,NavigationRevision=settingsNavigation,Page=settingsPage,Document=settingsDocument
  };
 }
 Task<SettingsResponse> DispatchSettings(SettingsRequest request){
  var completion=new TaskCompletionSource<SettingsResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
  if(stopping||IsDisposed){completion.SetResult(new SettingsResponse{Error="Manager is closing"});return completion.Task;}
  try{BeginInvoke(new Action(async()=>{try{completion.TrySetResult(await ExecuteSettings(request));}catch(Exception error){Log("Settings command: "+error.Message);var response=new SettingsResponse{Error=error.Message};try{if(!stopping)response.State=ReadSettingsState();}catch{}completion.TrySetResult(response);}}));}
  catch(Exception error){completion.TrySetResult(new SettingsResponse{Error=error.Message});}return completion.Task;
 }
 bool SettingBool(string value){bool result;if(!bool.TryParse(value,out result))throw new FormatException(T("windows.choose_boolean"));return result;}
 int SettingNumber(string value,int min,int max){int result;if(!int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out result)||result<min||result>max)throw new FormatException(F("windows.value_range",new TextArgument("min",min),new TextArgument("max",max)));return result;}
 void SaveShellSetting(string key,string value){LocalIni.Update(Path.Combine(root,"companion.ini"),new Dictionary<string,string>{{key,value}});}
 internal async Task<SettingsResponse> ExecuteSettings(SettingsRequest request){
  SettingsWire.Validate(request);string value=request.Value,message="";
  if(stopping||IsDisposed)throw new InvalidOperationException("Manager is closing");
  switch(request.Command){
   case SettingsCommand.Read:break;
   case SettingsCommand.Standby:ApplyControllerAction(()=>ApplyStandby(SettingBool(value)));break;
   case SettingsCommand.Pause:if(SettingBool(value)!=pause.Active)TogglePause();break;
   case SettingsCommand.AutoLive:ApplyControllerAction(()=>ApplyAutomaticLive(SettingBool(value)));break;
   case SettingsCommand.Dim:ApplyDisplayDim(SettingBool(value));break;
   case SettingsCommand.PadColor:ApplyControllerAction(()=>ableton.SelectPadColor(SettingNumber(value,1,17)));break;
   case SettingsCommand.KeyboardArpNoteLength:ApplyControllerAction(()=>ableton.SelectKeyboardArpNoteLength(SettingNumber(value,0,2000)));break;
   case SettingsCommand.KompleteIntegration:
    if(!DeluxeMikroManager.WindowsShell.ProductFeatures.KompleteKontrol)throw new InvalidOperationException(T("windows.status_unavailable"));
    bool kkEnabled=SettingBool(value);SaveShellSetting("KompleteIntegration",kkEnabled.ToString());settings.KompleteIntegration=kkEnabled;WindowsLivePlatform.KompleteIntegrationEnabled=kkEnabled;
    if(ableton!=null){ableton.SetKompleteIntegration(kkEnabled);ableton.RetryController();}lastProcessCheck=-1000;SafeTick();break;
   case SettingsCommand.BlockWhenLocked:
    bool blockWhenLocked=SettingBool(value);SaveShellSetting("BlockControllerWhenLocked",blockWhenLocked.ToString());settings.BlockControllerWhenLocked=blockWhenLocked;
    SetSessionLocked(SessionState.ShouldBlock(sessionReportedLocked,sessionDisconnected,SessionState.InputAvailable(),blockWhenLocked));SafeTick();break;
   case SettingsCommand.Channel:ApplyControllerAction(()=>ableton.SelectChannel(SettingNumber(value,1,16)));break;
   case SettingsCommand.Aftertouch:ApplyControllerAction(()=>ableton.SelectAftertouch((AftertouchMode)SettingNumber(value,0,2)));break;
   case SettingsCommand.WakeAction:ApplyControllerAction(()=>ApplyStandbyAction((StandbyButtonAction)SettingNumber(value,0,1)));break;
   case SettingsCommand.HoldMilliseconds:int holdValue=SettingNumber(value,200,10000);SaveShellSetting("HoldMilliseconds",holdValue.ToString(CultureInfo.InvariantCulture));settings.HoldMs=holdValue;foreach(var c in controllers.Values){c.Hold.CancelUntilRelease();c.Power.Cancel();}break;
   case SettingsCommand.Language:value=UiLanguage.NormalizePreference(value);SaveShellSetting("UiLanguage",value);settings.UiLanguage=value;break;
   case SettingsCommand.Startup:
    bool enabled=SettingBool(value);try{startupItem.Enabled=false;message=await StartupRegistration.Change(enabled,startupExecutable,Texts);startupItem.Checked=await StartupRegistration.IsEnabled(startupExecutable);}finally{startupItem.Enabled=true;}break;
   case SettingsCommand.Launcher:
    value=Path.GetFullPath(value);if(!File.Exists(value)||!string.Equals(Path.GetExtension(value),".exe",StringComparison.OrdinalIgnoreCase))throw new IOException(T("windows.message_choose_an_existing_windows_application"));SaveShellSetting("Executable",value);settings.Executable=value;break;
   case SettingsCommand.Identify:if(ableton==null||!ableton.Detect())throw new InvalidOperationException(T("windows.message_connect_and_activate_your_mikro_to_identify_it"));break;
   case SettingsCommand.RetryMidi:RetryMidi();break;
   case SettingsCommand.ReconnectController:ReconnectController();break;
   case SettingsCommand.Recordings:OpenFolder(MidiAutosaveDirectory);break;
   case SettingsCommand.Logs:OpenFolder(Path.Combine(root,"logs"));break;
   case SettingsCommand.SettingsFolder:OpenFolder(root);break;
   case SettingsCommand.InstallLive:message=await InstallLiveFromShell(value);break;
   case SettingsCommand.Import:
    SettingsImport.Validate(value);try{PauseIndefinitely();timer.Stop();if(ableton!=null){ableton.Dispose();ableton=null;}SettingsImport.Copy(value,root);message="Settings imported. Reopen Deluxe Mikro Manager to use them.";}finally{ScheduleManagerClose(2000);}break;
   case SettingsCommand.ExportDiagnostics:
    string reportPath=Path.GetFullPath(value);if(!string.Equals(Path.GetExtension(reportPath),".txt",StringComparison.OrdinalIgnoreCase))throw new IOException(T("windows.report_text_file"));
    var secrets=new List<string>{Environment.UserName,Environment.MachineName};foreach(var controller in controllers.Values){secrets.Add(controller.Serial);secrets.Add(controller.Path);}
    string uiLogs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Deluxe Mikro Manager","Settings");
    File.WriteAllText(reportPath,SupportReport.Create(ReadSettingsState().Details,new[]{Path.Combine(root,"logs"),uiLogs},secrets),new System.Text.UTF8Encoding(false));break;
   case SettingsCommand.Quit:ScheduleManagerClose(150);break;
   default:throw new InvalidOperationException("Unsupported settings action");
  }
  return new SettingsResponse{Id=request.Id,Message=message,State=ReadSettingsState()};
 }
 void ScheduleManagerClose(int delay){settingsExitPending=true;var closing=new System.Windows.Forms.Timer{Interval=delay};closing.Tick+=(s,e)=>{closing.Dispose();Close();};closing.Start();}
 async Task<string> InstallLiveFromShell(string library){
  if(Processes.Observe(settings).AbletonRunning)throw new InvalidOperationException("Save your work and close Ableton Live, then try again.");
  library=Path.GetFullPath(library);if(!Directory.Exists(library)||library.IndexOfAny(new[]{'"','\r','\n'})>=0)throw new IOException(T("windows.message_choose_your_existing_ableton_user_library"));
  var info=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"WindowsPowerShell","v1.0","powershell.exe"),"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+Path.Combine(paths.Assets,"Install-AbletonScript.ps1")+"\" -UserLibrary \""+library.TrimEnd('\\')+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
  using(var process=Process.Start(info)){var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();await Task.WhenAll(output,error);await Task.Run(()=>process.WaitForExit());Log("Live integration installer exit="+process.ExitCode+" "+output.Result+error.Result);if(process.ExitCode!=0)throw new IOException(T("windows.message_open_the_app_s_logs_to_review_installation_details_then_try_again"));}
  return T("windows.message_open_live_and_select_deluxe_mikro_manager_as_control_surface_deluxe");
 }
}
