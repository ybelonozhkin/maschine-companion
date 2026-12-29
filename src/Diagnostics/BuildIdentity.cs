using System;
using System.Reflection;

namespace DeluxeMikroManager.Diagnostics {
 public static class BuildIdentity {
  static readonly Assembly source=typeof(BuildIdentity).Assembly;
  static string Field(string key){foreach(AssemblyMetadataAttribute item in source.GetCustomAttributes(typeof(AssemblyMetadataAttribute),false))if(item.Key==key)return item.Value??"";return "";}
  public static string Version {get{return source.GetName().Version.ToString(3);}}
  public static string Id {get{return Field("BuildId");}}
  public static string Revision {get{return Field("Revision");}}
  public static string SourceHash {get{return Field("SourceHash");}}
  public static string Channel {get{return Field("BuildChannel");}}
  public static string Utc {get{return Field("BuildUtc");}}
  public static bool Modified {get{return Field("SourceModified")=="true";}}
  public static string Summary {get{return "Deluxe Mikro Manager "+Version+" | build "+Id+" | "+Channel+" | revision "+Revision+" | source "+SourceHash+(Modified?" | local changes":"");}}
 }
}
