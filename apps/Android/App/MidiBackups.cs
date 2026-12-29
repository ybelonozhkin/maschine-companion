using System;
using System.Collections.Generic;
using System.IO;
using Android.Content;
using Android.Net;
using Android.Provider;
using Uri=Android.Net.Uri;

namespace DeluxeMikroManager.AndroidApp;

// Private atomic MIDI backups are mirrored to this app's own public Downloads rows.
sealed class MidiBackups {
 const string Folder="Download/Deluxe Mikro Manager/MIDI Autosave/";
 readonly Context context;readonly Action<string> log;
 readonly HashSet<string> pending=new();
 readonly object publishGate=new();
 readonly ISharedPreferences published;
 bool recovered;
 long latestStamp;
 public string LatestUri {get;private set;}="";
 public string Error {get;private set;}="";
 public MidiBackups(Context owner,Action<string> logger){
  context=owner;log=logger;published=owner.GetSharedPreferences("publishedMidi",FileCreationMode.Private);
 }
 public void Enqueue(string file){lock(pending)pending.Add(file);}
 public void Publish(string directory){
  lock(publishGate){
   if(!recovered){
    try{
     if(Directory.Exists(directory))foreach(string file in Directory.EnumerateFiles(directory,"*.mid"))Enqueue(file);
     recovered=true;
    }catch(Exception failure){Report(failure);return;}
   }
   string[] files;
   lock(pending){
    if(pending.Count==0)return;
    files=new string[pending.Count];pending.CopyTo(files);pending.Clear();
   }
   bool failed=false;
   foreach(string file in files){
    try{PublishFile(file);}
    catch(Exception failure){failed=true;Enqueue(file);Report(failure);}
   }
   if(!failed)Error="";
  }
 }
 void Report(Exception error){
  if(Error!=error.Message){Error=error.Message;log("MIDI Downloads: "+Error);}
 }
 void PublishFile(string file){
    var info=new FileInfo(file);if(!info.Exists)return;
    long stamp=info.LastWriteTimeUtc.Ticks;
    var resolver=context.ContentResolver;string name=info.Name;Uri uri=null;
    using(var cursor=resolver.Query(MediaStore.Downloads.ExternalContentUri,new[]{"_id"},"_display_name=? AND relative_path=? AND owner_package_name=?",new[]{name,Folder,context.PackageName},null)){
     try{if(cursor!=null&&cursor.MoveToFirst())uri=ContentUris.WithAppendedId(MediaStore.Downloads.ExternalContentUri,cursor.GetLong(0));}finally{cursor?.Close();}
    }
    if(uri!=null&&published.GetLong(name,-1)==stamp){Remember(uri,stamp);return;}
    var values=new ContentValues();values.Put("is_pending",1);
    if(uri==null){values.Put("_display_name",name);values.Put("mime_type","audio/midi");values.Put("relative_path",Folder);uri=resolver.Insert(MediaStore.Downloads.ExternalContentUri,values)??throw new IOException("Downloads provider rejected the MIDI file");}
    else resolver.Update(uri,values,null,null);
    using(var source=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
    using(var output=resolver.OpenOutputStream(uri,"wt")){if(output==null)throw new IOException("Cannot write MIDI to Downloads");source.CopyTo(output);}
    values.Clear();values.Put("is_pending",0);
    if(resolver.Update(uri,values,null,null)!=1)throw new IOException("Downloads provider did not publish the MIDI file");
    published.Edit().PutLong(name,stamp).Apply();
    Remember(uri,stamp);
 }
 void Remember(Uri uri,long stamp){
  if(stamp>=latestStamp){latestStamp=stamp;LatestUri=uri.ToString();}
 }
}
