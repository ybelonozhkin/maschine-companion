using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

namespace DeluxeMikroManager.Localization {
 public sealed class HelpTopic {
  public string Id {get;internal set;} public string Title {get;internal set;} public string Text {get;internal set;} public string Language {get;internal set;}
 }
 public static class UiHelp {
  public static bool TryRead(string topic,UiText text,out HelpTopic result){
   result=null;string scope=text.Platform.ToString().ToLowerInvariant();
   var languages=new List<string>();var culture=CultureInfo.GetCultureInfo(text.Language.ContentTag);while(culture.Name.Length>0){languages.Add(culture.Name);culture=culture.Parent;}if(!languages.Contains("en"))languages.Add("en");
   foreach(string language in languages)foreach(string platform in new[]{scope,"common"})foreach(var row in CatalogData.Help){
    if(row[0]!=topic||row[1]!=platform||row[2]!=language)continue;
    using(var stream=typeof(UiHelp).Assembly.GetManifestResourceStream("Dmm.Help."+row[4])){
     if(stream==null)throw new InvalidOperationException("Bundled help resource missing: "+topic);
     using(var reader=new StreamReader(stream)){result=new HelpTopic{Id=topic,Title=text.Get(row[3]),Text=reader.ReadToEnd(),Language=language};return true;}
    }
   }return false;
  }
 }
}
