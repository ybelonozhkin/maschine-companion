using System;

// Shared wire commands for our Live Remote Script; channel 1 is fixed by the protocol.
// Host adapters implement delivery, endpoint lifetime and note/expression output.
public abstract class LiveMidiCommands {
 protected abstract void SendControlChange(int controller,int value);
 public void BrowserClose(){SendControlChange(67,127);SendControlChange(67,0);}
 public void BrowserFavorite(){SendControlChange(68,127);SendControlChange(68,0);}
 public void CreateTrack(){SendControlChange(69,127);SendControlChange(69,0);}
 public void PatternPad(int value){SendControlChange(71,value);}
 public void PatternToggle(){SendControlChange(70,127);SendControlChange(70,0);}
 public void SceneToggle(){SendControlChange(74,127);SendControlChange(74,0);}
 public void PatternTurn(int delta,bool horizontal=false){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(horizontal?73:72,delta>0?1:127);}
 public void Transport(MikroTransport command){if(command==MikroTransport.GridFeedback || command==MikroTransport.FixedVelocity || command==MikroTransport.SixteenVelocity)return;int cc=command==MikroTransport.Play?20:command==MikroTransport.Stop?21:command==MikroTransport.Record?22:command==MikroTransport.TapTempo?25:command==MikroTransport.Metronome?26:command==MikroTransport.Follow?27:command==MikroTransport.Mute?29:command==MikroTransport.Solo?30:command==MikroTransport.PadMode?31:command==MikroTransport.KeyboardMode?32:command==MikroTransport.Events?39:command==MikroTransport.Restart?45:command==MikroTransport.Loop?46:command==MikroTransport.Erase?47:command==MikroTransport.Volume?48:command==MikroTransport.Tempo?54:command==MikroTransport.Browse?57:command==MikroTransport.Step?61:command==MikroTransport.Duplicate?63:command==MikroTransport.Plugin?80:command==MikroTransport.CaptureMidi?99:34;SendControlChange(cc,127);SendControlChange(cc,0);}
 public void DeviceTurn(int delta,bool fast){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(fast?84:83,delta>0?1:127);}
 public void DeviceReset(){SendControlChange(93,127);SendControlChange(93,0);}
 public void DeviceStrip(int position){if(position<0 || position>127)throw new ArgumentOutOfRangeException("position");SendControlChange(94,position);}
 public void DeviceNavigate(int direction,bool device){SendControlChange(device?82:81,direction>0?1:127);}
 public void DeviceClose(){SendControlChange(85,127);SendControlChange(85,0);}
 public void NavigationToggle(){SendControlChange(86,127);SendControlChange(86,0);}
 public void NavigationPage(int direction){SendControlChange(87,direction>0?1:127);}
 public void NavigationTurn(int delta,bool fast){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(fast?89:88,delta>0?1:127);}
 public void ViewToggle(){SendControlChange(90,127);SendControlChange(90,0);}
 public void VolumeTurn(int delta,bool coarse=false){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(coarse?53:49,delta>0?1:127);}
 public void BrowserTurn(int delta){delta=Math.Max(-63,Math.Min(63,delta));if(delta!=0)SendControlChange(58,delta>0?delta:128+delta);}
 public void BrowserPress(bool back){SendControlChange(back?60:59,127);SendControlChange(back?60:59,0);}
 public void GridHold(bool held){SendControlChange(75,held?127:0);}
 public void GridTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(76,delta>0?1:127);}
 public void StepTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(64,delta>0?1:127);}
 public void StepSelectTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(77,delta>0?1:127);}
 public void StepSelectReset(){SendControlChange(79,127);SendControlChange(79,0);}
 public void PadBankTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(65,delta>0?1:127);}
 public void ScaleTypeTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(66,delta>0?1:127);}
 public void ScaleMode(bool enabled){SendControlChange(78,enabled?127:0);}
 public void StepPad(int position){SendControlChange(62,position);}
 public void VolumeReset(){SendControlChange(52,127);SendControlChange(52,0);}
 public void TempoTurn(int delta,bool coarse=false){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(coarse?56:55,delta>0?1:127);}
 public void Track(int direction){int cc=direction<0?50:51;SendControlChange(cc,127);SendControlChange(cc,0);}
 public void SelectEvent(int pitch){SendControlChange(40,pitch);}
 public void EventPage(int direction){SendControlChange(95,direction>0?1:127);}
 public void EventPropertyTurn(int delta,bool fast){delta=Math.Max(-63,Math.Min(63,delta));if(delta!=0)SendControlChange(fast?97:96,delta>0?delta:128+delta);}
 public void EventEncoderPress(){SendControlChange(98,127);SendControlChange(98,0);}
 public void EventTurn(int delta,bool extend){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(extend?42:41,delta>0?1:127);}
 public void Edit(int command){SendControlChange(37,command);}
 public void Modifier(bool shift){SendControlChange(38,shift?127:0);}
 public void ScaleTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(33,delta>0?1:127);}
 public void OctaveTurn(int delta){for(int i=0;i<Math.Abs(delta);i++)SendControlChange(91,delta>0?1:127);}
 public void KeyboardReset(){SendControlChange(100,127);SendControlChange(100,0);}
 public void PatternEdit(bool duplicate){SendControlChange(92,duplicate?1:2);}
 public void SelectNote(int note){SendControlChange(28,note);}
 public void Bank(int direction){int cc=direction==0?36:direction<0?23:24;SendControlChange(cc,127);SendControlChange(cc,0);}
}
