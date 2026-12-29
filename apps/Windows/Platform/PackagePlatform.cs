using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

static class PackagePlatform {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetCurrentPackageFullName(ref int length,StringBuilder name);
 [DllImport("CompanionMidi.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int MC_LocalData(StringBuilder path,int capacity);
 [DllImport("CompanionMidi.dll",CallingConvention=CallingConvention.Cdecl)] static extern int MC_Startup(int action,out int state);
 public static string FullName {get{int length=0;int result=GetCurrentPackageFullName(ref length,null);if(result==15700)return "unpackaged";if(result!=122)return "unavailable";var name=new StringBuilder(length);return GetCurrentPackageFullName(ref length,name)==0?name.ToString():"unavailable";}}
 public static bool IsPackaged {get{int length=0;int result=GetCurrentPackageFullName(ref length,null);if(result==15700)return false;if(result!=122)throw new InvalidOperationException("Cannot determine Windows package identity: "+result);return true;}}
 public static string LocalDataFolder(){return Task.Run(()=>{var path=new StringBuilder(32768);int result=MC_LocalData(path,path.Capacity);if(result!=0)Marshal.ThrowExceptionForHR(result);return path.ToString();}).GetAwaiter().GetResult();}
 public static Task<int> Startup(int action=0){return Task.Run(()=>{int state;int result=MC_Startup(action,out state);if(result!=0)Marshal.ThrowExceptionForHR(result);return state;});}
}

sealed class AppPaths {
 public readonly string Assets,Data;public readonly bool Packaged,FirstRun;
 public AppPaths(string assets,string data,bool packaged){
  Assets=Path.GetFullPath(assets);Data=Path.GetFullPath(data);Packaged=packaged;
  Directory.CreateDirectory(Data);
  string config=Path.Combine(Data,"companion.ini");FirstRun=!File.Exists(config);
  if(FirstRun)File.Copy(Path.Combine(Assets,"companion.example.ini"),config,false);
 }
 public static string UnpackagedData(string assets,string local){
  return File.Exists(Path.Combine(assets,"manager.install"))
   ? Path.Combine(local,"Deluxe Mikro Manager","Desktop") : assets;
 }
 public static AppPaths Current(){
  string assets=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));
  bool packaged=PackagePlatform.IsPackaged;
  string data=packaged?PackagePlatform.LocalDataFolder():UnpackagedData(assets,Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
  return new AppPaths(assets,data,packaged);
 }
}
