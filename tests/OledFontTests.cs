using System;
using System.Drawing;

static class OledFontTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static int Pixels(Bitmap image,int row){int count=0;for(int y=row;y<row+16;y++)for(int x=0;x<128;x++)if(image.GetPixel(x,y).R>127)count++;return count;}
 public static void Main(){
  using(var fallback=new Font("Segoe UI",12,GraphicsUnit.Pixel))using(var image=new Bitmap(128,32))using(var g=Graphics.FromImage(image))using(var format=(StringFormat)StringFormat.GenericTypographic.Clone()){
   var font=new OledFont(false,fallback);
   Check(font.Measure(g,"WWW",format)>font.Measure(g,"iii",format),"Helvetica must use proportional advances");
   Check(!font.Supports("\u0411"),"Unsupported Unicode must retain system rendering");
   Check(BankScreen.Fit(g,"Super Long Scale 2",font,format,75).EndsWith("2"),"Elision must retain the distinguishing suffix");
  }
  using(var image=BankScreen.Render("Agyp\nAgyp")){
   Check(Pixels(image,0)>Pixels(image,16),"Heading must be heavier than value");

  }
  string a="ROOT NOTE\n"+BankScreen.Cell("C1",true)+" Major",b="ROOT NOTE\n"+BankScreen.Cell("C#4",true)+" Major";
  Check(Convert.ToBase64String(BankScreen.TextReport(a,false))==Convert.ToBase64String(BankScreen.TextReport(b,false)),"Value changes must not dirty the heading report");
  using(var first=BankScreen.Render(a))using(var second=BankScreen.Render(b))for(int y=16;y<32;y++)for(int x=41;x<128;x++)Check(first.GetPixel(x,y)==second.GetPixel(x,y),"Fixed note cell must not move adjacent text");
  using(var unicode=BankScreen.Render("TRACK\n\u0411\u0430\u0441"))Check(Pixels(unicode,16)>0,"Unicode names must remain visible");
  Check(Convert.ToBase64String(BankScreen.TextReport(BankScreen.Rhythm(1,255),false))==Convert.ToBase64String(BankScreen.TextReport(BankScreen.Rhythm(1,85),false)),"Rhythm changes must stay in the lower report");
  var screens=new[]{"", "BASIC", "Agyp\nAgyp", "PAD BANK\n"+BankScreen.Mark("C1 - D#2"),a,b,"SCALE\n"+BankScreen.Mark("Super Long Scale 2"),"ARP RATE\n"+BankScreen.Mark("1/16T"),"STEP PAGE\n"+BankScreen.Mark("16/64"),BankScreen.Rhythm(1,255),BankScreen.Rhythm(2,85),"Long heading that must fit correctly\nOne\nTwo", "ONE "+BankScreen.Mark("TWO")};
  foreach(string text in screens){byte[] pixels;Check(MikroOledRasterizer.TryRender(text,out pixels),"portable screen is supported: "+text);using(var reference=BankScreen.RenderWithSystemFallback(text))for(int y=0;y<32;y++)for(int x=0;x<128;x++)Check((pixels[y*128+x]!=0)==(reference.GetPixel(x,y).R>127),"portable OLED differs from Windows at "+x+","+y+": "+text);}
  byte[] unsupported;Check(!MikroOledRasterizer.TryRender("TRACK\n\u0411\u0430\u0441",out unsupported),"unsupported Unicode retains platform fallback");
  Console.WriteLine("OLED font tests passed");
 }
}
