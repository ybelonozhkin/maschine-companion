using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

enum TrayActivity { Inactive, Active, Paused }
sealed class TrayIcons : IDisposable {
 readonly Icon[] icons=new Icon[3];
 public TrayIcons(){foreach(TrayActivity state in Enum.GetValues(typeof(TrayActivity)))icons[(int)state]=CreateIcon(state);}
 static Icon CreateIcon(TrayActivity state){
  int[] sizes={16,20,24,32,40,48,64};var frames=new byte[sizes.Length][];
  for(int i=0;i<sizes.Length;i++)using(var bitmap=Render(state,sizes[i]))using(var png=new MemoryStream()){bitmap.Save(png,System.Drawing.Imaging.ImageFormat.Png);frames[i]=png.ToArray();}
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){writer.Write((byte)sizes[i]);writer.Write((byte)sizes[i]);writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(frames[i].Length);writer.Write(offset);offset+=frames[i].Length;}
   foreach(var frame in frames)writer.Write(frame);writer.Flush();stream.Position=0;using(var icon=new Icon(stream,System.Windows.Forms.SystemInformation.SmallIconSize))return (Icon)icon.Clone();
  }
 }
 public Icon this[TrayActivity state]{get{return icons[(int)state];}}
 public static TrayActivity State(bool paused,bool ownsController,bool standby,bool midiReady){return paused?TrayActivity.Paused:ownsController&&!standby&&midiReady?TrayActivity.Active:TrayActivity.Inactive;}
 public static Bitmap Render(TrayActivity state,int size){
  var bitmap=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(bitmap)){
   g.Clear(Color.Transparent);
   using(var stream=typeof(TrayIcons).Assembly.GetManifestResourceStream("DeluxeMikroManager.Tray.png"))using(var art=Image.FromStream(stream)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;float ratio=Math.Min((size-2f)/art.Width,(size-2f)/art.Height),w=art.Width*ratio,h=art.Height*ratio;g.DrawImage(art,(size-w)/2,(size-h)/2,w,h);
   }
  }
  if(state==TrayActivity.Active)return bitmap;
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   var pixel=bitmap.GetPixel(x,y);
   int level=(299*pixel.R+587*pixel.G+114*pixel.B+500)/1000;
   level=Math.Min(180,level);
   bitmap.SetPixel(x,y,Color.FromArgb(pixel.A,level,level,level));
  }
  if(state==TrayActivity.Paused){
   var badge=HourglassBounds(size);
   using(var g=Graphics.FromImage(bitmap)){
    g.SmoothingMode=SmoothingMode.None;g.TranslateTransform(badge.X,badge.Y);g.ScaleTransform(badge.Width/7f,badge.Height/10f);
    g.FillRectangle(Brushes.White,0,0,7,10);
    using(var pen=new Pen(Color.Black,1)){
     g.DrawLine(pen,1,1,5,1);g.DrawLine(pen,1,8,5,8);
     g.DrawLines(pen,new[]{new Point(1,2),new Point(3,4),new Point(5,2)});
     g.DrawLines(pen,new[]{new Point(1,7),new Point(3,5),new Point(5,7)});
     g.DrawLine(pen,3,4,3,5);g.DrawLine(pen,2,7,4,7);
    }
   }
  }
  return bitmap;
 }
 internal static Rectangle HourglassBounds(int size){int width=Math.Max(7,size*7/16),height=Math.Max(10,size*10/16);return new Rectangle(size-width-1,size-height-1,width,height);}
 public void Dispose(){foreach(var icon in icons)if(icon!=null)icon.Dispose();}
}
