using System;
using System.Collections.Generic;
using System.Drawing;

// Native X11 Helvetica glyphs, with Unicode fallback for unsupported names.
sealed class OledFont {
 readonly MikroOledFont bitmap;readonly Font fallback;
 public OledFont(bool heavy,Font fallbackFont){bitmap=new MikroOledFont(heavy);fallback=fallbackFont;}
 internal bool Supports(string text){return bitmap.Supports(text);}
 public float Measure(Graphics graphics,string text,StringFormat format){if(!Supports(text))return graphics.MeasureString(text,fallback,10000,format).Width;return bitmap.Measure(text);}
 public void Draw(Graphics graphics,string text,Brush brush,float x,int row,StringFormat format){
  if(!Supports(text)){graphics.DrawString(text,fallback,brush,x,row-2,format);return;}
  bitmap.Draw(text,x,row,(px,py)=>graphics.FillRectangle(brush,px,py,1,1));
 }
}
