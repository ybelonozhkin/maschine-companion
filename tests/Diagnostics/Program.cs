using System;
using System.IO;
using System.Linq;
using DeluxeMikroManager.Diagnostics;
static class Program {
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static int Main(){string root=Path.Combine(Path.GetTempPath(),"Dmm-diagnostics-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);try{
  Check(BuildIdentity.Version.Split('.').Length==3,"Product version");
  for(int i=0;i<14;i++)using(var log=new DiagnosticLog(root,"manager",4096)){for(int n=0;n<80;n++)log.Write(new string('x',180));}
  var logs=Directory.GetFiles(root,"manager-*.log");Check(logs.Length==10,"Bounded session history");foreach(string file in logs){Check(new FileInfo(file).Length<=4096,"Bounded file size");Check(File.ReadAllText(file).StartsWith(BuildIdentity.Summary),"Version/build survive log rollover");}
  var old=Path.Combine(root,"manager-old.log");File.WriteAllText(old,"old");File.SetLastWriteTimeUtc(old,DateTime.UtcNow.AddDays(-31));File.WriteAllText(Path.Combine(root,"user-midi.mid"),"private music");using(var log=new DiagnosticLog(root,"manager"))log.Write(@"controller serial ABC12345; file C:\Users\Alice\Song.als; alice@example.com");Check(!File.Exists(old),"Expired logs removed at next startup");
  for(int i=0;i<8;i++)CrashReport.TryWrite(root,"test",new InvalidOperationException("test crash"));Check(Directory.GetFiles(root,"crash-*.txt").Length==5,"Bounded crash reports");Check(File.ReadAllText(Directory.GetFiles(root,"crash-*.txt")[0]).Contains(BuildIdentity.Id),"Crash has exact build");
  string redacted=SupportReport.Redact(@"ABC12345 C:\Users\Alice\Song.als"+"\n"+@"\\server\share\secret"+"\nalice@example.com\n/home/alice/song",new[]{"ABC12345"});Check(!redacted.Contains("ABC12345")&&!redacted.Contains("Alice")&&!redacted.Contains("server")&&!redacted.Contains("example.com")&&!redacted.Contains("/home/alice"),"Known identifiers, paths and email are masked");
  Check(SupportReport.Redact(new string('x',200000),null).Length==200000,"Long non-email diagnostic text remains bounded work");
  File.WriteAllText(Path.Combine(root,"devices.ini"),"not for support: ABC12345");string report=SupportReport.Create("ABC12345",new[]{root},new[]{"ABC12345"});Check(!report.Contains("private music")&&!report.Contains("not for support")&&!report.Contains("ABC12345"),"Support allowlist excludes music/settings");Check(report.Length<=262144,"Support size bound");
  Console.WriteLine("PASS build identity, diagnostic retention/rollover, local crash records and masked support allowlist");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}finally{Directory.Delete(root,true);}}
}
