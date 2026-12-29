using System;

public static class LiveScreenText {
 public const string StartupSplash="Mikro\nCompanion";
 public static string SerialLabel(string serial){if(!BasicDeviceSettings.ValidSerial(serial))throw new ArgumentException("Invalid controller serial");return "\u0006"+serial;}
 public static string PitchName(int note){return MikroScreenText.PitchName(note);}
 public static string NoteName(int note){return MikroScreenText.NoteName(note);}
 public static string Range(int baseNote){return MikroScreenText.Range(baseNote);}
 public static string ScaleName(string name){return name.Replace("Harmonic Minor","Harm.Min").Replace("Harmonic Major","Harm.Maj").Replace("Melodic Minor","Mel.Min").Replace("Minor Pentatonic","Min.Pent").Replace("Major Pentatonic","Maj.Pent").Replace("Pentatonic","Pent.").Replace("Harmonic","Harm.").Replace("Melodic","Mel.");}
 public static string Mark(string text){return MikroScreenText.Mark(text);}
 public static string Rhythm(int number,int mask){return MikroScreenText.Rhythm(number,mask);}
 public static string Cell(string text,bool inverse){return "\u0003"+(inverse?Mark(text):text)+"\u0004";}
}
