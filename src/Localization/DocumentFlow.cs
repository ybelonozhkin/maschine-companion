using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class DocumentFlow {
 public static string[] Lines(string markdown){
  var result=new List<string>();string paragraph="";bool code=false;
  Action flush=()=>{if(paragraph.Length>0){result.Add(paragraph);paragraph="";}};
  foreach(string raw in markdown.Replace("\r\n","\n").Replace('\r','\n').Split('\n')){
   string line=raw.TrimEnd();
   if(line.TrimStart().StartsWith("```",StringComparison.Ordinal)){flush();code=!code;result.Add(line);continue;}
   if(code){result.Add(line);continue;}
   if(line.Length==0){flush();if(result.Count>0&&result[result.Count-1].Length>0)result.Add("");continue;}
   if(Regex.IsMatch(line,@"^(#{1,6}\s|\||>| {4})")){flush();result.Add(line);continue;}
   if(Regex.IsMatch(line,@"^\s*([-*+]\s|\d+[.)]\s)"))flush();
   paragraph+=(paragraph.Length==0?"":" ")+line.Trim();
  }
  flush();return result.ToArray();
 }
}
