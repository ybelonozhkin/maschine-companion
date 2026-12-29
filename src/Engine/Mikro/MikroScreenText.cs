using System;
using System.Globalization;

public static class MikroScreenText {
 static readonly string[] names={"C","C#","D","D#","E","F","F#","G","G#","A","A#","B"};
 public static string PitchName(int note){return names[note%12];}
 public static string NoteName(int note){return names[note%12]+(note/12-2);}
 public static string Range(int baseNote){return NoteName(baseNote)+" - "+NoteName(baseNote+15);}
 public static string Mark(string text){return "\u0001"+text+"\u0002";}
 public static string Rhythm(int number,int mask){
  if(number<1||number>NoteRepeat.RhythmCount||mask<0||mask>255)throw new ArgumentOutOfRangeException();
  return "RHYTHM "+number.ToString("00")+"\n\u0005"+mask.ToString("X2",CultureInfo.InvariantCulture);
 }
}
