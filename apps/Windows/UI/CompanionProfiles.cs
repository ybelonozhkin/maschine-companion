using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

partial class Companion {
 ToolStripMenuItem controllerMenu,launcherItem,channelMenu,clockMenu,internalItem,externalItem,clockInputsMenu,saveMidiItem,resetStepItem,detectItem,aftertouchMenu,wakeActionItem,launchActionItem;
 readonly List<ToolStripMenuItem> aftertouchItems=new List<ToolStripMenuItem>();
 readonly List<ToolStripMenuItem> channelItems=new List<ToolStripMenuItem>();
 internal static string MidiAutosaveDirectory {get{
  string documents=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments,Environment.SpecialFolderOption.DoNotVerify);
  if(string.IsNullOrEmpty(documents))documents=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Documents");
  return Path.Combine(documents,"Deluxe Mikro Manager","MIDI Autosave");
 }}
 AbletonIntegration CreateControllerEngine(){WindowsLivePlatform.KompleteIntegrationEnabled=DeluxeMikroManager.WindowsShell.ProductFeatures.KompleteKontrol&&settings.KompleteIntegration;var engine=WindowsLiveController.Create(Log,showStartupSplash:false,activityInputs:settings.MidiActivityInputs,fixedVelocity:settings.FixedVelocity,nativeHandoff:settings.EnableNativeHandoff,basicDirectory:root,basicClockSource:settings.ClockSource,basicClockInput:settings.ClockInput,basicTempo:settings.BasicTempo,displayDim:settings.DisplayDim,standby:settings.ControllerStandby,midiAutosaveDirectory:MidiAutosaveDirectory,ownershipProbe:()=>processMonitor.Blocked(clock.ElapsedMilliseconds));engine.SetAutomaticallyConnectLive(settings.AutomaticallyConnectLive);engine.SetKompleteIntegration(DeluxeMikroManager.WindowsShell.ProductFeatures.KompleteKontrol&&settings.KompleteIntegration);return engine;}
 bool ControllerDisplayDim {get{return ableton!=null&&ableton.DeviceSerial.Length>0?ableton.DisplayDim:settings.DisplayDim;}}
 bool PowerHoldAllowed(){return controllers.Count==1&&ableton!=null&&!ableton.Standby&&ableton.OwnsController&&!sessionLocked&&!suspended&&!pause.Active&&!nativeBlockedNow;}
 void AddControllerMenus(ContextMenuStrip menu){
  controllerMenu=new ToolStripMenuItem(T("ui.controller")){Name="TrayController"};
  launcherItem=new ToolStripMenuItem(T("ui.controller_standby"),null,(s,e)=>SetControllerStandby(!settings.ControllerStandby)){Name="TrayStandby"};
  channelMenu=new ToolStripMenuItem(T("ui.midi_channel"));
  for(int n=1;n<=16;n++){int channel=n;var item=new ToolStripMenuItem(n.ToString(),null,(s,e)=>ControllerAction(()=>ableton.SelectChannel(channel)));channelMenu.DropDownItems.Add(item);channelItems.Add(item);}
  clockMenu=new ToolStripMenuItem(T("ui.midi")){Name="TrayMidi"};
  internalItem=new ToolStripMenuItem(T("windows.status_internal"),null,(s,e)=>ControllerAction(()=>ableton.SelectClock(MidiClockSource.Internal)));
  externalItem=new ToolStripMenuItem(T("windows.status_external_midi"),null,(s,e)=>ControllerAction(()=>ableton.SelectClock(MidiClockSource.External)));
  clockInputsMenu=new ToolStripMenuItem(T("windows.status_external_input"));clockInputsMenu.DropDownItems.Add(new ToolStripMenuItem(T("windows.message_checking_inputs")){Enabled=false});clockInputsMenu.DropDownOpening+=(s,e)=>PopulateClockInputs();
  aftertouchMenu=new ToolStripMenuItem(T("ui.aftertouch"));foreach(AftertouchMode mode in Enum.GetValues(typeof(AftertouchMode))){AftertouchMode selected=mode;var item=new ToolStripMenuItem(mode==AftertouchMode.Channel?T("ui.channel_pressure"):mode==AftertouchMode.Polyphonic?T("ui.polyphonic_pressure"):T("ui.off"),null,(s,e)=>ControllerAction(()=>ableton.SelectAftertouch(selected))){Tag=mode};aftertouchMenu.DropDownItems.Add(item);aftertouchItems.Add(item);}
  clockMenu.DropDownItems.AddRange(new ToolStripItem[]{channelMenu,aftertouchMenu,new ToolStripSeparator(),new ToolStripMenuItem(T("windows.status_clock_source")){Enabled=false},internalItem,externalItem,clockInputsMenu});
  saveMidiItem=new ToolStripMenuItem(T("windows.message_save_midi_file"),null,(s,e)=>SaveBasicMidi());
  var autosaveItem=new ToolStripMenuItem(T("ui.midi_recordings"),null,(s,e)=>OpenFolder(MidiAutosaveDirectory));
  resetStepItem=new ToolStripMenuItem(T("windows.message_reset_step_sequencer"),null,(s,e)=>{if(MessageBox.Show(T("windows.message_clear_the_local_step_pattern_save_a_midi_file_first_if_you_want_to_k"),T("windows.status_reset_step_sequencer"),MessageBoxButtons.OKCancel,MessageBoxIcon.Question)==DialogResult.OK)ControllerAction(()=>ableton.ResetLocalSequencer());});
  wakeActionItem=new ToolStripMenuItem(T("ui.activate_controller"),null,(s,e)=>SelectStandbyAction(StandbyButtonAction.Wake));
  launchActionItem=new ToolStripMenuItem(T("ui.open_selected_app"),null,(s,e)=>SelectStandbyAction(StandbyButtonAction.Launch));
  detectItem=new ToolStripMenuItem(T("ui.identify_controller"),null,(s,e)=>ControllerAction(()=>{if(ableton!=null)ableton.Detect();}));
  controllerMenu.DropDownItems.AddRange(new ToolStripItem[]{detectItem,dimItem,vegasItem,new ToolStripSeparator(),wakeActionItem,launchActionItem});
  var step=new ToolStripMenuItem(T("windows.status_step_sequencer")){Name="TrayStep"};step.DropDownItems.AddRange(new ToolStripItem[]{saveMidiItem,autosaveItem,new ToolStripSeparator(),resetStepItem});
  menu.Items.AddRange(new ToolStripItem[]{launcherItem,new ToolStripSeparator(),controllerMenu,clockMenu,step});
 }
 void ApplyControllerAction(Action action){action();if(ableton!=null){settings.ClockSource=ableton.ClockSource;settings.ClockInput=ableton.ClockInputName;settings.BasicTempo=ableton.InternalTempo;}lastProcessCheck=-1000;SafeTick();}
 void ControllerAction(Action action){try{ApplyControllerAction(action);}catch(Exception ex){Log("Controller setting: "+ex.Message);tray.ShowBalloonTip(5000,T("windows.status_controller_setting"),ex.Message,ToolTipIcon.Error);}}
 void SetControllerStandby(bool value){ControllerAction(()=>ApplyStandby(value));}
 void ApplyStandby(bool value){
  pendingLaunch=null;LocalIni.Update(Path.Combine(root,"companion.ini"),new Dictionary<string,string>{{"ControllerStandby",value.ToString()}});settings.ControllerStandby=value;ableton.SetStandby(value);
  foreach(var c in controllers.Values){c.LedSet=c.LedAttempted=false;c.Hold.CancelUntilRelease();c.Power.Cancel();c.ContrastDim=null;}
 }
 void UseLauncher(){SetControllerStandby(true);}
 void SetAutomaticallyConnectLive(bool value){ControllerAction(()=>ApplyAutomaticLive(value));}
 void ApplyAutomaticLive(bool value){LocalIni.Update(Path.Combine(root,"companion.ini"),new Dictionary<string,string>{{"AutomaticallyConnectLive",value.ToString()}});settings.AutomaticallyConnectLive=value;ableton.SetAutomaticallyConnectLive(value);}
 void SelectStandbyAction(StandbyButtonAction value){ControllerAction(()=>ApplyStandbyAction(value));}
 void ApplyStandbyAction(StandbyButtonAction value){pendingLaunch=null;LocalIni.Update(Path.Combine(root,"companion.ini"),new Dictionary<string,string>{{"StandbyAction",value.ToString()}});settings.StandbyAction=value;foreach(var c in controllers.Values){c.Hold.CancelUntilRelease();c.Power.Cancel();c.Action=0;} }
 void WakeController(){SetControllerStandby(false);Log("controller woken");}
 void PopulateClockInputs(){clockInputsMenu.DropDownItems.Clear();try{foreach(string name in MidiClockInput.Names()){string input=name;var item=new ToolStripMenuItem(name,null,(s,e)=>ControllerAction(()=>ableton.SelectClock(MidiClockSource.External,input))){Checked=ableton!=null&&ableton.ClockInputName==name};clockInputsMenu.DropDownItems.Add(item);}if(clockInputsMenu.DropDownItems.Count==0)clockInputsMenu.DropDownItems.Add(new ToolStripMenuItem(T("windows.status_no_midi_inputs_available")){Enabled=false});}catch(Exception ex){Log("Clock input list: "+ex.Message);clockInputsMenu.DropDownItems.Add(new ToolStripMenuItem(T("windows.status_midi_inputs_unavailable")){Enabled=false});}}
 void UpdateControllerMenus(){if(controllerMenu==null)return;
  bool connected=controllers.Count==1;
  bool identified=connected&&ableton!=null&&ableton.DeviceSerial.Length>0;
  launcherItem.Enabled=controllers.Count<=1;launcherItem.Checked=settings.ControllerStandby;
  wakeActionItem.Checked=settings.StandbyAction==StandbyButtonAction.Wake;launchActionItem.Checked=!wakeActionItem.Checked;
  channelMenu.Enabled=clockMenu.Enabled=aftertouchMenu.Enabled=identified;dimItem.Enabled=connected;dimItem.Checked=ControllerDisplayDim;
  foreach(var item in aftertouchItems)item.Checked=identified&&(AftertouchMode)item.Tag==ableton.Aftertouch;
  if(identified){for(int i=0;i<channelItems.Count;i++)channelItems[i].Checked=i+1==ableton.MidiChannel;internalItem.Checked=ableton.ClockSource==MidiClockSource.Internal;externalItem.Checked=!internalItem.Checked;}
  saveMidiItem.Enabled=resetStepItem.Enabled=identified&&ableton.HasLocalPattern;
  detectItem.Enabled=identified&&ableton.CanDetect&&!sessionLocked&&!suspended&&!pause.Active;
 }
 void SaveBasicMidi(){using(var dialog=new SaveFileDialog{Title=T("windows.status_save_midi_file"),Filter="MIDI file (*.mid)|*.mid",DefaultExt="mid",AddExtension=true,OverwritePrompt=true,FileName="MikroPattern-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".mid"}){if(dialog.ShowDialog()==DialogResult.OK)ControllerAction(()=>{ableton.SaveLocalMidi(dialog.FileName);Log("Local MIDI pattern saved: "+dialog.FileName);});}}
}
