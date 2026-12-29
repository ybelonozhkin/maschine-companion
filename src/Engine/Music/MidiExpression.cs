public static class MidiExpression {
 public static int StripPitch(int raw){return raw==0?8192:raw<=100?(raw-1)*8192/99:8192+(raw-101)*8191/99;}
}
