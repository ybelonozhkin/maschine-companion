using System.Windows.Forms;

partial class Companion {
 ToolStripMenuItem retryMidiItem;
 TrayIcons trayIcons;TrayActivity? trayActivity;
 void UpdateTrayIcon(){
  if(tray==null||trayIcons==null)return;
  var state=TrayIcons.State(pause.Active||sessionLocked||suspended||ableton!=null&&ableton.PausedForMidiMode,ableton!=null&&ableton.OwnsController,ableton==null||ableton.Standby,ableton!=null&&ableton.MidiReady);
  if(trayActivity==state)return;tray.Icon=trayIcons[state];trayActivity=state;
 }
 internal ContextMenuStrip TrayMenu {get{return tray.ContextMenuStrip;}}
 ContextMenuStrip CreateTrayMenu(){
  var menu=new ContextMenuStrip();
  menu.Items.Add(new ToolStripMenuItem(T("ui.settings"),null,(s,e)=>ShowDashboardPage("controller")){Name="TraySettings"});
  menu.Items.Add(new ToolStripSeparator());
  vegasItem=new ToolStripMenuItem(T("windows.message_vegas_mode"),null,(s,e)=>ToggleVegas()){Name="TrayVegas"};
  dimItem=new ToolStripMenuItem(T("ui.dim_controller_screen"),null,(s,e)=>ToggleDim()){Name="TrayDim",Checked=settings.DisplayDim};
  AddControllerMenus(menu);
  menu.Items.Add(new ToolStripSeparator());
  manualPauseItem=new ToolStripMenuItem(T("ui.pause_manager"),null,(s,e)=>TogglePause()){Name="TrayPause"};menu.Items.Add(manualPauseItem);
  retryMidiItem=new ToolStripMenuItem(T("ui.retry_midi"),null,(s,e)=>{if(ableton!=null&&ableton.ControllerRetryAvailable)ReconnectController();else RetryMidi();}){Name="TrayRetryMidi",Visible=false};menu.Items.Add(retryMidiItem);
  menu.Items.Add(new ToolStripSeparator());
  startupExecutable=System.Reflection.Assembly.GetExecutingAssembly().Location;
  startupItem=new ToolStripMenuItem(T("windows.start_with_windows"));
  var help=new ToolStripMenuItem(T("ui.help")){Name="TrayHelp"};
  help.DropDownItems.Add(T("windows.status_open_help"),null,(s,e)=>ShowDashboardPage("help"));
  help.DropDownItems.Add(T("ui.quick_start"),null,(s,e)=>OpenDocument("GETTING-STARTED.md",T("ui.quick_start")));
  help.DropDownItems.Add(new ToolStripSeparator());help.DropDownItems.Add(T("windows.status_open_logs"),null,(s,e)=>OpenFolder(System.IO.Path.Combine(root,"logs")));menu.Items.Add(help);
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add(new ToolStripMenuItem(T("windows.status_quit_app"),null,(s,e)=>Close()){Name="TrayQuit"});
  RememberTrayCopy(menu.Items,new System.Collections.Generic.Dictionary<string,string>{{"Start playing","ui.activate_controller"},{"Aftertouch","ui.aftertouch"},{"Channel pressure","ui.channel_pressure"},{"Controller","ui.controller"},{"Controller standby","ui.controller_standby"},{"Dim controller screen","ui.dim_controller_screen"},{"Help","ui.help"},{"Identify controller","ui.identify_controller"},{"MIDI","ui.midi"},{"MIDI channel","ui.midi_channel"},{"MIDI pattern backups","ui.midi_recordings"},{"Off","ui.off"},{"Open selected app","ui.open_selected_app"},{"Pause manager","ui.pause_manager"},{"Polyphonic pressure","ui.polyphonic_pressure"},{"Quick start","ui.quick_start"},{"Retry MIDI","ui.retry_midi"},{"Settings","ui.settings"},{"Start with Windows","windows.start_with_windows"},{"Idle light animation","windows.message_vegas_mode"},{"Save MIDI file…","windows.message_save_midi_file"},{"Reset step sequencer…","windows.message_reset_step_sequencer"},{"Start a new pattern? This clears the current pattern from the sequencer.","windows.message_clear_the_local_step_pattern_save_a_midi_file_first_if_you_want_to_k"},{"Checking MIDI inputs…","windows.message_checking_inputs"},{"Internal","windows.status_internal"},{"External MIDI","windows.status_external_midi"},{"External input","windows.status_external_input"},{"Clock source","windows.status_clock_source"},{"Open help","windows.status_open_help"},{"Open logs","windows.status_open_logs"},{"Quit app","windows.status_quit_app"},{"Step sequencer","windows.status_step_sequencer"},{"No MIDI inputs available","windows.status_no_midi_inputs_available"},{"MIDI inputs unavailable","windows.status_midi_inputs_unavailable"},{"Save MIDI file","windows.status_save_midi_file"},{"Reset step sequencer","windows.status_reset_step_sequencer"},{"Controller setting","windows.status_controller_setting"}});
  menu.Opening+=(s,e)=>{RefreshTrayCopy();UpdateStatus(clock.ElapsedMilliseconds);RefreshStartup();};
  return menu;
 }
 internal void UpdateTrayPause(bool paused,bool retryAvailable){
  manualPauseItem.Checked=pause.Active;
  bool controllerRetry=ableton!=null&&ableton.ControllerRetryAvailable;
  retryMidiItem.Text=controllerRetry?"Reconnect controller":T("ui.retry_midi");
  retryMidiItem.Visible=!paused&&(retryAvailable||controllerRetry);
 }
}
