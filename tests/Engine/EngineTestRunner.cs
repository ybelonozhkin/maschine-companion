using System;

static class EngineTestRunner {
 static int Main(){
  try{
   MikroInputTests.Main(new[]{"tests/fixtures/mikro-native-20261017.txt"});
   ControllerContractTests.Run();
   AftertouchTests.Main();NoteRepeatTests.Main();
   ChordTests.Run();
   PerformanceControlsTests.Run();
   InstrumentBrowserTests.Run();
   MidiAutosaveTests.Main();
   UsbBasicInputTests.Main();UiLanguageTests.Main();
   ControllerPowerHoldTests.Main();ControllerPowerLightTests.Main();
   PanelOutputTests.Run();
   SequencerPlaybackTests.Run();
   ClockInputMigrationTests.Run();DeviceSettingsCodecTests.Run();
   ControllerOwnershipPolicyTests.Run();
   // A real clock -> pattern -> note lifetime through the independently built DLL.
   double now=0;int ons=0,offs=0;
   var clock=new BasicClock(()=>now);
   var pattern=new BasicSequencer(clock.Read,(n,v,down)=>{if(down)ons++;else offs++;});
   pattern.Toggle(36,0,100);pattern.Start();pattern.Pump();now=.2;pattern.Pump();pattern.Stop();
   if(ons!=1||offs!=1)throw new Exception("portable clock/Step note lifetime");
   Console.WriteLine("PASS portable Engine: actual DLL, HID replay, expression, Arp/repeat and Step without Windows assemblies");return 0;
  }catch(Exception error){Console.Error.WriteLine(error);return 1;}
 }
}
