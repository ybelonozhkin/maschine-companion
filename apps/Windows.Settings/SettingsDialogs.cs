using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;
using DeluxeMikroManager.WindowsShell;

namespace DeluxeMikroManager.SettingsApp;

sealed partial class SettingsWindow {
 async Task<string> PickFolder(string commit){
  var picker=new FolderPicker{SuggestedStartLocation=PickerLocationId.DocumentsLibrary,CommitButtonText=commit};picker.FileTypeFilter.Add("*");
  WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));var folder=await picker.PickSingleFolderAsync();return folder?.Path;
 }
 async Task ChooseLauncher(){try{
  var picker=new FileOpenPicker{SuggestedStartLocation=PickerLocationId.ComputerFolder};picker.FileTypeFilter.Add(".exe");WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));var file=await picker.PickSingleFileAsync();if(file!=null)await Send(SettingsCommand.Launcher,file.Path);
 }catch(Exception error){await Message(T("ui.choose_app_442fb0"),error.Message);}}
 async Task ChooseLibrary(){try{string folder=await PickFolder(T("ui.select_user_library"));if(folder!=null){userLibrary=folder;ApplyExtraState();}}catch(Exception error){await Message(T("ui.choose_user_library_577473"),error.Message);}}
 async Task InstallLive(){if(Directory.Exists(userLibrary))await Send(SettingsCommand.InstallLive,userLibrary);}
 async Task Import(){try{
  string folder=await PickFolder(T("ui.select_settings_folder"));if(folder==null)return;
  var dialog=new ContentDialog{Title=T("ui.import_previous_settings"),Content=T("ui.current_settings_will_be_backed_up_the_manager_will"),PrimaryButtonText=T("ui.import_2cff9b"),CloseButtonText=T("ui.cancel"),DefaultButton=ContentDialogButton.Close,XamlRoot=root.XamlRoot};
  if(await dialog.ShowAsync()==ContentDialogResult.Primary)await Send(SettingsCommand.Import,folder);
 }catch(Exception error){await Message(T("ui.import_settings"),error.Message);}}
 async Task SaveSupportReport(){try{
  var picker=new FileSavePicker{SuggestedStartLocation=PickerLocationId.DocumentsLibrary,SuggestedFileName="Deluxe-Mikro-Manager-support"};picker.FileTypeChoices.Add(T("ui.support_report"),new[]{".txt"});WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));var file=await picker.PickSaveFileAsync();if(file!=null)await Send(SettingsCommand.ExportDiagnostics,file.Path);
 }catch(Exception error){await Message(T("ui.save_support_report"),error.Message);}}
 bool ContainsFocus(DependencyObject ancestor){var focused=Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root.XamlRoot) as DependencyObject;for(var item=focused;item!=null;item=Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(item))if(ReferenceEquals(item,ancestor))return true;return false;}
}
