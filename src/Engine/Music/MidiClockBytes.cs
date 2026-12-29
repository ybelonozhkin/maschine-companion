using System;

// Byte-stream hosts may split Song Position and interleave realtime messages.
public sealed class MidiClockBytes {
 readonly object gate=new object();readonly Action<uint> receive;int remaining,low;
 public MidiClockBytes(Action<uint> output){receive=output;}
 public void Feed(byte[] bytes,int offset,int count){
  if(bytes==null||offset<0||count<0||offset>bytes.Length-count)throw new ArgumentException("Invalid MIDI byte range");
  lock(gate)for(int i=offset;i<offset+count;i++){
   int value=bytes[i];
   if(value>=0xf8){if(value==0xf8||value==0xfa||value==0xfb||value==0xfc)receive((uint)value);continue;}
   if(value>=0x80){remaining=value==0xf2?2:0;continue;}
   if(remaining==2){low=value;remaining=1;}else if(remaining==1){remaining=0;receive((uint)(0xf2|low<<8|value<<16));}
  }
 }
}
