using System;
using System.Threading;
using System.Windows.Forms;

class ApplicationLifecycleTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void OnUiThread(Action test){
  Exception failure=null;
  var thread=new Thread(()=>{try{test();}catch(Exception ex){failure=ex;}}){IsBackground=true};
  thread.SetApartmentState(ApartmentState.STA);thread.Start();
  Check(thread.Join(5000),"closed window must not leave an empty message loop running");
  if(failure!=null)throw new Exception("application lifecycle failed",failure);
 }
 static void Main(){
  OnUiThread(()=>{using(var form=new Form()){form.Close();Check(form.IsDisposed,"startup close disposes the window");bool prepared=false;Companion.RunWindow(form,()=>{prepared=true;form.BeginInvoke(new Action(()=>{}));});Check(!prepared,"startup close must skip setup-window scheduling");}});
  OnUiThread(()=>{using(var form=new Form()){Companion.RunWindow(form,form.Close);Check(form.IsDisposed,"close during preparation must not start an empty message loop");}});
  OnUiThread(()=>{using(var form=new Form()){bool shown=false;form.Shown+=(s,e)=>{shown=true;form.BeginInvoke(new Action(form.Close));};Companion.RunWindow(form);Check(shown&&form.IsDisposed,"ordinary launch still pumps events and closes");}});
  Console.WriteLine("PASS close before message loop and ordinary application launch/exit");
 }
}
