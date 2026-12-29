using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using DeluxeMikroManager.WindowsShell;

static class SettingsPipeTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Main(){Run().GetAwaiter().GetResult();}
 static async Task<SettingsResponse> RoundTrip(string name,SettingsRequest request){using(var pipe=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous))using(var stop=new CancellationTokenSource(5000)){await pipe.ConnectAsync(1500,stop.Token);await SettingsWire.WriteAsync(pipe,request,stop.Token);return await SettingsWire.ReadAsync<SettingsResponse>(pipe,stop.Token);}}
 static async Task Run(){
  var user=WindowsIdentity.GetCurrent().User;bool owner=false,network=false;
  foreach(PipeAccessRule rule in SettingsPipeServer.Security().GetAccessRules(true,false,typeof(SecurityIdentifier))){if(rule.IdentityReference.Equals(user)&&rule.AccessControlType==AccessControlType.Allow)owner=true;if(rule.IdentityReference.Equals(new SecurityIdentifier(WellKnownSidType.NetworkSid,null))&&rule.AccessControlType==AccessControlType.Deny)network=true;}
  Check(owner&&network,"settings channel is owned by the current user and denies network tokens");
  string data=Path.Combine(Path.GetTempPath(),"DmmPipe-"+Guid.NewGuid().ToString("N"));int calls=0;
  using(var server=new SettingsPipeServer(data,request=>{calls++;return Task.FromResult(new SettingsResponse{State=new SettingsState{Language="ja",ConnectedController="Mikro · test",Paused=request.Command==SettingsCommand.Pause}});},s=>{})){
   var request=new SettingsRequest{Command=SettingsCommand.Pause,Value="true"};var response=await RoundTrip(server.Name,request);Check(response.Id==request.Id&&response.State.Paused&&response.State.Language=="ja","typed cross-runtime state round trip and matching request ID");
   using(var malformed=new NamedPipeClientStream(".",server.Name,PipeDirection.InOut,PipeOptions.Asynchronous)){await malformed.ConnectAsync(1500);byte[] size=BitConverter.GetBytes(SettingsWire.MaximumBytes+1);await malformed.WriteAsync(size,0,4);malformed.Dispose();}
   response=await RoundTrip(server.Name,new SettingsRequest());Check(response.State!=null&&calls==2,"oversized connection is rejected and server continues");
  }
  bool invalid=false;try{SettingsWire.Validate(new SettingsRequest{Command=(SettingsCommand)999});}catch(InvalidDataException){invalid=true;}Check(invalid,"unknown command rejected");
  invalid=false;using(var stream=new MemoryStream(BitConverter.GetBytes(-1))){try{await SettingsWire.ReadAsync<SettingsRequest>(stream,CancellationToken.None);}catch(InvalidDataException){invalid=true;}}Check(invalid,"negative frame size rejected");
  Console.WriteLine("PASS settings IPC: local user ACL, bounded frames, typed JSON, request IDs, invalid commands and reconnect");
 }
}
