using System;
using System.IO;

static class AppStorageTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception("FAIL "+message);}
 static void Rejected(Action action){bool failed=false;try{action();}catch(FormatException){failed=true;}catch(Exception ex){if(ex.Message.StartsWith("Unknown config"))failed=true;else throw;}Check(failed,"invalid import rejected");}
 public static int Main(){
  string root=Path.Combine(Path.GetTempPath(),"DmmStorage-"+Guid.NewGuid().ToString("N"));string assets=Path.Combine(root,"assets"),data=Path.Combine(root,"user data"),source=Path.Combine(root,"previous");
  Directory.CreateDirectory(assets);Directory.CreateDirectory(source);File.WriteAllText(Path.Combine(assets,"companion.example.ini"),"# defaults\nFixedVelocity=90\n");
  Check(AppPaths.UnpackagedData(assets,root)==assets,"development checkout uses local settings");
  File.WriteAllText(Path.Combine(assets,"manager.install"),"installer");
  var desktop=AppPaths.UnpackagedData(assets,root);
  Check(desktop==Path.Combine(root,"Deluxe Mikro Manager","Desktop"),"setup data outside binaries");
  Check(new AppPaths(assets,desktop,false).FirstRun,"first installed launch");
  File.WriteAllText(Path.Combine(desktop,"companion.ini"),"FixedVelocity=73");
  Check(!new AppPaths(assets,desktop,false).FirstRun&&Settings.Load(Path.Combine(desktop,"companion.ini")).FixedVelocity==73,"setup upgrade retains settings");
  var paths=new AppPaths(assets,data,true);Check(paths.FirstRun&&Settings.Load(Path.Combine(data,"companion.ini")).FixedVelocity==90,"packaged first-run defaults");
  Check(!Directory.Exists(Path.Combine(assets,"logs"))&&!File.Exists(Path.Combine(assets,"companion.ini")),"assets remain separate from writable data");
  File.WriteAllText(Path.Combine(data,"companion.ini"),"# previous user setting\nFixedVelocity=79\n");
  Check(!new AppPaths(assets,data,true).FirstRun&&Settings.Load(Path.Combine(data,"companion.ini")).FixedVelocity==79,"update preserves existing settings");
  File.WriteAllText(Path.Combine(source,"companion.ini"),"UnknownOption=true\n");Rejected(()=>SettingsImport.Copy(source,data));Check(Settings.Load(Path.Combine(data,"companion.ini")).FixedVelocity==79,"invalid INI leaves previous settings");
  File.WriteAllText(Path.Combine(source,"companion.ini"),"# retained source comment\nFixedVelocity=101\n");File.WriteAllText(Path.Combine(source,"devices.ini"),"[Mikro.TEST0123]\nMidiChannel=19\n");
  Rejected(()=>SettingsImport.Copy(source,data));Check(Settings.Load(Path.Combine(data,"companion.ini")).FixedVelocity==79,"invalid device leaves previous settings");
  File.WriteAllText(Path.Combine(source,"devices.ini"),"[Mikro.TEST0123]\nMidiChannel=6\nPadBase=52\n");
  string backup=SettingsImport.Copy(source,data);Check(Settings.Load(Path.Combine(data,"companion.ini")).FixedVelocity==101,"valid import applied");Check(Settings.Load(Path.Combine(backup,"companion.ini")).FixedVelocity==79,"previous INI backed up");
  Check(new BasicDeviceStore(data).Load("TEST0123").Channel==6&&File.ReadAllText(Path.Combine(source,"companion.ini")).Contains("retained source comment"),"device values and source preserved");
  File.WriteAllText(Path.Combine(source,"companion.ini"),"FixedVelocity=102\n");
  using(var locked=new FileStream(Path.Combine(data,"devices.ini"),FileMode.Open,FileAccess.Read,FileShare.Read)){
   bool failed=false;try{SettingsImport.Copy(source,data);}catch(IOException){failed=true;}Check(failed,"locked second file fails import");
  }
  Check(Settings.Load(Path.Combine(data,"companion.ini")).FixedVelocity==101,"failed second replacement rolls back first");
  Console.WriteLine("PASS packaged data separation, first run, settings retention and validated import/backup/rollback");return 0;
 }
}
