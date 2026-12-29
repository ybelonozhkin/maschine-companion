using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DeluxeMikroManager.WindowsShell {
 public enum SettingsCommand { Read,Standby,Pause,Dim,Channel,Aftertouch,WakeAction,HoldMilliseconds,Language,AutoLive,Startup,Launcher,Identify,RetryMidi,ReconnectController,Recordings,Logs,SettingsFolder,InstallLive,Import,Quit,ExportDiagnostics,PadColor,KeyboardArpNoteLength,BlockWhenLocked,KompleteIntegration }
 [DataContract] public sealed class SettingsRequest {
  [DataMember] public int Protocol=1;
  [DataMember] public string Id=Guid.NewGuid().ToString("N");
  [DataMember] public SettingsCommand Command;
  [DataMember] public string Value="";
 }
 [DataContract] public sealed class SettingsResponse {
  [DataMember] public int Protocol=1;
  [DataMember] public string Id="",Error="",Message="";
  [DataMember] public SettingsState State;
 }
 [DataContract] public sealed class SettingsState {
  [DataMember] public string Build="",BuildChannel="",Revision="",Package="";
  [DataMember] public string ConnectedController="Not connected",Version="",Language="system",Launcher="";
  [DataMember] public bool Standby,Paused,Dim,AutoLive,Startup,StartupAvailable,ControllerAvailable,CanIdentify,CanStandby=true;
  [DataMember] public int Channel=1,Aftertouch,HoldMilliseconds=350,WakeAction;
  [DataMember] public int PadColor=11,KeyboardArpNoteMilliseconds;
  [DataMember] public bool BlockWhenLocked;
  [DataMember] public bool KompleteIntegration;
  [DataMember] public bool NeedsAttention,ManagerClosing;
  [DataMember] public string AttentionTitle="",AttentionMessage="",Recovery="",Details="";
  [DataMember] public int ManagerPid,NavigationRevision;
  [DataMember] public string Page="overview",Document="";
 }
 // Length-prefixed, bounded UTF-8 JSON. Never deserialize arbitrary runtime types.
 public static class SettingsWire {
  public const int MaximumBytes=65536;
  static DataContractJsonSerializer Serializer(Type type){return new DataContractJsonSerializer(type);}
  public static async Task WriteAsync<T>(Stream stream,T value,CancellationToken cancellation){
   byte[] bytes;using(var buffer=new MemoryStream()){Serializer(typeof(T)).WriteObject(buffer,value);bytes=buffer.ToArray();}
   if(bytes.Length>MaximumBytes)throw new InvalidDataException("Settings message is too large");
   byte[] size=BitConverter.GetBytes(bytes.Length);await stream.WriteAsync(size,0,size.Length,cancellation).ConfigureAwait(false);await stream.WriteAsync(bytes,0,bytes.Length,cancellation).ConfigureAwait(false);await stream.FlushAsync(cancellation).ConfigureAwait(false);
  }
  static async Task ReadExactly(Stream stream,byte[] bytes,CancellationToken cancellation){int offset=0;while(offset<bytes.Length){int count=await stream.ReadAsync(bytes,offset,bytes.Length-offset,cancellation).ConfigureAwait(false);if(count==0)throw new EndOfStreamException("Settings connection closed");offset+=count;}}
  public static async Task<T> ReadAsync<T>(Stream stream,CancellationToken cancellation){
   var size=new byte[4];await ReadExactly(stream,size,cancellation).ConfigureAwait(false);int length=BitConverter.ToInt32(size,0);if(length<1||length>MaximumBytes)throw new InvalidDataException("Invalid settings message size");
   var bytes=new byte[length];await ReadExactly(stream,bytes,cancellation).ConfigureAwait(false);using(var buffer=new MemoryStream(bytes))return (T)Serializer(typeof(T)).ReadObject(buffer);
  }
  public static void Validate(SettingsRequest request){
   if(request==null||request.Protocol!=1||request.Id==null||request.Id.Length!=32||request.Value==null||request.Value.Length>4096||!Enum.IsDefined(typeof(SettingsCommand),request.Command))throw new InvalidDataException("Unsupported settings request");
  }
 }
}
