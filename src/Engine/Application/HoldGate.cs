public sealed class HoldGate {
 bool down, fired; long started; public bool IsDown {get{return down;}} public bool IsFired {get{return fired;}}
 public void Input(bool pressed,long now) { if(pressed && !down){started=now;fired=false;} if(!pressed)fired=false;down=pressed; }
 public bool Tick(long now,int threshold,bool blocked) { if(!down || fired || now-started<threshold)return false;fired=true;return !blocked; }
 public void Reset(){down=false;fired=false;}
 public void CancelUntilRelease(){fired=true;}
}
