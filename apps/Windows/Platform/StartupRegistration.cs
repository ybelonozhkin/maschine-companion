using System;
using Microsoft.Win32;
using System.Threading.Tasks;
static class StartupRegistration {
 static readonly DeluxeMikroManager.Localization.UiText DefaultCopy=new DeluxeMikroManager.Localization.UiText(DeluxeMikroManager.Localization.UiPlatform.Windows);
 const string RunKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
 const string ValueName="MaschineCompanion";
 public static string Command(string executable){return "\""+executable+"\" --background";}
 static bool Matches(string value,string executable){return string.Equals(value,Command(executable),StringComparison.OrdinalIgnoreCase)||string.Equals(value,"\""+executable+"\"",StringComparison.OrdinalIgnoreCase);}
 public static bool Enabled(string executable){using(var key=Registry.CurrentUser.OpenSubKey(RunKey))return key!=null && Matches(key.GetValue(ValueName) as string,executable);}
 public static void Set(bool enabled,string executable) {
  using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
   if(key==null)throw new Exception("Cannot open current-user Windows startup settings");
   if(enabled)key.SetValue(ValueName,Command(executable),RegistryValueKind.String);
   else if(Matches(key.GetValue(ValueName) as string,executable))key.DeleteValue(ValueName,false);
  }
 }
 public static async Task<bool> IsEnabled(string executable){if(!PackagePlatform.IsPackaged)return Enabled(executable);int state=await PackagePlatform.Startup();return state==2||state==4;}
 public static async Task<string> Change(bool enabled,string executable,DeluxeMikroManager.Localization.UiText copy=null){
  var Copy=copy??DefaultCopy;
  if(!PackagePlatform.IsPackaged){Set(enabled,executable);return enabled?Copy.Get("windows.startup_enabled"):Copy.Get("windows.startup_disabled");}
  int state=await PackagePlatform.Startup(enabled?1:2);
  if(state==1)return Copy.Get("windows.message_disabled_in_windows_open_settings_apps_startup_to_enable_it");
  if(state==3)return Copy.Get("windows.message_startup_is_disabled_by_windows_policy");
  return state==2||state==4?Copy.Get("windows.startup_enabled"):Copy.Get("windows.startup_disabled");
 }
}
