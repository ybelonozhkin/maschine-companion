using System;

static class ControllerPowerLightTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static void Main(){
  Check(ControllerPowerLight.Level(true,124)==124&&ControllerPowerLight.Level(false,0)==124,"Active power light uses the same quiet brightness as dim standby");
  for(int i=0;i<10;i++)Check(ControllerPowerLight.Level(false,127)==124&&ControllerPowerLight.Level(true,124)==124,"Mode changes add no timed blackout or bright pulse");
  Check(ControllerPowerLight.Level(true,0)==0&&ControllerPowerLight.Level(true,126)==126,"Standby preferences remain respected");
  Console.WriteLine("PASS steady dim power LED without transition blackout or bright pulse");
 }
}
