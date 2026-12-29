using System;

// The host supplies allowKomplete only after observing a running NI coordinator.
public static class NativeControllerApplications {
 static readonly string[] Exclusive={"Maschine 3","Maschine3","Maschine 2","Maschine2","Controller Editor"};
 public static bool Blocks(string name,bool allowKomplete=false){
  if(string.Equals(name,"Komplete Kontrol",StringComparison.OrdinalIgnoreCase))return !allowKomplete;
  foreach(string value in Exclusive)if(string.Equals(name,value,StringComparison.OrdinalIgnoreCase))return true;
  return false;
 }
}
