using System;
using System.Collections.Generic;
using System.IO;
static class ControllerContractTests {
 static byte[] Controls(ulong buttons){var r=new byte[64];r[0]=1;for(int n=0;n<5;n++)r[n+1]=(byte)(buttons>>(8*n));return r;}
 public static void Run(){
  int count=0;foreach(string line in File.ReadLines("tests/fixtures/mikro-command-contract.csv")){
   if(line.StartsWith("bit,"))continue;string[] row=line.Split(',');int bit=int.Parse(row[0]);bool shift=row[1]=="shift";var expected=(MikroTransport)Enum.Parse(typeof(MikroTransport),row[2]);var input=new MikroInput();var actual=new List<MikroTransport>();input.Transport+=actual.Add;
   ulong modifier=shift?1UL<<25:0;input.Feed(Controls(modifier));input.Feed(Controls(modifier|1UL<<bit));input.Feed(Controls(modifier|1UL<<bit));input.Feed(Controls(modifier));input.Feed(Controls(0));if(actual.Count!=1||actual[0]!=expected)throw new Exception("Button contract: "+row[3]);count++;
  }
  if(count!=33)throw new Exception("Incomplete supported command fixture");
  // Modifier and continuous inputs are separate events, rather than commands.
  var controls=new MikroInput();int repeat=0,grid=0,strip=0;controls.Repeat+=v=>repeat+=v?1:-1;controls.Grid+=v=>grid++;controls.Strip+=v=>strip++;
  controls.Feed(Controls(1UL<<17));if(!controls.RepeatHeld||repeat!=1)throw new Exception("Repeat press");controls.Feed(Controls(0));if(repeat!=0)throw new Exception("Repeat release");
  controls.Feed(Controls((1UL<<25)|(1UL<<21)));controls.Feed(Controls(0));if(grid!=2)throw new Exception("Grid lifecycle");
  controls.Feed(Controls((1UL<<4)|(1UL<<14)|(1UL<<36)));if(!controls.SwingHeld||!controls.Group||!controls.Select)throw new Exception("Held modifiers");controls.Reset();if(controls.SwingHeld||controls.Group||controls.Select)throw new Exception("Modifier reset");
  foreach(int position in new[]{200,0,201}){var r=Controls(0);r[10]=(byte)position;controls.Feed(r);}if(strip!=2)throw new Exception("Strip endpoint and invalid value contract");
  Console.WriteLine("PASS 33 button/Shift command contracts, duplicate edges, held modifiers, Grid and strip endpoints (synthetic HID)");
 }
}
