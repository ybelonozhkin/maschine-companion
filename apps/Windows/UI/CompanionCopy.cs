using System;
using System.Collections.Generic;
using System.Windows.Forms;
using DeluxeMikroManager.Localization;

partial class Companion {
 UiText interfaceText;string interfacePreference;
 UiText Texts {get{string preference=settings.UiLanguage;if(interfaceText==null||interfacePreference!=preference){interfaceText=new UiText(UiPlatform.Windows,preference,new[]{System.Globalization.CultureInfo.CurrentUICulture.Name});interfacePreference=preference;}return interfaceText;}}
 string T(string key){return Texts.Get(key);}
 string F(string key,params TextArgument[] arguments){return Texts.Format(key,arguments);}
 readonly Dictionary<ToolStripItem,string> trayCopy=new Dictionary<ToolStripItem,string>();
 void RememberTrayCopy(ToolStripItemCollection items,Dictionary<string,string> keys){foreach(ToolStripItem item in items){if(!ReferenceEquals(item,retryMidiItem)){string key;if(keys.TryGetValue(item.Text,out key))trayCopy[item]=key;else foreach(var candidate in keys)if(T(candidate.Value)==item.Text){trayCopy[item]=candidate.Value;break;}}var menu=item as ToolStripMenuItem;if(menu!=null)RememberTrayCopy(menu.DropDownItems,keys);}}
 void RefreshTrayCopy(){foreach(var pair in trayCopy)pair.Key.Text=T(pair.Value);}
}
