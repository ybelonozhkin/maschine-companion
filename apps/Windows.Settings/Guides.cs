using System;
using DeluxeMikroManager.Localization;
using DeluxeMikroManager.WindowsShell;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Text;

namespace DeluxeMikroManager.SettingsApp;

sealed partial class SettingsWindow {
 static readonly HashSet<string> guideFiles=new(StringComparer.OrdinalIgnoreCase){"GETTING-STARTED.md","basic/README.md","integrations/ableton/README.md","PRIVACY.md","THIRD-PARTY-NOTICES.md","docs/user/WINDOWS-INSTALLATION.md","launcher/README.md"};
 int renderedTables;string currentGuide="";bool openingGuide;
 sealed class GuideLocation {public string Page,Document;public double Offset;}
 readonly Stack<GuideLocation> guideHistory=new();
 GuideLocation[] restoredGuideHistory;
 internal void PreserveGuideHistory(SettingsWindow previous){restoredGuideHistory=previous.guideHistory.ToArray();}
 void RestoreGuideHistory(){if(restoredGuideHistory==null)return;guideHistory.Clear();for(int i=restoredGuideHistory.Length-1;i>=0;i--)guideHistory.Push(restoredGuideHistory[i]);restoredGuideHistory=null;guideBack.Content=GuideReturnLabel();}
 readonly Button guideBack=new Button();
 static bool IsLicense(string name)=>name.StartsWith("LICENSES/",StringComparison.Ordinal)&&!name.Contains("..")&&!name.Substring(9).Contains("/")&&name.EndsWith(".txt",StringComparison.OrdinalIgnoreCase);
 static bool AllowedGuide(string name)=>name.StartsWith("help:",StringComparison.Ordinal)&&UiHelp.TryRead(name.Substring(5),SettingsApplication.Texts,out _)||name=="LICENSE"||guideFiles.Contains(name)||IsLicense(name);
 void ShowGuide(string name){
  name=name.Replace('\\','/');if(!AllowedGuide(name))return;
  if(activePage=="help"&&guideHost.Visibility==Visibility.Visible&&currentGuide==name)return;
  guideHistory.Push(new GuideLocation{Page=activePage,Document=activePage=="help"&&guideHost.Visibility==Visibility.Visible?currentGuide:"",Offset=(pages[activePage] as ScrollViewer)?.VerticalOffset??0});
  DisplayGuide(name);
 }
 string GuideReturnLabel(){
  if(guideHistory.Count==0)return T("ui.back_to_help");var previous=guideHistory.Peek();
  if(previous.Document.Length>0)return previous.Document=="THIRD-PARTY-NOTICES.md"?T("ui.back_to_licenses"):T("ui.back_to_previous_page");
  return F("ui.back_to",A("page",destinations.TryGetValue(previous.Page,out var destination)?destination.Content.ToString():T("ui.settings")));
 }
 void ReturnFromGuide(){
  if(guideHistory.Count==0){Navigate("help");return;}var previous=guideHistory.Pop();
  if(previous.Document.Length>0)DisplayGuide(previous.Document);else Navigate(previous.Page);
  if(pages.TryGetValue(previous.Page,out var page)&&page is ScrollViewer scroll)DispatcherQueue.TryEnqueue(()=>scroll.ChangeView(null,previous.Offset,null,true));
 }
 void DisplayGuide(string name){
  bool license=name=="LICENSE"||IsLicense(name);openingGuide=true;try{Navigate("help");}finally{openingGuide=false;}
  currentGuide=name;helpHome.Visibility=Visibility.Collapsed;guideHost.Visibility=Visibility.Visible;guideHost.Children.Clear();
  guideBack.Content=GuideReturnLabel();guideBack.Click-=GuideBackClick;guideBack.Click+=GuideBackClick;Id(guideBack,"GuideBack");guideHost.Children.Add(guideBack);
  try{string text;if(name.StartsWith("help:",StringComparison.Ordinal)&&UiHelp.TryRead(name.Substring(5),SettingsApplication.Texts,out var topic))text="# "+topic.Title+"\n\n"+topic.Text;else if(!license&&UiGuide.TryRead(name,SettingsApplication.Texts,out var localized))text=localized;else {text=File.ReadAllText(Path.Combine(assets,name.Replace('/',Path.DirectorySeparatorChar)));if(SettingsApplication.Texts.Language.ContentTag!="en")guideHost.Children.Add(Label(T("ui.english_reference")));}if(license){var licenseText=ReadOnlyText(text);licenseText.MaxHeight=650;ScrollViewer.SetVerticalScrollBarVisibility(licenseText,ScrollBarVisibility.Auto);guideHost.Children.Add(licenseText);}else RenderGuide(text);}catch(Exception error){guideHost.Children.Add(Label(F("ui.could_not_open_guide",A("error",error.Message))));}
  if(pages["help"] is ScrollViewer scroll)DispatcherQueue.TryEnqueue(()=>scroll.ChangeView(null,0,null,true));
  if(name=="help:setup"||name=="help:playing"){string reference=name=="help:setup"?"GETTING-STARTED.md":"basic/README.md";guideHost.Children.Add(Action(T("ui.english_reference"),()=>ShowGuide(reference)));}
 }
 void GuideBackClick(object sender,RoutedEventArgs args){ReturnFromGuide();}
 static readonly Regex inlinePattern=new(@"\*\*([^*]+)\*\*|`([^`]+)`|\[([^\]]+)\]\(([^)]+)\)|\*([^*]+)\*");
 void Inline(InlineCollection target,string text){int start=0;foreach(Match match in inlinePattern.Matches(text)){
  if(match.Index>start)target.Add(new Run{Text=text.Substring(start,match.Index-start)});
  if(match.Groups[1].Success){var bold=new Bold();bold.Inlines.Add(new Run{Text=match.Groups[1].Value});target.Add(bold);}
  else if(match.Groups[2].Success)target.Add(new Run{Text=match.Groups[2].Value,FontFamily=new FontFamily("Consolas")});
  else if(match.Groups[3].Success){var link=new Hyperlink();link.Inlines.Add(new Run{Text=match.Groups[3].Value});string url=match.Groups[4].Value;link.Click+=async(s,e)=>await OpenGuideLink(url);target.Add(link);}
  else{var italic=new Italic();italic.Inlines.Add(new Run{Text=match.Groups[5].Value});target.Add(italic);}
  start=match.Index+match.Length;
 }if(start<text.Length)target.Add(new Run{Text=text.Substring(start)});}
 async System.Threading.Tasks.Task OpenGuideLink(string url){
   try{if(Uri.TryCreate(url,UriKind.Absolute,out var uri)){if(uri.Scheme=="https"||uri.Scheme=="http"){
#if UI_PREVIEW
    await Message(T("ui.website"),uri.AbsoluteUri);
#else
    await Windows.System.Launcher.LaunchUriAsync(uri);
#endif
   }}
   else{string path=Path.GetFullPath(Path.Combine(assets,Path.GetDirectoryName(currentGuide)??"",url.Split('#')[0]));string relative=Path.GetRelativePath(assets,path).Replace('\\','/');if(AllowedGuide(relative))ShowGuide(relative);}}catch(Exception error){await Message(T("ui.could_not_open_link"),error.Message);}
 }
 RichTextBlock Paragraph(string text,int headingLevel=0,bool code=false){
  var block=new RichTextBlock{IsTextSelectionEnabled=true,TextWrapping=TextWrapping.Wrap,FontSize=headingLevel==1?26:headingLevel==2?20:headingLevel>0?17:14,Margin=new Thickness(0,headingLevel>0?12:0,0,4)};
  var paragraph=new Paragraph();if(headingLevel>0)paragraph.FontWeight=FontWeights.SemiBold;
  if(code)paragraph.Inlines.Add(new Run{Text=text,FontFamily=new FontFamily("Consolas")});else Inline(paragraph.Inlines,text);block.Blocks.Add(paragraph);return block;
 }
 static string[] Cells(string line){return line.Trim().Trim('|').Split('|');}
 static bool TableRule(string line){foreach(string cell in Cells(line))if(!Regex.IsMatch(cell.Trim(),@"^:?-{3,}:?$"))return false;return true;}
 void RenderGuide(string markdown){
  renderedTables=0;string[] lines=DocumentFlow.Lines(markdown);bool code=false;
  for(int index=0;index<lines.Length;index++){
   string line=lines[index];if(line.TrimStart().StartsWith("```",StringComparison.Ordinal)){code=!code;continue;}
   if(code){guideHost.Children.Add(Paragraph(line,code:true));continue;}
   if(line.StartsWith("|")&&index+1<lines.Length&&TableRule(lines[index+1])){
    var table=new Grid{ColumnSpacing=16,RowSpacing=0,Margin=new Thickness(0,6,0,12)};int columns=Cells(line).Length;for(int c=0;c<columns;c++)table.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(c==0&&columns==2?1:columns==2?2:1,GridUnitType.Star)});
    int row=0;index++;for(;;){table.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});string[] values=Cells(line);
     for(int col=0;col<columns;col++){var text=Paragraph(col<values.Length?values[col].Trim():"");if(row==0)text.FontWeight=FontWeights.SemiBold;var cell=new Border{Style=(Style)Application.Current.Resources["TableCellSurface"],Padding=new Thickness(0,8,0,8),BorderThickness=new Thickness(0,0,0,1),Child=text};Grid.SetRow(cell,row);Grid.SetColumn(cell,col);table.Children.Add(cell);}
     row++;if(index+1>=lines.Length||!lines[index+1].StartsWith("|"))break;line=lines[++index];
    }guideHost.Children.Add(table);renderedTables++;continue;
   }
   var headingMatch=Regex.Match(line,@"^(#{1,6})\s+(.+)$");if(headingMatch.Success){guideHost.Children.Add(Paragraph(headingMatch.Groups[2].Value,headingMatch.Groups[1].Length));continue;}
   var list=Regex.Match(line,@"^\s*([-*+]|\d+[.)])\s+(.+)$");if(list.Success){string marker=list.Groups[1].Value;guideHost.Children.Add(Paragraph((marker.Length==1&&!char.IsDigit(marker[0])?"•":marker)+"  "+list.Groups[2].Value));continue;}
   if(line.Length>0)guideHost.Children.Add(Paragraph(line));
  }
 }
}
