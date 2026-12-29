using System;
using System.Drawing;
using System.IO;

static class TrayIconTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void Main(){
  Check(TrayIcons.State(false,true,false,true)==TrayActivity.Active,"Owned active mode uses color");
  Check(TrayIcons.State(false,true,true,true)==TrayActivity.Inactive&&TrayIcons.State(false,false,false,true)==TrayActivity.Inactive,"Standby and handoff use black and white");
  Check(TrayIcons.State(true,true,false,true)==TrayActivity.Paused,"Pause takes precedence over ready connections");
  foreach(TrayActivity state in Enum.GetValues(typeof(TrayActivity)))foreach(int size in new[]{16,32,64})using(var bitmap=TrayIcons.Render(state,size)){
   int transparent=0,colors=0,gray=0;for(int y=0;y<size;y++)for(int x=0;x<size;x++){var p=bitmap.GetPixel(x,y);if(p.A==0){transparent++;continue;}if(p.R!=p.G||p.G!=p.B)colors++;if(p.R>50&&p.R<200&&p.R==p.G&&p.G==p.B)gray++;if(state==TrayActivity.Inactive)Check(p.R<=180,"Inactive pads must remain gray instead of white");}
   Check(transparent>size*size/8&&bitmap.GetPixel(0,0).A==0,"Tray icon needs a transparent exterior");
   Check(state==TrayActivity.Active?colors>10:colors==0,"Only active state is colored");
   if(state!=TrayActivity.Active)Check(gray>size*size/20,"Monochrome artwork must retain gray pad detail");
  }
  foreach(int size in new[]{16,24,32,48,64})using(var active=TrayIcons.Render(TrayActivity.Active,size))using(var inactive=TrayIcons.Render(TrayActivity.Inactive,size))using(var paused=TrayIcons.Render(TrayActivity.Paused,size)){
   var badge=TrayIcons.HourglassBounds(size);int dark=0,light=0;
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    Check(active.GetPixel(x,y).A==inactive.GetPixel(x,y).A,"Inactive state changed the controller silhouette");
    if(!badge.Contains(x,y))Check(inactive.GetPixel(x,y)==paused.GetPixel(x,y),"Pause resized or changed the controller outside the hourglass overlay");
    else {var pixel=paused.GetPixel(x,y);if(pixel.R<30)dark++;if(pixel.R>225)light++;}
   }
   Check(dark>=8&&light>=12,"Hourglass needs visible dark strokes and a light backing even at 16 px");
  }
  using(var icons=new TrayIcons())foreach(TrayActivity state in Enum.GetValues(typeof(TrayActivity)))Check(icons[state]!=null&&icons[state].Size==System.Windows.Forms.SystemInformation.SmallIconSize,"Native tray icon must use the notification-area pixel size");
  Console.WriteLine("PASS transparent tray icons at 16/32/64 px and active/inactive/paused policy");
 }
 public static void SavePreview(string path){using(var bitmap=new Bitmap(600,296))using(var g=Graphics.FromImage(bitmap)){
  g.Clear(Color.White);
  for(int row=0;row<2;row++){g.FillRectangle(row==0?Brushes.White:Brushes.Black,0,row*88,600,88);int col=0;foreach(TrayActivity state in Enum.GetValues(typeof(TrayActivity))){using(var icon=TrayIcons.Render(state,48))g.DrawImageUnscaled(icon,20+col*200,row*88+10);g.DrawString(state.ToString(),SystemFonts.MessageBoxFont,row==0?Brushes.Black:Brushes.White,80+col*200,row*88+30);col++;}}
  int column=0;foreach(TrayActivity state in Enum.GetValues(typeof(TrayActivity))){using(var icon=TrayIcons.Render(state,16)){g.DrawImageUnscaled(icon,20+column*200,205);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;g.DrawImage(icon,new Rectangle(65+column*200,186,80,80),0,0,16,16,GraphicsUnit.Pixel);}g.DrawString("16 px / enlarged",SystemFonts.MessageBoxFont,Brushes.Black,20+column*200,275);column++;}
  bitmap.Save(path);
 }}
}
