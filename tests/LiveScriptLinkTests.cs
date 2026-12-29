using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

static class LiveScriptLinkTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static void Main(){
  var link=new LiveScriptLink();var peer=new IPEndPoint(IPAddress.Loopback,12345);NiOwnerState owner;bool changed;
  Func<string,string[]> words=s=>s.Split(' ');
  Check(!link.Receive(words("MH1 1 2 0 0 0 ready"),new IPEndPoint(IPAddress.Parse("192.0.2.1"),12345),0,out owner,out changed),"non-local discovery is rejected");
  Check(!link.Receive(words("MH1 1 2 1 0 0 ready"),peer,0,out owner,out changed),"inconsistent ownership cannot discover a script");
  Check(link.Receive(words("MH1 1 2 1 1 0 ready"),peer,0,out owner,out changed)&&changed&&owner.Selected&&link.Present(1999),"script discovery includes native ownership independently of process names");
  Check(!link.Receive(words("MH1 2 3 0 0 0 ready"),new IPEndPoint(IPAddress.Loopback,12346),100,out owner,out changed),"a second surface cannot oscillate a healthy peer");
  Check(!link.Present(2000),"silent script expires");
  Check(link.Receive(words("MH1 2 3 0 0 0 ready"),new IPEndPoint(IPAddress.Loopback,12346),2001,out owner,out changed)&&changed&&!owner.Selected,"a restarted peer can replace an expired session");
  using(var receiver=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))using(var sender=new UdpClient()){
   receiver.Client.ReceiveTimeout=2000;
   var endpoint=(IPEndPoint)receiver.Client.LocalEndPoint;var lease=new LiveScriptLink();
   lease.Receive(words("MH1 8 2 0 0 0 ready"),endpoint,0,out owner,out changed);
   lease.Reply(sender,0,false);IPEndPoint source=null;
   Check(Encoding.ASCII.GetString(receiver.Receive(ref source))=="MA1 8 0 ready","passive lease uses the current session");
   lease.Reply(sender,10,false);Check(receiver.Available==0,"unchanged lease is rate limited");
   lease.Reply(sender,11,true);Check(Encoding.ASCII.GetString(receiver.Receive(ref source))=="MA1 8 1 ready","role change is sent immediately");
   lease.Reply(sender,2000,true);Check(receiver.Available==0,"expired peer does not receive an activation");
  }
  Console.WriteLine("PASS local script discovery, native metadata, peer pinning, restart, expiry and role leases");
 }
}
