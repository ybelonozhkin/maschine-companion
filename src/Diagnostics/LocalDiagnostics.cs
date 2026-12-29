using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DeluxeMikroManager.Diagnostics {
 public sealed class DiagnosticLog : IDisposable {
  readonly object gate=new object();readonly StreamWriter writer;readonly int maximum;bool closed;
  public DiagnosticLog(string directory,string component,int maximumBytes=2097152){
   if(!Regex.IsMatch(component,@"^[a-z-]+$"))throw new ArgumentException("Invalid log component");if(maximumBytes<4096)throw new ArgumentOutOfRangeException("maximumBytes");maximum=maximumBytes;
   Directory.CreateDirectory(directory);Prune(directory,component+"-*.log",9);
   writer=new StreamWriter(Path.Combine(directory,component+"-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".log"),false,new UTF8Encoding(false));writer.AutoFlush=true;Header();
  }
  void Header(){writer.WriteLine(BuildIdentity.Summary);writer.WriteLine("UTC timestamps; local diagnostic log");}
  public void Write(string message){lock(gate){
   if(closed)return;string text=message??"";int limit=Math.Min(32768,maximum/8);if(text.Length>limit)text=text.Substring(0,limit)+" [truncated]";
   if(writer.BaseStream.Length+Encoding.UTF8.GetByteCount(text)+64>maximum){writer.Flush();writer.BaseStream.SetLength(0);writer.BaseStream.Position=0;Header();writer.WriteLine("Earlier session lines removed at size limit");}
   writer.WriteLine(DateTime.UtcNow.ToString("o")+" "+text);
  }}
  public void Dispose(){lock(gate){if(closed)return;closed=true;writer.Dispose();}}
  internal static void Prune(string directory,string pattern,int keep){var files=new List<FileInfo>();foreach(string path in Directory.GetFiles(directory,pattern)){var file=new FileInfo(path);if((file.Attributes&FileAttributes.ReparsePoint)==0)files.Add(file);}files.Sort((a,b)=>b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));for(int i=0;i<files.Count;i++)if(i>=keep||files[i].LastWriteTimeUtc<DateTime.UtcNow.AddDays(-30))try{files[i].Delete();}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 public static class CrashReport {
  public static void TryWrite(string directory,string component,Exception error){try{Directory.CreateDirectory(directory);DiagnosticLog.Prune(directory,"crash-*.txt",4);string text=BuildIdentity.Summary+"\nComponent: "+component+"\nUTC: "+DateTime.UtcNow.ToString("o")+"\n"+(error==null?"Unknown fatal error":error.ToString());if(text.Length>32768)text=text.Substring(0,32768);File.WriteAllText(Path.Combine(directory,"crash-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".txt"),text,new UTF8Encoding(false));}catch{}}
 }
 public static class SupportReport {
  public static string Redact(string text,IEnumerable<string> privateTokens){
   if(text==null)return "";if(privateTokens!=null)foreach(string token in privateTokens)if(!string.IsNullOrEmpty(token)&&token.Length>=3)text=Regex.Replace(text,Regex.Escape(token),"[private]",RegexOptions.IgnoreCase);
   text=Regex.Replace(text,@"(?i)(?:[a-z]:\\|\\\\)[^\r\n]*","[path removed]");
   text=Regex.Replace(text,@"/(?:Users|home|data/user)/[^\r\n]*","[path removed]");
   text=Regex.Replace(text,@"(?<![A-Za-z0-9._%+-])[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9.-]{1,253}\.[A-Za-z]{2,63}","[email removed]");return text;
  }
  public static string Create(string details,IEnumerable<string> directories,IEnumerable<string> tokens){
   var output=new StringBuilder(BuildIdentity.Summary+"\n\nKnown device IDs and personal paths are masked. Review this report before sharing.\n\n"+Redact(details,tokens));
   foreach(string directory in directories){if(!Directory.Exists(directory)||(File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)continue;var files=new List<FileInfo>();foreach(string file in Directory.GetFiles(directory)){string name=Path.GetFileName(file);if((name.StartsWith("manager-")||name.StartsWith("settings-")||name.StartsWith("crash-"))&&(name.EndsWith(".log")||name.EndsWith(".txt")))files.Add(new FileInfo(file));}files.Sort((a,b)=>b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));int count=0;foreach(var file in files){if(count++>=5||output.Length>=262144)break;if((file.Attributes&FileAttributes.ReparsePoint)!=0)continue;try{using(var stream=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){if(stream.Length>32768)stream.Position=stream.Length-32768;using(var reader=new StreamReader(stream,Encoding.UTF8))output.Append("\n--- ").Append(file.Name).Append(" ---\n").Append(Redact(reader.ReadToEnd(),tokens));}}catch(IOException){}catch(UnauthorizedAccessException){}}}
   if(output.Length>262144)output.Length=262144;return output.ToString();
  }
 }
}
