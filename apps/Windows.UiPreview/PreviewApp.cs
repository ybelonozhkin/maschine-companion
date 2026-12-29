using System;
using DeluxeMikroManager.Localization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Forms=System.Windows.Forms;
using DeluxeMikroManager.WindowsShell;

namespace DeluxeMikroManager.SettingsApp;

public sealed partial class SettingsApplication : Application {
 internal static UiText Texts {get;private set;}=new UiText(UiPlatform.Windows,Option("--language","en"));
 internal static bool SelectLanguage(string preference){var next=new UiText(UiPlatform.Windows,preference,new[]{"en"});bool changed=next.Language.ContentTag!=Texts.Language.ContentTag;Texts=next;return changed;}
 internal static void Reopen(string page,string document){var app=(SettingsApplication)Current;var previous=app.window;previous.AppWindow.Closing-=app.HideOnClose;app.window=new SettingsWindow("",Option("--assets",Path.Combine(AppContext.BaseDirectory,"Guides")),page,document,true);app.window.PreserveGuideHistory(previous);app.window.AppWindow.Closing+=app.HideOnClose;app.window.Activate();previous.Close();var menu=app.tray.ContextMenuStrip;app.tray.ContextMenuStrip=app.CreateMenu();menu.Dispose();}
 void HideOnClose(Microsoft.UI.Windowing.AppWindow sender,Microsoft.UI.Windowing.AppWindowClosingEventArgs args){if(!quitting){args.Cancel=true;window.AppWindow.Hide();}}
 const string Prefix="Local\\DeluxeMikroManager.UiPreview.";
 SettingsWindow window;Forms.NotifyIcon tray;TrayIcons icons;bool quitting;Mutex instance;EventWaitHandle show,exit;RegisteredWaitHandle showWait,exitWait;
 public SettingsApplication(){InitializeComponent();UnhandledException+=(s,e)=>{File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"preview-errors.log"),e.Exception+Environment.NewLine);};}
 public static string Option(string name,string fallback=""){string[] args=Environment.GetCommandLineArgs();for(int i=1;i+1<args.Length;i++)if(args[i]==name)return args[i+1];return fallback;}
 protected override void OnLaunched(LaunchActivatedEventArgs args){
  instance=new Mutex(true,Prefix+"Instance",out bool first);if(!first){try{EventWaitHandle.OpenExisting(Prefix+"Show").Set();}catch{}Exit();return;}
  SettingsClient.Model.Language=Option("--language","en");
  window=new SettingsWindow("",Option("--assets",Path.Combine(AppContext.BaseDirectory,"Guides")),Option("--page","controller"));
  window.AppWindow.Closing+=HideOnClose;
  show=new EventWaitHandle(false,EventResetMode.AutoReset,Prefix+"Show");exit=new EventWaitHandle(false,EventResetMode.AutoReset,Prefix+"Exit");
  showWait=ThreadPool.RegisterWaitForSingleObject(show,(s,t)=>window.DispatcherQueue.TryEnqueue(()=>Open()),null,-1,false);
  exitWait=ThreadPool.RegisterWaitForSingleObject(exit,(s,t)=>window.DispatcherQueue.TryEnqueue(Quit),null,-1,false);
  icons=new TrayIcons();tray=new Forms.NotifyIcon{Text="Deluxe Mikro Manager — UI preview",Icon=icons[TrayActivity.Active],Visible=true};
  tray.DoubleClick+=(s,e)=>Open();tray.ContextMenuStrip=CreateMenu();SettingsClient.Changed+=UpdateTray;UpdateTray();window.Activate();
 }
 Forms.ContextMenuStrip CreateMenu(){
  var menu=new Forms.ContextMenuStrip();
  Forms.ToolStripMenuItem Add(string text,Action action){var item=new Forms.ToolStripMenuItem(text);item.Click+=(s,e)=>action();menu.Items.Add(item);return item;}
  Add("Settings…",()=>Open("settings"));menu.Items.Add(new Forms.ToolStripSeparator());
  var standby=Add("Controller standby",()=>{SettingsClient.Model.Standby=!SettingsClient.Model.Standby;SettingsClient.Notify();});
  var pause=Add("Pause manager",()=>{SettingsClient.Model.Paused=!SettingsClient.Model.Paused;SettingsClient.Notify();});
  menu.Items.Add(new Forms.ToolStripSeparator());Add("Help",()=>Open("help"));
  var scenarios=new Forms.ToolStripMenuItem("Preview scenarios");
  void Scenario(string title,Action action){var item=new Forms.ToolStripMenuItem(title);item.Click+=(s,e)=>action();scenarios.DropDownItems.Add(item);}
  Scenario("Controller connected",()=>Controller(true));Scenario("Controller not connected",()=>Controller(false));
  scenarios.DropDownItems.Add(new Forms.ToolStripSeparator());
  Scenario("Ableton Live detected",()=>{window.SetLiveScenario(true);Open("live");});Scenario("Ableton Live not detected",()=>{window.SetLiveScenario(false);Open("live");});
  menu.Items.Add(scenarios);menu.Items.Add(new Forms.ToolStripSeparator());Add("Quit preview",Quit);
  menu.Opening+=(s,e)=>{standby.Checked=SettingsClient.Model.Standby;pause.Checked=SettingsClient.Model.Paused;};return menu;
 }
 void Controller(bool connected){var m=SettingsClient.Model;m.ControllerAvailable=m.CanIdentify=connected;m.ConnectedController=connected?"Maschine Mikro MK3 · DEMO-001":"Not connected";SettingsClient.Notify();Open("controller");}
 void UpdateTray(){var m=SettingsClient.Model;tray.Icon=icons[TrayIcons.State(m.Paused,m.ControllerAvailable,m.Standby,true)];}
 void Open(string page=null){window.AppWindow.Show();if(page!=null)window.PreviewNavigate(page);window.Activate();}
 internal async Task VerifyTray(){
  var menu=tray.ContextMenuStrip;
  Forms.ToolStripMenuItem Item(string text)=>menu.Items.OfType<Forms.ToolStripMenuItem>().Single(item=>item.Text==text);
  void Check(bool condition,string reason){if(!condition)throw new Exception(reason);}
  window.PreviewNavigate("data");window.AppWindow.Hide();Item("Settings…").PerformClick();Check(window.AppWindow.IsVisible&&window.PreviewPage=="settings","Tray Settings opens Start up");window.PreviewNavigate("data");
  Check(!menu.Items.OfType<Forms.ToolStripMenuItem>().Any(item=>item.Text=="Language"),"Tray keeps language selection in the app");Item("Help").PerformClick();Check(window.PreviewPage=="help","Tray Help opens internal help");await Task.CompletedTask;
  var m=SettingsClient.Model;bool priorStandby=m.Standby,priorPause=m.Paused;
  Item("Controller standby").PerformClick();Check(m.Standby!=priorStandby,"Tray standby checkbox");Item("Pause manager").PerformClick();Check(m.Paused!=priorPause,"Tray pause checkbox");
  menu.Show(new System.Drawing.Point(window.AppWindow.Position.X+30,window.AppWindow.Position.Y+60));Check(Item("Controller standby").Checked==m.Standby&&Item("Pause manager").Checked==m.Paused,"Tray checkmarks follow state");menu.Close();
  Item("Controller standby").PerformClick();Item("Pause manager").PerformClick();Check(m.Standby==priorStandby&&m.Paused==priorPause,"Tray toggles restore independently");
  var scenarios=Item("Preview scenarios").DropDownItems.OfType<Forms.ToolStripMenuItem>().ToArray();scenarios.Single(item=>item.Text=="Ableton Live not detected").PerformClick();Check(!window.LiveDetected&&window.UserLibrary.Length==0,"Tray missing-Live scenario");scenarios.Single(item=>item.Text=="Ableton Live detected").PerformClick();Check(window.LiveDetected&&window.UserLibrary.Length>0,"Tray found-Live scenario");
  scenarios.Single(item=>item.Text=="Controller not connected").PerformClick();Check(!m.ControllerAvailable&&m.ConnectedController=="Not connected","Tray disconnected-controller scenario");scenarios.Single(item=>item.Text=="Controller connected").PerformClick();Check(m.ControllerAvailable,"Tray connected-controller scenario");
 }
 void Quit(){if(quitting)return;quitting=true;SettingsClient.Changed-=UpdateTray;tray?.Dispose();icons?.Dispose();showWait?.Unregister(null);exitWait?.Unregister(null);show?.Dispose();exit?.Dispose();window.Close();instance?.Dispose();Exit();}
}
