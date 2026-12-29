using System;

static class ControllerOwnershipPolicyTests {
 sealed class Owner : INiOwnership,INiDeviceIdentity {
  public bool Granted {get;set;}public bool Busy {get;set;}public string Status {get{return "test";}}
  public string Serial {get;set;}public int Resets;
  public void Request(bool value,long revision){if(!value)Granted=false;}
  public void Reset(){Resets++;Granted=false;}public void Dispose(){Granted=false;}
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static void Run(){
  bool idle=true,fail=false;int created=0;
  var snapshot=new ControllerEnvironment(ControllerAccessMode.Standalone);
  var native=new Owner{Serial="TEST0123"};
  using(var access=new AutomaticControllerOwnership(_=>{},()=>idle,()=>{if(fail)throw new Exception("unavailable");return snapshot;},_=>"TEST0123",()=>{created++;return native;})){
   access.Poll("hid",0);access.CompleteTransition(0);access.Request(true,1);
   Check(access.Granted&&created==0,"standalone uses hardware identity without NI transport");
   snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"NI present",10);idle=false;access.Poll("hid",500);access.CompleteTransition(500);access.Request(true,2);
   Check(!access.Granted&&created==0,"output generation must drain before changing owner");
   idle=true;access.CompleteTransition(501);access.Request(true,2);native.Granted=true;
   Check(access.Granted&&created==1,"native grant opens shared identity gate");
   snapshot=new ControllerEnvironment(ControllerAccessMode.Standalone);access.Poll("hid",1000);access.CompleteTransition(1999);access.Request(true,3);
   Check(!access.Granted&&native.Resets>0,"NI disappearance revokes immediately and settles before direct access");
   access.CompleteTransition(2000);access.Request(true,3);Check(access.Granted,"direct access after settle barrier");
   fail=true;access.Poll("hid",2500);access.CompleteTransition(2500);access.Request(true,4);Check(!access.Granted,"observation error never means NI absent");
   fail=false;snapshot=new ControllerEnvironment(ControllerAccessMode.NativeInstruments,"NI present",11);access.Poll("hid",3000);access.CompleteTransition(3000);access.Request(true,5);native.Granted=true;native.Serial="TEST0456";
   Check(!access.Granted,"mismatched serial cannot authorize access between polls");
  }
  Console.WriteLine("PASS shared controller ownership: standalone, NI transitions, output barriers, errors and identity gate");
 }
}
