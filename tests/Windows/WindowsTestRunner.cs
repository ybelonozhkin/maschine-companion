using System;
using System.Reflection;

static class WindowsTestRunner {
 static void Run(Type suite,string[] args=null){
  var method=suite.GetMethod("Main",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
  var value=method.Invoke(null,method.GetParameters().Length==0?null:new object[]{args??new string[0]});
  if(value is int && (int)value!=0)throw new Exception(suite.Name+" failed: "+value);
 }
 [STAThread]static int Main(string[] args){
  try{
   if(args.Length==2&&args[0]=="--ui-snapshot")return WindowSmokeTests.Run(args[1]);
   if(args.Length==2&&args[0]=="--ui-layout")return WindowSmokeTests.Run(args[1],false);
   if(args.Length==3&&args[0]=="--ui-package")return WindowSmokeTests.Run(args[2],true,args[1]);
   if(args.Length==2&&args[0]=="--tray-icons"){Run(typeof(TrayIconTests));TrayIconTests.SavePreview(args[1]);return 0;}
   if(args.Length==2&&args[0]=="--help-snapshot"){Run(typeof(DocumentViewTests));DocumentViewTests.SavePreviews(args[1]);return 0;}
   if(args.Length>0&&args[0]=="--midi"){Run(typeof(NativeMidiTests));return 0;}
   if(args.Length>0&&args[0]=="--midi-lifetime"){NativeMidiTests.PortLifetimeTests();return 0;}
   if(args.Length>0&&args[0]=="--basic-midi"){Run(typeof(NativeMidiTests),new[]{"--basic-only"});return 0;}
   if(args.Length>0&&args[0]=="--auto-live"){Run(typeof(NativeMidiTests),new[]{"--auto-live-only"});return 0;}
   if(args.Length>0&&args[0]=="--settings-actions"){Run(typeof(SettingsActionTests));return 0;}
   if(args.Length>0&&args[0]=="--live-coordinator"){CoordinatorTests.Run();return 0;}
   if(args.Length>0&&args[0]=="--instrument-browser"){InstrumentBrowserTests.Run();return 0;}
   Run(typeof(ProductFeatureTests));Tests.Run();NiClientHost.TestTransport();Run(typeof(LiveScriptLinkTests));CoordinatorTests.Run();ChordTests.Run();PerformanceControlsTests.Run();InstrumentBrowserTests.Run();
   Run(typeof(SettingsPipeTests));Run(typeof(AbletonLibraryDiscoveryTests));Run(typeof(LockedControllerInputTests));
   Run(typeof(AppStorageTests));Run(typeof(DashboardStatusTests));Run(typeof(DocumentViewTests));Run(typeof(UiLanguageTests));Run(typeof(UiLanguageSettingsTests));Run(typeof(ControllerPowerHoldTests));Run(typeof(ControllerPowerLightTests));Run(typeof(TrayIconTests));Run(typeof(HandoffFeedbackTests));
   foreach(var suite in new[]{typeof(ApplicationLifecycleTests),typeof(ControllerOwnershipTests),typeof(StandbyTests),typeof(OledFontTests),typeof(AftertouchTests),typeof(BrowserMouseInputTests),typeof(NoteRepeatTests),typeof(WindowsNoteRepeatTests),typeof(MidiConnectionTests),typeof(FlashRefreshTests),typeof(BasicModeTests)})Run(suite);
   Run(typeof(MikroInputTests),new[]{"tests/fixtures/mikro-native-20261017.txt"});
   Run(typeof(MidiAutosaveTests));Run(typeof(MidiAutosaveIntegrationTests));
   Console.WriteLine("PASS Windows application and shared Engine regression suites");return 0;
  }catch(Exception error){Console.Error.WriteLine(error is TargetInvocationException?error.InnerException:error);return 1;}
 }
}
