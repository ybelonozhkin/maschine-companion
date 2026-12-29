using System;

public enum ChordBank { Harmonizer, Triads, Sevenths, Suspended, Open }
public sealed class ChordSettings {
 public ChordBank Bank;
 public int ChromaticType=3,ScaleType=3,Inversion,Spread,StrumMilliseconds,StrumDirection;
 public ChordSettings Clone(){return (ChordSettings)MemberwiseClone();}
 public void Validate(){
  if(!Enum.IsDefined(typeof(ChordBank),Bank)||ChromaticType<0||ChromaticType>=Chords.ChromaticNames.Length||ScaleType<0||ScaleType>=Chords.ScaleNames.Length||Inversion<0||Inversion>3||Spread<0||Spread>1||StrumMilliseconds<0||StrumMilliseconds>100||StrumDirection<0||StrumDirection>2)throw new FormatException("Invalid chord settings");
 }
}

// Independently expressed interval rules. Common chord meanings are documented
// in MusicXML 4.0 kind-value; no factory chord banks or third-party code/data.
public static class Chords {
 public static readonly string[] ChromaticNames={"Octave","Perfect 4","Perfect 5","Major","Minor","Sus4","Major 7","Minor 7","Dominant 7","Dominant 9","Minor 7b5","Diminished 7","Augmented","Quartal","Trichord","Sus2","Add9","Minor add9","Major 6","Minor 6","Major 9","Minor 9","Diminished","7sus4"};
 static readonly int[][] chromatic={new[]{0,12},new[]{0,5},new[]{0,7},new[]{0,4,7},new[]{0,3,7},new[]{0,5,7},new[]{0,4,7,11},new[]{0,3,7,10},new[]{0,4,7,10},new[]{0,4,7,10,14},new[]{0,3,6,10},new[]{0,3,6,9},new[]{0,4,8},new[]{0,5,10,15},new[]{0,5,11},new[]{0,2,7},new[]{0,4,7,14},new[]{0,3,7,14},new[]{0,4,7,9},new[]{0,3,7,9},new[]{0,4,7,11,14},new[]{0,3,7,10,14},new[]{0,3,6},new[]{0,5,7,10}};
 public static readonly string[] ScaleNames={"Octave","1-3","1-5","1-3-5","1-4-5","1-3-5-7","1-4-7"};
 static readonly int[][] degrees={null,new[]{0,2},new[]{0,4},new[]{0,2,4},new[]{0,3,4},new[]{0,2,4,6},new[]{0,3,6}};
 public static readonly string[] BankNames={"Harmonizer","Triads","Sevenths","Suspended/Add9","Open voicings"};
 public static int VoiceCount(ChordSettings settings,bool diatonic){if(settings.Bank==ChordBank.Triads||settings.Bank==ChordBank.Suspended)return 3;if(settings.Bank==ChordBank.Sevenths||settings.Bank==ChordBank.Open)return 4;return diatonic?(settings.ScaleType==0?2:degrees[settings.ScaleType].Length):chromatic[settings.ChromaticType].Length;}
 public static bool ValidIntervals(int[] intervals){if(intervals==null||intervals.Length<1||intervals.Length>12||intervals[0]!=0)return false;for(int i=0;i<intervals.Length;i++)if(intervals[i]<0||intervals[i]>11||i>0&&intervals[i]<=intervals[i-1])return false;return true;}
 public static int DegreePitch(int tonic,int degree,int[] intervals){int octave=degree/intervals.Length,remainder=degree%intervals.Length;if(remainder<0){remainder+=intervals.Length;octave--;}return tonic+octave*12+intervals[remainder];}
 public static int[] Resolve(int root,int position,ChordSettings settings,bool scale,int tonic,int[] intervals){
  if(root<0||root>127)return new int[0];if(settings==null)throw new ArgumentNullException("settings");settings.Validate();
  if(!ValidIntervals(intervals))throw new ArgumentException("A sorted 12-TET scale is required","intervals");
  bool diatonic=scale&&intervals.Length<12;int[] recipe;bool octave=false;
  switch(settings.Bank){
   case ChordBank.Triads:recipe=diatonic?new[]{0,2,4}:new[]{0,4,7};break;
   case ChordBank.Sevenths:case ChordBank.Open:recipe=diatonic?new[]{0,2,4,6}:new[]{0,4,7,11};break;
   case ChordBank.Suspended:recipe=diatonic?(position%2==0?new[]{0,1,4}:new[]{0,2,4,8}):(position%2==0?new[]{0,2,7}:new[]{0,4,7,14});break;
   default:octave=diatonic&&settings.ScaleType==0;recipe=diatonic?(octave?new[]{0,intervals.Length}:degrees[settings.ScaleType]):chromatic[settings.ChromaticType];break;
  }
  int degree=0;if(diatonic){int relative=root-tonic;int oct=relative/12,pc=relative%12;if(pc<0){pc+=12;oct--;}int at=Array.IndexOf(intervals,pc);if(at<0)return new int[0];degree=oct*intervals.Length+at;}
  var notes=new int[recipe.Length];for(int i=0;i<notes.Length;i++)notes[i]=diatonic?DegreePitch(tonic,degree+recipe[i],intervals):root+recipe[i];
  for(int i=0;i<settings.Inversion%notes.Length;i++){int moved=notes[0]+12;while(Array.IndexOf(notes,moved,1)>=0)moved+=12;notes[0]=moved;Array.Sort(notes);}
  if(settings.Spread!=0){for(int i=1;i<notes.Length;i+=2)notes[i]+=12;Array.Sort(notes);}
  for(int i=0;i<notes.Length;i++)if(notes[i]<0||notes[i]>127)return new int[0];int count=0;foreach(int note in notes)if(count==0||notes[count-1]!=note)notes[count++]=note;if(count<notes.Length)Array.Resize(ref notes,count);return notes;
 }
}

