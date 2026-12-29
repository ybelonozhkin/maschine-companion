using System;
using System.Diagnostics;
using System.IO;
using DeluxeMikroManager.WindowsShell;

static class ProductFeatureTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static void Main(){
  Check(!ProductFeatures.KompleteKontrol,"Experimental KK is outside the release feature set");
  bool enabled=WindowsLivePlatform.KompleteIntegrationEnabled,service=WindowsLivePlatform.KompleteServiceAvailable;
  try{
   WindowsLivePlatform.KompleteIntegrationEnabled=true;WindowsLivePlatform.KompleteServiceAvailable=true;
   Check(!WindowsLivePlatform.AllowKomplete,"Legacy and service flags cannot bypass release policy");
   using(var browser=new WindowsLivePlatform(()=>false).CreateInstrumentBrowser(_=>{})){
    browser.Enabled=true;browser.Tick(true,0);
    Check(browser is DisabledInstrumentBrowser&&!browser.Available&&!browser.Active,"Release factory creates the inert adapter");
    Check(!browser.Turn(1,false,false)&&!browser.Arrow(1,false),"Release adapter cannot emit browser input");
   }
  }finally{WindowsLivePlatform.KompleteIntegrationEnabled=enabled;WindowsLivePlatform.KompleteServiceAvailable=service;}
  string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MaschineCompanion.exe");
  using(var worker=Process.Start(new ProcessStartInfo(exe,"--kk-browser-worker"){UseShellExecute=false,CreateNoWindow=true})){
   if(!worker.WaitForExit(5000)){worker.Kill();throw new Exception("Disabled browser worker did not exit");}
   Check(worker.ExitCode==2,"Release binary rejects the obsolete worker command");
  }
  Console.WriteLine("PASS release feature policy: legacy flags, inert browser factory and disabled worker entry point");
 }
}
