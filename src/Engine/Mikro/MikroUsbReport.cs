using System;

// USB interrupt transfers contain the report's actual length. Windows HID reads
// use fixed 64-byte slots. Keep that padding at the host boundary, not in MIDI logic.
public static class MikroUsbReport {
 public static byte[] Normalize(byte[] bytes){
  if(bytes==null)return null;
  if(bytes.Length==64||bytes.Length==128)return bytes;
  if(bytes.Length>64||bytes.Length==0)return null;
  bool controls=bytes[0]==1&&bytes.Length>=12;
  bool pads=bytes[0]==2&&bytes.Length>=4&&(bytes.Length-1)%3==0;
  if(!controls&&!pads)return null;
  var padded=new byte[64];Array.Copy(bytes,padded,bytes.Length);return padded;
 }
}
