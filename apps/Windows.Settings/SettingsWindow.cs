using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using DeluxeMikroManager.Localization;
using DeluxeMikroManager.WindowsShell;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;
using Windows.UI;
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Text;

namespace DeluxeMikroManager.SettingsApp;

sealed partial class SettingsWindow : Window {
 static string T(string key)=>SettingsApplication.Texts.Get(key);
 static string F(string key,params TextArgument[] args)=>SettingsApplication.Texts.Format(key,args);
 static TextArgument A(string key,object value)=>new TextArgument(key,value);
 readonly SettingsClient client;readonly string assets;readonly DispatcherTimer timer=new DispatcherTimer();
 readonly Grid root=new Grid();readonly NavigationView navigation=new NavigationView();readonly Grid content=new Grid();
 readonly NavigationViewItem languageShortcut=new NavigationViewItem{Content=T("ui.language"),Tag="language",Icon=new FontIcon{Glyph="\uE774"}};FrameworkElement languagePane;
 readonly Dictionary<string,FrameworkElement> pages=new();readonly Dictionary<string,NavigationViewItem> destinations=new();string activePage="controller";readonly HashSet<ComboBox> openLists=new();
 readonly TextBlock heading=new TextBlock{FontSize=28,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
 readonly InfoBar attention=new InfoBar{IsOpen=false,IsClosable=false,Severity=InfoBarSeverity.Warning,Margin=new Thickness(0,0,0,16)};
 readonly TextBlock controller=new TextBlock{Text=T("ui.not_connected"),TextWrapping=TextWrapping.Wrap,IsTextSelectionEnabled=true};
 readonly ToggleSwitch standby=new ToggleSwitch{OnContent="",OffContent=""},pause=new ToggleSwitch{OnContent="",OffContent=""};
 readonly Button identify=new Button{Content=T("ui.identify_controller")},recovery=new Button();
 readonly ToggleSwitch dim=new ToggleSwitch{OnContent="",OffContent=""},autoLive=new ToggleSwitch{OnContent="",OffContent=""},startup=new ToggleSwitch{OnContent="",OffContent=""};
 readonly ToggleSwitch blockWhenLocked=new ToggleSwitch{OnContent="",OffContent=""},arpFixedLength=new ToggleSwitch{OnContent="",OffContent=""};
 readonly ComboBox padColor=new ComboBox{Width=180};
 readonly NumberBox arpLength=new NumberBox{Minimum=1,Maximum=2000,SmallChange=10,LargeChange=50,SpinButtonPlacementMode=NumberBoxSpinButtonPlacementMode.Inline,Width=132};
 readonly NumberBox channel=new NumberBox{Minimum=1,Maximum=16,SpinButtonPlacementMode=NumberBoxSpinButtonPlacementMode.Inline,Width=116};
 readonly NumberBox hold=new NumberBox{Minimum=.2,Maximum=10,SmallChange=.05,LargeChange=.1,SpinButtonPlacementMode=NumberBoxSpinButtonPlacementMode.Inline,Width=116};
 readonly RadioButtons pressure=new RadioButtons{MaxColumns=3},wake=new RadioButtons{MaxColumns=1,MinHeight=80};readonly ComboBox language=new ComboBox();
 readonly Button launcher=new Button{Content=T("ui.choose_app"),MaxWidth=260};
 readonly TextBlock version=new TextBlock{TextWrapping=TextWrapping.Wrap,IsTextSelectionEnabled=true};readonly StackPanel helpHome=new StackPanel{Spacing=12},guideHost=new StackPanel{Spacing=12};
 SettingsState state;Process managerProcess;bool applying,refreshing,closed,managerClosing,languageReopening;int commandsPending;string commandError="";int navigationRevision=-1;int failures;
 readonly Windows.UI.ViewManagement.UISettings themeSettings=new();
 readonly string initialPage,initialDocument;readonly bool restoreOnConnect;
 public SettingsWindow(string pipe,string assetRoot,string page,string document="",bool restoreOnConnect=false){
  initialPage=page;initialDocument=document;this.restoreOnConnect=restoreOnConnect;
  client=new SettingsClient(pipe);assets=assetRoot;Title=T("ui.deluxe_mikro_manager");SystemBackdrop=new MicaBackdrop();
  var area=Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id,Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
  int width=Math.Min(1080,area.Width-40),height=Math.Min(960,area.Height-60);AppWindow.MoveAndResize(new RectInt32(area.X+(area.Width-width)/2,area.Y+(area.Height-height)/2,width,height));
  if(AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter){presenter.PreferredMinimumWidth=760;presenter.PreferredMinimumHeight=640;}
  try{AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory,"Assets","App.ico"));}catch{}
  root.Style=(Style)Application.Current.Resources["PageSurface"];root.Children.Add(navigation);Content=root;
  navigation.IsSettingsVisible=true;navigation.IsBackButtonVisible=NavigationViewBackButtonVisible.Collapsed;navigation.PaneDisplayMode=NavigationViewPaneDisplayMode.Left;navigation.OpenPaneLength=200;
  navigation.PaneDisplayMode=NavigationViewPaneDisplayMode.Auto;navigation.CompactModeThresholdWidth=680;navigation.ExpandedModeThresholdWidth=920;
  navigation.IsPaneToggleButtonVisible=true;navigation.IsPaneOpen=true;navigation.Content=content;
  CreateNavigation();
  navigation.ItemInvoked+=(s,e)=>{if(e.IsSettingsInvoked)Navigate("settings");else if(e.InvokedItemContainer is NavigationViewItem item)Navigate((string)item.Tag);};
  content.Margin=new Thickness(32,20,32,24);content.MaxWidth=1000;content.HorizontalAlignment=HorizontalAlignment.Stretch;
  content.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});content.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});content.RowDefinitions.Add(new RowDefinition());
  content.Children.Add(CreatePageHeader());Grid.SetRow(attention,1);content.Children.Add(attention);
  attention.ActionButton=recovery;recovery.Click+=async(s,e)=>await Recover();attention.CloseButtonClick+=(s,e)=>commandError="";
  CreateShellPages();CreateLanguage();WireControls();Navigate(page);
  navigation.FooterMenuItems.Add(languageShortcut);navigation.PaneOpening+=(s,e)=>LanguagePane(true);navigation.PaneClosing+=(s,e)=>LanguagePane(false);LanguagePane(navigation.IsPaneOpen);
  timer.Interval=TimeSpan.FromMilliseconds(500);timer.Tick+=async(s,e)=>await Refresh();
  root.Loaded+=async(s,e)=>{SizeForDisplay();UpdateTheme();await Refresh();if(closed||languageReopening)return;timer.Start();if(SettingsApplication.Option("--smoke-dir").Length>0)await RunSmoke(SettingsApplication.Option("--smoke-dir"));};
  themeSettings.ColorValuesChanged+=ThemeChanged;
  Closed+=(s,e)=>{closed=true;timer.Stop();themeSettings.ColorValuesChanged-=ThemeChanged;managerProcess?.Dispose();};
  if(int.TryParse(SettingsApplication.Option("--manager-pid"),out int managerPid)&&managerPid>0)WatchManager(managerPid,true);
 }
 void SizeForDisplay(){var area=Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id,Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;double scale=root.XamlRoot.RasterizationScale;int width=Math.Min((int)(1080*scale),area.Width-40),height=Math.Min((int)(960*scale),area.Height-60);if(AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter p){p.PreferredMinimumWidth=Math.Min((int)(760*scale),width);p.PreferredMinimumHeight=Math.Min((int)(640*scale),height);}AppWindow.MoveAndResize(new RectInt32(area.X+(area.Width-width)/2,area.Y+(area.Height-height)/2,width,height));}
 void ThemeChanged(Windows.UI.ViewManagement.UISettings sender,object args){DispatcherQueue.TryEnqueue(UpdateTheme);}
 void UpdateTheme(){Color color=themeSettings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Background);root.RequestedTheme=color.R+color.G+color.B<384?ElementTheme.Dark:ElementTheme.Light;}
 static void Id(DependencyObject target,string value){AutomationProperties.SetAutomationId(target,value);}
 static TextBlock Label(string text,int size=14,bool strong=false){return new TextBlock{Text=text,FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap};}
 static TextBox ReadOnlyText(string text){return new TextBox{AcceptsReturn=true,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Text=text};}
 void LanguagePane(bool expanded){languagePane.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;languageShortcut.Visibility=expanded?Visibility.Collapsed:Visibility.Visible;}
 static SettingsCard Row(string title,FrameworkElement control){AutomationProperties.SetName(control,title);return new SettingsCard{Header=title,Content=control};}
 static Button Action(string text,Action callback){var button=new Button{Content=text};button.Click+=(s,e)=>callback();return button;}
 Button CommandButton(string text,SettingsCommand command){var button=new Button{Content=text};button.Click+=async(s,e)=>await Send(command);return button;}
 static StackPanel Stack(){return new StackPanel{Spacing=12};}
 void AddPage(string key,FrameworkElement page){pages.Add(key,page);Grid.SetRow(page,2);content.Children.Add(page);}
 void Navigate(string target){
  bool handled=false;HandleExtraNavigation(target,ref handled);if(handled)return;
  if(target=="language"){navigation.IsPaneOpen=true;DispatcherQueue.TryEnqueue(()=>language.Focus(FocusState.Programmatic));return;}
  if(target=="overview")target="controller";
  if(!pages.ContainsKey(target))target="controller";
  if(!openingGuide){guideHistory.Clear();currentGuide="";}
  activePage=target;
  foreach(var page in pages)page.Value.Visibility=page.Key==target?Visibility.Visible:Visibility.Collapsed;
  heading.Text=destinations.TryGetValue(target,out var destination)?destination.Content.ToString():T("ui.settings");
  navigation.SelectedItem=destination??navigation.SettingsItem;
  if(target=="help"){guideHost.Visibility=Visibility.Collapsed;helpHome.Visibility=Visibility.Visible;}
 }
 async Task Refresh(){if(closed||refreshing||commandsPending>0||managerClosing)return;refreshing=true;try{var response=await client.Send();if(closed||commandsPending>0)return;failures=0;if(response.State!=null)Apply(response.State);}catch{if(closed)return;if(commandError.Length==0){attention.IsOpen=true;attention.IsClosable=false;attention.Severity=InfoBarSeverity.Informational;attention.Title=T("ui.connecting_to_deluxe_mikro_manager");attention.Message=T("ui.manager_reconnects");recovery.Visibility=Visibility.Collapsed;}
   if(++failures>=3&&state!=null){try{if(Process.GetProcessById(state.ManagerPid).HasExited)Close();}catch(ArgumentException){Close();}}
  }finally{refreshing=false;}}
 void Apply(SettingsState value){
  if(managerProcess==null&&value.ManagerPid>0)WatchManager(value.ManagerPid);
  if(SettingsApplication.SelectLanguage(value.Language)){languageReopening=true;timer.Stop();DispatcherQueue.TryEnqueue(()=>SettingsApplication.Reopen(activePage,currentGuide));return;}
  state=value;applying=true;try{
   root.FlowDirection=SettingsApplication.Texts.IsRightToLeft?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
   controller.Text=value.ConnectedController;standby.IsOn=value.Standby;standby.IsEnabled=value.CanStandby;pause.IsOn=value.Paused;dim.IsOn=value.Dim;autoLive.IsOn=value.AutoLive;startup.IsOn=value.Startup;startup.IsEnabled=value.StartupAvailable;identify.IsEnabled=value.CanIdentify;
   blockWhenLocked.IsOn=value.BlockWhenLocked;arpFixedLength.IsOn=value.KeyboardArpNoteMilliseconds>0;
   if(!openLists.Contains(padColor))padColor.SelectedIndex=value.PadColor-1;padColor.IsEnabled=value.ControllerAvailable;
   arpFixedLength.IsEnabled=value.ControllerAvailable;arpLength.IsEnabled=value.ControllerAvailable&&arpFixedLength.IsOn;
   if(!ContainsFocus(arpLength))arpLength.Value=value.KeyboardArpNoteMilliseconds>0?value.KeyboardArpNoteMilliseconds:250;
   channel.IsEnabled=pressure.IsEnabled=value.ControllerAvailable;if(!ContainsFocus(channel))channel.Value=value.Channel;
   if(!ContainsFocus(hold))hold.Value=value.HoldMilliseconds/1000.0;
   pressure.SelectedIndex=value.Aftertouch;wake.SelectedIndex=value.WakeAction;
   if(!openLists.Contains(language)){string selectedLanguage=value.Language==UiLanguage.SystemDefault?UiLanguage.SystemDefault:SettingsApplication.Texts.Language.ContentTag;ComboBoxItem found=null;foreach(ComboBoxItem item in language.Items)if((string)item.Tag==selectedLanguage)found=item;if(found==null)found=(ComboBoxItem)language.Items[0];language.SelectedItem=found;}
   launcher.Content=File.Exists(value.Launcher)?Path.GetFileNameWithoutExtension(value.Launcher)+"…":T("ui.choose_app");version.Text=F("ui.version",A("version",value.Version))+"\n"+F("ui.build_identity",A("build",value.Build),A("channel",value.BuildChannel));launcher.IsEnabled=value.WakeAction==1;
   attention.IsOpen=commandError.Length>0||value.NeedsAttention;attention.IsClosable=commandError.Length>0;attention.Severity=commandError.Length>0?InfoBarSeverity.Error:InfoBarSeverity.Warning;attention.Title=commandError.Length>0?T("ui.setting_needs_attention"):value.AttentionTitle;attention.Message=commandError.Length>0?commandError:value.AttentionMessage;recovery.Visibility=commandError.Length==0&&value.NeedsAttention&&value.Recovery!="None"?Visibility.Visible:Visibility.Collapsed;
   recovery.Content=value.Recovery=="RetryController"?T("ui.reconnect_controller"):value.Recovery=="MidiRequirements"?T("windows.windows_update"):value.Recovery=="Diagnostics"?T("ui.view_diagnostic_report"):T("ui.retry_midi");ApplyExtraState();
  }finally{applying=false;}
  if(navigationRevision!=value.NavigationRevision){bool restoring=restoreOnConnect&&navigationRevision<0;navigationRevision=value.NavigationRevision;Navigate(restoring?initialPage:value.Page);string document=restoring?initialDocument:value.Document;if(document.Length>0)ShowGuide(document);if(restoring)RestoreGuideHistory();Activate();}
 }
 partial void ApplyExtraState();
 partial void HandleExtraNavigation(string target,ref bool handled);
 void WatchManager(int pid,bool required=false){try{managerProcess=Process.GetProcessById(pid);managerProcess.Exited+=(s,e)=>DispatcherQueue.TryEnqueue(()=>{if(!managerClosing&&!closed)Close();});managerProcess.EnableRaisingEvents=true;if(managerProcess.HasExited)DispatcherQueue.TryEnqueue(()=>{if(!closed)Close();});}catch{managerProcess?.Dispose();managerProcess=null;if(required)DispatcherQueue.TryEnqueue(()=>{if(!closed)Close();});}}
 void WireControls(){
  blockWhenLocked.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.BlockWhenLocked,blockWhenLocked.IsOn.ToString());};
  arpFixedLength.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.KeyboardArpNoteLength,arpFixedLength.IsOn?"250":"0");};
  arpLength.ValueChanged+=async(s,e)=>{if(!applying&&state!=null&&arpFixedLength.IsOn&&!double.IsNaN(arpLength.Value)&&((int)arpLength.Value!=state.KeyboardArpNoteMilliseconds||commandsPending>0))await Send(SettingsCommand.KeyboardArpNoteLength,((int)arpLength.Value).ToString(CultureInfo.InvariantCulture));};
  Commit(padColor,async()=>{if(state!=null&&padColor.SelectedIndex>=0&&padColor.SelectedIndex+1!=state.PadColor)await Send(SettingsCommand.PadColor,(padColor.SelectedIndex+1).ToString(CultureInfo.InvariantCulture));});
  standby.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.Standby,standby.IsOn.ToString());};pause.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.Pause,pause.IsOn.ToString());};
  dim.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.Dim,dim.IsOn.ToString());};autoLive.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.AutoLive,autoLive.IsOn.ToString());};startup.Toggled+=async(s,e)=>{if(!applying)await Send(SettingsCommand.Startup,startup.IsOn.ToString());};
  channel.ValueChanged+=async(s,e)=>{if(!applying&&state!=null&&!double.IsNaN(channel.Value)&&((int)channel.Value!=state.Channel||commandsPending>0))await Send(SettingsCommand.Channel,((int)channel.Value).ToString(CultureInfo.InvariantCulture));};hold.ValueChanged+=async(s,e)=>{if(!applying&&state!=null&&!double.IsNaN(hold.Value)&&((int)Math.Round(hold.Value*1000)!=state.HoldMilliseconds||commandsPending>0))await Send(SettingsCommand.HoldMilliseconds,((int)Math.Round(hold.Value*1000)).ToString(CultureInfo.InvariantCulture));};
  pressure.SelectionChanged+=async(s,e)=>{if(!applying&&state!=null&&pressure.SelectedIndex>=0&&(pressure.SelectedIndex!=state.Aftertouch||commandsPending>0))await Send(SettingsCommand.Aftertouch,pressure.SelectedIndex.ToString(CultureInfo.InvariantCulture));};wake.SelectionChanged+=async(s,e)=>{if(!applying&&state!=null&&wake.SelectedIndex>=0&&(wake.SelectedIndex!=state.WakeAction||commandsPending>0))await Send(SettingsCommand.WakeAction,wake.SelectedIndex.ToString(CultureInfo.InvariantCulture));};Commit(language,async()=>{if(language.SelectedItem is ComboBoxItem item)await Send(SettingsCommand.Language,(string)item.Tag);});
  identify.Click+=async(s,e)=>await Send(SettingsCommand.Identify);launcher.Click+=async(s,e)=>await ChooseLauncher();
 }
 void Commit(ComboBox box,Func<Task> save){box.DropDownOpened+=(s,e)=>openLists.Add(box);box.DropDownClosed+=async(s,e)=>{openLists.Remove(box);if(!applying)await save();};box.SelectionChanged+=async(s,e)=>{if(!applying&&!openLists.Contains(box)&&box.SelectedIndex>=0)await save();};}
 async Task Send(SettingsCommand command,string value=""){
  if(closed)return;commandsPending++;commandError="";try{var response=await client.Send(command,value);if(closed)return;if(response.State!=null){if(commandsPending==1)Apply(response.State);managerClosing=response.State.ManagerClosing;}
   if(response.Error.Length>0){ShowCommandError(response.Error);if(managerClosing){await Message(T("ui.reopen_deluxe_mikro_manager"),response.Error);Close();}}
   else if(command==SettingsCommand.Quit){managerClosing=true;Close();}
   else if(response.Message.Length>0){managerClosing=command==SettingsCommand.Import;await Message(T("ui.deluxe_mikro_manager"),response.Message);if(managerClosing)Close();}
  }catch(Exception error){if(!closed)ShowCommandError(error.Message);}finally{commandsPending--;}
 }
 void ShowCommandError(string message){commandError=message;attention.Title=T("ui.setting_needs_attention");attention.Message=message;attention.Severity=InfoBarSeverity.Error;attention.IsClosable=true;attention.IsOpen=true;recovery.Visibility=Visibility.Collapsed;}
 async Task Recover(){if(state==null)return;if(state.Recovery=="MidiRequirements")await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:windowsupdate"));else if(state.Recovery=="Diagnostics")await ShowDetails();else await Send(state.Recovery=="RetryController"?SettingsCommand.ReconnectController:SettingsCommand.RetryMidi);}
 async Task Message(string title,string message){var text=new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,IsTextSelectionEnabled=true};await new ContentDialog{Title=title,Content=new ScrollViewer{Content=text,MaxHeight=480},CloseButtonText=T("ui.done"),XamlRoot=root.XamlRoot}.ShowAsync();}
 FrameworkElement LogActions(){var actions=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8};actions.Children.Add(CommandButton(T("ui.open_folder"),SettingsCommand.Logs));var report=Action(T("ui.view_report"),async()=>await ShowDetails());Id(report,"ViewDiagnosticReport");actions.Children.Add(report);
#if !UI_PREVIEW
  actions.Children.Add(Action(T("ui.save_support_report"),async()=>await SaveSupportReport()));
#endif
return actions;}
 async Task ShowDetails(){if(state==null)return;var text=ReadOnlyText(state.Details);text.MinWidth=420;text.MaxHeight=480;var dialog=new ContentDialog{Title=T("ui.diagnostic_report"),Content=new ScrollViewer{Content=text},CloseButtonText=T("ui.done"),XamlRoot=root.XamlRoot};
#if !UI_PREVIEW
  dialog.PrimaryButtonText=T("ui.copy_details");dialog.PrimaryButtonClick+=(s,e)=>{var data=new Windows.ApplicationModel.DataTransfer.DataPackage();data.SetText(text.Text);Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);};
#endif
  await dialog.ShowAsync();}
}
