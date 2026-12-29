using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.WinUI.Controls;
using DeluxeMikroManager.Localization;
using DeluxeMikroManager.WindowsShell;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace DeluxeMikroManager.SettingsApp;

sealed partial class SettingsWindow {
 readonly TextBlock liveStatus=Label(""),liveDescription=Label(""),libraryPath=Label("");
 readonly Button installScript=new Button{Content=T("ui.install_or_update_script")};
 readonly AbletonLibraryLocation liveDiscovery=AbletonLibraryDiscovery.Find(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Ableton"));
 string userLibrary="";
 readonly NavigationViewItem pauseShortcut=new NavigationViewItem{Content=T("ui.pause_manager"),Tag="pause-shortcut",SelectsOnInvoked=false,Icon=new SymbolIcon(Symbol.Pause)};
 void CreateNavigation(){
  navigation.IsSettingsVisible=false;
  AddNavigation("controller",T("ui.controller"),Symbol.AllApps);AddNavigation("midi",T("ui.midi"),Symbol.Audio);
  AddNavigation("live",T("ui.ableton_live"),Symbol.Link);AddNavigation("settings",T("ui.start_up"),Symbol.Setting);
  AddNavigation("data",T("ui.data"),Symbol.Folder);AddNavigation("help",T("ui.help"),Symbol.Help);AddNavigation("about",T("ui.about"),Symbol.ContactInfo);
  userLibrary=liveDiscovery.UserLibrary;
 }
 UIElement CreatePageHeader(){return new StackPanel{Margin=new Thickness(0,0,0,22),Children={heading}};}
 void CreateShellPages(){CreateController();CreateMidi();CreateLive();CreateGeneral();CreateData();CreateHelp();CreateAbout();}
 void AddNavigation(string key,string title,Symbol icon){var item=new NavigationViewItem{Content=title,Tag=key,Icon=new SymbolIcon(icon)};Id(item,"Navigate"+key);destinations.Add(key,item);navigation.MenuItems.Add(item);}
 void AddSettingsPage(string key,StackPanel body){var scroll=new ScrollViewer{Content=body,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Id(scroll,key+"Page");AddPage(key,scroll);}
 HyperlinkButton GuideLink(string title,string document){var link=new HyperlinkButton{Content=title,HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,8,0,8)};link.Click+=(s,e)=>ShowGuide(document);return link;}
 void CreateController(){
  Id(controller,"ConnectedController");Id(standby,"ControllerStandby");Id(identify,"IdentifyController");Id(dim,"DimController");Id(wake,"StandbyActionSelector");Id(hold,"PowerHoldSeconds");
  var page=Stack();page.Children.Add(new SettingsCard{Header=T("ui.connected_controller"),Description=controller,Content=identify});
  page.Children.Add(Row(T("ui.controller_standby"),standby));page.Children.Add(Row(T("ui.dim_controller_screen"),dim));
  Id(padColor,"PadColorSelector");Id(blockWhenLocked,"BlockControllerWhenLocked");
  foreach(string key in new[]{"ui.pad_color_red","ui.pad_color_orange","ui.pad_color_amber","ui.pad_color_gold","ui.pad_color_yellow","ui.pad_color_lime","ui.pad_color_green","ui.pad_color_mint","ui.pad_color_cyan","ui.pad_color_azure","ui.pad_color_blue","ui.pad_color_indigo","ui.pad_color_violet","ui.pad_color_purple","ui.pad_color_magenta","ui.pad_color_pink","ui.pad_color_white"})padColor.Items.Add(T(key));
  page.Children.Add(Row(T("ui.pad_color"),padColor));
  page.Children.Add(Row(T("windows.block_controller_when_locked"),blockWhenLocked));

  wake.Items.Add(T("ui.activate_controller"));wake.Items.Add(T("ui.open_selected_app"));
  var buttonOptions=Stack();Id(buttonOptions,"MaschineButtonOptions");buttonOptions.Children.Add(Label(T("ui.maschine_button"),16,true));
  buttonOptions.Children.Add(Row(T("ui.hold_action"),wake));buttonOptions.Children.Add(Row(T("ui.hold_time_seconds"),hold));buttonOptions.Children.Add(Row(T("ui.app_to_open"),launcher));page.Children.Add(buttonOptions);
  page.Children.Add(GuideLink(T("ui.sound_help"),"help:sound"));
  page.Children.Add(GuideLink(T("ui.controller_buttons"),"basic/README.md"));AddSettingsPage("controller",page);
 }
 void CreateMidi(){
  Id(channel,"MidiChannel");Id(pressure,"AftertouchSelector");pressure.Items.Add(T("ui.off"));pressure.Items.Add(T("ui.channel_pressure"));pressure.Items.Add(T("ui.polyphonic_pressure"));
  var page=Stack();page.Children.Add(Label(T("ui.choose_deluxe_mikro_manager_as_the_midi_input_in")));page.Children.Add(Row(T("ui.midi_channel"),channel));page.Children.Add(Row(T("ui.aftertouch"),pressure));
  Id(arpFixedLength,"FixedKeyboardArpLength");Id(arpLength,"KeyboardArpMilliseconds");
  page.Children.Add(Row(T("ui.keyboard_arp_fixed_length"),arpFixedLength));page.Children.Add(Row(T("ui.note_length_ms"),arpLength));
  page.Children.Add(Label(T("ui.keyboard_arp_length_hint")));
  page.Children.Add(GuideLink(T("ui.sound_help"),"help:sound"));
  page.Children.Add(GuideLink(T("ui.playing_instruments"),"help:playing"));AddSettingsPage("midi",page);
 }
 void CreateLive(){
  Id(autoLive,"AutomaticallyConnectLive");Id(liveStatus,"LiveDetectionStatus");Id(libraryPath,"LiveUserLibrary");Id(installScript,"InstallLiveIntegration");
  var page=Stack();page.Children.Add(new SettingsCard{Header=liveStatus,Description=liveDescription});
  page.Children.Add(Row(T("ui.automatically_connect_to_ableton_live"),autoLive));
  var choose=Action(T("ui.choose_user_library"),async()=>await ChooseLibrary());Id(choose,"ChooseLiveLibrary");
  page.Children.Add(new SettingsCard{Header=T("ui.ableton_user_library"),Description=libraryPath,Content=choose});
  installScript.Click+=async(s,e)=>await InstallLive();page.Children.Add(new SettingsCard{Header=T("ui.control_surface_script"),Description=T("ui.install_the_script_in_the_selected_user_library"),Content=installScript});
  page.Children.Add(GuideLink(T("ui.setup_steps"),"GETTING-STARTED.md"));page.Children.Add(GuideLink(T("ui.using_ableton_live"),"integrations/ableton/README.md"));AddSettingsPage("live",page);
 }
 void CreateGeneral(){Id(startup,"StartWithWindows");var page=Stack();page.Children.Add(Row(T("windows.start_with_windows"),startup));AddSettingsPage("settings",page);}
 void CreateData(){
  var page=Stack();page.Children.Add(new SettingsCard{Header=T("ui.midi_recordings"),Description=T("ui.automatic_midi_backups_of_your_patterns"),Content=CommandButton(T("ui.open_folder"),SettingsCommand.Recordings)});
  page.Children.Add(GuideLink(T("help.patterns.title"),"help:patterns"));
  page.Children.Add(new SettingsCard{Header=T("ui.logs"),Description=T("ui.troubleshooting_records_and_the_current_connection_report"),Content=LogActions()});
  page.Children.Add(new SettingsCard{Header=T("ui.settings_folder"),Description=T("windows.preferences_for_your_windows_account"),Content=CommandButton(T("ui.open_folder"),SettingsCommand.SettingsFolder)});
  page.Children.Add(new SettingsCard{Header=T("ui.previous_settings"),Description=T("ui.bring_preferences_from_an_earlier_installation"),Content=Action(T("ui.import"),async()=>await Import())});AddSettingsPage("data",page);
 }
 void CreateHelp(){
  foreach(var item in new[]{(T("ui.quick_start"),"help:setup"),(T("ui.playing_instruments"),"help:playing"),(T("ui.using_ableton_live"),"integrations/ableton/README.md")}){
   string document=item.Item2;helpHome.Children.Add(new SettingsCard{Header=item.Item1,Content=Action(T("ui.read"),()=>ShowGuide(document))});
  }
  foreach(var topic in new[]{("help.sound.title","sound"),("help.patterns.title","patterns")}){string document="help:"+topic.Item2;helpHome.Children.Add(new SettingsCard{Header=T(topic.Item1),Content=Action(T("ui.read"),()=>ShowGuide(document))});}
  helpHome.Children.Add(new SettingsCard{Header=T("help.clock.title"),Content=Action(T("ui.read"),()=>ShowGuide("help:clock"))});
  var help=new Grid();help.Children.Add(helpHome);help.Children.Add(guideHost);guideHost.Visibility=Visibility.Collapsed;AddPage("help",new ScrollViewer{Content=help,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 }
 void CreateAbout(){
  var page=Stack();page.Children.Add(Label(T("ui.deluxe_mikro_manager"),24,true));page.Children.Add(version);page.Children.Add(Label(T("ui.accelerator_deluxe")));page.Children.Add(Label(T("ui.independent_software_for_maschine_mikro_mk3")));
  page.Children.Add(new SettingsCard{Header=T("ui.privacy"),Content=Action(T("ui.read"),()=>ShowGuide("PRIVACY.md"))});page.Children.Add(new SettingsCard{Header=T("ui.licenses"),Content=Action(T("ui.read"),()=>ShowGuide("THIRD-PARTY-NOTICES.md"))});AddSettingsPage("about",page);
 }
 void CreateLanguage(){
  Id(language,"LanguageSelector");Id(pause,"PauseManager");pause.MinWidth=0;pause.Width=40;
  var footer=new StackPanel{Spacing=8,Margin=new Thickness(16,12,16,16)};
  var pauseRow=new Grid{ColumnSpacing=8};pauseRow.ColumnDefinitions.Add(new ColumnDefinition());pauseRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});var pauseLabel=Label(T("ui.pause_manager"));pauseLabel.VerticalAlignment=VerticalAlignment.Center;pauseRow.Children.Add(pauseLabel);Grid.SetColumn(pause,1);pauseRow.Children.Add(pause);Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(pause,T("ui.pause_manager"));footer.Children.Add(pauseRow);
  footer.Children.Add(new Border{Height=1,Background=(Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["DividerStrokeColorDefaultBrush"],Margin=new Thickness(0,4,0,4)});
  footer.Children.Add(Label(UiLanguage.SelectorLabel));language.MinWidth=0;language.HorizontalAlignment=HorizontalAlignment.Stretch;footer.Children.Add(language);languagePane=footer;navigation.PaneFooter=footer;
  foreach(var option in UiLanguage.Choices)if(option.Tag==UiLanguage.SystemDefault||UiText.AvailableLanguages(UiPlatform.Windows).Contains(option.Tag))language.Items.Add(new ComboBoxItem{Content=option.Tag==UiLanguage.SystemDefault?T("ui.system_default"):option.NativeName,Tag=option.Tag});
  navigation.FooterMenuItems.Add(pauseShortcut);
  navigation.PaneOpening+=(s,e)=>pauseShortcut.Visibility=Visibility.Collapsed;navigation.PaneClosing+=(s,e)=>pauseShortcut.Visibility=Visibility.Visible;pauseShortcut.Visibility=navigation.IsPaneOpen?Visibility.Collapsed:Visibility.Visible;
 }
 partial void ApplyExtraState(){
  liveStatus.Text=T("ui.live_setup_title");
  liveDescription.Text=T("ui.live_setup_hint");
  libraryPath.Text=userLibrary.Length>0?userLibrary:T("ui.choose_your_user_library_to_install_the_script");
  installScript.IsEnabled=Directory.Exists(userLibrary);
 }
 partial void HandleExtraNavigation(string target,ref bool handled){
  if(target=="pause-shortcut"){handled=true;_=Send(SettingsCommand.Pause,(!(state?.Paused??false)).ToString());}
  if(target=="language"){handled=true;navigation.IsPaneOpen=true;DispatcherQueue.TryEnqueue(()=>{language.Focus(FocusState.Programmatic);language.IsDropDownOpen=true;});}
 }
}