// Shared hardware parameter pages. Hosts supply their own Root/Scale edits.
public static class ChordControls {
 public const int RootPage=2,ScalePage=3,ScaleModePage=4,LastPage=6;
 public static bool Turn(ChordSettings value,int page,int delta,bool diatonic){
  if(page==0){var next=(ChordBank)Math.Max(0,Math.Min(Chords.BankNames.Length-1,(int)value.Bank+delta));if(next!=value.Bank){value.Bank=next;value.Spread=next==ChordBank.Open?1:0;}}
  else if(page==1){if(value.Bank!=ChordBank.Harmonizer)return true;if(diatonic)value.ScaleType=Math.Max(0,Math.Min(Chords.ScaleNames.Length-1,value.ScaleType+delta));else value.ChromaticType=Math.Max(0,Math.Min(Chords.ChromaticNames.Length-1,value.ChromaticType+delta));}
  else if(page==5){int voices=Chords.VoiceCount(value,diatonic);value.Inversion=Math.Max(0,Math.Min(Math.Min(3,voices-1),value.Inversion%voices+delta));}
  else if(page==6)value.Spread=delta>0?1:0;else return false;value.Inversion=Math.Min(value.Inversion,Math.Min(3,Chords.VoiceCount(value,diatonic)-1));return true;
 }
 public static string Screen(ChordSettings value,int page,string root,string scale,bool diatonic,bool scaleOn){
  string title=page==0?"CHORD BANK":page==1?"CHORD TYPE":page==2?"ROOT NOTE":page==3?"SCALE":page==4?"SCALE MODE":page==5?"INVERSION":"VOICING";
  string text=page==0?Chords.BankNames[(int)value.Bank]:page==1?(value.Bank==ChordBank.Harmonizer?(diatonic?Chords.ScaleNames[value.ScaleType]:Chords.ChromaticNames[value.ChromaticType]):Chords.BankNames[(int)value.Bank]):page==2?root:page==3?scale:page==4?(scaleOn?"On":"Chromatic"):page==5?(value.Inversion%Chords.VoiceCount(value,diatonic)).ToString():(value.Spread!=0?"Open":"Closed");
  return title+"\n"+MikroScreenText.Mark(text);
 }
 public static int Navigate(ChordSettings value,int page,int direction){int next=Math.Max(0,Math.Min(LastPage,page+direction));if(next==1&&value.Bank!=ChordBank.Harmonizer)next=direction>0?2:0;return next;}
}
