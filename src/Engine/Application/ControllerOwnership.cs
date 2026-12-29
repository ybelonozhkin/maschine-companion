using System;

public interface INiOwnership : IDisposable {
 bool Granted {get;} bool Busy {get;} string Status {get;}
 void Request(bool value,long revision);void Reset();
}
public interface INiDeviceIdentity {string Serial {get;}}
public interface INiOwnershipRecovery {bool RetryAvailable {get;}}
