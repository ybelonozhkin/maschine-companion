using System;
using System.Collections.Generic;

static class PanelOutputTests {
 public static void Run(){
  Func<string,byte[][]> render=text=>{byte[] pixels;if(!MikroOledRasterizer.TryRender(text,out pixels))throw new Exception("test font");return MikroOledRasterizer.Reports(pixels);};
  var output=new PanelOutput(render);var sent=new List<byte[]>();Action<string,byte[]> write=(path,report)=>sent.Add(report);
  var leds=new byte[81];leds[0]=0x80;
  if(!output.Send("device",leds,"PAD BANK\nC1",write,()=>true)||sent.Count!=3)throw new Exception("LED + complete OLED output");
  sent.Clear();output.Send("device",leds,"PAD BANK\nC1",write,()=>true);if(sent.Count!=0)throw new Exception("unchanged frames are skipped");
  leds[1]=124;output.Send("device",leds,"PAD BANK\nC2",write,()=>true,()=>true);
  if(sent.Count!=1||sent[0][0]!=0x80)throw new Exception("latest LEDs precede superseded screen");
  sent.Clear();output.Send("device",leds,"PAD BANK\nC2",write,()=>true);if(sent.Count!=1)throw new Exception("only changed OLED half");
  sent.Clear();output.Send("reconnected",leds,"PAD BANK\nC2",write,()=>true);if(sent.Count!=3)throw new Exception("reconnected device gets full frame");
  Console.WriteLine("PASS portable LED/OLED ordering, deduplication, superseded screens and reconnect");
 }
}
