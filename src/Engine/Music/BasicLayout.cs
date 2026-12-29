using System;

public static class BasicLayout {
 // Standard interval definitions, authored independently of Live's scale catalogue.
 public static readonly string[] ScaleNames={"Major","Minor","Dorian","Phrygian","Lydian","Mixolydian","Locrian","Harmonic Minor","Melodic Minor","Major Pentatonic","Minor Pentatonic","Blues","Chromatic"};
 static readonly int[][] intervals={new[]{0,2,4,5,7,9,11},new[]{0,2,3,5,7,8,10},new[]{0,2,3,5,7,9,10},new[]{0,1,3,5,7,8,10},new[]{0,2,4,6,7,9,11},new[]{0,2,4,5,7,9,10},new[]{0,1,3,5,6,8,10},new[]{0,2,3,5,7,8,11},new[]{0,2,3,5,7,9,11},new[]{0,2,4,7,9},new[]{0,3,5,7,10},new[]{0,3,5,6,7,10},new[]{0,1,2,3,4,5,6,7,8,9,10,11}};
 static readonly int[] banks={0,4,20,36,52,68,84,100,112};
 public static int[] Intervals(int index){return (int[])intervals[index].Clone();}
 public static int Bank(int current,int delta){for(int i=0;i<Math.Abs(delta);i++){int next=current;foreach(int bank in banks)if(delta>0?bank>current&&(next==current||bank<next):bank<current&&(next==current||bank>next))next=bank;current=next;}return current;}
 public static int[] Notes(BasicDeviceSettings settings){var notes=new int[16];int count=0;for(int n=settings.KeyboardStart;n<128&&count<16;n++)if(!settings.Scale||Array.IndexOf(intervals[settings.ScaleIndex],(n-settings.Root+120)%12)>=0)notes[count++]=n;while(count<16)notes[count++]=-1;return notes;}
 public static int DefaultStart(BasicDeviceSettings settings){return 36+settings.Root;}
}
