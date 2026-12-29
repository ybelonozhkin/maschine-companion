using System;
using System.Globalization;
using System.IO;

namespace DeluxeMikroManager.Localization {
 public static class UiGuide {
  // Original document paths stay stable for contextual history and internal
  // links. Only catalog-listed, embedded prose can override an English guide.
  public static bool TryRead(string document,UiText text,out string content){
   content=null;if(text.Platform!=UiPlatform.Windows)return false;
   var culture=CultureInfo.GetCultureInfo(text.Language.ContentTag);
   while(culture.Name.Length>0){
    foreach(var entry in CatalogData.Guides){
     if(!string.Equals(entry[0],document,StringComparison.Ordinal)||entry[1]!=culture.Name)continue;
     using(var stream=typeof(UiGuide).Assembly.GetManifestResourceStream("Dmm.Guides."+entry[2])){
      if(stream==null)throw new InvalidOperationException("Bundled guide missing: "+document);
      using(var reader=new StreamReader(stream)){content=reader.ReadToEnd();return true;}
     }
    }
    culture=culture.Parent;
   }
   return false;
  }
 }
}
