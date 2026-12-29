using System;
using System.IO;

static class ClockInputMigrationTests {
 public static void Run(){
  string folder=Path.Combine(Path.GetTempPath(),"DmmClockName-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  string path=Path.Combine(folder,"devices.ini");string original="[Mikro.TEST123]\nClockSource=External\nClockInput=Mikro Companion Send\nBasicTempo=137\nMidiChannel=8\n";File.WriteAllText(path,original);
  var store=new BasicDeviceStore(folder);var value=store.Load("TEST123");
  if(value.ClockInput!="Deluxe Mikro Manager Send"||value.ClockSource!=MidiClockSource.External||value.BasicTempo!=137||value.Channel!=8)throw new Exception("Clock input migration changed musical preferences");
  if(File.ReadAllText(path)!=original)throw new Exception("Reading clock preferences must preserve the original file");
  store.Save("TEST123",value);if(new BasicDeviceStore(folder).Load("TEST123").ClockInput!="Deluxe Mikro Manager Send")throw new Exception("Migrated clock input did not persist");
  value.ClockInput="Other instrument clock";store.Save("TEST123",value);if(new BasicDeviceStore(folder).Load("TEST123").ClockInput!="Other instrument clock")throw new Exception("A user-selected clock input was renamed");
  Console.WriteLine("PASS clock input name migration: previous settings, saved values and custom ports");
 }
}
