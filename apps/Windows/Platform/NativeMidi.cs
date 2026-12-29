using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Publish a WinMM handle only after initialization. Failed closes retain the
// handle for cleanup before another open, rather than leaking it on each retry.
sealed class MidiOutputSession {
 readonly Func<uint,IntPtr> open;readonly Func<IntPtr,uint,uint> send;readonly Func<IntPtr,uint> close;
 IntPtr handle;public bool Ready {get;private set;}
 public MidiOutputSession(Func<uint,IntPtr> openPort,Func<IntPtr,uint,uint> sendMessage,Func<IntPtr,uint> closePort){open=openPort;send=sendMessage;close=closePort;}
 public void Open(uint id){
  if(Ready)return;
  Close();handle=open(id);
  if(handle==IntPtr.Zero)throw new InvalidOperationException("MIDI output returned an empty handle");
  try{
   uint result=send(handle,0xb0u|(123u<<8));
   if(result!=0)throw new InvalidOperationException("MIDI output initialization error="+result);
   Ready=true;
  }catch(Exception error){try{Close();}catch(Exception cleanup){throw new AggregateException("MIDI initialization failed: "+error.Message+"; cleanup: "+cleanup.Message,error,cleanup);}throw;}
 }
 public uint Send(uint message){if(!Ready)throw new InvalidOperationException("MIDI output is not ready");return send(handle,message);}
 public void Close(){Ready=false;if(handle==IntPtr.Zero)return;uint result=close(handle);if(result!=0)throw new InvalidOperationException("MIDI output close error="+result);handle=IntPtr.Zero;}
}

// Windows MIDI Services creates the cable; WinMM sends short messages directly.
sealed class NativeMidi : LiveMidiOutput {
 [DllImport("CompanionMidi.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int MC_Create(StringBuilder error,int capacity);
 [DllImport("CompanionMidi.dll",CallingConvention=CallingConvention.Cdecl)] static extern int MC_Close();
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Caps {
  public ushort manufacturer,product;public uint version;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;
  public ushort technology,voices,notes,channelMask;public uint support;
 }
 [DllImport("winmm.dll")] static extern uint midiOutGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)] static extern uint midiOutGetDevCapsW(UIntPtr id,out Caps caps,uint size);
 [DllImport("winmm.dll")] static extern uint midiOutOpen(out IntPtr handle,uint id,IntPtr callback,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint midiOutShortMsg(IntPtr handle,uint message);
 [DllImport("winmm.dll")] static extern uint midiOutClose(IntPtr handle);
 readonly MidiOutputSession output=new MidiOutputSession(OpenOutput,midiOutShortMsg,midiOutClose);
 bool created;readonly bool[] notes=new bool[128];readonly int[] polyPressure=new int[128];int channelPressure;int bend=8192,modulation,channel=1;
 public override int Channel {get{lock(outputGate)return channel;}set{if(value<1||value>16)throw new ArgumentOutOfRangeException("Channel");lock(outputGate){if(channel==value)return;if(Ready)ReleaseAll();channel=value;bend=8192;modulation=0;}}}
 static IntPtr OpenOutput(uint id){IntPtr handle;uint result=midiOutOpen(out handle,id,IntPtr.Zero,UIntPtr.Zero,0);if(result!=0)throw new Exception("MIDI output open error="+result);return handle;}
 public override bool Ready {get{return output.Ready;}}
 public override void Create(){if(created)return;var error=new StringBuilder(512);int result=MC_Create(error,error.Capacity);if(result!=0)throw new Exception("Windows MIDI port: "+error+" ("+result+")");created=true;}
 public override bool TryOpen(){
  if(Ready)return true;if(!created)return false;
  output.Close();
  for(uint i=0;i<midiOutGetNumDevs();i++) {Caps c;if(midiOutGetDevCapsW((UIntPtr)i,out c,(uint)Marshal.SizeOf(typeof(Caps)))==0 && c.name=="Deluxe Mikro Manager Send"){
   output.Open(i);return true;
  }}return false;
 }
 readonly object outputGate=new object();
 void Send(int status,int a,int b){lock(outputGate){uint r=output.Send((uint)(status|(a<<8)|(b<<16)));if(r!=0)throw new Exception("MIDI output send error="+r);}}
 public override void Note(int note,int velocity,bool down){if(note<0||note>127||velocity<0||velocity>127)throw new ArgumentOutOfRangeException();lock(outputGate){Send((down?0x90:0x80)|(channel-1),note,down?velocity:0);notes[note]=down;if(!down){PolyPressure(note,0);if(Array.IndexOf(notes,true)<0)ChannelPressure(0);}}}
 public override void PolyPressure(int note,int value){
  if(note<0||note>127||value<0||value>127)throw new ArgumentOutOfRangeException();
  lock(outputGate){if(value>0&&!notes[note]||polyPressure[note]==value)return;Send(0xa0|(channel-1),note,value);polyPressure[note]=value;}
 }
 public override void ChannelPressure(int value){
  if(value<0||value>127)throw new ArgumentOutOfRangeException("value");
  lock(outputGate){if(value>0&&Array.IndexOf(notes,true)<0||channelPressure==value)return;Send(0xd0|(channel-1),value,0);channelPressure=value;}
 }
 public override void ResetAftertouch(){lock(outputGate){Exception error=null;for(int n=0;n<128;n++)if(polyPressure[n]!=0)try{PolyPressure(n,0);}catch(Exception ex){error=ex;}try{ChannelPressure(0);}catch(Exception ex){error=ex;}if(error!=null)throw error;}}
 public override void PitchBend(int value){if(value<0||value>16383)throw new ArgumentOutOfRangeException("value");lock(outputGate)if(value!=bend){Send(0xe0|(channel-1),value&127,value>>7);bend=value;}}
 public override void Modulation(int value){if(value<0||value>127)throw new ArgumentOutOfRangeException("value");lock(outputGate)if(value!=modulation){Send(0xb0|(channel-1),1,value);modulation=value;}}
 public override void ResetExpression(){PitchBend(8192);Modulation(0);}
 protected override void SendControlChange(int controller,int value){Send(0xb0,controller,value);}
 public override void ReleaseAll(){lock(outputGate){Exception error=null;for(int i=0;i<128;i++)if(notes[i])try{Note(i,0,false);}catch(Exception ex){error=ex;}try{ResetExpression();}catch(Exception ex){error=ex;}try{ResetAftertouch();}catch(Exception ex){error=ex;}if(error!=null)throw error;}}
 public override void Dispose(){try{if(Ready)ReleaseAll();}finally{try{output.Close();}finally{if(created){int result=MC_Close();if(result!=0)throw new Exception("Windows MIDI port cleanup error="+result);created=false;}}}}
}

// A separate input client observes strikes; it never sends or forwards MIDI.
sealed class MidiInputTap : IDisposable {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]public struct Caps{public ushort manufacturer,product;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public uint support;}
 delegate void Callback(IntPtr handle,uint message,UIntPtr instance,UIntPtr data,UIntPtr timestamp);
 [DllImport("winmm.dll")]internal static extern uint midiInGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]internal static extern uint midiInGetDevCapsW(UIntPtr id,out Caps caps,uint size);
 [DllImport("winmm.dll")]static extern uint midiInOpen(out IntPtr handle,uint id,Callback callback,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")]static extern uint midiInStart(IntPtr handle);
 [DllImport("winmm.dll")]static extern uint midiInStop(IntPtr handle);
 [DllImport("winmm.dll")]static extern uint midiInClose(IntPtr handle);
 IntPtr handle;readonly Callback callback;readonly Action<int> strike;
 public MidiInputTap(uint id,Action<int> onStrike){
  strike=onStrike;callback=Receive;uint result=midiInOpen(out handle,id,callback,UIntPtr.Zero,0x30000);
  if(result!=0)throw new Exception("MIDI activity input open error="+result);
  result=midiInStart(handle);if(result!=0){midiInClose(handle);handle=IntPtr.Zero;throw new Exception("MIDI activity input start error="+result);}
 }
 void Receive(IntPtr source,uint message,UIntPtr instance,UIntPtr data,UIntPtr timestamp){
  if(message!=0x3c3)return;uint packet=(uint)data.ToUInt64();
  if((packet&0xf0)==0x90 && ((packet>>16)&127)>0){try{strike((int)((packet>>8)&127));}catch{}}
 }
 public void Dispose(){if(handle!=IntPtr.Zero){midiInStop(handle);midiInClose(handle);handle=IntPtr.Zero;}GC.KeepAlive(callback);}
}

