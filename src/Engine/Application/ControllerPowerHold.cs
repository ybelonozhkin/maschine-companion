// A fresh unmodified hold can enter Standby only while this app owns the controller.
public sealed class ControllerPowerHold {
 readonly HoldGate hold=new HoldGate();bool baseline;
 public void Input(byte[] report,long now,bool allowed){
  if(report==null||(report.Length!=64&&report.Length!=128))return;
  for(int offset=0;offset<report.Length;offset+=64){
   if(report[offset]!=1)continue;
   hold.Input((report[offset+1]&1)!=0,now);
   if(!baseline||!allowed||(report[offset+4]&2)!=0)hold.CancelUntilRelease();
   baseline=true;
  }
 }
 public bool Tick(long now,int threshold,bool allowed){if(!allowed)hold.CancelUntilRelease();return hold.Tick(now,threshold,!allowed);}
 public void Cancel(){hold.CancelUntilRelease();}
}
