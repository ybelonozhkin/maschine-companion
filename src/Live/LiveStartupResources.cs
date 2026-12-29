using System;
using System.Collections.Generic;

// Failed adapter/endpoint creation must not strand a previously started worker.
sealed class LiveStartupResources : IDisposable {
 readonly List<IDisposable> acquired=new List<IDisposable>();readonly Action<string> log;
 public LiveStartupResources(Action<string> logger){log=logger;}
 public T Own<T>(T resource) where T:class,IDisposable {
  if(resource==null)throw new InvalidOperationException("Live platform returned an empty adapter");
  acquired.Add(resource);return resource;
 }
 public void Commit(){acquired.Clear();}
 public void Dispose(){for(int i=acquired.Count-1;i>=0;i--)try{acquired[i].Dispose();}catch(Exception error){try{log("Live startup cleanup: "+error.Message);}catch{}}acquired.Clear();}
}
