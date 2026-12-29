using System;
using System.Diagnostics;

// The coordinator owns adapters returned by this factory. Hosts serialize Tick,
// Feed, commands and refresh callbacks; music and physical output use workers.
// MIDI output must be thread-safe. NativeApplicationRunning, WritePanel and
// RenderScreen can run on the panel worker and must not assume a UI thread.
public abstract class LivePlatform {
 public abstract LiveMidiOutput CreateMidiOutput();
 public abstract ILiveRefreshTimer CreateRefreshTimer(Action refresh,int intervalMilliseconds);
 public abstract NoteRepeat CreateNoteRepeat(Action<int,int,bool> notes,Action<string> log,Func<double> now);
 public abstract BasicController CreateBasicController(BasicClock clock,Action<int,int,bool> notes,Action<int> pitch,Action<int> modulation,Action<string> log,int fixedVelocity,Func<double> now,Action<int,int> polyPressure,Action<int> channelPressure);
 public abstract ILiveClockInput CreateClockInput(Action<uint> receive);
 public abstract ILiveActivityInputs CreateActivityInputs(string names,Action<string> log);
 public virtual ILiveBrowserOutput CreateBrowserOutput(Func<bool> ready,Action<string> log){return new DisabledLiveBrowserOutput();}
 public virtual IInstrumentBrowserControls CreateInstrumentBrowser(Action<string> log){return new DisabledInstrumentBrowser();}
 public abstract INiOwnership CreateOwnership(Action<string> log,Func<bool> panelIdle);
 public abstract bool NativeApplicationRunning();
 public abstract void WritePanel(string path,byte[] report);
 public abstract byte[][] RenderScreen(string text);
}

public abstract class LiveMidiOutput : LiveMidiCommands,IDisposable {
 public abstract bool Ready {get;}
 public abstract int Channel {get;set;}
 public abstract void Create();
 public abstract bool TryOpen();
 public abstract void Note(int note,int velocity,bool down);
 public abstract void PolyPressure(int note,int value);
 public abstract void ChannelPressure(int value);
 public abstract void ResetAftertouch();
 public abstract void PitchBend(int value);
 public abstract void Modulation(int value);
 public abstract void ResetExpression();
 public abstract void ReleaseAll();
 public abstract void Dispose();
}

public interface ILiveRefreshTimer : IDisposable {
 bool Enabled {get;}
 void Start();
 void Stop();
}
public interface ILiveClockInput : IDisposable {
 void Tick(long now,string name,bool enabled);
 // Release the current endpoint, keeping this adapter usable for later Tick.
 void Stop();
}
public interface ILiveActivityInputs : IDisposable {
 void Tick(long now);
 int[] Drain();
 void Pause();
}
public interface ILiveBrowserOutput : IDisposable {
 bool Enabled {get;set;}
 bool Favorite {get;}
 void Post(int command);
 void NewSession();
 bool TryResult(out int result);
}
sealed class DisabledLiveBrowserOutput : ILiveBrowserOutput {
 public bool Enabled {get{return false;}set{}}
 public bool Favorite {get{return false;}}
 public void Post(int command){}
 public void NewSession(){}
 public bool TryResult(out int result){result=0;return false;}
 public void Dispose(){}
}

public interface ILiveTime {
 long ElapsedMilliseconds {get;}
 // Same monotonic epoch as the local Remote Script, used for MR2 sample age.
 double TimestampSeconds {get;}
}
sealed class StopwatchLiveTime : ILiveTime {
 readonly Stopwatch elapsed=Stopwatch.StartNew();
 public long ElapsedMilliseconds {get{return elapsed.ElapsedMilliseconds;}}
 public double TimestampSeconds {get{return Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;}}
}
