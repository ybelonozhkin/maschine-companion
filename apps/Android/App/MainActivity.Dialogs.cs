using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Android.Content;
using Android.Text;
using Android.Views;
using Android.Widget;
using DeluxeMikroManager.Localization;
using Google.Android.Material.Dialog;
using Google.Android.Material.TextField;
using Orientation=Android.Widget.Orientation;

namespace DeluxeMikroManager.AndroidApp;

public partial class MainActivity {
 void Message(string title,string message)=>new MaterialAlertDialogBuilder(this).SetTitle(title).SetMessage(message).SetPositiveButton(T("ui.done"),(s,e)=>{}).Show();
 void Choose(string title,string[] values,int selected,Action<int> changed){
  var dialog=new MaterialAlertDialogBuilder(this).SetTitle(title).SetSingleChoiceItems(values,selected,(s,e)=>{changed(e.Which);((Android.Content.IDialogInterface)s).Dismiss();}).SetNegativeButton(T("android.cancel"),(s,e)=>{}).Create();dialog.Show();
 }
 string LanguageName(){foreach(var option in UiLanguage.Choices)if(option.Tag==AndroidText.SelectionTag)return option.Tag==UiLanguage.SystemDefault?T("ui.system_default"):option.NativeName;return T("ui.system_default");}
 void ChooseLanguage(){
  var options=new List<LanguageOption>();
  var available=UiText.AvailableLanguages(UiPlatform.Android);
  foreach(var option in UiLanguage.Choices)
   if(option.Tag==UiLanguage.SystemDefault||available.Contains(option.Tag))options.Add(option);
  var names=new string[options.Count];
  int selected=0;
  for(int i=0;i<options.Count;i++){
   names[i]=options[i].Tag==UiLanguage.SystemDefault?T("ui.system_default"):options[i].NativeName;
   if(options[i].Tag==AndroidText.SelectionTag)selected=i;
  }
  Choose(UiLanguage.SelectorLabel,names,selected,n=>{
   if(options[n].Tag==AndroidText.SelectionTag)return;
   AndroidText.Select(this,options[n].Tag);
   MikroMidiService.Current?.RefreshUiLanguage();
  });
 }
 string[] AftertouchNames()=>new[]{T("ui.off"),T("ui.channel_pressure"),T("android.polyphonic")};
 void ChooseChannel(){var values=new string[16];for(int i=0;i<16;i++)values[i]=F("android.channel",A("number",i+1));Choose(T("android.midi_channel"),values,Math.Max(0,Number(State(),"channel")-1),n=>Service(s=>s.SetChannel(n+1)));}
 void ChooseAftertouch()=>Choose(T("ui.aftertouch"),AftertouchNames(),Number(State(),"aftertouch"),n=>Service(s=>s.SetAftertouch((AftertouchMode)n)));
 string[] PadColorNames(){var keys=new[]{"red","orange","amber","gold","yellow","lime","green","mint","cyan","azure","blue","indigo","violet","purple","magenta","pink","white"};var names=new string[keys.Length];for(int i=0;i<keys.Length;i++){string key="ui.pad_color_"+keys[i];names[i]=T(key);}return names;}
 void ChoosePadColor()=>Choose(T("ui.pad_color"),PadColorNames(),Math.Max(0,Number(State(),"padColor")-1),n=>Service(s=>s.SetPadColor(n+1)));
 void ChooseArpLength()=>Choose(T("ui.keyboard_arp_fixed_length"),new[]{T("ui.follow_arp_gate"),T("ui.note_length_ms")},Number(State(),"arpNoteMilliseconds")>0?1:0,n=>{if(n==0){Service(s=>s.SetArpNoteLength(0));return;}NumberDialog(T("ui.note_length_ms"),Math.Max(1,Number(State(),"arpNoteMilliseconds")==0?250:Number(State(),"arpNoteMilliseconds")).ToString(CultureInfo.InvariantCulture),1,2000,false,value=>Service(s=>s.SetArpNoteLength((int)value)));});
 void ChooseClock()=>Choose(T("android.clock_source"),new[]{T("android.internal"),T("android.external_midi_clock")},Number(State(),"clockSource"),n=>Service(s=>s.SetClockSource((MidiClockSource)n)));
 void ChooseMode()=>Choose(T("android.playing_mode"),new[]{T("android.pads"),T("android.keyboard"),T("android.chords")},Flag(State(),"chords")?2:Flag(State(),"keyboard")?1:0,n=>Service(s=>{if(n==2)s.SetChords();else s.SetKeyboard(n==1);}));
 void EditTempo(){if(Number(State(),"clockSource")!=0){ChooseClock();return;}NumberDialog(T("android.tempo_bpm"),Value(State(),"tempo"),20,999,true,value=>Service(s=>s.SetTempo(value)));}
 void EditVelocity()=>NumberDialog(T("android.fixed_velocity"),Value(State(),"fixedVelocity"),1,127,false,value=>Service(s=>s.SetFixedVelocity((int)value)));
 void NumberDialog(string title,string current,int minimum,int maximum,bool decimals,Action<double> save){
  var box=new LinearLayout(this){Orientation=Orientation.Vertical};box.SetPadding(Dp(24),Dp(8),Dp(24),0);
  var field=new TextInputLayout(this,null,Resource.Attribute.textInputOutlinedStyle){Hint=title};var edit=new TextInputEditText(field.Context){InputType=InputTypes.ClassNumber|(decimals?InputTypes.NumberFlagDecimal:0),Text=current};edit.SetSingleLine(true);edit.SetSelectAllOnFocus(true);field.AddView(edit,new LinearLayout.LayoutParams(-1,-2));box.AddView(field);
  var dialog=new MaterialAlertDialogBuilder(this).SetTitle(title).SetView(box).SetPositiveButton(T("android.save"),(s,e)=>{}).SetNegativeButton(T("android.cancel"),(s,e)=>{}).Create();dialog.Show();
  dialog.GetButton(-1).SetOnClickListener(new Click(()=>{bool valid=double.TryParse(edit.Text,NumberStyles.Float,CultureInfo.CurrentCulture,out double value)||double.TryParse(edit.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out value);if(!valid||double.IsNaN(value)||double.IsInfinity(value)||value<minimum||value>maximum||!decimals&&value!=Math.Truncate(value)){field.Error=F("android.value_range",A("min",minimum),A("max",maximum));return;}save(value);dialog.Dismiss();}));
 }
 sealed class Click : Java.Lang.Object,View.IOnClickListener {readonly Action action;public Click(Action value){action=value;}public void OnClick(View view)=>action();}
 void ConfirmNewPattern()=>new MaterialAlertDialogBuilder(this).SetTitle(T("android.new_pattern")).SetMessage(T("android.new_pattern_confirm")).SetPositiveButton(T("android.start_new_pattern"),(s,e)=>Service(service=>service.ResetPattern())).SetNegativeButton(T("android.cancel"),(s,e)=>{}).Show();
 void ShareMidi(){string value=MikroMidiService.Current?.LatestBackupUri;if(string.IsNullOrEmpty(value))return;var intent=new Intent(Intent.ActionSend);intent.SetType("audio/midi");intent.PutExtra(Intent.ExtraStream,global::Android.Net.Uri.Parse(value));intent.AddFlags(ActivityFlags.GrantReadUriPermission);StartActivity(Intent.CreateChooser(intent,T("android.share_latest_midi")));}
 void ConnectController(){var preferences=GetSharedPreferences("app",FileCreationMode.Private);if(OperatingSystem.IsAndroidVersionAtLeast(33)&&CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications)!=global::Android.Content.PM.Permission.Granted&&!preferences.GetBoolean("notifications_prompted",false)){preferences.Edit().PutBoolean("notifications_prompted",true).Apply();connectAfterPermission=true;RequestPermissions(new[]{global::Android.Manifest.Permission.PostNotifications},5);return;}Service(s=>s.ConnectFromActivity());}
 public override void OnRequestPermissionsResult(int requestCode,string[] permissions,global::Android.Content.PM.Permission[] grantResults){base.OnRequestPermissionsResult(requestCode,permissions,grantResults);if(requestCode==5&&connectAfterPermission){connectAfterPermission=false;Service(s=>s.ConnectFromActivity());}}
 void OpenLink(string uri){try{StartActivity(new Intent(Intent.ActionView,global::Android.Net.Uri.Parse(uri)));}catch(ActivityNotFoundException){Message(T("android.support"),"acceleratordeluxe@gmail.com");}}
 void BuildHelp(LinearLayout body){foreach(string id in new[]{"setup","playing","patterns","sound","clock"})if(UiHelp.TryRead(id,AndroidText.Current,out var topic)){string target=id;ActionRow(body,topic.Title,T("android.read_guide"),()=>Navigate("help:"+target));}}
 void BuildHelpTopic(LinearLayout body,string id){if(UiHelp.TryRead(id,AndroidText.Current,out var topic)){var text=Text(topic.Text);text.SetTextIsSelectable(true);body.AddView(text,Space(8));}}
 static readonly Dictionary<string,(string File,string Key)> LicenseFiles=new(){
  {"runtime",("dotnet-android-MIT.txt","android.license_runtime")},{"runtime-notices",("dotnet-android-THIRD-PARTY-NOTICES.txt","android.license_runtime_notices")},{"font",("helvetica-x11-LICENSE.txt","android.license_font")},{"material",("android-material-NOTICES.txt","android.license_material")},{"icons",("material-icons-Apache-2.0.txt","android.license_icons")},{"additional",("additional-copyright-notices.txt","android.license_additional")}
 };
 void BuildLicenses(LinearLayout body){foreach(string id in LicenseFiles.Keys){string target=id;ActionRow(body,T(LicenseFiles[id].Key),T("android.read_license"),()=>Navigate("license:"+target));}}
 void BuildLicense(LinearLayout body,string id){if(!LicenseFiles.TryGetValue(id,out var entry))return;try{using var reader=new StreamReader(Assets.Open("Notices/LICENSES/"+entry.File));var text=Text(reader.ReadToEnd(),Resource.Style.TextAppearance_Material3_BodyMedium);text.SetTextIsSelectable(true);body.AddView(text,Space(8));}catch(IOException){body.AddView(Text(T("android.license_unavailable")),Space(8));}}
}