sealed class MidiActivityInputs : ILiveActivityInputs {
 readonly string[] patterns;readonly Action<string> log;readonly Dictionary<string,MidiInputTap> taps=new Dictionary<string,MidiInputTap>();
 readonly Queue<int> strikes=new Queue<int>();readonly HashSet<string> failed=new HashSet<string>();long nextScan;
 public MidiActivityInputs(string names,Action<string> logger){patterns=names.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);log=logger;}
 public static bool Matches(string name,string pattern){return Regex.IsMatch(name,"^"+Regex.Escape(pattern.Trim()).Replace("\\*",".*")+"$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);}
 void Strike(int note){lock(strikes){if(strikes.Count<256)strikes.Enqueue(note);}}
 public void Tick(long now){
  if(patterns.Length==0 || now<nextScan)return;nextScan=now+5000;var present=new HashSet<string>();
  for(uint id=0;id<MidiInputTap.midiInGetNumDevs();id++){
   MidiInputTap.Caps caps;if(MidiInputTap.midiInGetDevCapsW((UIntPtr)id,out caps,(uint)Marshal.SizeOf(typeof(MidiInputTap.Caps)))!=0)continue;
   if(caps.name=="Deluxe Mikro Manager" || caps.name=="Deluxe Mikro Manager Send")continue;
   bool match=false;foreach(string pattern in patterns)if(Matches(caps.name,pattern)){match=true;break;}if(!match)continue;
   string key=id+":"+caps.name;present.Add(key);if(taps.ContainsKey(key))continue;
   try{taps.Add(key,new MidiInputTap(id,Strike));failed.Remove(key);log("MIDI activity input: "+caps.name);}
   catch(Exception error){if(failed.Add(key))log(caps.name+": "+error.Message);}
  }
  var removed=new List<string>();foreach(string key in taps.Keys)if(!present.Contains(key))removed.Add(key);
  foreach(string key in removed){taps[key].Dispose();taps.Remove(key);}
 }
 public int[] Drain(){lock(strikes){var notes=strikes.ToArray();strikes.Clear();return notes;}}
 public void Pause(){foreach(var tap in taps.Values)tap.Dispose();taps.Clear();Drain();nextScan=0;}
 public void Dispose(){Pause();}
}
