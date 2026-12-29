using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;

static class HandoffFeedbackTests {
 sealed class Owner : INiOwnership,INiDeviceIdentity {
  public bool Granted {get;private set;}public bool Busy {get{return false;}}
  public string Serial {get{return "TEST0123";}}public string Status {get{return "test ownership";}}
  public void Request(bool wanted,long revision){Granted=wanted;}
  public void Reset(){Granted=false;}public void Dispose(){}
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static readonly BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Main(){
  string folder=Path.Combine(Path.GetTempPath(),"DmmHandoff-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  try{
   foreach(bool handoff in new[]{false,true}){
    using(var engine=WindowsLiveController.Create(s=>{},(p,f)=>{},0,nativeHandoff:handoff,ownership:new Owner(),basicDirectory:folder,standby:true))using(var sender=new UdpClient()){
     var socket=(UdpClient)typeof(AbletonIntegration).GetField("socket",Fields).GetValue(engine);
     var endpoint=(IPEndPoint)socket.Client.LocalEndPoint;
     Action<int,int,int> publish=(selected,count,uncertain)=>{
      byte[] packet=Encoding.ASCII.GetBytes("MC8 65535 0 0 7 36 2 0 0 -1 0 0 1 "+selected+" "+count+" "+uncertain+" ready");
      sender.Send(packet,packet.Length,endpoint);Check(SpinWait.SpinUntil(()=>socket.Available>0,1000),"ownership datagram arrives");engine.Tick("test",true,false);
     };
     engine.Tick("test",true,false);Check(engine.OwnsController,"Live without configured feedback permits Standby");
     foreach(var state in new[]{new[]{1,1,0},new[]{0,1,1}}){
      if(handoff&&state[0]==0&&state[2]==0)continue;
      publish(state[0],state[1],state[2]);Check(!engine.OwnsController,"native or uncertain snapshot releases Standby");
      Check(SpinWait.SpinUntil(()=>!engine.PanelWriting,2000),"old panel drains before checking stable handoff");
      typeof(AbletonIntegration).GetField("niOwnerAt",Fields).SetValue(engine,-10000L);
      long revision=engine.OutputRevision;
      for(int i=0;i<20;i++)engine.Tick("test",true,false);
      Check(!engine.OwnsController&&engine.OutputRevision==revision,"feedback expiry does not reclaim or repeatedly reset native ownership");
      publish(0,0,0);Check(engine.OwnsController,"fresh ordinary-track snapshot restores Standby");
     }
     publish(1,1,0);engine.Resume();engine.Tick("test",true,false);
     Check(!engine.OwnsController,"Resume cannot override the last known native handoff");
     engine.Tick("test",false,false);Check(engine.OwnsController,"Live exit restores Standby");
     engine.Tick("test",true,false);Check(engine.OwnsController,"a new Live session does not inherit the old native veto");
    }
   }
  }finally{foreach(string file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
  Console.WriteLine("PASS native handoff across feedback expiry, stable ticks, Resume, fresh state and Live restart");
 }
}
