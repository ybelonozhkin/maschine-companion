using System;

public enum InstrumentBrowserArea { Presets,Products,Content,SoundType,Character,Brand }
public enum InstrumentBrowserAction { Open,Close,Move,Choose,ChangeArea }
public sealed class InstrumentBrowserCommand {
 public readonly long Epoch;public readonly InstrumentBrowserAction Action;public readonly InstrumentBrowserArea Area;public readonly int Delta;
 public InstrumentBrowserCommand(long epoch,InstrumentBrowserAction action,InstrumentBrowserArea area,int delta=0){Epoch=epoch;Action=action;Area=area;Delta=delta;}
}
// Hosts enqueue work and return completion on their serialized controller thread.
public sealed class InstrumentBrowserControl {
 readonly Action<InstrumentBrowserCommand> enqueue;long epoch;bool enabled;
 public bool Active {get;private set;}public bool Opening {get;private set;}public bool Loading {get;private set;}
 public bool Available;
 public InstrumentBrowserArea Area {get;private set;}
 public long Epoch {get{return epoch;}}
 public bool Engaged {get{return Active||Opening||Loading;}}
 public bool Enabled {get{return enabled;}set{if(enabled==value)return;enabled=value;if(!value)Cancel();}}
 public InstrumentBrowserControl(Action<InstrumentBrowserCommand> sink){if(sink==null)throw new ArgumentNullException("sink");enqueue=sink;}
 void Send(InstrumentBrowserAction action,int delta=0){enqueue(new InstrumentBrowserCommand(epoch,action,Area,delta));}
 public void CompleteOpen(long requestEpoch,bool success){if(requestEpoch!=epoch||!Opening)return;Opening=false;Active=success;if(!success)Cancel();}
 public void CompleteChoose(long requestEpoch,bool success){if(requestEpoch!=epoch)return;if(!success||Loading)Cancel();}
 public void Cancel(){bool was=Engaged;epoch++;Active=Opening=Loading=false;Area=InstrumentBrowserArea.Presets;if(was)Send(InstrumentBrowserAction.Close);}
 public bool Transport(MikroTransport command){
  if(!enabled)return false;
  if(command==MikroTransport.Browse){if(Engaged)Cancel();else{if(!Available)return false;epoch++;Opening=true;Area=InstrumentBrowserArea.Presets;Send(InstrumentBrowserAction.Open);}return true;}
  if(!Engaged)return false;
  switch(command){
   case MikroTransport.PadMode:case MikroTransport.KeyboardMode:case MikroTransport.ChordsMode:case MikroTransport.Plugin:
   case MikroTransport.Step:case MikroTransport.Events:case MikroTransport.Pattern:case MikroTransport.Scene:case MikroTransport.Volume:case MikroTransport.Tempo:
    Cancel();return false;
   case MikroTransport.ScaleToggle:if(Active&&!Loading){Loading=Area==InstrumentBrowserArea.Presets;Send(InstrumentBrowserAction.Choose);}return true;
   default:return false;
  }
 }
 public bool Turn(int delta,bool shift,bool group=false){if(!enabled||!Engaged||group)return false;if(Active&&!Loading&&delta!=0)Send(InstrumentBrowserAction.Move,(int)Math.Max(-64,Math.Min(64,(long)delta*(shift?6:1))));return true;}
 public bool Arrow(int delta,bool group=false){if(!enabled||!Engaged||group)return false;if(Active&&!Loading){int next=(int)Math.Max(0,Math.Min(5,(long)(int)Area+delta));if(next!=(int)Area){Area=(InstrumentBrowserArea)next;Send(InstrumentBrowserAction.ChangeArea);}}return true;}
}
public interface IInstrumentBrowserControls : IDisposable {
 bool Enabled {get;set;}
 bool Available {get;}
 bool Active {get;}
 string Screen {get;}
 bool Left {get;}bool Right {get;}
 void Tick(bool allowed,long now);
 bool Transport(MikroTransport command);
 bool Turn(int delta,bool shift,bool group);
 bool Arrow(int delta,bool group);
 void Cancel();
}
public sealed class DisabledInstrumentBrowser : IInstrumentBrowserControls {
 public bool Available {get{return false;}}
 public bool Enabled {get;set;}public bool Active {get{return false;}}public string Screen {get{return "";}}
 public bool Left {get{return false;}}public bool Right {get{return false;}}
 public void Tick(bool allowed,long now){}public bool Transport(MikroTransport command){return false;}
 public bool Turn(int delta,bool shift,bool group){return false;}public bool Arrow(int delta,bool group){return false;}
 public void Cancel(){}public void Dispose(){}
}
