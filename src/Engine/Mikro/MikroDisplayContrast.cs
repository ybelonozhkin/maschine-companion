using System;

// Same feature report previously validated through licensed Hardware Preferences.
public static class MikroDisplayContrast {
 public static byte[] Report(bool dim,int length=33){
  if(length!=33)throw new ArgumentException("Unsupported HID feature length="+length);
  var report=new byte[length];byte[] prefix={0xf8,0x80,0,0x20,0,1,0,0,0,(byte)(dim?0:100),0};Array.Copy(prefix,report,prefix.Length);return report;
 }
}
