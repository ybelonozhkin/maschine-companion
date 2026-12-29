using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Host-independent musical preferences. App language/startup/paths stay outside.
public static class DeviceSettingsCodec {
 public const int SchemaVersion=1;
 public static BasicDeviceSettings FromValues(IEnumerable<KeyValuePair<string,string>> values,BasicDeviceSettings defaults=null){
  var result=defaults==null?new BasicDeviceSettings():defaults.Clone();
  foreach(var pair in values){switch(pair.Key.ToLowerInvariant()){
   case "profile":result.Profile=(ControllerProfile)Enum.Parse(typeof(ControllerProfile),pair.Value,true);break;
   case "midichannel":result.Channel=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "padbase":result.PadBase=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "keyboardstart":result.KeyboardStart=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "root":result.Root=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "scaleindex":result.ScaleIndex=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "keyboard":result.Keyboard=bool.Parse(pair.Value);break;
   case "scale":result.Scale=bool.Parse(pair.Value);break;
   case "chords":result.Chords=bool.Parse(pair.Value);break;
   case "chordbank":result.Chord.Bank=(ChordBank)Enum.Parse(typeof(ChordBank),pair.Value,true);break;
   case "chordchromatictype":result.Chord.ChromaticType=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "chordscaletype":result.Chord.ScaleType=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "chordinversion":result.Chord.Inversion=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "chordspread":result.Chord.Spread=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "chordstrum":result.Chord.StrumMilliseconds=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "chorddirection":result.Chord.StrumDirection=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "clocksource":result.ClockSource=(MidiClockSource)Enum.Parse(typeof(MidiClockSource),pair.Value,true);break;
   case "clockinput":result.ClockInput=pair.Value;break;
   case "basictempo":result.BasicTempo=double.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "displaydim":result.DisplayDim=bool.Parse(pair.Value);break;
   case "fixedvelocity":result.FixedVelocity=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "padcolor":result.PadColor=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "keyboardarpnotemilliseconds":result.KeyboardArpNoteMilliseconds=int.Parse(pair.Value,CultureInfo.InvariantCulture);break;
   case "aftertouch":result.Aftertouch=(AftertouchMode)Enum.Parse(typeof(AftertouchMode),pair.Value,true);break;
  }}result.Validate();return result;
 }
 public static Dictionary<string,string> ToValues(BasicDeviceSettings value){
  value.Validate();return new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
   {"Profile",value.Profile.ToString()},{"MidiChannel",value.Channel.ToString(CultureInfo.InvariantCulture)},
   {"PadBase",value.PadBase.ToString(CultureInfo.InvariantCulture)},{"KeyboardStart",value.KeyboardStart.ToString(CultureInfo.InvariantCulture)},
   {"Root",value.Root.ToString(CultureInfo.InvariantCulture)},{"ScaleIndex",value.ScaleIndex.ToString(CultureInfo.InvariantCulture)},
   {"Keyboard",value.Keyboard.ToString().ToLowerInvariant()},{"Scale",value.Scale.ToString().ToLowerInvariant()},
   {"ClockSource",value.ClockSource.ToString()},{"ClockInput",value.ClockInput},{"BasicTempo",value.BasicTempo.ToString("0.###",CultureInfo.InvariantCulture)},
   {"DisplayDim",value.DisplayDim.ToString().ToLowerInvariant()},{"FixedVelocity",value.FixedVelocity.ToString(CultureInfo.InvariantCulture)},
   {"Aftertouch",value.Aftertouch.ToString()},
   {"PadColor",value.PadColor.ToString(CultureInfo.InvariantCulture)},
   {"KeyboardArpNoteMilliseconds",value.KeyboardArpNoteMilliseconds.ToString(CultureInfo.InvariantCulture)},
   {"Chords",value.Chords.ToString().ToLowerInvariant()},{"ChordBank",value.Chord.Bank.ToString()},
   {"ChordChromaticType",value.Chord.ChromaticType.ToString(CultureInfo.InvariantCulture)},{"ChordScaleType",value.Chord.ScaleType.ToString(CultureInfo.InvariantCulture)},
   {"ChordInversion",value.Chord.Inversion.ToString(CultureInfo.InvariantCulture)},{"ChordSpread",value.Chord.Spread.ToString(CultureInfo.InvariantCulture)},
   {"ChordStrum",value.Chord.StrumMilliseconds.ToString(CultureInfo.InvariantCulture)},{"ChordDirection",value.Chord.StrumDirection.ToString(CultureInfo.InvariantCulture)}};

 }
 public static string Encode(BasicDeviceSettings value){
  var fields=ToValues(value);var keys=new List<string>(fields.Keys);keys.Sort(StringComparer.Ordinal);
  var text=new StringBuilder("DMM-DEVICE-SETTINGS 1\n");foreach(string key in keys)text.Append(key).Append('=').Append(fields[key]).Append('\n');return text.ToString();
 }
 public static BasicDeviceSettings Decode(string text){
  if(text==null||text.Length>16384||text.IndexOf('\0')>=0)throw new FormatException("Invalid device settings document");
  string[] lines=text.Replace("\r\n","\n").Split('\n');if(lines.Length==0||lines[0]!="DMM-DEVICE-SETTINGS 1")throw new FormatException("Unsupported device settings schema");
  var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  for(int i=1;i<lines.Length;i++){string line=lines[i];if(line.Length==0)continue;int eq=line.IndexOf('=');if(eq<=0||fields.Count>=64)throw new FormatException("Invalid device settings entry");string key=line.Substring(0,eq);if(fields.ContainsKey(key))throw new FormatException("Duplicate device settings entry");fields.Add(key,line.Substring(eq+1));}
  try{return FromValues(fields);}catch(ArgumentException error){throw new FormatException("Invalid device settings value",error);}catch(OverflowException error){throw new FormatException("Invalid device settings value",error);}
 }
}
