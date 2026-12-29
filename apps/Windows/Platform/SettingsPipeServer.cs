using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DeluxeMikroManager.WindowsShell;

// Per-user, local-only control channel. It never executes incoming code/commands.
sealed class SettingsPipeServer : IDisposable {
 readonly CancellationTokenSource stop=new CancellationTokenSource();readonly Func<SettingsRequest,Task<SettingsResponse>> dispatch;readonly Action<string> log;
 readonly object gate=new object();NamedPipeServerStream current;readonly Task worker;
 public readonly string Name;
 public static string ChannelName(string data){using(var sha=SHA256.Create()){byte[] bytes=sha.ComputeHash(Encoding.UTF8.GetBytes(WindowsIdentity.GetCurrent().User.Value+"|"+Path.GetFullPath(data).ToUpperInvariant()));return "DeluxeMikroManager.Settings."+BitConverter.ToString(bytes,0,16).Replace("-","");}}
 internal static PipeSecurity Security(){var security=new PipeSecurity();var user=WindowsIdentity.GetCurrent().User;security.SetAccessRuleProtection(true,false);security.SetOwner(user);security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));security.AddAccessRule(new PipeAccessRule(user,PipeAccessRights.FullControl,AccessControlType.Allow));return security;}
 public SettingsPipeServer(string data,Func<SettingsRequest,Task<SettingsResponse>> handle,Action<string> logger){Name=ChannelName(data);dispatch=handle;log=logger;worker=Task.Run(Run);}
 async Task Run(){while(!stop.IsCancellationRequested){
  try{using(var pipe=new NamedPipeServerStream(Name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,Security())){
   lock(gate){if(stop.IsCancellationRequested)return;current=pipe;}
   await pipe.WaitForConnectionAsync(stop.Token).ConfigureAwait(false);
   using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
    deadline.CancelAfter(10000);using(deadline.Token.Register(()=>{try{pipe.Dispose();}catch{}})){
     var request=await SettingsWire.ReadAsync<SettingsRequest>(pipe,deadline.Token).ConfigureAwait(false);SettingsWire.Validate(request);
     if(request.Command==SettingsCommand.InstallLive||request.Command==SettingsCommand.Import)deadline.CancelAfter(120000);
     SettingsResponse response;try{response=await dispatch(request).ConfigureAwait(false);}catch(Exception error){response=new SettingsResponse{Error=error.Message};}
     response.Id=request.Id;await SettingsWire.WriteAsync(pipe,response,deadline.Token).ConfigureAwait(false);
    }
   }
  }}catch(Exception error){if(!stop.IsCancellationRequested)try{log("Settings connection: "+error.Message);}catch{}}
  finally{lock(gate)current=null;}
 }}
 public void Dispose(){stop.Cancel();lock(gate)if(current!=null)current.Dispose();if(!worker.Wait(1500))log("Settings channel is finishing a request");}
}
