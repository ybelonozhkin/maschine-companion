using System;
using System.Collections.Generic;

static class UsbBasicInputTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 static byte[] Controls(ulong buttons=0,int encoder=0,int strip=0){var report=new byte[12];report[0]=1;for(int i=0;i<5;i++)report[i+1]=(byte)(buttons>>(i*8));report[7]=(byte)encoder;report[10]=(byte)strip;report[11]=(byte)(strip>>8);return report;}
 static byte[] Pad(int kind){return new byte[]{2,12,(byte)(kind|(kind==0x10?12:0)),(byte)(kind==0x10?128:0)};}
 public static void Main(){
  Check(MikroUsbReport.Normalize(null)==null&&MikroUsbReport.Normalize(new byte[0])==null,"empty USB transfers are not input");
  Check(MikroUsbReport.Normalize(new byte[]{1,0,0})==null&&MikroUsbReport.Normalize(new byte[]{2,12,16})==null,"truncated controls/pads are rejected");
  Check(MikroUsbReport.Normalize(new byte[]{3,0,0,0})==null,"unknown short reports are ignored");
  var canonical=new byte[128];Check(ReferenceEquals(canonical,MikroUsbReport.Normalize(canonical)),"Windows two-slot input is preserved");
  var clockPackets=new List<uint>();var decoder=new MidiClockBytes(clockPackets.Add);
  decoder.Feed(new byte[]{0xfa,0xf2,5},0,3);decoder.Feed(new byte[]{0xf8,2,0xfc},0,3);
  Check(clockPackets.Count==4&&clockPackets[0]==0xfa&&clockPackets[1]==0xf8&&clockPackets[2]==(0xf2u|5u<<8|2u<<16)&&clockPackets[3]==0xfc,"split Song Position survives interleaved realtime");
  decoder.Feed(new byte[]{0xf2,3,0x90,60,100,0xf8},0,6);Check(clockPackets.Count==5&&clockPackets[4]==0xf8,"other messages cancel incomplete Song Position");
  double now=0;var notes=new List<int>();var clock=new BasicClock(()=>now);
  using(var core=new BasicController(clock,(n,v,d)=>{if(d)notes.Add(n);},v=>{},v=>{},s=>{},now:()=>now)){
   core.Configure(new BasicDeviceSettings{Profile=ControllerProfile.Basic});core.Activate();
   Action<byte[]> feed=raw=>{var normalized=MikroUsbReport.Normalize(raw);Check(normalized!=null,"complete USB packet accepted");core.Feed(normalized);};
   int encoder=0;Action<int> press=bit=>{feed(Controls(1UL<<bit,encoder));feed(Controls(0,encoder));};
   feed(Controls());feed(Controls(0,++encoder));Check(core.Settings.PadBase==52,"12-byte encoder changes the pad bank");
   feed(Pad(0x10));feed(Pad(0x30));Check(notes[notes.Count-1]==52,"4-byte pad uses changed bank");
   press(39);Check(core.Settings.PadBase==36,"encoder press resets bank");
   press(28);Check(core.Settings.Keyboard,"physical Keyboard report selects keyboard");
   feed(Controls(0,++encoder));Check(core.Settings.KeyboardStart==37,"keyboard encoder changes root");
   press(9);feed(Controls(0,++encoder));Check(core.Settings.ScaleIndex==1,"arrows and encoder select scale");
   press(27);Check(!core.Settings.Keyboard,"Pad Mode returns to drum bank");
   press(30);feed(Pad(0x10));feed(Pad(0x30));Check(core.StepMode&&core.Sequence.Snapshot().Length==1,"physical Step and short pad edit shared sequencer");
   press(24);Check(!core.Sequence.Playing,"physical Stop stops local transport");
   press(22);Check(core.Sequence.Playing,"physical Play starts local transport");
   press(23);Check(core.Sequence.Recording,"physical Rec toggles recording");
   press(24);Check(!core.Sequence.Playing&&!core.Sequence.Recording,"physical Stop releases recording");
   press(27);Check(!core.StepMode,"physical Pad Mode exits Step");
  }
  Console.WriteLine("PASS USB short controls/pads -> shared Basic: banks, encoder reset, Keyboard, scale, Step, Play/Stop/Rec");
 }
}
