using System;
using System.Collections.Generic;

// Licensed X11 Helvetica at the same native size on every platform.
public sealed class MikroOledFont {
 sealed class Glyph {public int Advance,Width,Left;public uint[] Rows;}
 static Dictionary<char,Glyph> Decode(string encoded){
  byte[] data=Convert.FromBase64String(encoded);var result=new Dictionary<char,Glyph>();
  if(data.Length%69!=0)throw new InvalidOperationException("Invalid OLED font data");
  for(int i=0;i<data.Length;i+=69){var glyph=new Glyph{Advance=data[i+2],Width=data[i+3],Left=(sbyte)data[i+4],Rows=new uint[16]};for(int y=0;y<16;y++)glyph.Rows[y]=BitConverter.ToUInt32(data,i+5+y*4);result.Add((char)BitConverter.ToUInt16(data,i),glyph);}return result;
 }
 static readonly Dictionary<char,Glyph> regular=Decode(OledFontData.RegularPixels),bold=Decode(OledFontData.BoldPixels);
 readonly Dictionary<char,Glyph> glyphs;
 public MikroOledFont(bool heavy){glyphs=heavy?bold:regular;}
 public bool Supports(string text){foreach(char c in text)if(!glyphs.ContainsKey(c))return false;return true;}
 public int Measure(string text){int width=0;foreach(char c in text)width+=glyphs[c].Advance;return width;}
 public void Draw(string text,double x,int row,Action<int,int> plot){
  int left=(int)Math.Round(x);foreach(char c in text){var glyph=glyphs[c];for(int y=0;y<16;y++)for(int col=0;col<glyph.Width;col++)if((glyph.Rows[y]&(1u<<(glyph.Width-1-col)))!=0)plot(left+glyph.Left+col,row+y);left+=glyph.Advance;}
 }
}
