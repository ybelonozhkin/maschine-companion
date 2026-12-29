using System;
using System.Globalization;
using System.Collections.Generic;
using DeluxeMikroManager.Localization;

static class Program {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void Reject(Action action,string message){bool failed=false;try{action();}catch(FormatException){failed=true;}catch(KeyNotFoundException){failed=true;}if(!failed)throw new Exception(message);}
 static int Main(){try{
  var culture=CultureInfo.CurrentCulture;var ui=CultureInfo.CurrentUICulture;
  foreach(UiPlatform platform in Enum.GetValues(typeof(UiPlatform))){var text=new UiText(platform,"system",new[]{"fi-FI"});Check(text.Language.ContentTag=="en","English fallback for unshipped translations");Check(text.Get("ui.help")=="Help","Common text available to every platform");HelpTopic help;Check(UiHelp.TryRead("clock",text,out help)&&help.Text.Contains("internal clock"),"Shared help embedded in the actual DLL");
   Check(UiText.AvailableLanguages(platform).Count==13,"All thirteen interface languages are available");
   foreach(var language in UiText.AvailableLanguages(platform)){var localized=new UiText(platform,language);Check(localized.Language.ContentTag==language,"Exact released locale");Check(localized.Get("ui.language")=="Language","Language label stays recognizable");Check(localized.Format("ui.version",new TextArgument("version","1.0.0")).Contains("1.0.0"),"Localized version template");Check(UiHelp.TryRead("playing",localized,out help)&&help.Text.Contains("Pad Mode")&&help.Text.Contains("MIDI 60"),"Localized help preserves hardware names and reset pitch");
    Check(!UiHelp.TryRead("komplete",localized,out help),"No hidden browser guide in any locale");
    string guide;Check(!UiGuide.TryRead("../private.md",localized,out guide),"Only explicitly catalogued guides may be loaded");
   }
  }
  var windows=new UiText(UiPlatform.Windows,"en");var android=new UiText(UiPlatform.Android,"en");
  Reject(()=>android.Get("windows.live_preferences_found"),"Windows copy leaked to Android");Reject(()=>windows.Get("android.summary"),"Android copy leaked to Windows");
  HelpTopic topic;Check(UiHelp.TryRead("setup",android,out topic)&&topic.Text.Contains("USB host")&&!topic.Text.Contains("Windows"),"Android setup selected by topic");Check(!UiHelp.TryRead("setup",new UiText(UiPlatform.MacOS),out topic),"Unimplemented Mac setup must not fall back to Windows");
  Check(UiHelp.TryRead("sound",android,out topic)&&topic.Text.Contains("instrument app supplies the sound"),"Sound troubleshooting is embedded for Android");
  Check(UiHelp.TryRead("patterns",windows,out topic)&&topic.Text.Contains("Data > MIDI pattern backups"),"Pattern backups use the actual Windows route");
  Check(!UiHelp.TryRead("komplete",windows,out topic)&&!UiHelp.TryRead("komplete",android,out topic),"Experimental browser help is excluded on both platforms");
  Check(windows.Format("ui.version",new TextArgument("version","0.6.0"))=="Version 0.6.0","Named complete message");
  Reject(()=>windows.Format("ui.version"),"Missing placeholder not detected");Reject(()=>windows.Format("ui.version",new TextArgument("version","x"),new TextArgument("extra",1)),"Unused argument not detected");
  // Synthetic resources test fallback/RTL mechanics, not shipped translations.
  var rows=new[]{new[]{"test.title","common","en","English"},new[]{"test.title","windows","en","Windows English"},new[]{"test.title","common","fr","French"},new[]{"test.number","common","en","Value: {number}"},new[]{"test.title","common","ar","RTL fixture"}};
  var regional=new UiText(UiPlatform.Windows,"fr-CA",null,rows,new[]{"en","fr","ar"});Check(regional.Get("test.title")=="French","Localized common text precedes English platform fallback");
  var fallback=new UiText(UiPlatform.Windows,"de",null,rows,new[]{"en","fr"});Check(fallback.Get("test.title")=="Windows English","Platform override before common English");
  Check(new UiText(UiPlatform.Windows,"ar",null,rows,new[]{"en","ar"}).IsRightToLeft,"Content controls layout direction");
  Check(CultureInfo.CurrentCulture.Equals(culture)&&CultureInfo.CurrentUICulture.Equals(ui),"No global culture mutation");
  Console.WriteLine("PASS actual shared localization DLL: platform isolation, complete templates, locale fallback, RTL and embedded help");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}}
}
