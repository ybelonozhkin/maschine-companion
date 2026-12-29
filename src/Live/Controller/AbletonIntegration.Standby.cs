using System;
using System.Threading.Tasks;

public sealed partial class AbletonIntegration {
 readonly MikroInput standbyInput=new MikroInput();
 bool standby,standbyActive;public bool StandbyLaunch {get;set;}byte[] standbyFrame;
 void ApplyPowerLight(byte[] frame){frame[1]=ControllerPowerLight.Level(standby,frame[1]);}
 public bool Standby {get{return standby;}}
 public void SetStandby(bool value){
  if(standby==value)return;
  if(value)scriptLink.Reply(socket,clock.ElapsedMilliseconds,false);
  if(!value)handoverPads|=standbyInput.HeldPadMask;
  // Standby and playing belong to the same owner. Keep that lease while
  // releasing notes and invalidating queued frames, avoiding a hardware reset.
  if(OwnsController){EndIdentification();Deactivate(false);}else Pause(false);
  standby=value;standbyInput.Reset();lastFrame=null;
 }
 public void SetStandbyFrame(byte[] frame){standbyFrame=frame;}
 bool TickStandby(string controllerPath,bool blocked){
  if(!standby)return false;
  bool request=!blocked&&!modeChanged&&controllerPath!=null&&!NativeOwnershipBlocked;
  if(!request||path!=controllerPath){EndIdentification();if(standbyActive)Deactivate(false);}
  if(ni!=null)ni.Request(request,basicLeaseRevision);
  if(!request||!LeaseAllowed){if(standbyActive)Deactivate(false);return true;}
  BindDevice();path=controllerPath;standbyActive=true;RenderStandbyPanel();return true;
 }
 void RenderStandbyPanel(){
  if(!standbyActive||!LeaseAllowed)return;
  byte[] frame=standbyFrame==null?new byte[81]:(byte[])standbyFrame.Clone();frame[0]=0x80;ApplyPowerLight(frame);
  string label=IdentificationLabel("");
  QueuePanelFrame(path,frame,label);
 }
}
