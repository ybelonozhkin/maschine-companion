using System;
using System.Linq;

static class DocumentViewTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Main(){
  var lines=DocumentFlow.Lines("# Guide\r\n\r\nA long paragraph\r\nwrapped in source.\r\n\r\n1. A list item\r\n   continued here.\r\n2. Next item\r\n\r\n| Key | Action |\r\n| --- | --- |\r\n\r\n```ini\r\n    Path=A B\r\n\r\nValue=2\r\n```\r\n");
  Check(lines.Contains("A long paragraph wrapped in source."),"Source wrapping must not force display line breaks");
  Check(lines.Contains("1. A list item continued here.")&&lines.Contains("2. Next item"),"Numbered list items retain their boundaries");
  Check(lines.Contains("| Key | Action |")&&lines.Contains("    Path=A B")&&lines.Contains("Value=2"),"Tables and code retain structural lines");
  Check(lines.Count(line=>line=="")>=3,"Paragraph separation is preserved");
  Console.WriteLine("PASS shared help source wrapping, paragraphs, lists, table and code boundaries");
 }
 public static void SavePreviews(string path){if(WindowSmokeTests.Run(path)!=0)throw new Exception("WinUI help snapshot failed");}
}
