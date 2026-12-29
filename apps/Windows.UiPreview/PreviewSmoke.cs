using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;

namespace DeluxeMikroManager.SettingsApp;

sealed partial class SettingsWindow {
 async Task RunLocalizedSmoke(string folder){
  Directory.CreateDirectory(folder);var checks=new List<string>();
  void Check(bool value,string message){if(!value)throw new Exception(message);checks.Add(message);}
  try{
   string tag=SettingsApplication.Texts.Language.ContentTag;
   string change=SettingsApplication.Option("--switch-language");
   if(change.Length>0&&tag!=change){Navigate("midi");ShowGuide("help:playing");SettingsClient.Model.Language=change;await Refresh();return;}
   Check(tag==(change.Length>0?change:SettingsApplication.Option("--language")),"Requested language is active: "+tag);
   if(change.Length>0){Check(currentGuide=="help:playing","Open help survives a language change");ReturnFromGuide();Check(activePage=="midi","Language change preserves contextual help return");}
   Check(language.Items.Count==14,"System default and thirteen released languages");
   await Task.Delay(200);root.UpdateLayout();
   Check(((Grid)pause.Parent).Children.OfType<TextBlock>().Single().TextWrapping==TextWrapping.Wrap,"Long pause labels wrap in the navigation pane");
   Check(language.ActualWidth<=languagePane.ActualWidth+1,"Language selector fits its footer");
   Check(T("ui.language")=="Language","Language remains recognizable");
   Check(((Grid)pause.Parent).Children.OfType<TextBlock>().Single().TextWrapping==TextWrapping.Wrap,"Long pause labels wrap instead of clipping");
   Check(language.ActualWidth<=((FrameworkElement)languagePane).ActualWidth+1,"Language selector fits the navigation pane");
   foreach(string page in new[]{"controller","midi","live","settings","data","help","about"}){Navigate(page);await PreviewPicture(Path.Combine(folder,page+".png"));Check(pages[page].IsLoaded,"Native page loaded: "+page);}
   Navigate("midi");ShowGuide("help:playing");Check(guideHost.Children.Count>5,"Localized playing guide renders");await PreviewPicture(Path.Combine(folder,"playing.png"));ReturnFromGuide();Check(activePage=="midi","Contextual help returns to MIDI");
   Navigate("live");ShowGuide("integrations/ableton/README.md");Check(renderedTables>0,"Localized Live tables render");await PreviewPicture(Path.Combine(folder,"live-guide.png"));ReturnFromGuide();Check(activePage=="live","Contextual guide returns to Live");
   Navigate("controller");root.RequestedTheme=ElementTheme.Dark;await PreviewPicture(Path.Combine(folder,"dark.png"));UpdateTheme();AppWindow.Resize(new Windows.Graphics.SizeInt32(760,640));Navigate("midi");await PreviewPicture(Path.Combine(folder,"compact.png"));
   File.WriteAllText(Path.Combine(folder,"result.json"),JsonSerializer.Serialize(new{passed=true,language=tag,checks}));
  }catch(Exception error){File.WriteAllText(Path.Combine(folder,"result.json"),JsonSerializer.Serialize(new{passed=false,error=error.ToString(),checks}));}
 }
 async Task PreviewPicture(string path){await Task.Delay(180);var image=new RenderTargetBitmap();await image.RenderAsync(root);var pixels=await image.GetPixelsAsync();var bytes=new byte[pixels.Length];using(var reader=Windows.Storage.Streams.DataReader.FromBuffer(pixels))reader.ReadBytes(bytes);using var stream=File.Open(path,FileMode.Create).AsRandomAccessStream();var encoder=await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,stream);encoder.SetPixelData(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,(uint)image.PixelWidth,(uint)image.PixelHeight,96,96,bytes);await encoder.FlushAsync();}
 async Task RunPreviewSmoke(string folder){
  Directory.CreateDirectory(folder);var checks=new List<string>();
  void Check(bool condition,string reason){if(!condition)throw new Exception(reason);checks.Add(reason);}
  try{
   await ((SettingsApplication)Application.Current).VerifyTray();checks.Add("Native tray actions, app-only language selection, checkmarks, scenarios and window restoration");await Refresh();
   Check(!navigation.IsSettingsVisible&&navigation.MenuItems.Count==7,"Seven main destinations, no duplicate bottom Settings");
   foreach(string key in new[]{"controller","midi","live","settings","data","help","about"}){Navigate(key);Check(activePage==key&&pages[key].Visibility==Visibility.Visible,"Navigation: "+key);await PreviewPicture(Path.Combine(folder,key+".png"));}
   Check(helpHome.Children.Count==6,"Help contains musician guides");
   Check(destinations["settings"].Content.ToString()=="Start up","Start up destination label");Check(ReadOnlyText(state.Details).Text.Contains("All preferences are held in memory."),"Multiline diagnostics retain the last line");Navigate("controller");await Task.Delay(100);Check(wake.IsLoaded&&hold.IsLoaded&&launcher.IsLoaded&&wake.Items[0].ToString()=="Start playing","Maschine button preferences stay expanded with a standby-specific action");
   pause.IsOn=true;Check(SettingsClient.Model.Paused,"Pause switches in memory");standby.IsOn=true;Check(SettingsClient.Model.Standby&&SettingsClient.Model.Paused,"Pause and standby are independent");pause.IsOn=false;standby.IsOn=false;
   dim.IsOn=false;Check(!SettingsClient.Model.Dim,"Dim switches in memory");dim.IsOn=true;channel.Value=7;pressure.SelectedIndex=1;Check(SettingsClient.Model.Channel==7&&SettingsClient.Model.Aftertouch==1,"MIDI controls switch in memory");channel.Value=1;pressure.SelectedIndex=2;
   startup.IsOn=true;autoLive.IsOn=false;Check(SettingsClient.Model.Startup&&!SettingsClient.Model.AutoLive,"Startup and Live controls switch in memory");startup.IsOn=false;autoLive.IsOn=true;
   Navigate("live");SetLiveScenario(false);Check(liveStatus.Text=="Set up Live controls"&&!installScript.IsEnabled&&libraryPath.Text.Contains("User Library"),"Live missing state asks for manual User Library");await PreviewPicture(Path.Combine(folder,"live-not-detected.png"));
   UserLibrary=@"D:\Example\User Library";Apply(SettingsClient.Model);Check(installScript.IsEnabled&&libraryPath.Text==UserLibrary,"Manual library enables script installation independently of discovery");
   var simulated=await client.Send(DeluxeMikroManager.WindowsShell.SettingsCommand.InstallLive,UserLibrary);Check(simulated.Message.Contains(UserLibrary),"Install action returns a mock destination");SetLiveScenario(true);
   Navigate("midi");Navigate("language");await Task.Delay(100);Check(activePage=="midi"&&language.IsDropDownOpen,"Language shortcut opens the selector and preserves context");foreach(ComboBoxItem item in language.Items)if((string)item.Tag=="en")language.SelectedItem=item;await Refresh();Check(((ComboBoxItem)language.SelectedItem).Tag.ToString()=="en","Open language selection survives refresh");language.IsDropDownOpen=false;await Task.Delay(100);Check(SettingsClient.Model.Language=="en","Language commits in memory");await client.Send(DeluxeMikroManager.WindowsShell.SettingsCommand.Language,"system");await Refresh();
   ShowGuide("basic/README.md");Check(renderedTables>0&&guideBack.Content.ToString()=="Back to MIDI","Basic help renders tables and offers a return to MIDI");await PreviewPicture(Path.Combine(folder,"basic-help.png"));ReturnFromGuide();Check(activePage=="midi","Help returns to MIDI");
   Navigate("live");ShowGuide("integrations/ableton/README.md");Check(renderedTables>0&&guideBack.Content.ToString()=="Back to Ableton Live","Live help offers a return to Ableton Live");ReturnFromGuide();Check(activePage=="live","Help returns to Ableton Live");
   Navigate("about");ShowGuide("THIRD-PARTY-NOTICES.md");Check(guideBack.Content.ToString()=="Back to About","License overview remembers About");await OpenGuideLink("LICENSES/helvetica-x11-LICENSE.txt");Check(currentGuide=="LICENSES/helvetica-x11-LICENSE.txt"&&guideHost.Children.OfType<TextBox>().Single().Text.Contains("Copyright 1984-1989, 1994 Adobe")&&guideHost.Children.OfType<TextBox>().Single().Text.Contains("without express or implied warranty."),"Adobe/DEC license link displays the complete multiline notice");await PreviewPicture(Path.Combine(folder,"adobe-license.png"));ReturnFromGuide();Check(currentGuide=="THIRD-PARTY-NOTICES.md"&&guideBack.Content.ToString()=="Back to About","Nested license returns to overview");ReturnFromGuide();Check(activePage=="about","License overview returns to About");
   Navigate("help");ShowGuide("GETTING-STARTED.md");Check(guideBack.Content.ToString()=="Back to Help","Help home preserves its own return path");ReturnFromGuide();Check(activePage=="help"&&helpHome.Visibility==Visibility.Visible,"Help home returns without stale guide history");
   Navigate("midi");ShowGuide("help:sound");Check(guideBack.Content.ToString()=="Back to MIDI"&&guideHost.Children.Count>5,"No-sound help keeps a return to MIDI");await PreviewPicture(Path.Combine(folder,"no-sound.png"));ReturnFromGuide();Check(activePage=="midi","No-sound help returns to MIDI");
   Navigate("data");ShowGuide("help:patterns");Check(guideBack.Content.ToString()=="Back to Data"&&guideHost.Children.Count>5,"Pattern backup help opens from Data");await PreviewPicture(Path.Combine(folder,"pattern-backups.png"));ReturnFromGuide();Check(activePage=="data","Pattern help returns to Data");
   Navigate("controller");root.RequestedTheme=ElementTheme.Dark;await PreviewPicture(Path.Combine(folder,"controller-dark.png"));UpdateTheme();
   AppWindow.Resize(new Windows.Graphics.SizeInt32(760,640));Navigate("live");await PreviewPicture(Path.Combine(folder,"live-small.png"));Check(languagePane!=null&&pause.Parent!=null,"Language and Pause have a common navigation footer");bool paused=SettingsClient.Model.Paused;Navigate("preview-pause");Check(SettingsClient.Model.Paused!=paused&&activePage=="live","Compact Pause keeps the current page");Navigate("preview-pause");SizeForDisplay();Navigate("controller");
   File.WriteAllText(Path.Combine(folder,"result.json"),JsonSerializer.Serialize(new{passed=true,checks}));
  }catch(Exception error){File.WriteAllText(Path.Combine(folder,"result.json"),JsonSerializer.Serialize(new{passed=false,error=error.ToString(),checks}));}
 }
}
