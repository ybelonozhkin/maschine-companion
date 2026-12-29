using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;

namespace DeluxeMikroManager.SettingsApp;

sealed partial class SettingsWindow {
 bool OnPage(DependencyObject control,string page){for(var item=control;item!=null;item=Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(item))if(ReferenceEquals(item,pages[page]))return true;return false;}
 async Task Wait(Func<bool> condition,string reason){for(int n=0;n<100;n++){if(condition())return;await Task.Delay(50);}throw new Exception(reason);}
 async Task Picture(string path){await Task.Delay(180);var image=new RenderTargetBitmap();await image.RenderAsync(root);var pixels=await image.GetPixelsAsync();var bytes=new byte[pixels.Length];using(var reader=Windows.Storage.Streams.DataReader.FromBuffer(pixels))reader.ReadBytes(bytes);using var stream=File.Open(path,FileMode.Create).AsRandomAccessStream();var encoder=await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,stream);encoder.SetPixelData(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,(uint)image.PixelWidth,(uint)image.PixelHeight,96,96,bytes);await encoder.FlushAsync();}
 async Task RunSmoke(string directory){
  Directory.CreateDirectory(directory);var checks=new List<string>();
  try{
   await Wait(()=>state!=null,"Manager snapshot was not received");Navigate("overview");await Picture(Path.Combine(directory,"controller.png"));
   if(activePage!="controller"||!OnPage(standby,"controller")||!OnPage(dim,"controller")||OnPage(pause,"controller"))throw new Exception("Controller landing page or global pause placement");
   if(!OnPage(padColor,"controller")||!OnPage(blockWhenLocked,"controller"))throw new Exception("Performance preference placement");
   padColor.SelectedIndex=6;await Wait(()=>state.PadColor==7,"Pad color command did not reach manager");
   blockWhenLocked.IsOn=true;await Wait(()=>state.BlockWhenLocked,"Windows lock command did not reach manager");blockWhenLocked.IsOn=false;await Wait(()=>!state.BlockWhenLocked,"Windows lock command did not clear");
   Navigate("midi");await Wait(()=>OnPage(arpLength,"midi"),"MIDI note length control is outside its page");arpFixedLength.IsOn=true;await Wait(()=>state.KeyboardArpNoteMilliseconds==250,"Arp fixed length command did not reach manager");arpLength.Value=380;await Wait(()=>state.KeyboardArpNoteMilliseconds==380,"Arp millisecond value did not reach manager");await Picture(Path.Combine(directory,"midi-note-length.png"));arpFixedLength.IsOn=false;await Wait(()=>state.KeyboardArpNoteMilliseconds==0,"Gate mode did not return");Navigate("controller");
   checks.Add("Pad color, optional Windows lock and fixed Keyboard Arp milliseconds reach the manager");
   await Picture(Path.Combine(directory,"controller-button.png"));if(commandError.Length>0)throw new Exception("Displaying button options sends an unintended settings command: "+commandError);
   if(navigation.IsSettingsVisible||!destinations.ContainsKey("data")||!destinations.ContainsKey("about")||destinations["settings"].Content.ToString()!="Start up")throw new Exception("Approved navigation missing");
   if(!version.Text.Contains(state.Build)||!version.Text.Contains(state.Version))throw new Exception("About omits actual manager build");
   Navigate("data");if(!pages.ContainsKey("data"))throw new Exception("App data missing");await Picture(Path.Combine(directory,"data.png"));Navigate("about");await Picture(Path.Combine(directory,"about.png"));checks.Add("Approved Start up, Data, About and persistent sidebar controls");
   if(Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(standby)!="Controller standby"||Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(pause)!="Pause manager")throw new Exception("Stable control labels");
   pause.IsOn=true;await Wait(()=>state.Paused,"Pause command did not reach manager");bool prior=state.Standby;standby.IsOn=!prior;await Wait(()=>state.Standby!=prior,"Standby command did not reach manager");if(pause.IsOn!=true)throw new Exception("Standby cleared manager pause");pause.IsOn=false;await Wait(()=>!state.Paused,"Resume command did not reach manager");standby.IsOn=prior;await Wait(()=>state.Standby==prior,"Standby preference restore");checks.Add("Stable toggle commands through actual settings pipe");
   dim.IsOn=!state.Dim;bool expectedDim=dim.IsOn;await Wait(()=>state.Dim==expectedDim,"Dim command");
   Navigate("midi");channel.Value=10;await Wait(()=>state.Channel==10,"Channel command");await Picture(Path.Combine(directory,"midi.png"));if(!OnPage(channel,"midi")||!OnPage(pressure,"midi"))throw new Exception("MIDI settings placement");
   Navigate("live");autoLive.IsOn=!state.AutoLive;bool expectedAuto=autoLive.IsOn;await Wait(()=>state.AutoLive==expectedAuto,"Automatic Live command");await Picture(Path.Combine(directory,"live.png"));if(!OnPage(autoLive,"live"))throw new Exception("Live settings placement");
   Navigate("settings");await Picture(Path.Combine(directory,"settings.png"));if(!OnPage(startup,"settings")||OnPage(dim,"settings")||OnPage(channel,"settings"))throw new Exception("App settings contains controller/MIDI controls");checks.Add("Controller, MIDI, Live and app settings stay in their own categories with global pause");
   await Send(DeluxeMikroManager.WindowsShell.SettingsCommand.Channel,"99");await Refresh();if(!attention.IsOpen||commandError.Length==0)throw new Exception("Command error disappears during polling");await Send(DeluxeMikroManager.WindowsShell.SettingsCommand.Channel,"10");if(commandError.Length>0)throw new Exception("Successful retry keeps old error");checks.Add("Command errors remain readable until dismissal or retry");
   Navigate("midi");Navigate("language");if(activePage!="midi")throw new Exception("Language shortcut loses page context");language.IsDropDownOpen=true;foreach(ComboBoxItem item in language.Items)if((string)item.Tag=="en")language.SelectedItem=item;var pending=language.SelectedItem;await Refresh();if(!ReferenceEquals(pending,language.SelectedItem))throw new Exception("Polling resets open language selection");language.IsDropDownOpen=false;await Wait(()=>state.Language=="en","Language commit");checks.Add("Language stays English-labelled; pending selection and current page survive polling");
   Navigate("midi");ShowGuide("basic/README.md");if(guideBack.Content.ToString()!="Back to MIDI")throw new Exception("Contextual MIDI return missing");ReturnFromGuide();if(activePage!="midi")throw new Exception("MIDI return fails");
   ShowGuide("basic/README.md");if(renderedTables==0)throw new Exception("Native help tables missing");Navigate("language");if(guideHost.Visibility!=Visibility.Visible||currentGuide!="basic/README.md")throw new Exception("Language shortcut discards the open guide");await Picture(Path.Combine(directory,"playing-instruments.png"));ShowGuide("integrations/ableton/README.md");if(renderedTables==0)throw new Exception("Live help tables missing");await Picture(Path.Combine(directory,"using-live.png"));checks.Add("Native help paragraphs, tables, inline formatting and links");
   Navigate("midi");ShowGuide("help:clock");if(currentGuide!="help:clock"||guideBack.Content.ToString()!="Back to MIDI"||guideHost.Children.Count<3)throw new Exception("Shared embedded help or contextual return missing");ReturnFromGuide();if(activePage!="midi")throw new Exception("Shared help return lost page");checks.Add("Shared localization DLL help resource and contextual return");
   if(AllowedGuide("../LICENSES/test.txt")||AllowedGuide("LICENSES/../test.txt")||!AllowedGuide("LICENSES/community-toolkit-MIT.txt"))throw new Exception("Guide allowlist");ShowGuide("LICENSES/community-toolkit-MIT.txt");if(currentGuide!="LICENSES/community-toolkit-MIT.txt"||guideHost.Children.Count!=2)throw new Exception("Bundled license is not readable");
   Navigate("controller");root.RequestedTheme=ElementTheme.Dark;await Picture(Path.Combine(directory,"controller-dark.png"));UpdateTheme();
   AppWindow.Resize(new Windows.Graphics.SizeInt32(760,640));foreach(string page in new[]{"controller","midi","live","settings","data","about"}){Navigate(page);await Picture(Path.Combine(directory,page+"-small.png"));}checks.Add("Responsive native navigation and categorized settings at minimum window size");
   File.WriteAllText(Path.Combine(directory,"result.json"),JsonSerializer.Serialize(new{passed=true,checks,width=root.ActualWidth,height=root.ActualHeight,framework=typeof(Window).Assembly.GetName().Name}));
  }catch(Exception error){File.WriteAllText(Path.Combine(directory,"result.json"),JsonSerializer.Serialize(new{passed=false,error=error.ToString()}));}
  finally{Close();}
 }
}
