using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DeluxeMikroManager.Localization {
 public enum UiPlatform { Windows, Android, MacOS, IOS, Linux }
 public sealed class TextArgument {
  public string Name {get;private set;} public object Value {get;private set;}
  public TextArgument(string name,object value){Name=name;Value=value;}
 }
 // Immutable per-host context. Resolving interface copy never changes global
 // cultures, persisted musical settings, hardware labels or protocol identifiers.
 public sealed class UiText {
  readonly Dictionary<string,string> entries;
  static readonly Regex token=new Regex(@"\{([A-Za-z][A-Za-z0-9_]*)\}");
  public UiPlatform Platform {get;private set;}
  public LanguageResolution Language {get;private set;}
  public bool IsRightToLeft {get{return CultureInfo.GetCultureInfo(Language.ContentTag).TextInfo.IsRightToLeft;}}
  static string Scope(UiPlatform platform){if(!Enum.IsDefined(typeof(UiPlatform),platform))throw new ArgumentOutOfRangeException("platform");return platform.ToString().ToLowerInvariant();}
  public static IList<string> AvailableLanguages(UiPlatform platform){var result=new List<string>();string scope=Scope(platform);foreach(var row in CatalogData.Languages)if(row[0]==scope)result.Add(row[1]);return result.AsReadOnly();}
  public UiText(UiPlatform platform,string preference="system",IEnumerable<string> systemLanguages=null):this(platform,preference,systemLanguages,CatalogData.Rows,AvailableLanguages(platform)){}
  internal UiText(UiPlatform platform,string preference,IEnumerable<string> systemLanguages,IEnumerable<string[]> rows,IEnumerable<string> languages){
   Platform=platform;string scope=Scope(platform);Language=UiLanguage.Resolve(preference,systemLanguages,languages);
   var materialized=new List<string[]>(rows);var identities=new HashSet<string>(StringComparer.Ordinal);foreach(var row in materialized){if(row.Length!=4)throw new ArgumentException("Resource row must contain key, platform, language, text");if(!identities.Add(row[0]+"|"+row[1]+"|"+row[2]))throw new ArgumentException("Duplicate resource row");}
   entries=new Dictionary<string,string>(StringComparer.Ordinal);
   var cultures=new List<string>();var culture=CultureInfo.GetCultureInfo(Language.ContentTag);while(culture.Name.Length>0){cultures.Add(culture.Name);culture=culture.Parent;}if(!cultures.Contains("en"))cultures.Add("en");
   // Reverse assignment: a specific language wins before platform fallback.
   for(int i=cultures.Count-1;i>=0;i--)foreach(string audience in new[]{"common",scope})foreach(var row in materialized)if(row[1]==audience&&row[2]==cultures[i])entries[row[0]]=row[3];
  }
  public string Get(string key){string value;if(key==null||!entries.TryGetValue(key,out value))throw new KeyNotFoundException("Missing "+Scope(Platform)+" resource: "+key);return value;}
  public string Format(string key,params TextArgument[] arguments){
   var values=new Dictionary<string,object>(StringComparer.Ordinal);foreach(var item in arguments??new TextArgument[0]){if(item==null||string.IsNullOrEmpty(item.Name)||values.ContainsKey(item.Name))throw new ArgumentException("Named text arguments must be unique");values.Add(item.Name,item.Value);}
   string template=Get(key);var used=new HashSet<string>(StringComparer.Ordinal);var culture=CultureInfo.GetCultureInfo(Language.RequestedTag);
   string result=token.Replace(template,match=>{string name=match.Groups[1].Value;object value;if(!values.TryGetValue(name,out value))throw new FormatException("Missing text argument: "+name);used.Add(name);var formatted=value as IFormattable;return formatted!=null?formatted.ToString(null,culture):value==null?"":value.ToString();});
   if(used.Count!=values.Count)throw new FormatException("Unused text argument");return result;
  }
 }
}
