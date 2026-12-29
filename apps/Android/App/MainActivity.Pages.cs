using System;
using System.Collections.Generic;
using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using AndroidX.Core.View;
using AndroidX.Core.Widget;
using DeluxeMikroManager.Diagnostics;
using DeluxeMikroManager.Localization;
using Google.Android.Material.Button;
using Google.Android.Material.Card;
using Google.Android.Material.Color;
using Google.Android.Material.MaterialSwitch;
using Orientation=Android.Widget.Orientation;

namespace DeluxeMikroManager.AndroidApp;

public partial class MainActivity {
 TextView controllerState,midiState,screen,connectionHint,tempoValue,patternCount,recordingState,backupState,details,channelValue,aftertouchValue,clockValue,velocityValue;
 MaterialButton connect,disconnect,pads,keyboard,chords,play,stopButton,record,share,newPattern,checkMidi;
 MaterialButtonToggleGroup modes;MaterialSwitch pause,arp,step,dim;
 TextView modeValue,padColorValue,arpLengthValue;
 bool CompactActions=>Resources.Configuration.ScreenWidthDp<480&&Resources.Configuration.FontScale>1.3f;
 void ClearBindings(){controllerState=midiState=screen=connectionHint=tempoValue=patternCount=recordingState=backupState=details=channelValue=aftertouchValue=clockValue=velocityValue=modeValue=padColorValue=arpLengthValue=null;connect=disconnect=pads=keyboard=chords=play=stopButton=record=share=newPattern=checkMidi=null;modes=null;pause=arp=step=dim=null;}
 void BuildController(LinearLayout body){
  var card=Card(body);card.AddView(Text("Mikro MK3",Resource.Style.TextAppearance_Material3_TitleLarge));
  controllerState=Info(card,T("android.connection"));midiState=Info(card,T("android.midi_app"));
  connectionHint=Text(T("android.connect_hint"),secondary:true);card.AddView(connectionHint,Space(8));
  var actions=new LinearLayout(this){Orientation=Orientation.Horizontal};connect=Button(T("android.connect_mikro"),ConnectController);disconnect=Button(T("android.disconnect"),()=>Service(s=>s.Disconnect()),text:true,icon:Resource.Drawable.ic_disconnect);actions.AddView(connect);actions.AddView(disconnect);card.AddView(actions,Space(12));
  pause=Switch(card,T("android.pause_manager"),value=>Service(s=>{if(Flag(s.Snapshot(),"paused")!=value)s.TogglePause();}));
  ActionRow(body,T("ui.sound_help"),T("android.read_guide"),()=>Navigate("help:sound"));
  Section(body,T("android.controller_display"));screen=Text(T("android.connect_your_mikro"),Resource.Style.TextAppearance_Material3_TitleLarge);screen.SetTypeface(Typeface.Monospace,TypefaceStyle.Normal);screen.SetTextIsSelectable(true);Card(body).AddView(screen);
  Section(body,T("android.playing_mode"));if(CompactActions)modeValue=ActionRow(body,T("android.playing_mode"),"",ChooseMode);else{modes=new MaterialButtonToggleGroup(this){SingleSelection=true,SelectionRequired=true};
  pads=Mode(T("android.pads"),()=>Service(s=>s.SetKeyboard(false)));keyboard=Mode(T("android.keyboard"),()=>Service(s=>s.SetKeyboard(true)));chords=Mode(T("android.chords"),()=>Service(s=>s.SetChords()));
  foreach(var button in new[]{pads,keyboard,chords})modes.AddView(button,new LinearLayout.LayoutParams(0,-2,1));body.AddView(modes,Space(8));}
  arp=Switch(body,T("android.arp"),value=>Service(s=>s.SetArp(value)));step=Switch(body,T("android.step"),value=>Service(s=>{if(Flag(s.Snapshot(),"step")!=value)s.Command(MikroTransport.Step);}));
  body.AddView(Text(T("android.hardware_controls_hint"),secondary:true),Space(4));
  Section(body,T("android.transport"));var transport=new LinearLayout(this){Orientation=CompactActions?Orientation.Vertical:Orientation.Horizontal};
  play=Button(T("android.play"),()=>Service(s=>s.Command(MikroTransport.Play)),outlined:true,icon:Resource.Drawable.ic_play);stopButton=Button(T("android.stop"),()=>Service(s=>s.Command(MikroTransport.Stop)),outlined:true,icon:Resource.Drawable.ic_stop);record=Button(T("android.rec"),()=>Service(s=>s.Command(MikroTransport.Record)),outlined:true,icon:Resource.Drawable.ic_record);record.Checkable=true;play.Checkable=true;
  foreach(var button in new[]{play,stopButton,record})transport.AddView(button,CompactActions?new LinearLayout.LayoutParams(-1,-2){TopMargin=Dp(8)}:new LinearLayout.LayoutParams(0,-2,1){MarginEnd=Dp(4)});body.AddView(transport,Space(8));
  body.AddView(Text(T("android.transport_hint"),secondary:true),Space(6));
  tempoValue=ActionRow(body,T("android.tempo_bpm"),"",()=>EditTempo());
  ActionRow(body,T("android.connect_instrument"),T("android.connect_instrument_hint"),()=>Navigate("help:setup"));
 }
 void BuildRecordings(LinearLayout body){
  body.AddView(Text(T("android.recordings_intro")),Space(8));var card=Card(body);patternCount=Info(card,T("android.pattern_notes"));recordingState=Info(card,T("android.recording"));backupState=Text("",secondary:true);card.AddView(backupState,Space(8));
  share=Button(T("android.share_latest_midi"),ShareMidi,icon:Resource.Drawable.ic_share);body.AddView(share,Space(16));
  body.AddView(Text(T("android.recordings_location"),secondary:true),Space(8));newPattern=Button(T("android.new_pattern"),ConfirmNewPattern,outlined:true);body.AddView(newPattern,Space(24));ActionRow(body,T("android.recording_help"),T("android.recording_help_hint"),()=>Navigate("help:patterns"));
 }
 void BuildSettings(LinearLayout body){
  ActionRow(body,UiLanguage.SelectorLabel,LanguageName(),ChooseLanguage);
  Section(body,T("android.controller"));dim=Switch(body,T("android.dim_oled"),value=>Service(s=>s.SetDim(value)));velocityValue=ActionRow(body,T("android.fixed_velocity"),"",()=>EditVelocity());
  padColorValue=ActionRow(body,T("ui.pad_color"),"",ChoosePadColor);
  Section(body,T("android.midi"));channelValue=ActionRow(body,T("android.midi_channel"),"",ChooseChannel);aftertouchValue=ActionRow(body,T("ui.aftertouch"),"",ChooseAftertouch);clockValue=ActionRow(body,T("android.clock_source"),"",ChooseClock);
  arpLengthValue=ActionRow(body,T("ui.keyboard_arp_fixed_length"),"",ChooseArpLength);body.AddView(Text(T("ui.keyboard_arp_length_hint"),secondary:true),Space(6));
  body.AddView(Text(T("android.external_clock_hint"),secondary:true),Space(6));
  ActionRow(body,T("ui.sound_help"),T("android.read_guide"),()=>Navigate("help:sound"));
  ActionRow(body,T("android.clock_help"),T("android.clock_help_hint"),()=>Navigate("help:clock"));
 }
 void BuildAbout(LinearLayout body){
  var image=new ImageView(this){ImportantForAccessibility=ImportantForAccessibility.No};image.SetImageResource(Resource.Mipmap.ic_launcher);body.AddView(image,new LinearLayout.LayoutParams(Dp(88),Dp(88)){Gravity=GravityFlags.CenterHorizontal,TopMargin=Dp(16)});
  body.AddView(Text("Deluxe Mikro Manager",Resource.Style.TextAppearance_Material3_HeadlineSmall),Space(16));body.AddView(Text(T("android.android_beta"),secondary:true),Space(4));Info(body,T("android.version"),BuildIdentity.Version);Info(body,T("android.build"),BuildIdentity.Id);Info(body,T("android.publisher"),"Accelerator Deluxe");
  ActionRow(body,T("android.licenses_and_notices"),T("android.licenses_hint"),()=>Navigate("licenses"));ActionRow(body,T("android.diagnostics"),T("android.diagnostics_hint"),()=>Navigate("diagnostics"));
  ActionRow(body,T("android.support"),"acceleratordeluxe@gmail.com",()=>OpenLink("mailto:acceleratordeluxe@gmail.com"));
 }
 void BuildDiagnostics(LinearLayout body){body.AddView(Text(T("android.diagnostics_intro")),Space(8));details=Text("",Resource.Style.TextAppearance_Material3_BodySmall);details.SetTextIsSelectable(true);body.AddView(details,Space(16));checkMidi=Button(T("android.check_midi"),()=>Service(s=>s.RunDiagnostics()),outlined:true);body.AddView(checkMidi,Space(16));body.AddView(Text(T("android.midi_check_hint"),secondary:true),Space(8));}
 void Refresh(){
  var state=State();bool connected=Flag(state,"usbConnected"),paused=Flag(state,"paused"),ready=connected&&!paused&&Number(state,"midiClients")>0;
  updating=true;try{
   SetText(controllerState,connected?T("android.connected"):T("android.not_connected"));SetText(midiState,Number(state,"midiClients")>0?T("android.connected"):T("android.waiting_for_instrument"));
   SetText(connectionHint,Value(state,"error").Length>0?T("android.connection_attention"):connected?T("android.choose_midi_input"):T("android.connect_hint"));
   if(connect!=null){connect.Visibility=connected?ViewStates.Gone:ViewStates.Visible;disconnect.Visibility=connected?ViewStates.Visible:ViewStates.Gone;connect.Enabled=MikroMidiService.Current!=null;}
   if(pause!=null){pause.Checked=paused;pause.Enabled=connected;}
   SetText(screen,connected?(paused?T("android.manager_paused"):Number(state,"midiClients")==0?T("android.open_instrument_display"):Clean(Value(state,"screen"))):T("android.connect_your_mikro"));
   if(modes!=null)modes.Check(Flag(state,"chords")?chords.Id:Flag(state,"keyboard")?keyboard.Id:pads.Id);
   SetText(modeValue,Flag(state,"chords")?T("android.chords"):Flag(state,"keyboard")?T("android.keyboard"):T("android.pads"));
   foreach(var button in new[]{pads,keyboard,chords})if(button!=null)button.Enabled=MikroMidiService.Current!=null;
   if(arp!=null){arp.Checked=Flag(state,"arp");arp.Enabled=MikroMidiService.Current!=null;}if(step!=null){step.Checked=Flag(state,"step");step.Enabled=ready;}
   if(play!=null){play.Enabled=stopButton.Enabled=record.Enabled=ready;play.Checked=Flag(state,"playing");record.Checked=Flag(state,"recording");}
   SetText(tempoValue,Number(state,"clockSource")==0?F("android.bpm",A("value",Value(state,"tempo"))):Flag(state,"clockAvailable")?F("android.external_bpm",A("value",Value(state,"tempo"))):T("android.waiting_for_clock"));
   SetText(patternCount,Number(state,"notes").ToString());SetText(recordingState,Flag(state,"recording")?T("android.recording_active"):Flag(state,"playing")?T("android.playing"):T("android.stopped"));
   SetText(backupState,Value(state,"backupError").Length>0?T("android.backup_attention"):Value(state,"backupUri").Length>0?T("android.backup_ready"):Number(state,"notes")>0?T("android.backup_saving"):T("android.backup_empty"));
   if(share!=null){share.Enabled=Value(state,"backupUri").Length>0;newPattern.Enabled=Number(state,"notes")>0;}
   if(dim!=null)dim.Checked=Flag(state,"dim");SetText(channelValue,F("android.channel",A("number",Math.Max(1,Number(state,"channel")))));SetText(velocityValue,Math.Max(1,Number(state,"fixedVelocity")).ToString());
   SetText(aftertouchValue,AftertouchNames()[Math.Max(0,Math.Min(2,Number(state,"aftertouch")))]);SetText(clockValue,Number(state,"clockSource")==0?T("android.internal"):T("android.external_midi_clock"));
   SetText(padColorValue,PadColorNames()[Math.Max(0,Math.Min(16,Number(state,"padColor")-1))]);
   SetText(arpLengthValue,Number(state,"arpNoteMilliseconds")==0?T("ui.follow_arp_gate"):F("ui.milliseconds",A("value",Number(state,"arpNoteMilliseconds"))));
   if(details!=null)SetText(details,BuildIdentity.Summary+"\n\n"+F("android.diagnostic_details",A("serial",Value(state,"serial")),A("reports",Value(state,"usbReports")),A("on",Value(state,"noteOn")),A("off",Value(state,"noteOff")),A("errors",Value(state,"midiFailures")),A("engine",Value(state,"sharedEngine")),A("error",Value(state,"error")),A("backup_error",Value(state,"backupError")))+"\n\n"+F("android.midi_check_result",A("result",Value(state,"diagnostics"))));if(checkMidi!=null)checkMidi.Enabled=MikroMidiService.Current!=null;
  }finally{updating=false;}
 }
 Android.Graphics.Color ThemeColor(int attribute)=>new Android.Graphics.Color(MaterialColors.GetColor(this,attribute,0));
 TextView Text(string value,int style=0,bool secondary=false){var text=new TextView(this){Text=value};TextViewCompat.SetTextAppearance(text,style==0?Resource.Style.TextAppearance_Material3_BodyLarge:style);if(secondary)text.SetTextColor(ThemeColor(Resource.Attribute.colorOnSurfaceVariant));return text;}
 void Section(LinearLayout parent,string title){var text=Text(title,Resource.Style.TextAppearance_Material3_TitleMedium);ViewCompat.SetAccessibilityHeading(text,true);parent.AddView(text,Space(24));}
 LinearLayout Card(LinearLayout parent){var card=new MaterialCardView(this);var box=new LinearLayout(this){Orientation=Orientation.Vertical};box.SetPadding(Dp(20),Dp(16),Dp(20),Dp(16));card.AddView(box);parent.AddView(card,Space(12));return box;}
 TextView Info(LinearLayout parent,string title,string value=""){var row=new LinearLayout(this){Orientation=Orientation.Vertical};row.SetPadding(0,Dp(8),0,Dp(8));row.AddView(Text(title,Resource.Style.TextAppearance_Material3_BodyMedium,true));var text=Text(value);row.AddView(text,Space(2));parent.AddView(row,Space(0));return text;}
 TextView ActionRow(LinearLayout parent,string title,string subtitle,Action action){var row=new LinearLayout(this){Orientation=Orientation.Vertical,Clickable=true,Focusable=true};row.SetMinimumHeight(Dp(64));row.SetPadding(Dp(4),Dp(14),Dp(4),Dp(14));var attribute=new Android.Util.TypedValue();Theme.ResolveAttribute(global::Android.Resource.Attribute.SelectableItemBackground,attribute,true);row.SetBackgroundResource(attribute.ResourceId);row.AddView(Text(title));var value=Text(subtitle,Resource.Style.TextAppearance_Material3_BodyMedium,true);row.AddView(value,Space(4));row.Click+=(s,e)=>action();parent.AddView(row,Space(4));return value;}
 MaterialSwitch Switch(LinearLayout parent,string title,Action<bool> action){var toggle=new MaterialSwitch(this){Text=title};TextViewCompat.SetTextAppearance(toggle,Resource.Style.TextAppearance_Material3_BodyLarge);toggle.SetMinimumHeight(Dp(56));toggle.CheckedChange+=(s,e)=>{if(!updating)action(e.IsChecked);};parent.AddView(toggle,Space(4));return toggle;}
 MaterialButton Button(string title,Action action,bool outlined=false,bool text=false,int icon=0){var button=new MaterialButton(this,null,text?Resource.Attribute.dmmTextButtonStyle:outlined?Resource.Attribute.materialButtonOutlinedStyle:Resource.Attribute.materialButtonStyle){Text=title};button.SetAllCaps(false);button.SetMinHeight(Dp(48));if(icon!=0)button.SetIconResource(icon);button.Click+=(s,e)=>{if(!updating)action();};return button;}
 MaterialButton Mode(string title,Action action){var button=Button(title,action,outlined:true);button.Id=View.GenerateViewId();button.Checkable=true;return button;}
 LinearLayout.LayoutParams Space(int top)=>new(-1,-2){TopMargin=Dp(top)};
 static void SetText(TextView text,string value){if(text!=null&&text.Text!=value)text.Text=value;}
 int Dp(int value)=>(int)(value*Resources.DisplayMetrics.Density+.5f);
}
