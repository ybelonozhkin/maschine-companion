using System;
using System.Globalization;
using DeluxeMikroManager.Localization;

static class UiLanguageTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 public static void Main(){
  Check(UiLanguage.NormalizePreference(" SYSTEM ")=="system","System choice remains distinct from a fixed language");
  Check(UiLanguage.Resolve("fi",new[]{"ja"}).ContentTag=="en","Untranslated selection uses English");
  var system=UiLanguage.Resolve("system",new[]{"de-DE","es-MX"},new[]{"en","es"});
  Check(system.ContentTag=="es"&&system.UsesSystemPreference,"OS preference list tries the next supported language before English fallback");
  Check(UiLanguage.Resolve("pt-BR",null,new[]{"en","pt"}).ContentTag=="pt","Regional preference can use its parent language");
  Check(UiLanguage.Resolve("pt-BR",null,new[]{"en","pt-BR","pt"}).ContentTag=="pt-BR","Exact regional translation takes priority");
  Check(UiLanguage.Resolve("zh-Hant-HK",null,new[]{"en","zh-Hant","zh-Hans"}).ContentTag=="zh-Hant","Script fallback preserves Traditional Chinese");
  Check(UiLanguage.Resolve("system",new[]{"../bad","fr-FR"}).ContentTag=="fr","Malformed OS input is safely skipped");
  Check(UiLanguage.Resolve("pt-AO",null).ContentTag=="pt-PT","Neutral Portuguese uses European Portuguese");
  Check(UiLanguage.Resolve("pt-BR",null).ContentTag=="pt-BR","Brazilian Portuguese retains its regional translation");
  Check(UiLanguage.Resolve("system",new[]{"ko-KR","en"}).ContentTag=="ko","Korean OS preference selects the released Korean translation");
  bool rejected=false;try{UiLanguage.NormalizePreference("../../en");}catch(FormatException){rejected=true;}Check(rejected,"Preference cannot contain a file path");
  rejected=false;try{UiLanguage.Resolve("fr",null,new[]{"fr"});}catch(ArgumentException){rejected=true;}Check(rejected,"An English fallback must exist");
  var format=CultureInfo.CurrentCulture;var ui=CultureInfo.CurrentUICulture;
  UiLanguage.Resolve("de",new[]{"ja"});
  Check(CultureInfo.CurrentCulture.Equals(format)&&CultureInfo.CurrentUICulture.Equals(ui),"Language policy never changes process/thread formatting or UI cultures");
  Console.WriteLine("PASS shared language preference, regional/script fallback, OS priorities and culture isolation");
 }
}
