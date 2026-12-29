using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

static class WindowsControllerEnvironment {
 [StructLayout(LayoutKind.Sequential)]struct ServiceStatus {public uint Type,State,Controls,Win32Exit,ServiceExit,Checkpoint,WaitHint,Process,Flags;}
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenSCManager(string machine,string database,uint access);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenService(IntPtr manager,string name,uint access);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool QueryServiceStatusEx(IntPtr service,int level,out ServiceStatus status,int length,out int needed);
 [DllImport("advapi32.dll")]static extern bool CloseServiceHandle(IntPtr handle);
 static ServiceStatus Read(IntPtr manager,string name){
  IntPtr service=OpenService(manager,name,4);
  if(service==IntPtr.Zero){int error=Marshal.GetLastWin32Error();if(error==1060)return new ServiceStatus();throw new Win32Exception(error,"Cannot query "+name);}
  try{ServiceStatus status;int needed;if(!QueryServiceStatusEx(service,0,out status,Marshal.SizeOf(typeof(ServiceStatus)),out needed))throw new Win32Exception(Marshal.GetLastWin32Error(),"Cannot read "+name);return status;}finally{CloseServiceHandle(service);}
 }
 public static ControllerEnvironment Classify(uint host,uint hardware,bool nativeApplication,int hostPid=0){
  if(nativeApplication)return new ControllerEnvironment(ControllerAccessMode.Blocked,"Paused: NI application is running");
  if(host==4&&hostPid<=0)return new ControllerEnvironment(ControllerAccessMode.Blocked,"Waiting for NI service process");
  if(host==4)return new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"NI service coordination",hostPid);
  if((host==0||host==1)&&(hardware==0||hardware==1))return new ControllerEnvironment(ControllerAccessMode.Standalone,"Standalone (NI services not running)");
  return new ControllerEnvironment(ControllerAccessMode.Blocked,"Waiting for NI services to settle");
 }
 public static ControllerEnvironment Observe(Func<bool> blocked){
  IntPtr manager=OpenSCManager(null,null,1);if(manager==IntPtr.Zero){WindowsLivePlatform.KompleteServiceAvailable=false;throw new Win32Exception(Marshal.GetLastWin32Error(),"Cannot inspect Windows services");}
  try{var host=Read(manager,"NIHostIntegrationAgent");var hardware=Read(manager,"NIHardwareService");WindowsLivePlatform.KompleteServiceAvailable=host.State==4&&host.Process>0;return Classify(host.State,hardware.State,blocked(),(int)host.Process);}
  catch{WindowsLivePlatform.KompleteServiceAvailable=false;throw;}finally{CloseServiceHandle(manager);}
 }
}
