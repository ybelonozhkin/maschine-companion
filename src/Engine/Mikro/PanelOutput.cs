using System;

public sealed class PanelOutput {
 readonly Func<string,byte[][]> render;
 public PanelOutput(Func<string,byte[][]> renderer){if(renderer==null)throw new ArgumentNullException("renderer");render=renderer;}
 string path,label;byte[] leds;byte[][] screen;
 public void Reset(){path=label=null;leds=null;screen=null;}
 static bool Same(byte[] left,byte[] right){
  if(left==null || right==null || left.Length!=right.Length)return false;
  for(int i=0;i<left.Length;i++)if(left[i]!=right[i])return false;
  return true;
 }
 public bool Send(string target,byte[] frame,string text,Action<string,byte[]> write,Func<bool> allowed,Func<bool> superseded=null){
  if(path!=target)Reset();
  try{
   // LEDs precede the more expensive text rendering. The strip is one report.
   if(!Same(frame,leds)){
    if(!allowed()){Reset();return false;}
    write(target,frame);leds=(byte[])frame.Clone();path=target;
   }
   if(superseded!=null&&superseded())return false;
   var next=label==text && screen!=null?screen:render(text);
   // Complete both OLED halves together, but skip a stale screen before starting.
   if(superseded!=null&&superseded())return false;
   for(int i=0;i<2;i++)if(!Same(next[i],screen==null?null:screen[i])){
    if(!allowed()){Reset();return false;}
    write(target,next[i]);
   }
   path=target;label=text;screen=next;return true;
  }catch{Reset();throw;}
 }
}
