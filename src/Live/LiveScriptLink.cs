using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

// Local discovery is independent of process names and of the controller's mode.
// A short renewable lease keeps an installed script passive without its manager.
public sealed class LiveScriptLink {
 public bool Observed {get;private set;}
 public long Session {get;private set;}
 IPEndPoint peer;long seenAt=-10000,replyAt=-10000;bool? lastActive;
 public bool Present(long now){return peer!=null&&now-seenAt<2000;}
 public bool Matches(IPEndPoint sender){return peer!=null&&peer.Equals(sender);}
 public bool Receive(string[] fields,IPEndPoint sender,long now,out NiOwnerState owner,out bool changed){
  owner=null;changed=false;long session;
  if(fields.Length!=7||fields[0]!="MH1"||sender==null||!IPAddress.IsLoopback(sender.Address)||!long.TryParse(fields[1],out session)||session<0)return false;
  if(!NiOwnerState.TryParse(new[]{"MO1",fields[2],fields[3],fields[4],fields[5],fields[6]},out owner))return false;
  if(Present(now)&&(!Matches(sender)||Session!=session)){owner=null;return false;}
  changed=peer==null||!Matches(sender)||Session!=session;
  if(changed){Session=session;peer=sender;replyAt=-10000;lastActive=null;}
  Observed=true;seenAt=now;return true;
 }
 public void Reply(UdpClient socket,long now,bool active){
  if(!Present(now)||lastActive==active&&now-replyAt<250)return;
  byte[] packet=Encoding.ASCII.GetBytes("MA1 "+Session+" "+(active?"1":"0")+" ready");
  try{socket.Send(packet,packet.Length,peer);lastActive=active;replyAt=now;}catch(SocketException){}catch(ObjectDisposedException){}
 }
}
