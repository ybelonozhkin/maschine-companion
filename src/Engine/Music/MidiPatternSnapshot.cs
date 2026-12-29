public sealed class MidiPatternSnapshot {
 public readonly BasicNote[] Notes;
 public readonly double Length,Tempo;
 public readonly int Channel;
 internal readonly object PatternId;
 internal readonly long Revision;
 internal MidiPatternSnapshot(BasicNote[] notes,double length,double tempo,int channel,object id,long revision)
  :this(notes,length,tempo,channel){PatternId=id;Revision=revision;}
 public MidiPatternSnapshot(BasicNote[] notes,double length,double tempo,int channel){Notes=notes;Length=length;Tempo=tempo;Channel=channel;}
}
