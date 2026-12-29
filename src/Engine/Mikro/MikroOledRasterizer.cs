using System;
using System.Collections.Generic;
using System.Globalization;

// 128x32 monochrome Basic OLED layout, independent of GDI, Canvas and system fonts.
public static class MikroOledRasterizer {
 sealed class Run {public string Text;public bool Inverse;public int Fixed;}
 static readonly MikroOledFont bold=new MikroOledFont(true),regular=new MikroOledFont(false);
 static List<Run> Runs(string text){
  var result=new List<Run>();bool inverse=false;
  for(int i=0;i<text.Length;){
   if(text[i]=='\u0001'){inverse=true;i++;continue;}if(text[i]=='\u0002'){inverse=false;i++;continue;}
   if(text[i]=='\u0003'){int end=text.IndexOf('\u0004',i+1);if(end<0)end=text.Length;string cell=text.Substring(i+1,end-i-1);result.Add(new Run{Text=cell.Replace("\u0001","").Replace("\u0002",""),Inverse=cell.IndexOf('\u0001')>=0,Fixed=40});i=Math.Min(text.Length,end+1);continue;}
   int start=i;while(i<text.Length&&text[i]!='\u0001'&&text[i]!='\u0002'&&text[i]!='\u0003')i++;
   result.Add(new Run{Text=text.Substring(start,i-start),Inverse=inverse});
  }return result;
 }
 static string Fit(string text,MikroOledFont font,double width){
  if(font.Measure(text)<=width)return text;var elements=new List<string>();var iterator=StringInfo.GetTextElementEnumerator(text);while(iterator.MoveNext())elements.Add(iterator.GetTextElement());
  for(int count=elements.Count-1;count>=2;count--){int left=(count+1)/2,right=count/2;string candidate=string.Join("",elements.GetRange(0,left).ToArray())+".."+string.Join("",elements.GetRange(elements.Count-right,right).ToArray());if(font.Measure(candidate)<=width)return candidate;}
  return font.Measure("..")<=width?"..":"";
 }
 static void Pixel(byte[] pixels,int x,int y,bool white,int top,int bottom){if(x>=0&&x<128&&y>=top&&y<bottom)pixels[y*128+x]=(byte)(white?1:0);}
 static void Value(byte[] pixels,string text,MikroOledFont font,int row){
  double x=1;
  foreach(var run in Runs(text)){
   if(x>=127)break;double width=Math.Min(127-x,run.Fixed>0?run.Fixed:font.Measure(run.Text)+(run.Text.Trim().Length>0?4:0));double padding=run.Text.Trim().Length>0?2:0;
   string fitted=Fit(run.Text,font,Math.Max(1,width-2*padding));
   if(run.Inverse)for(int y=row;y<Math.Min(32,row+16);y++)for(int col=(int)Math.Floor(x);col<(int)Math.Floor(x)+(int)Math.Ceiling(width);col++)Pixel(pixels,col,y,true,row,Math.Min(32,row+16));
   double left=run.Fixed>0?x+Math.Max(padding,(width-font.Measure(fitted))/2):x+padding;
   font.Draw(fitted,left,row,(px,py)=>Pixel(pixels,px,py,!run.Inverse,row,Math.Min(32,row+16)));x+=width;
  }
 }
 public static bool TryRender(string text,out byte[] pixels){
  pixels=null;text=(text??"").Replace("\r","");
  if(text.Length>0&&text[0]=='\u0006')return false; // Large serial identification uses a platform fallback.
  string plain=text.Replace("\u0001","").Replace("\u0002","").Replace("\u0003","").Replace("\u0004","").Replace("\u0005","").Replace("\n","");
  if(!bold.Supports(plain)||!regular.Supports(plain))return false;
  pixels=new byte[128*32];if(text.Length==0)return true;string[] lines=text.Split('\n');
  if(lines.Length==1){Value(pixels,lines[0],bold,8);return true;}
  var result=pixels;bold.Draw(Fit(lines[0],bold,126),1,0,(x,y)=>Pixel(result,x,y,true,0,16));
  string value=string.Join(" ",lines,1,lines.Length-1);byte rhythm;
  if(value.Length==3&&value[0]=='\u0005'&&byte.TryParse(value.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rhythm)){
   for(int y=16;y<32;y++)for(int x=1;x<127;x++)Pixel(pixels,x,y,true,16,32);
   for(int step=0;step<8;step++){int left=5+step*15;for(int y=20;y<28;y++)for(int x=left;x<left+10;x++)if((rhythm&(1<<step))!=0||x==left||x==left+9||y==20||y==27)Pixel(pixels,x,y,false,16,32);}
  }else Value(pixels,value,regular,16);
  return true;
 }
 public static byte[][] Reports(byte[] pixels){
  if(pixels==null||pixels.Length!=4096)throw new ArgumentException("Expected 128x32 pixels");var reports=new byte[2][];
  for(int half=0;half<2;half++){var report=new byte[265];for(int i=0;i<report.Length;i++)report[i]=255;byte[] header={0xe0,0,0,(byte)(half*2),0,128,0,2,0};Array.Copy(header,report,9);for(int y=0;y<16;y++)for(int x=0;x<128;x++)if(pixels[(y+half*16)*128+x]!=0)report[9+y/8*128+x]&=(byte)~(1<<(y%8));reports[half]=report;}
  return reports;
 }
}
