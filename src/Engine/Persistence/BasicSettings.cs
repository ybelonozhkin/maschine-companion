using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

public enum ControllerProfile { Basic, ControlSurface }

public static class LocalIni {
 public static void Write(string path,string text){
  string temporary=path+".tmp-"+Guid.NewGuid().ToString("N");
  try{File.WriteAllText(temporary,text,new UTF8Encoding(false));if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}
  finally{if(File.Exists(temporary))File.Delete(temporary);}
 }
 public static void Update(string path,IDictionary<string,string> values){
  var pending=new Dictionary<string,string>(values,StringComparer.OrdinalIgnoreCase);var lines=new List<string>();
  if(File.Exists(path))foreach(string line in File.ReadAllLines(path)){
   int eq=line.IndexOf('=');string key=eq>0?line.Substring(0,eq).Trim():"";
   if(pending.ContainsKey(key)){lines.Add(key+"="+pending[key]);pending.Remove(key);}else lines.Add(line);
  }
  foreach(var item in pending)lines.Add(item.Key+"="+item.Value);
  Write(path,string.Join(Environment.NewLine,lines.ToArray())+Environment.NewLine);
 }
}

public sealed class BasicDeviceSettings {
 public ControllerProfile Profile=ControllerProfile.ControlSurface;
 public int Channel=1,PadBase=36,KeyboardStart=36,ScaleIndex,Root;
 public MidiClockSource ClockSource=MidiClockSource.Internal;
 public string ClockInput="Deluxe Mikro Manager Send";
 public double BasicTempo=120;
 public bool DisplayDim;
 public int FixedVelocity=127;
 public int PadColor=11;
 // Zero follows the Arp gate percentage. Positive values hold Keyboard Arp notes in milliseconds.
 public int KeyboardArpNoteMilliseconds;
 public AftertouchMode Aftertouch=AftertouchMode.Off;
 public bool Keyboard,Scale=true;
 public bool Chords;
 public ChordSettings Chord=new ChordSettings();
 public BasicDeviceSettings Clone(){var result=(BasicDeviceSettings)MemberwiseClone();result.Chord=Chord.Clone();return result;}
 public static string NormalizeClockInput(string value){return string.Equals(value,"Mikro Companion Send",StringComparison.OrdinalIgnoreCase)?"Deluxe Mikro Manager Send":value;}
 public static bool ValidSerial(string serial){if(string.IsNullOrEmpty(serial)||serial.Length>128)return false;foreach(char c in serial)if(c>127 || !char.IsLetterOrDigit(c))return false;return true;}
 public void Validate(){
  ClockInput=NormalizeClockInput(ClockInput);
  if(Chord==null)throw new FormatException("Missing chord settings");Chord.Validate();
  if(Channel<1||Channel>16||PadBase<0||PadBase>112||KeyboardStart<0||KeyboardStart>127||Root<0||Root>11||ScaleIndex<0||ScaleIndex>=BasicLayout.ScaleNames.Length || !Enum.IsDefined(typeof(ControllerProfile),Profile))throw new FormatException("Invalid device MIDI/layout settings");
  if(!Enum.IsDefined(typeof(MidiClockSource),ClockSource)||BasicTempo<20||BasicTempo>999||double.IsNaN(BasicTempo)||double.IsInfinity(BasicTempo))throw new FormatException("Invalid device clock settings");
  if(string.IsNullOrEmpty(ClockInput)||ClockInput.Length>128||ClockInput.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new FormatException("Invalid device clock input");
  if(FixedVelocity<1||FixedVelocity>127)throw new FormatException("Invalid device fixed velocity");
  if(PadColor<1||PadColor>17)throw new FormatException("Invalid pad color");
  if(KeyboardArpNoteMilliseconds<0||KeyboardArpNoteMilliseconds>2000)throw new FormatException("Invalid Keyboard Arp note length");
  if(!Enum.IsDefined(typeof(AftertouchMode),Aftertouch))throw new FormatException("Invalid device aftertouch mode");
 }
}

public sealed class BasicDeviceStore {
 readonly string path;readonly Dictionary<string,Dictionary<string,string>> sections=new Dictionary<string,Dictionary<string,string>>(StringComparer.OrdinalIgnoreCase);
 public BasicDeviceStore(string directory){path=Path.Combine(directory,"devices.ini");if(!File.Exists(path))return;Dictionary<string,string> current=null;
  foreach(string raw in File.ReadAllLines(path)){
   string line=raw.Trim();if(line.Length==0||line.StartsWith("#")||line.StartsWith(";"))continue;
   if(line.StartsWith("[")&&line.EndsWith("]")){string name=line.Substring(1,line.Length-2);if(!name.StartsWith("Mikro."))throw new FormatException("Invalid devices.ini section");string serial=name.Substring(6);if(!BasicDeviceSettings.ValidSerial(serial)||sections.ContainsKey(serial))throw new FormatException("Invalid or duplicate device serial");current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);sections.Add(serial,current);continue;}
   int eq=line.IndexOf('=');if(current==null||eq<=0)throw new FormatException("Invalid devices.ini entry");current[line.Substring(0,eq).Trim()]=line.Substring(eq+1).Trim();
  }
 }
 public BasicDeviceSettings Load(string serial,BasicDeviceSettings defaults=null){
  if(!BasicDeviceSettings.ValidSerial(serial))throw new ArgumentException("A valid device serial is required");
  var result=defaults==null?new BasicDeviceSettings():defaults.Clone();Dictionary<string,string> values;if(!sections.TryGetValue(serial,out values)){result.Validate();return result;}
  return DeviceSettingsCodec.FromValues(values,defaults);
 }
 public void Save(string serial,BasicDeviceSettings value){
  if(!BasicDeviceSettings.ValidSerial(serial))throw new ArgumentException("A valid device serial is required");value.Validate();
  var values=DeviceSettingsCodec.ToValues(value);
  Dictionary<string,string> previous;bool existed=sections.TryGetValue(serial,out previous);sections[serial]=values;
  try{var text=new StringBuilder("# Local settings, keyed by controller serial number\n");foreach(var section in sections){text.Append("\n[Mikro.").Append(section.Key).Append("]\n");foreach(var item in section.Value)text.Append(item.Key).Append('=').Append(item.Value).Append('\n');}LocalIni.Write(path,text.ToString());}
  catch{if(existed)sections[serial]=previous;else sections.Remove(serial);throw;}
 }
}
