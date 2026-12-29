using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

static class LiveTestRunner {
 sealed class Commands : LiveMidiCommands {
  public readonly List<string> Sent=new List<string>();
  protected override void SendControlChange(int controller,int value){Sent.Add(controller+":"+value);}
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void Wire(Action<Commands> action,string expected){var output=new Commands();action(output);Check(string.Join(" ",output.Sent)==expected,"Live command wire: "+expected);}
 static void CommandsTest(){
  Wire(c=>{c.VolumeReset();c.VolumeTurn(-4);c.VolumeTurn(-5,true);},"52:127 52:0 49:127 49:127 49:127 49:127 53:127 53:127 53:127 53:127 53:127");
  Wire(c=>{c.DeviceStrip(0);c.DeviceStrip(127);c.DeviceNavigate(1,true);c.DeviceNavigate(-1,false);c.DeviceReset();},"94:0 94:127 82:1 81:127 93:127 93:0");
  Wire(c=>{c.Transport(MikroTransport.CaptureMidi);},"99:127 99:0");
  Wire(c=>{c.Transport(MikroTransport.Play);c.Transport(MikroTransport.Stop);c.Transport(MikroTransport.Record);c.Transport(MikroTransport.FixedVelocity);},"20:127 20:0 21:127 21:0 22:127 22:0");
  Wire(c=>{c.BrowserTurn(200);c.BrowserTurn(-200);c.BrowserTurn(0);c.EventPropertyTurn(-2,true);},"58:63 58:65 97:126");
  Wire(c=>{c.PatternPad(15);c.StepPad(7);c.GridHold(true);c.GridHold(false);c.Modifier(true);c.Modifier(false);},"71:15 62:7 75:127 75:0 38:127 38:0");
  Wire(c=>{c.Bank(0);c.Bank(-1);c.Bank(1);c.ScaleMode(true);c.ScaleTurn(2);c.OctaveTurn(-1);},"36:127 36:0 23:127 23:0 24:127 24:0 78:127 33:1 33:1 91:127");
  bool rejected=false;try{new Commands().DeviceStrip(128);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"invalid strip position");
 }
 static void ProtocolTest(){
  ScaleState scale;Check(ScaleState.TryParse("MKS1 2 0 1 0,2,4,5,7,9,11 TWFqb3I= ready".Split(' '),out scale)&&scale.Intervals.Length==7&&scale.Name=="Major","complete chord scale decoder");
  foreach(string invalid in new[]{"MKS1 2 0 1 0,2,2 TWFqb3I= ready","MKS1 2 0 1 0,12 TWFqb3I= ready","MKS1 2 0 1 0 /w== ready","MKS1 -1 0 1 0 TWFqb3I= ready","MH1 2 0 1 0 TWFqb3I= ready"})Check(!ScaleState.TryParse(invalid.Split(' '),out scale),"invalid or reserved scale packet rejected");
  NiOwnerState owner;Check(NiOwnerState.TryParse("MO1 2 1 1 0 ready".Split(' '),out owner)&&!owner.CompanionRequested,"native ownership veto");
  Check(!NiOwnerState.TryParse("MO1 2 1 0 0 ready".Split(' '),out owner),"inconsistent ownership rejected");
  DeviceState device;Check(DeviceState.TryParse("MDEV2 2 1 1 0 1 1 0 UmFjaw== R2Fpbg== MC4w 127 ready".Split(' '),out device)&&device.Name=="Rack"&&device.Position==127,"device state decoder");
  NavigationState navigation;Check(NavigationState.TryParse("MNAV1 2 1 0 VHJhY2tz ready".Split(' '),out navigation)&&navigation.Label=="Tracks","navigation decoder");
  Check(!NavigationState.TryParse("MNAV1 2 1 0 /w== ready".Split(' '),out navigation),"invalid UTF-8 rejected");
  StepState step;Check(StepState.TryParse("MS1 2 1 1 36 0 1 65535 15 -1 11 0 25 24 0 ready".Split(' '),out step)&&step.Pitch==36,"step feedback decoder");
 }
 static void RetryTest(){
  int calls=0;bool ready=false;var retry=new MidiConnectionRetry(()=>{if(++calls==1)throw new InvalidOperationException("starting");},()=>ready=true,()=>ready,_=>{});
  retry.Tick(0);retry.Tick(499);Check(calls==1&&!ready,"bounded acquisition retry");retry.Tick(500);Check(calls==2&&ready&&retry.Error=="","acquisition recovers");
 }
 static int Main(){
  try{
   // These are project references to the production DLLs, never copied source.
   Check(typeof(AbletonIntegration).Assembly==typeof(LiveScriptLink).Assembly,"the full production coordinator is owned by the portable Live DLL");
   foreach(var assembly in new[]{typeof(LiveScriptLink).Assembly,typeof(BasicController).Assembly})
    Check(!assembly.GetReferencedAssemblies().Any(a=>a.Name.Contains("Windows")||a.Name=="System.Drawing"||a.Name=="MaschineCompanion"),"portable assembly dependency");
   foreach(string culture in new[]{"en-US","de-DE","ja-JP"}){CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);CommandsTest();ProtocolTest();}
   RetryTest();LiveScriptLinkTests.Main();
   CoordinatorTests.Run();
   Console.WriteLine("PASS shared Live DLL: MIDI command bytes, feedback validation, ownership, retry and discovery without Windows");return 0;
  }catch(Exception error){Console.Error.WriteLine(error);return 1;}
 }
}
