using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace DeluxeMikroManager.WindowsShell {
 public sealed class AbletonLibraryLocation {
  public bool Detected {get;internal set;}
  public string VersionName {get;internal set;}="";
  public string UserLibrary {get;internal set;}="";
 }
 // Only normal per-user Live preferences are read. Discovery never starts Live.
 public static class AbletonLibraryDiscovery {
  public static AbletonLibraryLocation Find(string preferencesRoot){
   var result=new AbletonLibraryLocation();
   try{
    if(!Directory.Exists(preferencesRoot))return result;
    var candidates=Directory.GetDirectories(preferencesRoot).Select(path=>new {Path=path,Match=Regex.Match(Path.GetFileName(path),@"^Live (12\.\d+(?:\.\d+)?)(?:[ab]\d+)?$")})
     .Where(item=>item.Match.Success).OrderByDescending(item=>Version.Parse(item.Match.Groups[1].Value)).ThenByDescending(item=>Directory.GetLastWriteTimeUtc(item.Path));
    foreach(var item in candidates){
     string config=Path.Combine(item.Path,"Preferences","Library.cfg");if(!File.Exists(config))continue;
     result.Detected=true;if(result.VersionName.Length==0)result.VersionName=Path.GetFileName(item.Path);
     try{
      var options=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4*1024*1024};
      var document=new XmlDocument{XmlResolver=null};using(var stream=new FileStream(config,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))using(var reader=XmlReader.Create(stream,options))document.Load(reader);
      var project=document.SelectSingleNode("//UserLibrary/LibraryProject");
      string parent=project?.SelectSingleNode("ProjectPath/@Value")?.Value,name=project?.SelectSingleNode("ProjectName/@Value")?.Value;
      if(string.IsNullOrWhiteSpace(parent)||string.IsNullOrWhiteSpace(name)||!Path.IsPathRooted(parent)||Path.IsPathRooted(name))continue;
      string library=Path.GetFullPath(Path.Combine(parent,name));if(!Directory.Exists(library))continue;
      result.VersionName=Path.GetFileName(item.Path);result.UserLibrary=library;break;
     }catch(IOException){}catch(UnauthorizedAccessException){}catch(XmlException){}catch(ArgumentException){}
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
   return result;
  }
 }
}
