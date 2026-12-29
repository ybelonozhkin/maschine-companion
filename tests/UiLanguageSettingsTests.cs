using System;
using System.IO;

static class UiLanguageSettingsTests {
 public static void Main(){
  string root=Path.Combine(Path.GetTempPath(),"DmmLanguage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);string path=Path.Combine(root,"companion.ini");
  File.WriteAllText(path,"# keep\nBasicTempo=123.5\nFixedVelocity=72\n");
  if(Settings.Load(path).UiLanguage!="system")throw new Exception("Existing settings must keep OS language preference");
  LocalIni.Update(path,new System.Collections.Generic.Dictionary<string,string>{{"UiLanguage","de"}});var settings=Settings.Load(path);
  if(settings.UiLanguage!="de"||settings.BasicTempo!=123.5||settings.FixedVelocity!=72||!File.ReadAllText(path).Contains("# keep"))throw new Exception("Language persistence changed musical settings");
  string destination=Path.Combine(root,"imported");Directory.CreateDirectory(destination);SettingsImport.Copy(root,destination);
  if(Settings.Load(Path.Combine(destination,"companion.ini")).UiLanguage!="de")throw new Exception("Settings import lost language preference");
  Console.WriteLine("PASS language preference persistence, prior config compatibility and settings import");
 }
}
