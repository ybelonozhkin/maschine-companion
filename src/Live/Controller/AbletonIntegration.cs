using System;
using System.Net;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading.Tasks;

public sealed partial class AbletonIntegration : IDisposable {
 readonly INiOwnership ni;readonly IInstrumentBrowserControls instrumentBrowser;
 public void SetKompleteIntegration(bool enabled){instrumentBrowser.Enabled=enabled;}
 long ownershipRevision=-1;
 bool hostExitPending;
 volatile bool disposed;
 NiOwnerState niOwner;long niOwnerAt=-10000;bool bundledOwnership;
 readonly LiveScriptLink scriptLink=new LiveScriptLink();bool? automaticLive;
 bool ScriptPresent {get{return scriptLink.Present(clock.ElapsedMilliseconds);}}
 bool LiveStateReady {get{return clock.ElapsedMilliseconds-stateAt<2000&&(scriptLink.Observed?ScriptPresent:host);}}
 bool LiveOwnershipRequested {
  get {
   return niOwner!=null && niOwner.Epoch==feedbackEpoch &&
    clock.ElapsedMilliseconds-niOwnerAt<1000 && niOwner.CompanionRequested;
  }
 }
 public bool AutomaticallyConnectLive {get{return automaticLive??Profile==ControllerProfile.ControlSurface;}}
 public void SetAutomaticallyConnectLive(bool value){automaticLive=value;}
 // Silence from Live cannot undo a previous handoff to Maschine. A new
 // ownership snapshot or Live exit is needed before Basic/Standby can return.
 bool NativeOwnershipBlocked {get{return (host||scriptLink.Observed)&&niOwner!=null&&!niOwner.CompanionRequested;}}
 bool LeaseAllowed {get{return ni==null || ni.Granted;}}
 bool InputAllowed {get{return !disposed && active && LeaseAllowed;}}
 bool PanelIdle {get{lock(panelGate)return panelTask==null || panelTask.IsCompleted;}}
 NavigationState navigationState;
 bool NavigationMode {get{return navigationState!=null && navigationState.Epoch==feedbackEpoch && navigationState.Enabled;}}
 DeviceState deviceState;long deviceTitleUntil;
 bool DeviceMode {get{return !NavigationMode && deviceState!=null && deviceState.Epoch==feedbackEpoch && deviceState.Enabled;}}
 bool DeviceStripMode {get{return DeviceMode && !GridMode && !StepPreview && !input.Group && deviceState.Position>=0;}}
 long gridEpoch=-1,noteTargetEpoch=-1;bool gridAvailable,gridHeld,targetNotes=true,targetMute=true;string gridText="1/16";
 bool GridMode {get{return gridHeld && gridEpoch==feedbackEpoch && gridAvailable;}}
 bool NotesAvailable {get{return noteTargetEpoch!=feedbackEpoch || targetNotes;}}
 bool MuteAvailable {get{return mixAvailable && (noteTargetEpoch!=feedbackEpoch || targetMute);}}
 long captureEpoch=-1;bool captureAvailable;
 long eventsEpoch=-1;bool eventsAvailable,eventsEnabled,eventsErase;long loopEpoch=-1;bool loopEnabled;int eventsPresent,eventsSelected;
 long propertyEpoch=-1;int eventPage;bool eventPropertyAvailable;string eventPropertyTitle="EVENTS",eventPropertyValue="NOTE SELECT";
 bool EventProperties {get{return input.SelectOnly && propertyEpoch==feedbackEpoch;}}
 string EventLabel(){return !EventProperties || eventPage==0 || input.Select?"EVENTS\n"+LiveScreenText.Mark("NOTE SELECT"):eventPropertyTitle+"\n"+(eventPropertyAvailable?LiveScreenText.Mark(eventPropertyValue):eventPropertyValue);}
 int editMask,pendingEditMask;long editEpoch=-1;readonly long[] editFlash=new long[16];
 long mixerEpoch=-1;bool volumeAvailable,volumeEnabled,trackLeft,trackRight;string volumeText="";
 bool VolumeMode {get{return !NavigationMode && mixerEpoch==feedbackEpoch && volumeEnabled;}}
 long tempoEpoch=-1;bool tempoEnabled;string tempoText="";
 bool TempoMode {get{return !NavigationMode && tempoEpoch==feedbackEpoch && tempoEnabled;}}
 long browserEpoch=-1;bool browserEnabled;
 bool BrowserMode {get{return !NavigationMode && browserEpoch==feedbackEpoch && browserEnabled;}}
 PatternState pattern;
 long clipEditEpoch=-1;bool clipDuplicate,clipErase;
 bool PatternMode {get{return pattern!=null && pattern.Epoch==feedbackEpoch && pattern.Enabled;}}
 bool SceneMode {get{return PatternMode && pattern.SceneMode;}}
 int stripMode,stripPosition,modPosition;long browserPollAt;
 bool ExpressionAvailable {get{return active && NotesAvailable && !PatternMode && !StepMode && !input.SelectOnly && !BrowserMode;}}
 StepState steps;
 bool StepMode {get{return steps!=null && steps.Epoch==feedbackEpoch && steps.Enabled;}}
 bool StepPreview {get{return StepMode && input.Select;}}
 bool MelodicPreview {get{return KeyboardMode;}}
 bool PatternSelection {get{return PatternMode && !SceneMode && input.Select;}}
 bool EncoderOverlay {get{return VolumeMode || TempoMode || BrowserMode || GridMode || DeviceMode || NavigationMode;}}
 KeyboardState keyboard,pendingKeyboard;
 bool KeyboardMode {get{return keyboard!=null && keyboard.Epoch==feedbackEpoch && keyboard.Enabled;}}
 long trackNameEpoch=-1;string trackName="",lastScreenLabel="";
 readonly LivePlatform platform;readonly ILiveRefreshTimer flashTimer;
 public bool FastRefreshActive {get{return flashTimer.Enabled;}}
 readonly LiveMidiOutput midi;readonly MikroInput input=new MikroInput();readonly Action<string> log;
 readonly MidiConnectionRetry midiConnection;
 readonly NoteRepeat repeat;long repeatClockAt=-10000;
 readonly PadAftertouch aftertouch;
 bool RepeatAvailable {get{return ExpressionAvailable && (clock.ElapsedMilliseconds-repeatClockAt<1500||repeat.StrumSelected);}}
 bool RepeatMode {get{return repeat.Enabled;}}
 bool arpView,padRepeatPinned;
 int keyboardPage,repeatPage;
 bool ArpMode {get{return repeat.Arpeggiator;}}
 bool ArpFocus {get{return ArpMode && arpView && !EncoderOverlay;}}
 readonly ConcurrentQueue<int> generatedFlashes=new ConcurrentQueue<int>();
 readonly ILiveActivityInputs externalInputs;
 readonly Action<string,byte[]> panelWrite;readonly Action<int> browserKeyWrite;readonly ILiveBrowserOutput browserKeys;
 readonly bool startupSplash;bool startupShown;long startupUntil;
 readonly UdpClient socket;readonly ILiveTime clock;
 long stateAt=-10000,velocityDarkUntil,selectionUntil;int mask,padColor=11;int pendingSelected=-1;bool muted,solo,mixAvailable;bool playing,recording,metronome,follow,host,modeChanged;volatile bool active;string path;byte[] lastFrame;string error="";
 readonly long[] padFlashUntil=new long[16];
 readonly long[] flashUntil=new long[128];
 readonly long[] playbackFlashUntil=new long[128];long feedbackEpoch=-1;bool feedbackSeen;
 readonly object panelGate=new object();byte[] pending;string pendingPath;string pendingLabel;Task panelTask;bool owned;long panelGeneration,panelRetryAt;int panelFailures;bool panelRecoveryAttempted,panelTimedOut;volatile string panelError="";readonly PanelOutput panelOutput;
 long outputGeneration=-1;
 public string Status {get{var automatic=ni as AutomaticControllerOwnership;if(automatic!=null&&(automatic.Waiting||automatic.Coordinating&&!automatic.Granted))return automatic.Status;return EngineStatus+(automatic!=null&&automatic.Standalone?" (standalone)":"");}}
 public int FeedbackPort {get{return ((IPEndPoint)socket.Client.LocalEndPoint).Port;}}
 public bool MidiReady {get{return midi.Ready;}}
 public string MidiSetupError {get{return midiConnection.Error;}}
 public bool ControllerRetryAvailable {get{var recovery=ni as INiOwnershipRecovery;lock(panelGate)return panelFailures>=3||recovery!=null&&recovery.RetryAvailable;}}
 public string ControllerError {get{return error.Length>0?error:profileError.Length>0?profileError:panelError.Length>0&&(OwnsController||ControllerRetryAvailable)?"Controller lights and screen: "+panelError:ControllerRetryAvailable&&ni!=null?ni.Status:"";}}
 public void RetryController(){lock(panelGate){panelRecoveryAttempted=panelTimedOut=false;panelFailures=0;}Pause(false);Resume();}
 public bool LiveScriptConnected {get{return scriptLink.Observed?ScriptPresent:LiveStateReady;}}
 public bool LiveControlActive {get{return active&&InputAllowed;}}
 public bool NativeTrackSelected {get{return NativeOwnershipBlocked&&niOwner.Selected&&!niOwner.Uncertain;}}
 string OwnershipStatus {get{
  if(NativeOwnershipBlocked)return niOwner.Uncertain?"Controller access paused: plug-in identity unavailable":niOwner.Count>1?"Maschine selected: choose its Controller manually":"Maschine VST selected";
  return niOwner==null||clock.ElapsedMilliseconds-niOwnerAt>=1000?"Waiting for controller ownership state":ni.Status;
 }}
 string EngineStatus {get{return standby&&standbyActive?"Standby: hold Maschine to "+(StandbyLaunch?"launch configured app":"wake last mode"):basic!=null&&profileError.Length>0?BasicStatus:error.Length>0?"Ableton unavailable: "+error:modeChanged?"Paused after MIDI mode: return to native, then Retry MIDI":midiConnection.Error.Length>0?(midiConnection.RetryAvailable?"MIDI unavailable; use Retry MIDI: ":"Retrying MIDI connection: ")+midiConnection.Error:!midi.Ready?"Waiting for MIDI port":basicActive?BasicStatus:ni!=null && !InputAllowed?OwnershipStatus:!active?"Waiting for Ableton control surface":"Ableton: notes + transport";}}
 public bool MidiRetryAvailable {get{return midiConnection.RetryAvailable;}}
 public int FixedVelocity {get{return input.FixedValue;}set{if(value<1 || value>127)throw new ArgumentOutOfRangeException("FixedVelocity");input.FixedValue=value;if(basic!=null){basic.FixedVelocity=value;basic.Settings.FixedVelocity=value;basic.Dirty=true;}}}
 public bool IsWriting {get{return !PanelIdle || ni!=null && ni.Busy;}}
 public bool PanelWriting {get{return !PanelIdle;}}
 public int RefreshIntervalMilliseconds {get{return InputAllowed&&DeviceStripMode?15:50;}}
 public long OutputRevision {get{lock(panelGate)return panelGeneration;}}
 public bool OwnsController {get{return (InputAllowed||(basicActive||standbyActive)&&LeaseAllowed) && !modeChanged;}}
 public bool PausedForMidiMode {get{return modeChanged;}}
 public AbletonIntegration(LivePlatform hostPlatform,Action<string> logger,Action<string,byte[]> writer=null,int statePort=39473,string activityInputs="",int fixedVelocity=127,Action<int> browserKeyWriter=null,bool showStartupSplash=true,bool nativeHandoff=false,INiOwnership ownership=null,string basicDirectory=null,MidiClockSource basicClockSource=MidiClockSource.Internal,string basicClockInput="Deluxe Mikro Manager Send",double basicTempo=120,bool displayDim=false,bool standby=false,string midiAutosaveDirectory=null,ILiveTime time=null){
  if(hostPlatform==null)throw new ArgumentNullException("hostPlatform");if(logger==null)throw new ArgumentNullException("logger");
  platform=hostPlatform;clock=time??new StopwatchLiveTime();
  using(var startup=new LiveStartupResources(logger)){
  instrumentBrowser=startup.Own(platform.CreateInstrumentBrowser(logger));
  midi=startup.Own(platform.CreateMidiOutput());panelOutput=new PanelOutput(platform.RenderScreen);
  this.standby=standby;standbyInput.Activity+=EndIdentification;
  if(basicDirectory!=null)deviceStore=new BasicDeviceStore(basicDirectory);
  if(nativeHandoff||basicDirectory!=null)ni=startup.Own(ownership ?? platform.CreateOwnership(logger,()=>PanelIdle));
  flashTimer=startup.Own(platform.CreateRefreshTimer(()=>{if(!FlashRefresh.RenderAndContinue(clock.ElapsedMilliseconds,RenderPanel,FlashesActive))flashTimer.Stop();},15));
  FixedVelocity=fixedVelocity;startupSplash=showStartupSplash;
  log=logger;panelWrite=writer ?? platform.WritePanel;browserKeys=startup.Own(platform.CreateBrowserOutput(()=>InputAllowed && LiveScriptConnected && BrowserMode && !modeChanged,logger));browserKeys.Enabled=browserKeyWriter==null;browserKeyWrite=browserKeyWriter ?? browserKeys.Post;
  repeat=startup.Own(platform.CreateNoteRepeat((n,v,d)=>{if(!d || InputAllowed)midi.Note(n,v,d);},logger,()=>clock.TimestampSeconds));
  aftertouch=new PadAftertouch((n,v)=>{if(midi.Ready&&(v==0||InputAllowed))midi.PolyPressure(n,v);},v=>{if(midi.Ready&&(v==0||InputAllowed))midi.ChannelPressure(v);},()=>InputAllowed&&(!repeat.Enabled||repeat.SingleStrum));
  input.PadHeld+=(p,n,d)=>{if(!ChordMode)aftertouch.Held(p,n,d);};input.RawPressure+=aftertouch.Pressure;input.PadNote+=ChordPad;
  repeat.Generated+=note=>generatedFlashes.Enqueue(note);
  externalInputs=startup.Own(platform.CreateActivityInputs(activityInputs,logger));
  socket=startup.Own(new UdpClient(new IPEndPoint(IPAddress.Loopback,statePort)));socket.Client.Blocking=false;
  input.Note+=(n,v,d)=>{if(active){if(!ChordMode)repeat.Note(n,v,d);if(d && !input.Sixteen)Latch(flashUntil,n);}};input.Transport+=Control;
  input.Activity+=EndIdentification;
  input.Pressure+=(n,v)=>{if(active&&!ChordMode)repeat.Pressure(n,v);};
  input.Repeat+=held=>{
   aftertouch.Clear();
   if(held && !input.Shift && DeviceMode)midi.DeviceClose();
   if(held && input.Shift){
    if(active && !input.Group){
     if(ArpMode)repeat.SetLatch(!repeat.Latch);
     else if(!KeyboardMode && RepeatAvailable){padRepeatPinned=!(padRepeatPinned && RepeatMode);repeat.SetEnabled(padRepeatPinned);}
    }
    return;
   }
   if(ArpMode){if(held){if(ArpFocus){input.CancelHeldNotes();ResetRepeat();}else{arpView=true;if(VolumeMode || TempoMode)midi.Transport(MikroTransport.KeyboardMode);}}return;}
   if(held && KeyboardMode && RepeatAvailable){repeat.SetArpeggiator(true);arpView=true;if(VolumeMode || TempoMode)midi.Transport(MikroTransport.KeyboardMode);return;}
   if(held && padRepeatPinned){padRepeatPinned=false;repeat.SetEnabled(false);return;}
   if((!held || RepeatAvailable) && !padRepeatPinned)repeat.SetEnabled(held);
  };
  input.Grid+=held=>{if(held){if(active && gridEpoch==feedbackEpoch && gridAvailable){gridHeld=true;midi.GridHold(true);}}else{bool wasHeld=gridHeld;gridHeld=false;if(wasHeld && midi.Ready)midi.GridHold(false);}};
  input.Modifier+=shift=>{if(active)midi.Modifier(shift && !StepPreview && !PatternSelection);};
  input.Edit+=command=>{if(active){Latch(editFlash,command-1);midi.Edit(command);}};
  input.Strike+=pad=>{Latch(padFlashUntil,pad);};
  input.Selected+=n=>{if(active){pendingSelected=n;selectionUntil=clock.ElapsedMilliseconds+600;midi.SelectNote(n);}};
  input.StepPad+=position=>{if(active && StepMode)midi.StepPad(position);};
  input.PatternPad+=value=>{if(midi.Ready && (active || value>=16))midi.PatternPad(value);};
  input.SelectEvent+=pitch=>{if(active)midi.SelectEvent(pitch);};
  input.Strip+=value=>{if(DeviceMode){if(DeviceStripMode && value>0 && value<=200){deviceTitleUntil=0;midi.DeviceStrip((value-1)*127/199);}return;}if(ExpressionAvailable){if(stripMode==1){stripPosition=value;midi.PitchBend(StripPitch(value));}else if(stripMode==2 && value>0){modPosition=value;midi.Modulation((value-1)*127/199);}}};
  input.Encoder+=delta=>TurnEncoder(delta,false);
  input.RootEncoder+=delta=>TurnEncoder(delta,true);
  input.Bank+=Navigate;
  midiConnection=new MidiConnectionRetry(midi.Create,midi.TryOpen,()=>midi.Ready,log);if(!standby)midiConnection.Tick(clock.ElapsedMilliseconds);
  if(basicDirectory!=null)InitializeBasic(basicDirectory,basicClockSource,basicClockInput,basicTempo,displayDim,midiAutosaveDirectory,startup);
  startup.Commit();
  }
 }
 void TurnEncoder(int delta,bool shift){
  if(!active || input.Group)return;
  if(instrumentBrowser.Turn(delta,shift,input.Group))return;
  if(StepPreview)midi.StepSelectTurn(delta);
  else if(GridMode)midi.GridTurn(delta);
  else if(NavigationMode)midi.NavigationTurn(delta,shift);
  else if(DeviceMode){deviceTitleUntil=0;midi.DeviceTurn(delta,shift);}
  else if(PatternMode)midi.PatternTurn(delta,!SceneMode && shift);
  else if(ArpFocus){repeat.TurnArp(delta,false);if(basic!=null){basic.Settings.KeyboardArpNoteMilliseconds=repeat.NoteLengthMilliseconds;basic.Dirty=true;SaveBasic();}if(ChordMode){LiveChords.StrumMilliseconds=repeat.StrumMilliseconds;LiveChords.StrumDirection=repeat.StrumDirection;SaveChordPreferences();}}
  else if(RepeatMode && !ArpMode)repeat.Turn(delta,repeatPage==1 || input.SwingHeld);
  else if(BrowserMode)midi.BrowserTurn(delta*(shift?6:1));
  else if(TempoMode)midi.TempoTurn(delta,shift);
  else if(VolumeMode)midi.VolumeTurn(delta,shift);
  else if(StepMode){if(!shift)midi.StepTurn(delta);}
  else if(input.SelectOnly){if(!EventProperties || eventPage==0 || input.Select)midi.EventTurn(delta,shift);else if(eventPropertyAvailable)midi.EventPropertyTurn(delta,shift);}
  else if(ChordMode)TurnChord(delta,shift);
  else if(KeyboardMode){if(keyboardPage==2)midi.ScaleMode(delta>0);else if(keyboardPage==1)midi.ScaleTypeTurn(delta);else if(shift)midi.OctaveTurn(delta);else midi.ScaleTurn(delta);}
  else if(NotesAvailable && !shift)midi.PadBankTurn(delta);
 }
 void Navigation(out bool left,out bool right){
  left=right=false;if(instrumentBrowser.Active&&!input.Group){left=instrumentBrowser.Left;right=instrumentBrowser.Right;return;}
  if(input.Group){left=mixerEpoch==feedbackEpoch && trackLeft;right=input.Shift || mixerEpoch==feedbackEpoch && trackRight;return;}
  if(StepPreview || GridMode)return;
  if(NavigationMode){left=navigationState.Page==1;right=navigationState.Page==0;return;}
  if(DeviceMode){left=input.Shift?deviceState.Previous:deviceState.Left;right=input.Shift?deviceState.Next:deviceState.Right;return;}
  if(PatternMode)return;
  if(input.SelectOnly){if(EventProperties && !input.Select){left=eventPage>0;right=eventPage<5;}return;}
  if(ArpFocus){left=repeat.ArpLeft;right=repeat.ArpRight;return;}
  if(RepeatMode && !ArpMode){left=repeatPage>0;right=repeatPage<1;return;}
  if(ChordMode&&!EncoderOverlay){left=chordPage>0;right=chordPage<ChordControls.LastPage;return;}
  if(!EncoderOverlay && !StepMode && !input.SelectOnly && KeyboardMode){left=keyboardPage>0;right=keyboardPage<2;}
 }
 void Navigate(int direction){
  if(!active || direction==0)return;
  if(instrumentBrowser.Arrow(direction,input.Group))return;
  bool left,right;Navigation(out left,out right);if(direction<0?!left:!right)return;
  if(input.Group){input.CancelHeldNotes();ResetRepeat();midi.ResetExpression();if(PatternMode)input.ReleasePatternPads();if(direction>0 && input.Shift)midi.CreateTrack();else midi.Track(direction);return;}
  if(NavigationMode && !GridMode){midi.NavigationPage(direction);return;}
  if(DeviceMode){deviceTitleUntil=input.Shift?clock.ElapsedMilliseconds+900:0;midi.DeviceNavigate(direction,input.Shift);return;}
  if(input.SelectOnly){midi.EventPage(direction);return;}
  if(ArpFocus){repeat.TurnArp(direction,true);return;}
  if(RepeatMode && !ArpMode){repeatPage=Math.Max(0,Math.Min(1,repeatPage+direction));return;}
  if(ChordMode){chordPage=ChordControls.Navigate(LiveChords,chordPage,direction);return;}
  if(KeyboardMode)keyboardPage=Math.Max(0,Math.Min(2,keyboardPage+direction));
 }
 void ResetRepeat(){try{repeat.Reset();}finally{aftertouch.Clear();arpView=padRepeatPinned=false;int ignored;while(generatedFlashes.TryDequeue(out ignored)){} }}
 void Control(MikroTransport command){
  if(!active)return;
  if(instrumentBrowser.Transport(command))return;
  if(command==MikroTransport.ChordsMode){if(!NotesAvailable)return;if(ChordMode){arpView=false;if(EncoderOverlay)midi.Transport(MikroTransport.KeyboardMode);return;}input.CancelHeldNotes();ResetRepeat();liveChords=true;chordPage=0;input.Sixteen=false;midi.Transport(MikroTransport.KeyboardMode);RefreshChordLayout();return;}
  if((command==MikroTransport.PadMode||command==MikroTransport.KeyboardMode)&&liveChords){input.CancelHeldNotes();ResetRepeat();liveChords=false;RefreshChordLayout();}
  if(command==MikroTransport.CaptureMidi){if(captureEpoch==feedbackEpoch && captureAvailable)midi.Transport(command);return;}
  if(command==MikroTransport.ViewToggle){midi.ViewToggle();return;}
  if(command==MikroTransport.Navigate){midi.NavigationToggle();return;}
  if(command==MikroTransport.ExitNavigation){if(NavigationMode)midi.NavigationToggle();return;}
  if(command==MikroTransport.ScaleToggle && NavigationMode)return;
  if(command==MikroTransport.ScaleToggle && DeviceMode && !GridMode && !StepPreview && !input.Group){deviceTitleUntil=0;midi.DeviceReset();return;}
  if(ArpMode){
   if(command==MikroTransport.KeyboardMode)arpView=false;
   if(command==MikroTransport.PadMode || command==MikroTransport.Step || command==MikroTransport.Events || command==MikroTransport.Browse || command==MikroTransport.Pattern || command==MikroTransport.Scene){input.CancelHeldNotes();ResetRepeat();}
  }
  if(command==MikroTransport.Pattern || command==MikroTransport.Scene){ResetRepeat();input.ReleaseAll();midi.ResetExpression();if(command==MikroTransport.Scene)midi.SceneToggle();else midi.PatternToggle();return;}
  if(PatternMode && (command==MikroTransport.ScaleToggle || command==MikroTransport.FixedVelocity || command==MikroTransport.SixteenVelocity))return;
  if(command==MikroTransport.Favorites){if(BrowserMode)midi.BrowserFavorite();return;}
  if(command==MikroTransport.Pitch || command==MikroTransport.Mod){if(ExpressionAvailable && !DeviceMode){midi.ResetExpression();stripPosition=modPosition=0;int selected=command==MikroTransport.Pitch?1:2;stripMode=stripMode==selected?0:selected;}return;}
  if(PatternMode && !SceneMode && (command==MikroTransport.Duplicate || command==MikroTransport.Erase)){
   bool duplicate=command==MikroTransport.Duplicate;
   if(clipEditEpoch==feedbackEpoch && (duplicate?clipDuplicate:clipErase))midi.PatternEdit(duplicate);
   return;
  }
  if(command==MikroTransport.Duplicate && !StepMode)return;
  if(command==MikroTransport.ScaleToggle && (GridMode || DeviceMode))return;
  if(command==MikroTransport.ScaleToggle && BrowserMode){midi.BrowserPress(input.Shift);return;}
  if(command==MikroTransport.ScaleToggle && input.SelectOnly){if(!input.Select && (eventPage==0 || (EventProperties && eventPropertyAvailable)))midi.EventEncoderPress();return;}
  if(command==MikroTransport.ScaleToggle && StepPreview){midi.StepSelectReset();return;}
  if(command==MikroTransport.ScaleToggle && StepMode && !EncoderOverlay)return;
  if(command==MikroTransport.Erase && !input.SelectOnly)return;
  if(command==MikroTransport.ScaleToggle && VolumeMode){midi.VolumeReset();return;}
  if(command==MikroTransport.ScaleToggle && TempoMode)return;
  if(command==MikroTransport.ScaleToggle&&ChordMode){if(chordPage==ChordControls.RootPage)midi.Bank(0);else if(chordPage==5||chordPage==6){if(chordPage==5)LiveChords.Inversion=0;else LiveChords.Spread=0;RefreshChordLayout();SaveChordPreferences();}return;}
  if(command==MikroTransport.ScaleToggle){if(!input.SelectOnly){if(KeyboardMode&&input.Shift)midi.KeyboardReset();else midi.Bank(0);}return;}
  if(command==MikroTransport.GridFeedback)return;
  if(!NotesAvailable && (command==MikroTransport.FixedVelocity || command==MikroTransport.SixteenVelocity))return;
  if(command==MikroTransport.FixedVelocity){input.SetMode(!input.Fixed,false);return;}
  if(command==MikroTransport.SixteenVelocity){
   if(ChordMode)return;
   if(input.SelectedNote<0){velocityDarkUntil=clock.ElapsedMilliseconds+200;return;}
   input.SetMode(false,!input.Sixteen);return;
  }
  if(command==MikroTransport.Mute && !MuteAvailable || command==MikroTransport.Solo && !mixAvailable)return;
  midi.Transport(command);
 }
 public static int StripPitch(int raw){return MidiExpression.StripPitch(raw);}
 void Latch(long[] flashes,int index){flashTimer.Start();flashes[index]=clock.ElapsedMilliseconds+50;}
 bool FlashesActive(long now){
  if(!active)return false;
  if(ArpMode && repeat.HasHeldNotes || !generatedFlashes.IsEmpty)return true;
  for(int i=0;i<128;i++)if(flashUntil[i]>now || playbackFlashUntil[i]>now)return true;
  for(int i=0;i<16;i++)if(padFlashUntil[i]>now || editFlash[i]>now)return true;
  return false;
 }
 void ClearPlayback(){Array.Clear(playbackFlashUntil,0,playbackFlashUntil.Length);}
 public bool Feed(string controllerPath,byte[] report){
  TrackReleasedPads(report);
  if(standby){if(controllerPath==path){
   if(report.Length>=5&&report[0]==1&&(report[1]&1)!=0&&(report[4]&2)!=0){modeChanged=true;Pause(true);log("Standby paused after MIDI-mode shortcut");}
   else{standbyInput.Feed(report);RenderStandbyPanel();}
  }return false;}
  if(basic!=null){
   if(basicActive&&LeaseAllowed&&path==controllerPath){if(report.Length>=5&&report[0]==1&&(report[1]&1)!=0&&(report[4]&2)!=0){modeChanged=true;Pause(true);log("Basic paused after MIDI-mode shortcut");}else try{basic.Feed(report);RenderBasicPanel();}catch(Exception ex){profileError=ex.Message;Pause(true);log("Basic input stopped: "+ex.Message);}return true;}
   if(!active)return true;
  }
  if(!LiveScriptConnected)return false;
  if(InputAllowed && path==controllerPath){
   if(report.Length>=5 && report[0]==1 && (report[1]&1)!=0 && (report[4]&2)!=0){modeChanged=true;Pause(true);log("Ableton paused after MIDI-mode shortcut");}
   else try{input.Feed(report);RenderPanel();}catch(Exception ex){error=ex.Message;Pause(true);log("Ableton input stopped: "+error);}
  }
  return true;
 }
 public void Pause(bool clear){
  EndIdentification();scriptLink.Reply(socket,clock.ElapsedMilliseconds,false);
  try{if(ni!=null)ni.Reset();}finally{Deactivate(clear && ni==null);}
 }
 public void CancelPhysicalInput(){
  if(basicActive)basic.CancelPhysicalInput();
  standbyInput.CancelHeldNotes();
  try{input.CancelHeldNotes();}finally{try{repeat.ReleaseHeldNotes();}finally{aftertouch.Clear();}}
 }
 void Deactivate(bool clear){
  instrumentBrowser.Cancel();
  standbyActive=false;
  if(active&&basic!=null)handoverPads|=input.HeldPadMask;
  if(basicActive)DeactivateBasic();
  startupUntil=0;flashTimer.Stop();Array.Clear(editFlash,0,16);
  bool wasActive=active;active=false;
  ResetRepeat();
  stripPosition=modPosition=0;browserKeys.NewSession();
  bool hadShift=input.Shift;input.Reset();try{if(hadShift && midi.Ready)midi.Modifier(false);midi.ReleaseAll();}catch(Exception ex){log("Ableton note release: "+ex.Message);}
  Array.Clear(padFlashUntil,0,padFlashUntil.Length);
  Array.Clear(flashUntil,0,flashUntil.Length);
  ClearPlayback();
  externalInputs.Pause();
  lock(panelGate){panelGeneration++;pending=null;if(clear && (owned || wasActive) && path!=null){var blank=new byte[81];blank[0]=0x80;QueuePanel(path,blank);}owned=false;}
  lastFrame=null;
 }
 public void ResetState(){
  stateAt=niOwnerAt=-10000;
  int drained=0;byte[] data;IPEndPoint sender;
  while(drained++<256 && TryReceiveFeedback(out data,out sender)){}
 }
 public void Resume(){if(disposed)return;ResumeProfiles();modeChanged=false;midiConnection.Resume(clock.ElapsedMilliseconds);ResetState();}
 public void Dispose(){
  if(disposed)return;
  disposed=true;
  lock(panelGate){panelGeneration++;pending=null;}
  var errors=new List<Exception>();
  Action<string,Action> cleanup=(name,action)=>{try{action();}catch(Exception ex){errors.Add(new InvalidOperationException(name+": "+ex.Message,ex));}};
  cleanup("Pause",()=>Pause(true));
  cleanup("Panel output",()=>{Task task;lock(panelGate){task=panelTask;}if(task!=null && !task.Wait(1500))throw new TimeoutException("Panel output did not finish");});
  if(ni!=null)cleanup("NI ownership",ni.Dispose);
  if(basic!=null)cleanup("Basic playing",basic.Dispose);
  if(midiAutosave!=null)cleanup("MIDI autosave",midiAutosave.Dispose);
  if(clockInput!=null)cleanup("MIDI clock input",clockInput.Dispose);
  cleanup("Note Repeat",repeat.Dispose);
  cleanup("MIDI activity inputs",externalInputs.Dispose);
  cleanup("Browser",browserKeys.Dispose);
  cleanup("Instrument browser",instrumentBrowser.Dispose);
  cleanup("Flash timer",flashTimer.Dispose);
  cleanup("UDP socket",socket.Close);
  cleanup("MIDI port",midi.Dispose);
  if(errors.Count>0)throw new AggregateException("Ableton cleanup failed: "+string.Join("; ",errors.ConvertAll(error=>error.Message).ToArray()),errors);
 }
}
