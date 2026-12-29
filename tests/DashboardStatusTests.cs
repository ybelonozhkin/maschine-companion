using System;
using System.Collections.Generic;

static class DashboardStatusTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static DashboardSnapshot Ready(){return new DashboardSnapshot{ControllerPresent=true,Serial="TEST123",ControllerOwned=true,MidiReady=true,MidiSystem=MidiSystemState.Running};}
 static void Main(){
  var s=Ready();var view=DashboardStatus.From(s);
  Check(view.Connections[0].Name=="Connected controller"&&view.Connections[4].Name=="Manager","Connection labels match the product UI");
  Check(view.Title=="Ready to play"&&view.Tone==ConnectionTone.Ready,"Basic does not require Live");
  s.ControllerPresent=false;view=DashboardStatus.From(s);
  Check(view.Connections[0].Value=="Not connected","Disconnected controller has a clear empty state");
  Check(view.Title=="Connect your Mikro"&&view.Tone!=ConnectionTone.Ready&&view.Connections[2].Tone==ConnectionTone.Ready,"A ready MIDI port must not imply a connected controller");
  s=Ready();s.BasicMode=false;s.LiveRunning=true;view=DashboardStatus.From(s);
  Check(view.Action==DashboardAction.None&&view.Tone==ConnectionTone.Ready&&view.Connections[3].Tone!=ConnectionTone.Ready,"An absent Live script does not make working instrument controls incomplete");
  s.LiveScriptConnected=true;Check(DashboardStatus.From(s).Tone==ConnectionTone.Ready,"Live feedback makes control surface ready");
  s.Paused=s.UserPaused=true;view=DashboardStatus.From(s);Check(view.Action==DashboardAction.None&&view.Tone!=ConnectionTone.Ready,"Manual pause is controlled by its checkbox");
  s.UserPaused=false;s.PauseReason="Return Mikro to native mode";view=DashboardStatus.From(s);Check(view.Action==DashboardAction.RetryMidi&&view.Message==s.PauseReason,"Hardware MIDI-mode pause retains its explanation and recovery action");
  s=Ready();s.MidiReady=false;s.MidiError="test failure";view=DashboardStatus.From(s);Check(view.Action==DashboardAction.RetryMidi&&view.Connections[2].Tone==ConnectionTone.Attention,"MIDI failure offers recovery");
  s.MidiError="";s.MidiSystem=MidiSystemState.Unsupported;Check(DashboardStatus.From(s).Action==DashboardAction.MidiRequirements,"Unsupported Windows offers requirements instead of endless retries");
  s=Ready();s.MidiReady=false;s.MidiSystem=MidiSystemState.Missing;view=DashboardStatus.From(s);Check(view.Title=="Windows MIDI is not installed"&&view.Action==DashboardAction.MidiRequirements,"Missing system MIDI offers Windows Update rather than retrying an absent service");
  s.MidiSystem=MidiSystemState.Stopped;view=DashboardStatus.From(s);Check(view.Title=="Windows MIDI is stopped"&&view.Action==DashboardAction.RetryMidi,"Stopped service has a distinct explanation and retry");
  s=Ready();s.Standby=true;Check(DashboardStatus.From(s).Title=="Controller standby","Standby does not claim ready to play");
  s.Standby=false;s.ControllerOwned=false;Check(DashboardStatus.From(s).Title=="Waiting for controller access","Detected HID is not acquired HID");
  s.NativeTrackSelected=true;view=DashboardStatus.From(s);Check(view.Action==DashboardAction.None&&view.Title=="Maschine track selected","Expected native handoff is not a connection fault");s.NativeTrackSelected=false;
  s.ControllerError="test failure";Check(DashboardStatus.From(s).Action==DashboardAction.Diagnostics,"Controller failures expose details");
  s=Ready();s.ControllerOwned=false;s.ControllerRetryAvailable=true;s.ControllerError="NI connection failed";Check(DashboardStatus.From(s).Action==DashboardAction.RetryController,"failed NI access has a reconnect action rather than repurposing Pause manager");
  var devices=new[]{new KeyValuePair<string,string>("interface-a","SERIAL1"),new KeyValuePair<string,string>("interface-b","SERIAL1"),new KeyValuePair<string,string>("interface-c","SERIAL2"),new KeyValuePair<string,string>("unknown-a",null),new KeyValuePair<string,string>("unknown-b",null)};
  var list=DashboardStatus.ControllerList(devices);Check(list.Length==4,"Serial deduplicates physical devices while unknown paths stay distinct");
  s=Ready();s.Controllers=list;view=DashboardStatus.From(s);Check(view.Title=="Multiple controllers detected"&&view.Tone!=ConnectionTone.Ready&&view.Connections[0].Value.Split(new[]{Environment.NewLine},StringSplitOptions.None).Length==4,"All detected devices are listed without promising simultaneous control");
  Check(!WindowsMidiStatusProbe.SupportsMidi(new Version(10,0,19045))&&!WindowsMidiStatusProbe.SupportsMidi(new Version(10,0,26100))&&WindowsMidiStatusProbe.SupportsMidi(new Version(10,0,26200)),"MIDI OS requirement does not imply Windows 10 support");
  Console.WriteLine("PASS dashboard connection and recovery states");
 }
}
