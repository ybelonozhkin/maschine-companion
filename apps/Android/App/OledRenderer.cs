using System;
using System.Linq;
using Android.Graphics;

namespace DeluxeMikroManager.AndroidApp;

static class OledRenderer {
 public static byte[][] Encode(string screen){
  if(MikroOledRasterizer.TryRender(screen,out var nativePixels))return MikroOledRasterizer.Reports(nativePixels);
  using var bitmap=Bitmap.CreateBitmap(128,32,Bitmap.Config.Argb8888);using var canvas=new Canvas(bitmap);
  canvas.DrawColor(Color.Black);using var paint=new Paint{Color=Color.White,TextSize=12,AntiAlias=false};paint.SetTypeface(Typeface.Create(Typeface.Monospace,TypefaceStyle.Bold));
  string[] lines=(screen??"Deluxe Mikro\nManager").Split('\n');
  for(int i=0;i<Math.Min(2,lines.Length);i++){
   string line=lines[i];
   if(line.StartsWith("\u0005")&&int.TryParse(line.Substring(1),System.Globalization.NumberStyles.HexNumber,null,out int mask)){
    for(int n=0;n<8;n++){paint.SetStyle((mask&(1<<n))!=0?Paint.Style.Fill:Paint.Style.Stroke);canvas.DrawRect(6+n*15,18,16+n*15,29,paint);}paint.SetStyle(Paint.Style.Fill);continue;
   }
   line=new string(line.Where(c=>!char.IsControl(c)).ToArray());
   paint.TextSize=12;while(paint.MeasureText(line)>126&&paint.TextSize>8)paint.TextSize--;
   canvas.DrawText(line,Math.Max(1,(128-paint.MeasureText(line))/2),i*16+12,paint);
  }
  var pixels=new int[128*32];bitmap.GetPixels(pixels,0,128,0,0,128,32);var result=new byte[2][];
  for(int half=0;half<2;half++){var report=new byte[265];Array.Fill(report,(byte)255);byte[] header={0xe0,0,0,(byte)(half*2),0,128,0,2,0};Array.Copy(header,report,9);
   for(int y=0;y<16;y++)for(int x=0;x<128;x++)if((pixels[(y+half*16)*128+x]&0xffffff)!=0)report[9+y/8*128+x]&=(byte)~(1<<(y%8));result[half]=report;
  }return result;
 }
}
