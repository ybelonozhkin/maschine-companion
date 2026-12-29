using System;
using System.Collections.Generic;
using System.Globalization;
using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.Core.View;
using DeluxeMikroManager.Localization;
using Google.Android.Material.AppBar;
using Google.Android.Material.BottomNavigation;
using Google.Android.Material.Color;
using Google.Android.Material.Navigation;
using Google.Android.Material.NavigationRail;
using Orientation=Android.Widget.Orientation;

namespace DeluxeMikroManager.AndroidApp;

[Activity(Label="Deluxe Mikro Manager",Name="com.acceleratordeluxe.mikromanager.MainActivity",MainLauncher=true,Exported=true)]
public partial class MainActivity : AppCompatActivity {
 static string T(string key)=>AndroidText.Current.Get(key);
 static string F(string key,params TextArgument[] args)=>AndroidText.Current.Format(key,args);
 static TextArgument A(string key,object value)=>new TextArgument(key,value);
 const int ControllerId=101,RecordingsId=102,SettingsId=103;
 readonly Handler handler=new(Looper.MainLooper);
 readonly Stack<string> history=new();readonly Dictionary<string,int> scrollPositions=new();
 MaterialToolbar toolbar;NavigationBarView navigation;FrameLayout content;ScrollView scroll;
 string page="controller",primary="controller";bool updating,navigating,connectAfterPermission;
 protected override void OnCreate(Bundle state){
  DynamicColors.ApplyToActivityIfAvailable(this);base.OnCreate(state);AndroidText.MigratePreference(this);AndroidText.Initialize(this);
  MikroMidiService.Current?.RefreshUiLanguage();
  AndroidX.Activity.EdgeToEdge.Enable(this);
  primary=state?.GetString("primary")??"controller";page=state?.GetString("page")??primary;
  connectAfterPermission=state?.GetBoolean("connectAfterPermission")??false;
  var saved=state?.GetStringArrayList("history");if(saved!=null)foreach(string value in saved)history.Push(value);
  var root=new LinearLayout(this){Orientation=Orientation.Vertical,LayoutDirection=AndroidText.Current.IsRightToLeft?LayoutDirection.Rtl:LayoutDirection.Ltr};
  root.SetBackgroundColor(ThemeColor(Resource.Attribute.colorSurface));
  ViewCompat.SetOnApplyWindowInsetsListener(root,new Insets());
  toolbar=new MaterialToolbar(this);toolbar.Menu.Add(0,201,0,T("ui.help")).SetIcon(TintedIcon(Resource.Drawable.ic_help)).SetShowAsAction(ShowAsAction.IfRoom);
  toolbar.Menu.Add(0,202,1,UiLanguage.SelectorLabel).SetShowAsAction(ShowAsAction.Never);
  toolbar.Menu.Add(0,203,2,T("android.about")).SetShowAsAction(ShowAsAction.Never);
  toolbar.MenuItemClick+=(s,e)=>{if(e.Item.ItemId==201)Navigate("help");else if(e.Item.ItemId==202)ChooseLanguage();else Navigate("about");e.Handled=true;};
  toolbar.NavigationClick+=(s,e)=>GoBack();root.AddView(toolbar,new LinearLayout.LayoutParams(-1,-2));
  var workspace=new LinearLayout(this){Orientation=Orientation.Horizontal};content=new FrameLayout(this);
  bool rail=Resources.Configuration.ScreenWidthDp>=600;
  navigation=rail?new NavigationRailView(this):new BottomNavigationView(this);
  navigation.Menu.Add(0,ControllerId,0,T("android.controller")).SetIcon(Resource.Drawable.ic_controller);
  navigation.Menu.Add(0,RecordingsId,1,T("android.recordings")).SetIcon(Resource.Drawable.ic_recordings);
  navigation.Menu.Add(0,SettingsId,2,T("ui.settings")).SetIcon(Resource.Drawable.ic_settings);
  navigation.ItemSelected+=(s,e)=>{if(navigating){e.Handled=true;return;}SelectPrimary(e.Item.ItemId==ControllerId?"controller":e.Item.ItemId==RecordingsId?"recordings":"settings");e.Handled=true;};
  navigation.ItemReselected+=(s,e)=>{if(!navigating)SelectPrimary(e.Item.ItemId==ControllerId?"controller":e.Item.ItemId==RecordingsId?"recordings":"settings");};
  if(rail)workspace.AddView(navigation,new LinearLayout.LayoutParams(Dp(96),-1));
  workspace.AddView(content,new LinearLayout.LayoutParams(0,-1,1));root.AddView(workspace,new LinearLayout.LayoutParams(-1,0,1));
  if(!rail)root.AddView(navigation,new LinearLayout.LayoutParams(-1,-2));
  SetContentView(root);OnBackPressedDispatcher.AddCallback(this,new Back(this));ShowPage();
 }
 protected override void OnSaveInstanceState(Bundle state){state.PutString("primary",primary);state.PutString("page",page);state.PutBoolean("connectAfterPermission",connectAfterPermission);var previous=new List<string>(history);previous.Reverse();state.PutStringArrayList("history",previous);base.OnSaveInstanceState(state);}
 protected override void OnResume(){
  base.OnResume();
  if(MikroMidiService.Current==null){
   try{StartService(new Intent(this,typeof(MikroMidiService)));}
   catch(Java.Lang.IllegalStateException error){Android.Util.Log.Warn("DMM","Service start deferred until the app is visible: "+error.Message);}
  }
  handler.RemoveCallbacksAndMessages(null);handler.Post(RefreshLoop);
 }
 protected override void OnPause(){handler.RemoveCallbacksAndMessages(null);base.OnPause();}
 void RefreshLoop(){if(IsFinishing||IsDestroyed)return;Refresh();handler.PostDelayed(RefreshLoop,500);}
 void SelectPrimary(string value){if(value==primary&&page==value)return;SaveScroll();history.Clear();primary=value;page=value;ShowPage();}
 void Navigate(string value){if(page==value)return;SaveScroll();history.Push(page);page=value;ShowPage();}
 void SaveScroll(){if(scroll!=null)scrollPositions[page]=scroll.ScrollY;}
 void GoBack(){if(history.Count>0){SaveScroll();page=history.Pop();ShowPage();}else if(page!="controller")SelectPrimary("controller");else Finish();}
 void ShowPage(){
  ClearBindings();content.RemoveAllViews();toolbar.Title=TitleFor(page);
  toolbar.NavigationIcon=page==primary?null:TintedIcon(Resource.Drawable.ic_back);toolbar.NavigationContentDescription=T("android.back");
  navigating=true;navigation.SelectedItemId=primary=="recordings"?RecordingsId:primary=="settings"?SettingsId:ControllerId;navigating=false;
  scroll=new ScrollView(this){FillViewport=true};var anchor=new FrameLayout(this);var body=new ContentColumn(this,Dp(720)){Orientation=Orientation.Vertical};body.SetPadding(Dp(24),Dp(8),Dp(24),Dp(24));
  anchor.AddView(body,new FrameLayout.LayoutParams(-1,-2,GravityFlags.Top|GravityFlags.CenterHorizontal));scroll.AddView(anchor);content.AddView(scroll,new FrameLayout.LayoutParams(-1,-1));
  if(page=="controller")BuildController(body);else if(page=="recordings")BuildRecordings(body);else if(page=="settings")BuildSettings(body);else if(page=="help")BuildHelp(body);else if(page.StartsWith("help:",StringComparison.Ordinal))BuildHelpTopic(body,page.Substring(5));else if(page=="about")BuildAbout(body);else if(page=="diagnostics")BuildDiagnostics(body);else if(page=="licenses")BuildLicenses(body);else if(page.StartsWith("license:",StringComparison.Ordinal))BuildLicense(body,page.Substring(8));
  if(scrollPositions.TryGetValue(page,out int offset))scroll.Post(()=>scroll.ScrollTo(0,offset));Refresh();
 }
 string TitleFor(string name)=>name=="controller"?T("android.controller"):name=="recordings"?T("android.recordings"):name=="settings"?T("ui.settings"):name=="about"?T("android.about"):name=="diagnostics"?T("android.diagnostics"):name=="licenses"||name.StartsWith("license:",StringComparison.Ordinal)?T("android.licenses_and_notices"):name.StartsWith("help:",StringComparison.Ordinal)&&UiHelp.TryRead(name.Substring(5),AndroidText.Current,out var topic)?topic.Title:T("ui.help");
 Dictionary<string,object> State()=>MikroMidiService.Current?.Snapshot()??new Dictionary<string,object>();
 static bool Flag(Dictionary<string,object> state,string key)=>state.TryGetValue(key,out object value)&&value is true;
 static int Number(Dictionary<string,object> state,string key)=>state.TryGetValue(key,out object value)?Convert.ToInt32(value,CultureInfo.InvariantCulture):0;
 static string Value(Dictionary<string,object> state,string key)=>state.TryGetValue(key,out object value)?Convert.ToString(value,CultureInfo.CurrentCulture)??"":"";
 static string Clean(string text){var chars=new List<char>();foreach(char c in text)if(c=='\n'||!char.IsControl(c))chars.Add(c);return new string(chars.ToArray());}
 void Service(Action<MikroMidiService> action){try{if(MikroMidiService.Current is { } service)action(service);else Message(T("android.starting"),T("android.starting_the_midi_service"));}catch(Exception error){Message(T("android.action_unavailable"),error.Message);}Refresh();}
 sealed class Back : AndroidX.Activity.OnBackPressedCallback {
  readonly MainActivity owner;public Back(MainActivity activity):base(true){owner=activity;}public override void HandleOnBackPressed()=>owner.GoBack();
 }
 global::Android.Graphics.Drawables.Drawable TintedIcon(int resource){var icon=GetDrawable(resource).Mutate();icon.SetTint(ThemeColor(Resource.Attribute.colorOnSurfaceVariant));return icon;}
 sealed class Insets : Java.Lang.Object,IOnApplyWindowInsetsListener {
  public WindowInsetsCompat OnApplyWindowInsets(View view,WindowInsetsCompat insets){var bars=insets.GetInsets(WindowInsetsCompat.Type.SystemBars()|WindowInsetsCompat.Type.DisplayCutout());view.SetPadding(bars.Left,bars.Top,bars.Right,bars.Bottom);return WindowInsetsCompat.Consumed;}
 }
 sealed class ContentColumn : LinearLayout {
  readonly int maximum;public ContentColumn(Context context,int width):base(context){maximum=width;}
  protected override void OnMeasure(int widthMeasureSpec,int heightMeasureSpec)=>base.OnMeasure(MeasureSpec.MakeMeasureSpec(Math.Min(MeasureSpec.GetSize(widthMeasureSpec),maximum),MeasureSpec.GetMode(widthMeasureSpec)),heightMeasureSpec);
 }
}
