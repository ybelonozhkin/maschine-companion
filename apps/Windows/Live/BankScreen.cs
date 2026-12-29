using System;
using System.Globalization;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;

static class BankScreen {
 public const string StartupSplash=LiveScreenText.StartupSplash;
 public static string SerialLabel(string serial){return LiveScreenText.SerialLabel(serial);}
 public static string PitchName(int note){return LiveScreenText.PitchName(note);}
 public static string NoteName(int note){return LiveScreenText.NoteName(note);}
 public static string Range(int baseNote){return LiveScreenText.Range(baseNote);}
 public static string ScaleName(string name){return LiveScreenText.ScaleName(name);}
 public static string Mark(string text){return LiveScreenText.Mark(text);}
 public static string Rhythm(int number,int mask){return LiveScreenText.Rhythm(number,mask);}
 public static string Cell(string text,bool inverse){return LiveScreenText.Cell(text,inverse);}
 sealed class Run {public string Text;public bool Inverse;public float Fixed;}
 static List<Run> Runs(string text){
  var result=new List<Run>();bool inverse=false;
  for(int i=0;i<text.Length;){
   if(text[i]=='\u0001'){inverse=true;i++;continue;}if(text[i]=='\u0002'){inverse=false;i++;continue;}
   if(text[i]=='\u0003'){int end=text.IndexOf('\u0004',i+1);if(end<0)end=text.Length;string cell=text.Substring(i+1,end-i-1);result.Add(new Run{Text=cell.Replace("\u0001","").Replace("\u0002",""),Inverse=cell.IndexOf('\u0001')>=0,Fixed=40});i=Math.Min(text.Length,end+1);continue;}
   int start=i;while(i<text.Length && text[i]!='\u0001' && text[i]!='\u0002' && text[i]!='\u0003')i++;
   result.Add(new Run{Text=text.Substring(start,i-start),Inverse=inverse});
  }
  return result;
 }
 static float Width(Graphics g,Run run,OledFont font,StringFormat format){return run.Fixed>0?run.Fixed:font.Measure(g,run.Text,format)+(run.Text.Trim().Length>0?4:0);}
 static void DrawValue(Graphics g,List<Run> runs,OledFont font,StringFormat format,int y){
  float x=1;
  foreach(var run in runs){
   if(x>=127)break;float width=Math.Min(127-x,Width(g,run,font,format));float padding=run.Text.Trim().Length>0?2:0;
   string text=Fit(g,run.Text,font,format,Math.Max(1,width-2*padding));
   if(run.Inverse)g.FillRectangle(Brushes.White,(float)Math.Floor(x),y,(float)Math.Ceiling(width),Math.Min(16,32-y));
   float left=run.Fixed>0?x+Math.Max(padding,(width-font.Measure(g,text,format))/2):x+padding;
   font.Draw(g,text,run.Inverse?Brushes.Black:Brushes.White,left,y,format);x+=width;
  }
 }
 public static byte[] Report(int baseNote,bool bottom){return TextReport(baseNote<0?"":"PAD BANK\n"+Mark(Range(baseNote)),bottom);}
 internal static string Fit(Graphics graphics,string text,OledFont font,StringFormat format,float maxWidth=126){
  if(font.Measure(graphics,text,format)<=maxWidth)return text;
  var elements=new List<string>();var iterator=StringInfo.GetTextElementEnumerator(text);
  while(iterator.MoveNext())elements.Add(iterator.GetTextElement());
  // Keep both ends, including distinguishing suffixes such as scale numbers.
  for(int count=elements.Count-1;count>=2;count--){
   int left=(count+1)/2,right=count/2;
   string candidate=string.Join("",elements.GetRange(0,left).ToArray())+".."+string.Join("",elements.GetRange(elements.Count-right,right).ToArray());
   if(font.Measure(graphics,candidate,format)<=maxWidth)return candidate;
  }
  return font.Measure(graphics,"..",format)<=maxWidth?"..":"";
 }
 public static Bitmap Render(string text){
  byte[] pixels;if(!MikroOledRasterizer.TryRender(text,out pixels))return RenderWithSystemFallback(text);
  var bitmap=new Bitmap(128,32);using(var graphics=Graphics.FromImage(bitmap))graphics.Clear(Color.Black);
  for(int y=0;y<32;y++)for(int x=0;x<128;x++)if(pixels[y*128+x]!=0)bitmap.SetPixel(x,y,Color.White);return bitmap;
 }
 internal static Bitmap RenderWithSystemFallback(string text){
  var bitmap=new Bitmap(128,32);
  using(var graphics=Graphics.FromImage(bitmap))using(var format=(StringFormat)StringFormat.GenericTypographic.Clone()){
   graphics.Clear(Color.Black);graphics.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
   format.FormatFlags|=StringFormatFlags.NoWrap|StringFormatFlags.MeasureTrailingSpaces;
   string[] lines=(text??"").Replace("\r","").Split('\n');
   if(text==null || text.Length==0)return bitmap;
   if(text[0]=='\u0006'){
    string serial=text.Substring(1);
    for(int size=28;size>=1;size--)using(var font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel)){
     SizeF measured=graphics.MeasureString(serial,font,10000,format);
     if((measured.Width>126||measured.Height>32)&&size>1)continue;
     graphics.DrawString(serial,font,Brushes.White,Math.Max(0,(128-measured.Width)/2),Math.Max(0,(32-measured.Height)/2),format);break;
    }
    return bitmap;
   }
   if(lines.Length==1){using(var fallback=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))DrawValue(graphics,Runs(lines[0]),new OledFont(true,fallback),format,8);}
   else{
    graphics.SetClip(new Rectangle(0,0,128,16));
    using(var fallback=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel)){var font=new OledFont(true,fallback);font.Draw(graphics,Fit(graphics,lines[0],font,format),Brushes.White,1,0,format);}
    // Keep every changing value pixel in the lower HID report, including inversion.
    graphics.SetClip(new Rectangle(0,16,128,16));
    string value=string.Join(" ",lines,1,lines.Length-1);byte rhythm;
    if(value.Length==3 && value[0]=='\u0005' && byte.TryParse(value.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rhythm)){
     graphics.FillRectangle(Brushes.White,1,16,126,16);
     for(int step=0;step<8;step++){int x=5+step*15;if((rhythm&(1<<step))!=0)graphics.FillRectangle(Brushes.Black,x,20,10,8);else graphics.DrawRectangle(Pens.Black,x,20,9,7);}
    }else{
     var runs=Runs(value);
     using(var fallback=new Font("Segoe UI",12,FontStyle.Regular,GraphicsUnit.Pixel))DrawValue(graphics,runs,new OledFont(false,fallback),format,16);
    }
   }
  }
  return bitmap;
 }
 public static byte[] TextReport(string text,bool bottom){return TextReports(text)[bottom?1:0];}
 public static byte[][] TextReports(string text){
  byte[] pixels;if(MikroOledRasterizer.TryRender(text,out pixels))return MikroOledRasterizer.Reports(pixels);
  var reports=new[]{LaunchScreen.Report(false,false),LaunchScreen.Report(false,true)};
  if(string.IsNullOrEmpty(text))return reports;
  using(var bitmap=Render(text))for(int y=0;y<32;y++)for(int x=0;x<128;x++)if(bitmap.GetPixel(x,y).R>127){int localY=y%16;int index=9+(localY/8)*128+x;reports[y/16][index]=(byte)(reports[y/16][index]&~(1<<(localY%8)));}
  return reports;
 }

}
