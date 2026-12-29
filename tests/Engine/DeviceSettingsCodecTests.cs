using System;
using System.Globalization;
using System.Linq;

static class DeviceSettingsCodecTests {
 public static void Run(){
  var previous=CultureInfo.CurrentCulture;
  try{
   var settings=new BasicDeviceSettings{Channel=13,PadBase=52,Keyboard=true,KeyboardStart=49,Root=1,Scale=false,ScaleIndex=3,BasicTempo=123.456,FixedVelocity=86,Aftertouch=AftertouchMode.Polyphonic,DisplayDim=true,PadColor=7,KeyboardArpNoteMilliseconds=387};
   string baseline=null;
   foreach(string language in new[]{"en-US","de-DE","ja-JP"}){
    CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(language);string text=DeviceSettingsCodec.Encode(settings);if(baseline!=null&&text!=baseline)throw new Exception("Musical settings changed with UI culture");baseline=text;
    var copy=DeviceSettingsCodec.Decode(text);var values=DeviceSettingsCodec.ToValues(copy);if(values.Count!=24||values.Any(pair=>DeviceSettingsCodec.ToValues(settings)[pair.Key]!=pair.Value))throw new Exception("Musical settings round trip lost a field");
   }
   foreach(string text in new[]{"DMM-DEVICE-SETTINGS 2\n","DMM-DEVICE-SETTINGS 1\nMidiChannel=1\nmidichannel=2\n","DMM-DEVICE-SETTINGS 1\nMidiChannel=99\n","DMM-DEVICE-SETTINGS 1\nAftertouch=unknown\n","DMM-DEVICE-SETTINGS 1\nMidiChannel=99999999999999\n"}){bool rejected=false;try{DeviceSettingsCodec.Decode(text);}catch(FormatException){rejected=true;}if(!rejected)throw new Exception("Invalid settings accepted");}
   Console.WriteLine("PASS shared device settings schema: all musical fields, invariant values, validation and version rejection");
  }finally{CultureInfo.CurrentCulture=previous;}
 }
}
