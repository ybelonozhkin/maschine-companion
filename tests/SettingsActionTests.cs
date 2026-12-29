using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DeluxeMikroManager.WindowsShell;

static class SettingsActionTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static T Complete<T>(Task<T> task){var until=DateTime.UtcNow.AddSeconds(8);while(!task.IsCompleted&&DateTime.UtcNow<until){Application.DoEvents();Thread.Sleep(5);}if(!task.IsCompleted)throw new TimeoutException("Settings action");return task.GetAwaiter().GetResult();}
 static SettingsResponse Act(Companion app,SettingsCommand command,string value){return Complete(app.ExecuteSettings(new SettingsRequest{Command=command,Value=value}));}
 public static void Main(){
  if(System.Diagnostics.Process.GetProcessesByName("MaschineCompanion").Length>0)throw new InvalidOperationException("Exit the manager before the isolated settings action test");
  string root=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));string data=Path.Combine(Path.GetTempPath(),"DmmSettingsActions-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(data);File.WriteAllLines(Path.Combine(data,"companion.ini"),new[]{"KompleteIntegration=true","UiLanguage=en"});Application.EnableVisualStyles();
  try{using(var queuedShow=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\DeluxeMikroManagerShow")){queuedShow.Set();using(var app=new Companion(new AppPaths(root,data,false))){
   try{
    foreach(string file in Directory.GetFiles(Path.Combine(data,"logs"),"*.log"))using(var input=new StreamReader(new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))Check(!input.ReadToEnd().Contains("monitoring temporarily unavailable"),"a settings request queued during startup must open after the channel is ready");
    var state=Act(app,SettingsCommand.Read,"").State;bool standby=state.Standby;
    Check(Act(app,SettingsCommand.Pause,"true").State.Paused,"pause reaches actual manager");Check(Act(app,SettingsCommand.Standby,(!standby).ToString()).State.Paused,"standby preserves actual manager pause");
    Act(app,SettingsCommand.Standby,standby.ToString());Act(app,SettingsCommand.Pause,"false");
    Check(Act(app,SettingsCommand.Language,"de").State.Language=="de"&&Settings.Load(Path.Combine(data,"companion.ini")).UiLanguage=="de","language preference persists in isolated app data");
    Check(Act(app,SettingsCommand.HoldMilliseconds,"450").State.HoldMilliseconds==450,"hold preference applies");
    Check(Act(app,SettingsCommand.AutoLive,"true").State.AutoLive,"automatic Live preference applies");
    Check(!state.KompleteIntegration&&!WindowsLivePlatform.AllowKomplete,"Legacy KK setting cannot activate a release feature");
    bool kkRejected=false;try{Act(app,SettingsCommand.KompleteIntegration,"true");}catch(InvalidOperationException){kkRejected=true;}Check(kkRejected,"Hidden KK command is rejected");
    Check(Settings.Load(Path.Combine(data,"companion.ini")).KompleteIntegration,"Legacy research preference is retained without activation");
    Check(Act(app,SettingsCommand.Dim,"true").State.Dim,"Dim preference applies");
    Check(Act(app,SettingsCommand.PadColor,"8").State.PadColor==8,"pad palette reaches actual manager");
    Check(Act(app,SettingsCommand.KeyboardArpNoteLength,"345").State.KeyboardArpNoteMilliseconds==345,"millisecond note length reaches actual manager");
    Check(Act(app,SettingsCommand.BlockWhenLocked,"true").State.BlockWhenLocked&&Settings.Load(Path.Combine(data,"companion.ini")).BlockControllerWhenLocked,"Windows lock preference persists");
    Check(!Act(app,SettingsCommand.BlockWhenLocked,"false").State.BlockWhenLocked,"Windows lock preference can be disabled");
    foreach(var bad in new[]{new SettingsRequest{Command=SettingsCommand.HoldMilliseconds,Value="199"},new SettingsRequest{Command=SettingsCommand.Startup,Value="invalid"},new SettingsRequest{Command=SettingsCommand.Language,Value="not a language"},new SettingsRequest{Command=SettingsCommand.Channel,Value="17"},new SettingsRequest{Command=SettingsCommand.PadColor,Value="18"},new SettingsRequest{Command=SettingsCommand.KeyboardArpNoteLength,Value="2001"}}){bool rejected=false;try{Complete(app.ExecuteSettings(bad));}catch(FormatException){rejected=true;}Check(rejected,"invalid settings command must fail before mutation");}
    string support=Path.Combine(data,"support.txt");Act(app,SettingsCommand.ExportDiagnostics,support);string report=File.ReadAllText(support);Check(report.Contains(DeluxeMikroManager.Diagnostics.BuildIdentity.Id)&&!report.Contains(data),"Actual manager exports masked report with exact build");
    Check(Act(app,SettingsCommand.Read,"").State.HoldMilliseconds==450,"invalid hold leaves persisted value intact");Act(app,SettingsCommand.Language,"en");TrayMenuTests.Verify(app,Path.Combine(data,"tray.png"));
   }finally{app.Close();Application.DoEvents();}
  }}}finally{Directory.Delete(data,true);}
  Console.WriteLine("PASS actual manager settings actions, isolated persistence, pause/standby, Dim, Live preference, validation and tray policy");
 }
}
