using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

static class ControllerDeviceIdentity {
 [StructLayout(LayoutKind.Sequential)]struct InterfaceData {public int Size;public Guid Class;public uint Flags;public UIntPtr Reserved;}
 [StructLayout(LayoutKind.Sequential)]struct DeviceData {public int Size;public Guid Class;public uint Instance;public UIntPtr Reserved;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [DllImport("hid.dll")]static extern bool HidD_GetSerialNumberString(SafeFileHandle device,IntPtr buffer,uint length);
 [DllImport("setupapi.dll")]static extern IntPtr SetupDiCreateDeviceInfoList(IntPtr classGuid,IntPtr parent);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool SetupDiOpenDeviceInterface(IntPtr set,string path,uint flags,ref InterfaceData data);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set,ref InterfaceData data,IntPtr detail,uint length,out uint needed,ref DeviceData device);
 [DllImport("setupapi.dll")]static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_ID(uint device,StringBuilder id,uint length,uint flags);
 [DllImport("cfgmgr32.dll")]static extern uint CM_Get_Parent(out uint parent,uint device,uint flags);
 public static string UsbSerial(string instance){
  if(instance==null)return null;string[] parts=instance.Split('\\');
  return parts.Length==3&&string.Equals(parts[0],"USB",StringComparison.OrdinalIgnoreCase)&&string.Equals(parts[1],"VID_17CC&PID_1700",StringComparison.OrdinalIgnoreCase)&&BasicDeviceSettings.ValidSerial(parts[2])?parts[2].ToUpperInvariant():null;
 }
 public static string ReadSerial(string path){
  if(path==null||path.IndexOf("vid_17cc&pid_1700",StringComparison.OrdinalIgnoreCase)<0)return null;
  using(var file=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero))if(!file.IsInvalid){
   IntPtr buffer=Marshal.AllocHGlobal(512);
   try{for(int i=0;i<512;i++)Marshal.WriteByte(buffer,i,0);if(HidD_GetSerialNumberString(file,buffer,512)){string serial=Marshal.PtrToStringUni(buffer);if(BasicDeviceSettings.ValidSerial(serial))return serial.ToUpperInvariant();}}finally{Marshal.FreeHGlobal(buffer);}
  }
  IntPtr set=SetupDiCreateDeviceInfoList(IntPtr.Zero,IntPtr.Zero);if(set==new IntPtr(-1))return null;
  try{
   var data=new InterfaceData{Size=Marshal.SizeOf(typeof(InterfaceData))};if(!SetupDiOpenDeviceInterface(set,path,0,ref data))return null;
   var device=new DeviceData{Size=Marshal.SizeOf(typeof(DeviceData))};uint needed;
   SetupDiGetDeviceInterfaceDetail(set,ref data,IntPtr.Zero,0,out needed,ref device);if(needed<8||needed>65536)return null;
   IntPtr detail=Marshal.AllocHGlobal((int)needed);
   try{Marshal.WriteInt32(detail,IntPtr.Size==8?8:6);if(!SetupDiGetDeviceInterfaceDetail(set,ref data,detail,needed,out needed,ref device))return null;}finally{Marshal.FreeHGlobal(detail);}
   uint current=device.Instance;
   for(int depth=0;depth<8;depth++){
    var id=new StringBuilder(512);if(CM_Get_Device_ID(current,id,512,0)==0){string serial=UsbSerial(id.ToString());if(serial!=null)return serial;}
    uint parent;if(CM_Get_Parent(out parent,current,0)!=0)break;current=parent;
   }
  }finally{SetupDiDestroyDeviceInfoList(set);}
  return null;
 }
}
