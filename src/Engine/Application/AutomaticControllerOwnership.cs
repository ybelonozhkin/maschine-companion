using System;

public enum ControllerAccessMode { Unknown, Standalone, NativeInstruments, Blocked }

public sealed class ControllerEnvironment {
 public readonly ControllerAccessMode Mode;public readonly string Reason;public readonly int ServiceProcess;
 public ControllerEnvironment(ControllerAccessMode mode,string reason="",int serviceProcess=0){Mode=mode;Reason=reason;ServiceProcess=serviceProcess;}
}

// Host callbacks supply environment/identity discovery and optional NI transport.
// The transition barriers and serial gate are identical across hosts.
public sealed class AutomaticControllerOwnership : INiOwnership,INiDeviceIdentity,INiOwnershipRecovery {
 readonly Func<ControllerEnvironment> observe;readonly Func<string,string> identify;
 readonly Func<INiOwnership> createNi;readonly Func<bool> panelIdle;readonly Action<string> log;
 INiOwnership managed;volatile ControllerEnvironment environment=new ControllerEnvironment(ControllerAccessMode.Unknown,"Checking NI services");
 volatile bool wanted,settled,disposed;volatile string serial;string path;long nextProbe,standaloneAt;
 bool probed,identityMismatch;public long Revision {get;private set;}
 public bool Standalone {get{return environment.Mode==ControllerAccessMode.Standalone;}}
 public bool Coordinating {get{return wanted&&environment.Mode==ControllerAccessMode.NativeInstruments;}}
 public string Serial {get{return serial;}}
 public bool Granted {get{var identity=managed as INiDeviceIdentity;return !disposed&&wanted&&settled&&BasicDeviceSettings.ValidSerial(serial)&&(Standalone||environment.Mode==ControllerAccessMode.NativeInstruments&&managed!=null&&managed.Granted&&identity!=null&&string.Equals(serial,identity.Serial,StringComparison.OrdinalIgnoreCase));}}
 public bool Busy {get{return !disposed&&(!settled||managed!=null&&managed.Busy);}}
 public bool Waiting {get{return !settled||identityMismatch||environment.Mode==ControllerAccessMode.Blocked||environment.Mode==ControllerAccessMode.Unknown||!BasicDeviceSettings.ValidSerial(serial);}}
 public bool RetryAvailable {get{var recovery=managed as INiOwnershipRecovery;return identityMismatch||recovery!=null&&recovery.RetryAvailable;}}
 public string Status {get{
  if(identityMismatch)return "Paused: hardware and NI controller identities disagree";
  if(environment.Mode==ControllerAccessMode.Unknown||environment.Mode==ControllerAccessMode.Blocked)return environment.Reason;
  if(!settled)return "Switching controller access";
  if(path==null)return "Controller disconnected";
  if(!BasicDeviceSettings.ValidSerial(serial))return "Controller identity unavailable; reconnect the Mikro";
  return Standalone?"Standalone controller access":managed==null?"Waiting for NI controller ownership":managed.Status;
 }}
 public AutomaticControllerOwnership(Action<string> logger,Func<bool> idle,Func<ControllerEnvironment> observer,Func<string,string> identifier,Func<INiOwnership> niFactory){
  if(logger==null||idle==null||observer==null||identifier==null||niFactory==null)throw new ArgumentNullException("ownership adapters");
  log=logger;panelIdle=idle;observe=observer;identify=identifier;createNi=niFactory;
 }
 public void Poll(string devicePath,long now){
  if(disposed)return;
  bool changed=path!=devicePath;
  if(changed){path=devicePath;serial=null;identityMismatch=false;Invalidate(now);nextProbe=now;}
  if(!probed||now>=nextProbe){
   nextProbe=now+500;ControllerEnvironment next;
   try{next=observe();if(next==null)throw new InvalidOperationException("No service snapshot");}
   catch(Exception ex){next=new ControllerEnvironment(ControllerAccessMode.Unknown,"Cannot check NI services: "+ex.Message);}
   if(!probed||next.Mode!=environment.Mode||next.ServiceProcess!=environment.ServiceProcess||next.Reason!=environment.Reason){
    bool wasManaged=environment.Mode==ControllerAccessMode.NativeInstruments;
    Invalidate(now);environment=next;if((wasManaged||managed!=null)&&Standalone)standaloneAt=now+1000;
    log("Controller access: "+(next.Reason.Length>0?next.Reason:next.Mode.ToString()));
   }
   probed=true;
   if(path!=null&&serial==null)try{string value=identify(path);if(BasicDeviceSettings.ValidSerial(value))serial=value.ToUpperInvariant();}catch(Exception ex){log("Controller identity: "+ex.Message);}
  }
  var identity=managed as INiDeviceIdentity;
  if(!identityMismatch&&environment.Mode==ControllerAccessMode.NativeInstruments&&managed!=null&&managed.Granted&&identity!=null&&BasicDeviceSettings.ValidSerial(identity.Serial)&&serial!=null&&!string.Equals(serial,identity.Serial,StringComparison.OrdinalIgnoreCase)){
   identityMismatch=true;Invalidate(now);log(Status);
  }
 }
 void Invalidate(long now){wanted=settled=false;standaloneAt=Math.Max(standaloneAt,now);Revision++;if(managed!=null)managed.Reset();}
 // Called after the integration has released voices and cancelled its old panel generation.
 public void CompleteTransition(long now){if(!disposed&&!settled&&!identityMismatch&&now>=standaloneAt&&panelIdle()&&(managed==null||!managed.Busy))settled=true;}
 public void Request(bool value,long revision){
  if(disposed)return;wanted=value;
  if(!value){if(managed!=null)managed.Request(false,revision);return;}
  if(!settled||identityMismatch||!BasicDeviceSettings.ValidSerial(serial)||environment.Mode!=ControllerAccessMode.NativeInstruments)return;
  if(managed==null)managed=createNi();managed.Request(true,revision);
 }
 public void Reset(){wanted=false;if(managed!=null)managed.Reset();nextProbe=0;identityMismatch=false;}
 public void Dispose(){if(disposed)return;disposed=true;wanted=settled=false;if(managed!=null)managed.Dispose();}
}
