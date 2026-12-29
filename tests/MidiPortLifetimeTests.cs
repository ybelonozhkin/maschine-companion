using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

partial class NativeMidiTests {
 static int ManagerPortCount(){int count=0;for(uint id=0;id<midiInGetNumDevs();id++){Caps caps;if(midiInGetDevCapsW((UIntPtr)id,out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0&&caps.name=="Deluxe Mikro Manager")count++;}return count;}
 // Keep the receiver's real WinMM handle open while three independent sender
 // sessions are created and disposed. Recreating the endpoint breaks this test.
 public static void PortLifetimeTests(){
  IntPtr receiver=IntPtr.Zero;
  var send=typeof(NativeMidi).GetMethod("Send",BindingFlags.Instance|BindingFlags.NonPublic);
  try{
   for(int phase=1;phase<=3;phase++){
    using(var midi=new NativeMidi()){
     midi.Create();Check(SpinWait.SpinUntil(()=>midi.TryOpen(),8000),"lifetime output enumeration");
     if(receiver==IntPtr.Zero){
      uint input=uint.MaxValue;for(uint id=0;id<midiInGetNumDevs();id++){Caps caps;if(midiInGetDevCapsW((UIntPtr)id,out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0&&caps.name=="Deluxe Mikro Manager")input=id;}
      Check(input!=uint.MaxValue&&midiInOpen(out receiver,input,callback,UIntPtr.Zero,0x30000)==0,"lifetime receiver open");Check(midiInStart(receiver)==0,"lifetime receiver start");
     }
     uint marker=0xb0u|(119u<<8)|((uint)phase<<16);lock(received)received.Clear();
     send.Invoke(midi,new object[]{0xb0,119,phase});
     Check(SpinWait.SpinUntil(()=>{lock(received)return received.Contains(marker);},2000),"same WinMM receiver survives sender session "+phase);
    }
    Check(ManagerPortCount()==1,"exactly one receiver endpoint remains after session "+phase);
   }
  }finally{if(receiver!=IntPtr.Zero){midiInStop(receiver);midiInClose(receiver);}GC.KeepAlive(callback);}
  Console.WriteLine("PASS native MIDI lifetime: the same WinMM input receives across three sender sessions without duplicate endpoints");
 }
}
