using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using DeluxeMikroManager.WindowsShell;

namespace DeluxeMikroManager.SettingsApp;

sealed class SettingsClient {
 readonly string pipe;readonly SemaphoreSlim gate=new SemaphoreSlim(1,1);
 public SettingsClient(string name){pipe=name;}
 public async Task<SettingsResponse> Send(SettingsCommand command=SettingsCommand.Read,string value=""){
  await gate.WaitAsync();try{
   using var deadline=new CancellationTokenSource(command==SettingsCommand.InstallLive?120000:7000);
   using var connection=new NamedPipeClientStream(".",pipe,PipeDirection.InOut,PipeOptions.Asynchronous);
   await connection.ConnectAsync(1500,deadline.Token);
   var request=new SettingsRequest{Command=command,Value=value};await SettingsWire.WriteAsync(connection,request,deadline.Token);
   var response=await SettingsWire.ReadAsync<SettingsResponse>(connection,deadline.Token);
   if(response.Protocol!=1||response.Id!=request.Id)throw new InvalidDataException("Unexpected manager response");return response;
  }finally{gate.Release();}
 }
}
