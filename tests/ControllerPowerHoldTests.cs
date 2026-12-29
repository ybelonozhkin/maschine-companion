using System;

static class ControllerPowerHoldTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static byte[] Report(bool down,bool shift=false){var report=new byte[64];report[0]=1;report[1]=(byte)(down?1:0);report[4]=(byte)(shift?2:0);return report;}
 public static void Main(){
  var power=new ControllerPowerHold();power.Input(Report(true),0,true);Check(!power.Tick(5000,600,true),"An already-held key on connection must wait for release");
  var quick=new ControllerPowerHold();quick.Input(Report(false),0,true);quick.Input(Report(true),10,true);Check(!quick.Tick(359,350,true)&&quick.Tick(360,350,true),"The shorter configured hold remains deliberate");
  power.Input(Report(false),5100,true);power.Input(Report(true),5200,true);Check(!power.Tick(5799,600,true)&&power.Tick(5800,600,true),"A fresh hold fires at the configured threshold");Check(!power.Tick(10000,600,true),"One transition per hold");
  power.Input(Report(false),10100,false);power.Input(Report(true),10200,false);Check(!power.Tick(12000,600,true),"A standby wake hold must not turn the controller back off");
  power.Input(Report(false),12100,true);power.Input(Report(true),12200,true);power.Tick(12300,600,false);Check(!power.Tick(14000,600,true),"Losing ownership cancels a partial hold");
  power.Input(Report(false),14100,true);power.Input(Report(true),14200,true);power.Input(Report(true,true),14300,true);power.Input(Report(true),14400,true);Check(!power.Tick(16000,600,true),"Shift + Maschine cannot become a standby hold");
  power.Input(Report(false),16100,true);power.Input(Report(true),16200,true);power.Cancel();Check(!power.Tick(18000,600,true),"Pause, lock and sleep cancellation survives resuming while held");
  power.Input(Report(false),18100,true);power.Input(Report(true),18200,true);Check(power.Tick(18800,600,true),"Release permits a new hold after cancellation");
  Console.WriteLine("PASS controller power hold threshold, reconnect, ownership, wake, modifiers and lifecycle cancellation");
 }
}
