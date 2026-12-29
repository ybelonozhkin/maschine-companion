using System;

public sealed partial class AbletonIntegration {
 readonly ChordSettings fallbackChords=new ChordSettings();
 readonly int[][] liveChordNotes=new int[16][];
 ScaleState chordScale;
 bool liveChords;int chordPage;string chordLayoutKey="";
 ChordSettings LiveChords {get{return basic==null?fallbackChords:basic.Settings.Chord;}}
 bool ChordMode {get{return liveChords&&KeyboardMode&&!StepMode&&!PatternMode&&!input.SelectOnly;}}
 bool ChordScaleReady {get{return chordScale!=null&&keyboard!=null&&chordScale.Epoch==keyboard.Epoch&&chordScale.Root==keyboard.Root&&chordScale.Enabled==keyboard.Scale&&chordScale.Name==keyboard.Name;}}
 void RefreshChordLayout(){
  repeat.SetChords(ChordMode,LiveChords);
  repeat.SetNoteLength(KeyboardArpNoteMilliseconds);
  if(!ChordMode){chordLayoutKey="";return;}
  string key=keyboard.Epoch+":"+keyboard.Start+":"+keyboard.Root+":"+keyboard.Scale+":"+(ChordScaleReady?string.Join(",",chordScale.Intervals):"missing")+":"+LiveChords.Bank+":"+LiveChords.ChromaticType+":"+LiveChords.ScaleType+":"+LiveChords.Inversion+":"+LiveChords.Spread;
  if(key==chordLayoutKey)return;chordLayoutKey=key;
  for(int i=0;i<16;i++)liveChordNotes[i]=ChordScaleReady?Chords.Resolve(keyboard.Notes[i],i,LiveChords,keyboard.Scale,keyboard.Root,chordScale.Intervals):new int[0];
 }
 void ChordPad(int pad,int root,int velocity,bool down){
  if(!active||!ChordMode)return;var notes=liveChordNotes[MikroInput.PadPosition(pad)];
  repeat.Chord(pad,root,notes,velocity,down);aftertouch.HeldGroup(pad,down?notes:null);
 }
 void SaveChordPreferences(){if(basic!=null){basic.Dirty=true;SaveBasic();}}
 void TurnChord(int delta,bool shift){
  if(!ChordScaleReady)return;
  if(!ChordControls.Turn(LiveChords,chordPage,delta,keyboard.Scale&&chordScale.Intervals.Length<12)){
   if(chordPage==ChordControls.RootPage){if(shift)midi.OctaveTurn(delta);else midi.ScaleTurn(delta);}
   else if(chordPage==ChordControls.ScalePage)midi.ScaleTypeTurn(delta);
   else midi.ScaleMode(delta>0);
  }else{RefreshChordLayout();SaveChordPreferences();}
 }
 string ChordLabel(){return !ChordScaleReady?"CHORDS\nUpdate Live script":ChordControls.Screen(LiveChords,chordPage,keyboard.Notes[0]<0?"--":LiveScreenText.NoteName(keyboard.Notes[0]),LiveScreenText.ScaleName(keyboard.Name),keyboard.Scale&&chordScale.Intervals.Length<12,keyboard.Scale);}
}
