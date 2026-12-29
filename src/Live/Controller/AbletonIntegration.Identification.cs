using System;

public sealed partial class AbletonIntegration {
 string identificationSerial;
 public bool IdentificationActive {get{return identificationSerial!=null;}}
 public bool CanDetect {get{return ProfilesEnabled&&BasicDeviceSettings.ValidSerial(deviceSerial)&&OwnsController;}}

 public bool Detect(){
  if(!CanDetect)return false;
  identificationSerial=deviceSerial;lastFrame=null;
  if(standbyActive)RenderStandbyPanel();else if(basicActive)RenderBasicPanel();else RenderPanel();
  return true;
 }

 void EndIdentification(){if(identificationSerial==null)return;identificationSerial=null;lastFrame=null;}
 string IdentificationLabel(string normal){return identificationSerial==null?normal:LiveScreenText.SerialLabel(identificationSerial);}
}
