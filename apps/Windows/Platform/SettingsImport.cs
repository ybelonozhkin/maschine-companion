using System;
using System.IO;
using System.Collections.Generic;

static class SettingsImport {
 public static void Validate(string source){
  Settings.Load(Path.Combine(source,"companion.ini"));
  string devices=Path.Combine(source,"devices.ini");
  if(!File.Exists(devices))return;
  var store=new BasicDeviceStore(source);
  foreach(string raw in File.ReadAllLines(devices)){
   string line=raw.Trim();if(line.StartsWith("[Mikro.")&&line.EndsWith("]"))store.Load(line.Substring(7,line.Length-8));
  }
 }
 public static string Copy(string source,string destination){
  source=Path.GetFullPath(source);destination=Path.GetFullPath(destination);
  if(string.Equals(source.TrimEnd('\\'),destination.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Choose a different previous installation folder.");
  Validate(source);Directory.CreateDirectory(destination);
  string backup=Path.Combine(destination,"imports",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
  Directory.CreateDirectory(backup);
  var copied=new List<string>();var previous=new HashSet<string>();
  try{
   foreach(string name in new[]{"companion.ini","devices.ini"}){
    string from=Path.Combine(source,name),to=Path.Combine(destination,name);if(!File.Exists(from))continue;
    if(File.Exists(to)){File.Copy(to,Path.Combine(backup,name));previous.Add(name);}
    // Keep a staged source copy so the selected installation remains untouched.
    string staged=Path.Combine(backup,name+".incoming");File.Copy(from,staged);
   }
   ValidateIncoming(backup);
   foreach(string name in new[]{"companion.ini","devices.ini"}){
    string staged=Path.Combine(backup,name+".incoming");if(!File.Exists(staged))continue;
    string to=Path.Combine(destination,name);if(File.Exists(to))File.Replace(staged,to,null);else File.Move(staged,to);copied.Add(name);
   }
   return backup;
  }catch{
   foreach(string name in copied){string to=Path.Combine(destination,name);if(previous.Contains(name))File.Copy(Path.Combine(backup,name),to,true);else File.Delete(to);}
   throw;
  }
 }
 static void ValidateIncoming(string backup){
  // Validate the actual staged bytes, including a source modified during copying.
  string folder=Path.Combine(backup,"validated");Directory.CreateDirectory(folder);
  foreach(string name in new[]{"companion.ini","devices.ini"})if(File.Exists(Path.Combine(backup,name+".incoming")))File.Copy(Path.Combine(backup,name+".incoming"),Path.Combine(folder,name));
  Validate(folder);
 }
}
