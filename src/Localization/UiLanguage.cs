using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DeluxeMikroManager.Localization {
 public sealed class LanguageOption {
  public string Tag {get;private set;} public string NativeName {get;private set;}
  public LanguageOption(string tag,string nativeName){Tag=tag;NativeName=nativeName;}
  public override string ToString(){return NativeName;}
 }
 public sealed class LanguageResolution {
  public string RequestedTag {get;internal set;} public string ContentTag {get;internal set;}
  public bool UsesSystemPreference {get;internal set;}
 }
 // Shared policy only: platform hosts supply OS preferences and persist the choice.
 // This class never changes thread culture, MIDI settings, or controller labels.
 public static class UiLanguage {
  public const string SystemDefault="system",SelectorLabel="Language";
  static readonly IList<LanguageOption> choices=Array.AsReadOnly(new[]{
   new LanguageOption(SystemDefault,"System default"),new LanguageOption("en","English"),
   new LanguageOption("ko","한국어"),new LanguageOption("ja","日本語"),new LanguageOption("es","Español"),new LanguageOption("fr","Français"),
   new LanguageOption("it","Italiano"),new LanguageOption("de","Deutsch"),new LanguageOption("nl","Nederlands"),
   new LanguageOption("pt-PT","Português (Portugal)"),new LanguageOption("pt-BR","Português (Brasil)"),
   new LanguageOption("es-MX","Español (México)"),new LanguageOption("pl","Polski"),new LanguageOption("ru","Русский")
  });
  static readonly IList<string> released=ReleasedLanguages();
  static IList<string> ReleasedLanguages(){var result=new List<string>();foreach(var row in CatalogData.Languages)if(!result.Contains(row[1]))result.Add(row[1]);return result.AsReadOnly();}
  public static IList<LanguageOption> Choices {get{return choices;}}
  // Preview choices are not an assertion that translations have shipped.
  public static IList<string> AvailableContentLanguages {get{return released;}}
  public static string NormalizePreference(string value){
   if(string.IsNullOrWhiteSpace(value))return SystemDefault;
   value=value.Trim();
   if(string.Equals(value,SystemDefault,StringComparison.OrdinalIgnoreCase))return SystemDefault;
   if(value.Length>64||!Regex.IsMatch(value,@"^[A-Za-z]{2,8}(?:-[A-Za-z0-9]{1,8})*$"))throw new FormatException("UiLanguage must be system or a language tag such as en or pt-BR.");
   try{return CultureInfo.GetCultureInfo(value).Name;}catch(CultureNotFoundException){throw new FormatException("Unknown UiLanguage tag: "+value);}
  }
  public static LanguageResolution Resolve(string preference,IEnumerable<string> systemPreferences,IEnumerable<string> available=null){
   preference=NormalizePreference(preference);var supported=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(string tag in available??released){string normalized=NormalizePreference(tag);if(normalized==SystemDefault)throw new ArgumentException("Content languages must be explicit.");supported.Add(normalized);}
   if(!supported.Contains("en"))throw new ArgumentException("English fallback content is required.");
   var requested=new List<string>();bool system=preference==SystemDefault;
   if(system){if(systemPreferences!=null)foreach(string tag in systemPreferences)try{string normalized=NormalizePreference(tag);if(normalized!=SystemDefault)requested.Add(normalized);}catch(FormatException){}}
   else requested.Add(preference);
   if(requested.Count==0)requested.Add("en");
   foreach(string candidate in requested){
    var culture=CultureInfo.GetCultureInfo(candidate);
    while(culture.Name.Length>0){if(supported.Contains(culture.Name))return new LanguageResolution{RequestedTag=requested[0],ContentTag=culture.Name,UsesSystemPreference=system};if(culture.Name=="pt"&&supported.Contains("pt-PT"))return new LanguageResolution{RequestedTag=requested[0],ContentTag="pt-PT",UsesSystemPreference=system};culture=culture.Parent;}
   }
   return new LanguageResolution{RequestedTag=requested[0],ContentTag="en",UsesSystemPreference=system};
  }
 }
}
