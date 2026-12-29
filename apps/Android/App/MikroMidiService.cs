using DeluxeMikroManager.Diagnostics;
using System;
using DeluxeMikroManager.Localization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Hardware.Usb;
using Android.Media.Midi;
using Android.OS;
using Android.Util;
using Thread=System.Threading.Thread;

namespace DeluxeMikroManager.AndroidApp;

[Service(Name="com.acceleratordeluxe.mikromanager.MikroMidiService",Exported=true,Permission="android.permission.BIND_MIDI_DEVICE_SERVICE",ForegroundServiceType=ForegroundService.TypeConnectedDevice)]
[IntentFilter(new[]{"android.media.midi.MidiDeviceService"})]
[MetaData("android.media.midi.MidiDeviceService",Resource="@xml/midi_device")]
public sealed class MikroMidiService : MidiDeviceService {
 static string T(string key)=>AndroidText.Current.Get(key);
 const string PermissionAction="com.acceleratordeluxe.mikromanager.USB_PERMISSION";
 public static MikroMidiService Current {get;private set;}
 readonly object coreGate=new();readonly object logGate=new();
 readonly ManualResetEvent stop=new(false);readonly AutoResetEvent musicWake=new(false);
 readonly Queue<string> recent=new();readonly List<string> events=new();
 readonly MikroInput physical=new();
 readonly Handler handler=new(Looper.MainLooper);
 BasicClock clock;BasicController core;MidiPatternAutosave autosave;MidiBackups backups;
 Action<uint> clockProbe;
 UsbManager usb;UsbMikroTransport transport;UsbEvents usbEvents;PowerManager.WakeLock wakeLock;
 Thread musicThread,panelThread,backupThread;ISharedPreferences preferences;
 volatile bool wanted,paused,destroyed,foreground;volatile int clients;
 double internalTempo=120;bool desiredArp;int reconnectAttempts;string pendingPermission,notice=T("android.tap_connect_mikro_to_begin"),error="",diagnostics="Not run";
 string privateMidiDirectory;long sent,ons,offs,failures,usbReports,hardwareCommands,encoderSteps;int channel=1;string lastNote="",serial="",lastHardwareCommand="";
 public override void OnCreate(){
  base.OnCreate();AndroidText.Initialize(this);usb=(UsbManager)GetSystemService(UsbService);preferences=GetSharedPreferences("controller",FileCreationMode.Private);
  var settings=new BasicDeviceSettings{Profile=ControllerProfile.Basic,Channel=preferences.GetInt("channel",1),Keyboard=preferences.GetBoolean("keyboard",false),PadBase=preferences.GetInt("padBase",36),KeyboardStart=preferences.GetInt("keyboardStart",36),Root=preferences.GetInt("root",0),Scale=preferences.GetBoolean("scale",true),ScaleIndex=preferences.GetInt("scaleIndex",0),BasicTempo=preferences.GetFloat("tempo",120),ClockSource=(MidiClockSource)preferences.GetInt("clockSource",0),FixedVelocity=preferences.GetInt("fixedVelocity",127),Aftertouch=(AftertouchMode)preferences.GetInt("aftertouch",0),DisplayDim=preferences.GetBoolean("dim",false)};
  try{settings.Validate();}catch{settings=new BasicDeviceSettings{Profile=ControllerProfile.Basic};}
  string savedEngine=preferences.GetString("engineSettingsV1",null);
  if(savedEngine!=null)try{settings=DeviceSettingsCodec.Decode(savedEngine);}catch(FormatException failure){LogLine("Settings migration fallback: "+failure.Message);}
  channel=settings.Channel;internalTempo=settings.BasicTempo;clock=new BasicClock();clock.Configure(settings.ClockSource,internalTempo);
  core=new BasicController(clock,(n,v,d)=>Emit(d?0x90:0x80,n,d?v:0),value=>Emit(0xe0,value&127,value>>7),value=>Emit(0xb0,1,value),LogLine,polyPressure:(n,v)=>Emit(0xa0,n,v),channelPressure:value=>Emit(0xd0,value,0));
  core.Configure(settings);core.WakeRequested+=()=>musicWake.Set();
  physical.Transport+=command=>{hardwareCommands++;lastHardwareCommand=command.ToString();};physical.Encoder+=delta=>encoderSteps+=Math.Abs(delta);physical.RootEncoder+=delta=>encoderSteps+=Math.Abs(delta);
  privateMidiDirectory=Path.Combine(FilesDir.AbsolutePath,"MIDI Autosave");autosave=new MidiPatternAutosave(privateMidiDirectory,previous=>{lock(coreGate)return core.Sequence.CaptureMidi(clock.Read().Tempo,channel,previous);},LogLine);
  backups=new MidiBackups(this,LogLine);autosave.Saved+=backups.Enqueue;
  ((NotificationManager)GetSystemService(NotificationService)).CreateNotificationChannel(new NotificationChannel("mikro",T("android.mikro_connection"),NotificationImportance.Low));
  wakeLock=((PowerManager)GetSystemService(PowerService)).NewWakeLock(WakeLockFlags.Partial,PackageName+":Midi");
  usbEvents=new UsbEvents(this);var filter=new IntentFilter(PermissionAction);filter.AddAction(UsbManager.ActionUsbDeviceAttached);filter.AddAction(UsbManager.ActionUsbDeviceDetached);
  if(OperatingSystem.IsAndroidVersionAtLeast(33))RegisterReceiver(usbEvents,filter,ReceiverFlags.NotExported);else RegisterReceiver(usbEvents,filter);
  musicThread=new Thread(MusicLoop){IsBackground=true,Name="Mikro music"};panelThread=new Thread(PanelLoop){IsBackground=true,Name="Mikro feedback"};backupThread=new Thread(()=>{while(!stop.WaitOne(2000))backups.Publish(privateMidiDirectory);}){IsBackground=true,Name="Mikro MIDI backups"};musicThread.Start();panelThread.Start();backupThread.Start();
  Current=this;handler.PostDelayed(StatusTick,1000);LogLine(BuildIdentity.Summary);LogLine("Android host created; shared Engine="+typeof(BasicController).Assembly.GetName().Version);
 }
 public override StartCommandResult OnStartCommand(Intent intent,StartCommandFlags flags,int startId){return StartCommandResult.NotSticky;}
 public override MidiReceiver[] OnGetInputPortReceivers(){return new MidiReceiver[]{new ClockReceiver(this)};}
 public override void OnDeviceStatusChanged(MidiDeviceStatus status){
  int previous=clients;clients=status.GetOutputPortOpenCount(0);
  handler.Post(()=>{if(destroyed)return;if(previous>0&&clients==0){lock(coreGate)core.Deactivate();}UpdateActive();LogLine("MIDI clients="+clients);});
 }
 public override void OnConfigurationChanged(Android.Content.Res.Configuration configuration){base.OnConfigurationChanged(configuration);RefreshUiLanguage();}
 public void RefreshUiLanguage(){AndroidText.Initialize(this);notice=transport?.Connected==true?T("android.mikro_connected"):T("android.tap_connect_mikro_to_begin");if(foreground)((NotificationManager)GetSystemService(NotificationService)).Notify(42,Notification(notice));SaveStatus();}
 public void ConnectFromActivity(){
  wanted=true;paused=false;error="";reconnectAttempts=0;RequestUsb();
 }
 void RequestUsb(){
  if(!wanted||destroyed)return;
  var target=usb.DeviceList.Values.FirstOrDefault(d=>d.VendorId==6092&&d.ProductId==5888);
  if(target==null){notice=T("android.connect_mikro_mk3_to_the_tablet_by_usb");SaveStatus();return;}
  if(transport?.Connected==true){UpdateActive();return;}
  if(usb.HasPermission(target)){OpenUsb(target);return;}
  if(pendingPermission==target.DeviceName)return;pendingPermission=target.DeviceName;notice=T("android.allow_usb_access_for_deluxe_mikro_manager");
  var intent=new Intent(PermissionAction).SetPackage(PackageName);var flags=PendingIntentFlags.UpdateCurrent;if(OperatingSystem.IsAndroidVersionAtLeast(31))flags|=PendingIntentFlags.Mutable;var permission=PendingIntent.GetBroadcast(this,1,intent,flags);
  usb.RequestPermission(target,permission);SaveStatus();
 }
 void OpenUsb(UsbDevice target){
  if(!wanted||destroyed||!usb.HasPermission(target))return;pendingPermission=null;
  try{
   if(!foreground){StartForeground(42,Notification(T("android.mikro_midi_is_active")),ForegroundService.TypeConnectedDevice);foreground=true;}
   UsbMikroTransport opened=null;
   opened=new UsbMikroTransport(usb,target,Feed,reason=>handler.Post(()=>{if(transport==opened)DisconnectUsb(reason);}));
   transport=opened;serial=opened.Serial;notice=T("android.mikro_connected");error="";UpdateActive();LogLine("Mikro connected, serial="+serial);
  }catch(Exception failure){error=failure.Message;notice=T("android.open_deluxe_mikro_manager_and_tap_connect_to_retry");LogLine("USB: "+error);if(transport==null&&foreground){StopForeground(StopForegroundFlags.Remove);foreground=false;}}
  SaveStatus();
 }
 Notification Notification(string text){
  var open=PendingIntent.GetActivity(this,0,new Intent(this,typeof(MainActivity)),PendingIntentFlags.UpdateCurrent|PendingIntentFlags.Immutable);
  return new Notification.Builder(this,"mikro").SetSmallIcon(Resource.Drawable.ic_stat_controller).SetContentTitle("Deluxe Mikro Manager").SetContentText(text).SetContentIntent(open).SetOngoing(true).Build();
 }
 void DisconnectUsb(string reason){
  var previous=transport;transport=null;LogLine("USB disconnected: "+reason);
  lock(coreGate)core.Deactivate();ReleaseMidi();previous?.Dispose();notice=reason;UpdateWakeLock();
  if(foreground)((NotificationManager)GetSystemService(NotificationService)).Notify(42,Notification(T("android.mikro_disconnected_reconnect_usb")));
  if(wanted&&foreground&&reconnectAttempts<3&&usb.DeviceList.Values.Any(d=>d.VendorId==6092&&d.ProductId==5888&&usb.HasPermission(d))){int attempt=++reconnectAttempts;handler.PostDelayed(()=>{if(wanted&&transport==null){LogLine("USB recovery attempt "+attempt);RequestUsb();}},attempt*1000);}
  handler.PostDelayed(()=>{if(transport==null&&foreground){StopForeground(StopForegroundFlags.Remove);foreground=false;}},30000);SaveStatus();
 }
 public void Disconnect(){wanted=false;pendingPermission=null;DisconnectUsb(T("android.disconnected_by_you"));if(foreground){StopForeground(StopForegroundFlags.Remove);foreground=false;}}
 public void TogglePause(){paused=!paused;UpdateActive();}
 void UpdateActive(){
  if(destroyed)return;
  lock(coreGate){bool active=wanted&&!paused&&transport?.Connected==true&&clients>0;
   if(!active&&core.Enabled)core.Deactivate();
   if(active&&!core.Enabled){core.Activate(physical.HeldPadMask);if(desiredArp)core.SetArpeggiator(true);}
  }UpdateWakeLock();musicWake.Set();SaveStatus();
 }
 void UpdateWakeLock(){bool active=wanted&&!paused&&transport?.Connected==true&&clients>0;try{if(active&&!wakeLock.IsHeld)wakeLock.Acquire();else if(!active&&wakeLock.IsHeld)wakeLock.Release();}catch(Exception failure){LogLine("Power: "+failure.Message);}}
 void Feed(byte[] bytes){Interlocked.Increment(ref usbReports);lock(coreGate){physical.Feed(bytes);core.Feed(bytes);}musicWake.Set();}
 void MusicLoop(){
  try{global::Android.OS.Process.SetThreadPriority(global::Android.OS.ThreadPriority.Audio);}catch{}
  while(!stop.WaitOne(0)){
   bool busy,enabled;
   lock(coreGate){try{core.Tick();core.Pump();}catch(Exception failure){try{core.CancelPlaying();}catch{}LogLine("Music stopped: "+failure.Message);}busy=core.NeedsPumping;enabled=core.Enabled;if(enabled)desiredArp=core.Arpeggiator;musicWake.Reset();}
   musicWake.WaitOne(busy?1:enabled?10:250);
  }
 }
 void PanelLoop(){
  byte[] previous=null;string previousScreen=null;UsbMikroTransport previousTransport=null;long lastScreen=0,contrastRetry=0;bool? previousDim=null;
  while(!stop.WaitOne(20)){
   var current=transport;if(current?.Connected!=true)continue;
   try{
    byte[] frame;string screen;bool dim;lock(coreGate){frame=core.Frame();screen=core.Screen;dim=core.Settings.DisplayDim;}
    if(paused)screen="PAUSED\nOpen manager";else if(clients==0)screen="MIKRO READY\nOpen MIDI app";
    if(current!=previousTransport){previous=null;previousScreen=null;previousTransport=current;previousDim=null;contrastRetry=0;}
    long contrastNow=SystemClock.ElapsedRealtime();if(previousDim!=dim&&contrastNow>=contrastRetry){if(current.SetDim(dim)){previousDim=dim;LogLine("OLED contrast="+(dim?"Dim":"Normal"));}else{contrastRetry=contrastNow+5000;LogLine("OLED contrast update failed; retrying");}}
    if(previous==null||!previous.SequenceEqual(frame)){if(current.Send(frame))previous=frame;}
    long now=SystemClock.ElapsedRealtime();if(screen!=previousScreen&&now-lastScreen>=100){var reports=OledRenderer.Encode(screen);if(current.Send(reports[0])&&current.Send(reports[1]))previousScreen=screen;lastScreen=now;}
   }catch(Exception failure){LogLine("Controller display: "+failure.Message);}
  }
 }
 void Emit(int status,int a,int b){
  byte[] packet=status==0xd0?new[]{(byte)(status+channel-1),(byte)a}:new[]{(byte)(status+channel-1),(byte)a,(byte)b};
  try{var receivers=GetOutputPortReceivers();if(receivers==null||receivers.Length==0)return;receivers[0].Send(packet,0,packet.Length,SystemClock.ElapsedRealtimeNanos());Interlocked.Increment(ref sent);if(status==0x90){Interlocked.Increment(ref ons);lastNote=a+" / "+b;}if(status==0x80)Interlocked.Increment(ref offs);}
  catch(Exception failure){Interlocked.Increment(ref failures);error="MIDI: "+failure.Message;}
 }
 void ReleaseMidi(){for(int c=0;c<16;c++)try{byte[] bytes={(byte)(0xb0+c),123,0};var receivers=GetOutputPortReceivers();if(receivers?.Length>0)receivers[0].Send(bytes,0,3,SystemClock.ElapsedRealtimeNanos());}catch{}}
 public void SetKeyboard(bool value){lock(coreGate){if(core.Enabled)core.Command(value?MikroTransport.KeyboardMode:MikroTransport.PadMode);else{var settings=core.Settings.Clone();settings.Keyboard=value;settings.Chords=false;core.Configure(settings);}desiredArp=core.Arpeggiator;}SaveSettings();}
 public void SetChords(){lock(coreGate){if(core.Enabled)core.Command(MikroTransport.ChordsMode);else{var settings=core.Settings.Clone();settings.Chords=true;core.Configure(settings);}desiredArp=core.Arpeggiator;}SaveSettings();}
 public void SetChannel(int value){if(value<1||value>16)return;lock(coreGate){core.CancelPlaying();ReleaseMidi();channel=value;core.SetChannel(value);}SaveSettings();}
 public void SetTempo(double value){if(value<20||value>999||double.IsNaN(value))return;lock(coreGate){if(clock.Source!=MidiClockSource.Internal)return;clock.SetTempo(value);internalTempo=value;core.Settings.BasicTempo=value;}SaveSettings();}
 public void SetClockSource(MidiClockSource value){if(!Enum.IsDefined(typeof(MidiClockSource),value))return;lock(coreGate){if(clock.Source==value)return;if(clock.Source==MidiClockSource.Internal)internalTempo=clock.Tempo;core.Deactivate();clock.Configure(value,internalTempo);core.Settings.ClockSource=value;}UpdateActive();SaveSettings();}
 public void SetFixedVelocity(int value){if(value<1||value>127)return;lock(coreGate){core.FixedVelocity=value;core.Settings.FixedVelocity=value;}SaveSettings();}
 public void SetPadColor(int value){lock(coreGate)core.SetPadColor(value);SaveSettings();}
 public void SetArpNoteLength(int value){lock(coreGate)core.SetKeyboardArpNoteLength(value);SaveSettings();}
 public void SetDim(bool value){lock(coreGate)core.Settings.DisplayDim=value;SaveSettings();}
 public void SetAftertouch(AftertouchMode value){lock(coreGate)core.Aftertouch=value;SaveSettings();}
 public void SetArp(bool value){lock(coreGate){desiredArp=value;if(core.Enabled)core.SetArpeggiator(value);else{var settings=core.Settings.Clone();if(value)settings.Keyboard=true;core.Configure(settings);}}SaveSettings();}
 public void Command(MikroTransport command){lock(coreGate){if(!core.Enabled){notice=T("android.message_connect_mikro_and_open_koala_or_another_midi_app_first");return;}core.Command(command);if(command==MikroTransport.Stop)desiredArp=false;}}
 public void ResetPattern(){lock(coreGate)core.Sequence.Reset();}
 void SaveSettings(){lock(coreGate){var s=core.Settings;if(clock.Source==MidiClockSource.Internal)internalTempo=clock.Tempo;s.BasicTempo=internalTempo;preferences.Edit().PutString("engineSettingsV1",DeviceSettingsCodec.Encode(s)).PutInt("channel",channel).PutBoolean("keyboard",s.Keyboard).PutInt("padBase",s.PadBase).PutInt("keyboardStart",s.KeyboardStart).PutInt("root",s.Root).PutBoolean("scale",s.Scale).PutInt("scaleIndex",s.ScaleIndex).PutFloat("tempo",(float)internalTempo).PutInt("clockSource",(int)clock.Source).PutInt("fixedVelocity",s.FixedVelocity).PutInt("aftertouch",(int)s.Aftertouch).PutBoolean("dim",s.DisplayDim).Apply();s.BasicTempo=internalTempo;core.Dirty=core.TempoDirty=false;}}
 int statusTicks;
 void StatusTick(){
  if(destroyed)return;
  bool dirty;
  lock(coreGate){dirty=core.Dirty||core.TempoDirty;if(dirty)SaveSettings();}
  // UI reads live state directly. Keep the on-disk diagnostics less frequent.
  if(dirty||++statusTicks>=5){statusTicks=0;SaveStatus();}
  handler.PostDelayed(StatusTick,1000);
 }
 public Dictionary<string,object> Snapshot(){
  lock(coreGate){return new Dictionary<string,object>{{"state",notice},{"usbConnected",transport?.Connected==true},{"serial",serial},{"midiClients",clients},{"paused",paused},{"playing",core.Sequence.Playing},{"recording",core.Sequence.Recording},{"keyboard",core.Settings.Keyboard&&!core.Settings.Chords},{"chords",core.Settings.Chords},{"arp",core.Enabled?core.Arpeggiator:desiredArp},{"step",core.StepMode},{"usbOutputs",transport?.Outputs??0},{"usbNullWaits",transport?.NullWaits??0},{"usbRecoveryAttempts",reconnectAttempts},{"channel",channel},{"tempo",clock.Tempo},{"clockSource",(int)clock.Source},{"clockAvailable",clock.Read().Available},{"fixedVelocity",core.Settings.FixedVelocity},{"aftertouch",(int)core.Settings.Aftertouch},{"dim",core.Settings.DisplayDim},{"padColor",core.Settings.PadColor},{"arpNoteMilliseconds",core.Settings.KeyboardArpNoteMilliseconds},{"notes",core.Sequence.NoteCount},{"screen",core.Screen},{"usbReports",Interlocked.Read(ref usbReports)},{"usbInputLengths",transport?.InputLengths??""},{"usbControlReports",transport?.ControlReports??0},{"usbPadReports",transport?.PadReports??0},{"usbRejectedReports",transport?.RejectedReports??0},{"lastControlReport",transport?.LastControlReport??""},{"hardwareCommands",hardwareCommands},{"lastHardwareCommand",lastHardwareCommand},{"encoderSteps",encoderSteps},{"padBase",core.Settings.PadBase},{"keyboardStart",core.Settings.KeyboardStart},{"scaleIndex",core.Settings.ScaleIndex},{"noteOn",Interlocked.Read(ref ons)},{"noteOff",Interlocked.Read(ref offs)},{"midiPackets",Interlocked.Read(ref sent)},{"midiFailures",Interlocked.Read(ref failures)},{"lastNote",lastNote},{"error",error},{"diagnostics",diagnostics},{"backupUri",backups.LatestUri},{"backupError",backups.Error},{"sharedEngine",typeof(BasicController).Assembly.GetName().Name},{"recent",Recent()}};}
 }
 string[] Recent(){lock(logGate)return recent.ToArray();}
 string savedStatus;
 void SaveStatus(){
  try{
   string json=JsonSerializer.Serialize(Snapshot());
   if(savedStatus==json)return;
   string path=Path.Combine(FilesDir.AbsolutePath,"status.json"),temp=path+".next";
   File.WriteAllText(temp,json);File.Move(temp,path,true);savedStatus=json;
#if DEBUG
   Log.Debug("DMMState",json);
#endif
  }catch(Exception failure){Log.Warn("DMM","Status write failed: "+failure.Message);}
 }
 public void LogLine(string message){lock(logGate){string text=DateTimeOffset.Now.ToString("O")+" "+message;recent.Enqueue(text);while(recent.Count>20)recent.Dequeue();Log.Info("DMM",message);try{string path=Path.Combine(FilesDir.AbsolutePath,"events.log");if(File.Exists(path)&&new FileInfo(path).Length>1024*1024)File.WriteAllText(path,"");File.AppendAllText(path,text+"\n");}catch{}}}
 public void PublishBackups(){backups.Publish(privateMidiDirectory);}
 public string LatestBackupUri=>backups.LatestUri;
 public void RunDiagnostics(){
  lock(coreGate){if(core.Busy||physical.HeldPadMask!=0){diagnostics="Stop playing before the MIDI check";return;}}
  if(diagnostics=="Running")return;diagnostics="Running";
  var manager=(MidiManager)GetSystemService(MidiService);var info=DeviceInfo;
  if(info==null){diagnostics="MIDI provider is not ready yet";return;}
  manager.OpenDevice(info,new Opened(device=>{
   if(device==null){diagnostics=T("android.message_fail_cannot_open_own_midi_output");return;}
   var port=device.OpenOutputPort(0);if(port==null){diagnostics=T("android.message_fail_cannot_open_midi_port");device.Close();return;}
   var collector=new Collector();port.Connect(collector);bool stepOk=false;
   bool internalClock=clock.Source==MidiClockSource.Internal;var clockPort=internalClock?device.OpenInputPort(0):null;bool checkClock=clockPort!=null;
   var probeClock=new BasicClock(()=>0);probeClock.Configure(MidiClockSource.External,120);int clockPackets=0;
   try{
    if(checkClock){clockProbe=packet=>{probeClock.Receive(packet);Interlocked.Increment(ref clockPackets);};if(clockPort!=null){clockPort.Send(new byte[]{0xfa,0xf2,8},0,3);clockPort.Send(new byte[]{0xf8,1,0xfc},0,3);}}
    double now=0;var testClock=new BasicClock(()=>now);
    using(var controller=new BasicController(testClock,(n,v,d)=>Emit(d?0x90:0x80,n,d?v:0),v=>{},v=>{},LogLine,now:()=>now)){
     controller.Configure(new BasicDeviceSettings{Profile=ControllerProfile.Basic,KeyboardStart=60});controller.Activate();
     Action<byte[]> feed=raw=>controller.Feed(MikroUsbReport.Normalize(raw));
     int encoder=0;Action<int> press=bit=>{feed(Controls(1UL<<bit,encoder));feed(Controls(0,encoder));};
     feed(Controls());feed(Pad(12,0x10));feed(Pad(12,0x30));
     feed(Controls(0,++encoder));feed(Pad(12,0x10));feed(Pad(12,0x30));bool bankOk=controller.Settings.PadBase==52;
     press(39);press(28);feed(Pad(12,0x10));feed(Pad(12,0x30));
     press(17);feed(Pad(13,0x10));controller.Tick();controller.Pump();now=.2;controller.Tick();controller.Pump();feed(Pad(13,0x30));
     press(27);press(30);feed(Pad(12,0x10));feed(Pad(12,0x30));controller.Tick();controller.Pump();now=.4;controller.Tick();controller.Pump();
     press(24);bool stopped=!controller.Sequence.Playing;press(22);bool playing=controller.Sequence.Playing;press(23);bool recording=controller.Sequence.Recording;press(24);
     stepOk=bankOk&&stopped&&playing&&recording&&controller.Sequence.NoteCount==1;
    }
   }catch(Exception failure){diagnostics="FAIL: "+failure.Message;}
   // Exercise managed/Java collection while the normal USB reader is waiting.
   // No queued input is canceled and the user's pattern remains untouched.
   ThreadPool.QueueUserWorkItem(_=>{for(int n=0;n<3&&!destroyed;n++){GC.Collect();Java.Lang.JavaSystem.Gc();Thread.Sleep(100);}});
   handler.PostDelayed(()=>{try{bool midiOk=collector.Has(0x90+channel-1,36)&&collector.Has(0x90+channel-1,52)&&collector.Has(0x90+channel-1,60)&&collector.Has(0x90+channel-1,62)&&collector.Has(0x80+channel-1,36)&&collector.Has(0x80+channel-1,52)&&collector.Has(0x80+channel-1,60)&&collector.Has(0x80+channel-1,62);bool clockOk=!checkClock||Volatile.Read(ref clockPackets)==4&&probeClock.Read().SongBeat==34&&!probeClock.Read().Running;if(diagnostics=="Running")diagnostics=midiOk&&stepOk&&clockOk?T("android.message_pass_usb_packet_path_android_midi_banks_keyboard_arp_step_transport")+(checkClock?" / Clock input":internalClock?" (clock input busy; skipped)":" (clock input skipped in External mode)"):T("android.message_fail_usb_packet_path_midi_clock_loopback_or_transport_check");LogLine("Diagnostics: "+diagnostics);}finally{clockProbe=null;clockPort?.Close();port.Close();device.Close();SaveStatus();}},750);
  }),handler);
 }
 static byte[] Pad(int pad,int kind){return new byte[]{2,(byte)pad,(byte)(kind|(kind==0x10?12:0)),(byte)(kind==0x10?128:0)};}
 static byte[] Controls(ulong buttons=0,int encoder=0){var bytes=new byte[12];bytes[0]=1;for(int i=0;i<5;i++)bytes[i+1]=(byte)(buttons>>(8*i));bytes[7]=(byte)encoder;return bytes;}
 sealed class Opened : Java.Lang.Object,MidiManager.IOnDeviceOpenedListener {
  readonly Action<MidiDevice> opened;public Opened(Action<MidiDevice> callback){opened=callback;}public void OnDeviceOpened(MidiDevice device){opened(device);}
 }
 sealed class Collector : MidiReceiver {
  readonly object gate=new();readonly List<string> notes=new();
  public override void OnSend(byte[] bytes,int offset,int count,long timestamp){lock(gate){for(int i=offset;i+2<offset+count;i+=3)notes.Add(bytes[i]+":"+bytes[i+1]);}}
  public bool Has(int status,int note){lock(gate)return notes.Contains(status+":"+note);}
 }
 public override void OnDestroy(){
  destroyed=true;wanted=false;handler.RemoveCallbacksAndMessages(null);stop.Set();musicWake.Set();
  musicThread?.Join(1500);panelThread?.Join(1500);backupThread?.Join(1500);lock(coreGate)try{core.Dispose();}catch(Exception failure){LogLine(failure.Message);}autosave?.Dispose();backups?.Publish(privateMidiDirectory);ReleaseMidi();transport?.Dispose();transport=null;
  if(wakeLock?.IsHeld==true)wakeLock.Release();if(usbEvents!=null)UnregisterReceiver(usbEvents);Current=null;base.OnDestroy();
 }
 sealed class ClockReceiver : MidiReceiver {
  readonly MikroMidiService owner;readonly MidiClockBytes decoder;public ClockReceiver(MikroMidiService value){owner=value;decoder=new MidiClockBytes(packet=>{if(!owner.destroyed&&owner.clock!=null){owner.clock.Receive(packet);Volatile.Read(ref owner.clockProbe)?.Invoke(packet);}});}
  public override void OnSend(byte[] data,int offset,int count,long timestamp){if(owner.destroyed||owner.clock==null)return;decoder.Feed(data,offset,count);owner.musicWake.Set();}
 }
 sealed class UsbEvents : BroadcastReceiver {
  readonly MikroMidiService owner;public UsbEvents(MikroMidiService value){owner=value;}
  public override void OnReceive(Context context,Intent intent){
   var device=OperatingSystem.IsAndroidVersionAtLeast(33)
    ? intent.GetParcelableExtra(UsbManager.ExtraDevice,Java.Lang.Class.FromType(typeof(UsbDevice))) as UsbDevice
    : intent.GetParcelableExtra(UsbManager.ExtraDevice) as UsbDevice;
   if(device==null||device.VendorId!=6092||device.ProductId!=5888)return;
   if(intent.Action==PermissionAction){owner.pendingPermission=null;if(owner.usb.HasPermission(device))owner.OpenUsb(device);else{owner.notice=T("android.message_usb_access_was_not_allowed_tap_connect_to_retry");owner.SaveStatus();}}
   else if(intent.Action==UsbManager.ActionUsbDeviceAttached)owner.RequestUsb();
   else if(intent.Action==UsbManager.ActionUsbDeviceDetached){owner.pendingPermission=null;owner.DisconnectUsb("Mikro disconnected");}
  }
 }
}
