using DeluxeMikroManager.Diagnostics;
using System;
using DeluxeMikroManager.Localization;
using System.Globalization;
using System.Threading;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.IO;

namespace DeluxeMikroManager.SettingsApp;

public sealed partial class SettingsApplication : Application {
 SettingsWindow window;
 internal static UiText Texts {get;private set;}=new UiText(UiPlatform.Windows,"system",new[]{CultureInfo.CurrentUICulture.Name});
 static string languageSelection="";
 internal static bool SelectLanguage(string preference){var languages=Windows.System.UserProfile.GlobalizationPreferences.Languages;string selection=preference+"|"+string.Join("|",languages);if(selection==languageSelection)return false;var text=new UiText(UiPlatform.Windows,preference,languages);bool changed=text.Language.ContentTag!=Texts.Language.ContentTag;Texts=text;languageSelection=selection;return changed;}
 internal static void Reopen(string page,string document){var app=(SettingsApplication)Current;var previous=app.window;app.window=new SettingsWindow(Option("--pipe"),Option("--assets",AppContext.BaseDirectory),page,document,true);app.window.PreserveGuideHistory(previous);app.window.Activate();previous.Close();}
 public SettingsApplication(){InitializeComponent();UnhandledException+=(s,e)=>Log(e.Exception);}
 public static string Option(string name,string fallback=""){string[] args=Environment.GetCommandLineArgs();for(int i=1;i+1<args.Length;i++)if(args[i]==name)return args[i+1];return fallback;}
 static DiagnosticLog diagnosticLog;
 static void Log(Exception error){try{string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Deluxe Mikro Manager","Settings");if(diagnosticLog==null)diagnosticLog=new DiagnosticLog(path,"settings");diagnosticLog.Write(error.ToString());CrashReport.TryWrite(path,"Windows Settings",error);}catch{}}

 protected override void OnLaunched(LaunchActivatedEventArgs args){window=new SettingsWindow(Option("--pipe"),Option("--assets",AppContext.BaseDirectory),Option("--page","overview"));window.Activate();}
}
