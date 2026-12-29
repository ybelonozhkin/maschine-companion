using System;
using System.IO;
using System.Security;
using DeluxeMikroManager.WindowsShell;

static class AbletonLibraryDiscoveryTests {
 static void Require(bool value,string message){if(!value)throw new Exception(message);}
 static void Config(string root,string version,string xml){string folder=Path.Combine(root,"Live "+version,"Preferences");Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"Library.cfg"),xml);}
 public static void Main(){
  string root=Path.Combine(Path.GetTempPath(),"dmm-discovery-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  try{
   Require(!AbletonLibraryDiscovery.Find(root).Detected,"Empty machine reported Live");
   string parent=Path.Combine(root,"Libraries"),first=Path.Combine(parent,"First & Music"),second=Path.Combine(parent,"Second");Directory.CreateDirectory(first);Directory.CreateDirectory(second);
   Func<string,string> xml=name=>"<Root><UserLibrary><LibraryProject><ProjectPath Value=\""+SecurityElement.Escape(parent)+"\"/><ProjectName Value=\""+SecurityElement.Escape(name)+"\"/></LibraryProject></UserLibrary></Root>";
   Config(root,"12.3.1",xml("First & Music"));Config(root,"12.4.16",xml("Second"));Config(root,"11.9.9",xml("First & Music"));
   var found=AbletonLibraryDiscovery.Find(root);Require(found.Detected&&found.UserLibrary==second&&found.VersionName=="Live 12.4.16","Latest Live 12 library selection");
   Config(root,"12.5.0b1","<broken");found=AbletonLibraryDiscovery.Find(root);Require(found.UserLibrary==second,"Broken newer preferences prevent fallback");
   Config(root,"12.6.0",xml("Missing"));found=AbletonLibraryDiscovery.Find(root);Require(found.UserLibrary==second,"Missing library prevents fallback");
   Config(root,"12.7.0","<!DOCTYPE Root [<!ENTITY ext SYSTEM 'file:///missing'>]><Root>&ext;</Root>");Require(AbletonLibraryDiscovery.Find(root).UserLibrary==second,"External entity must not be resolved");
   Console.WriteLine("PASS Live library discovery: latest version, missing library, corrupt XML and external-entity rejection");
  }finally{Directory.Delete(root,true);}
 }
}
