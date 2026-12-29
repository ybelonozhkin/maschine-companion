using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static class TrayMenuTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static ToolStripMenuItem Item(ContextMenuStrip menu,string name){return (ToolStripMenuItem)menu.Items[name];}
 static int Depth(ToolStripItem item){var group=item as ToolStripMenuItem;return group==null||group.DropDownItems.Count==0?1:1+group.DropDownItems.Cast<ToolStripItem>().Max(Depth);}
 public static void Verify(Companion app,string snapshot){
  var menu=app.TrayMenu;
  var groups=menu.Items.OfType<ToolStripMenuItem>().Where(i=>i.DropDownItems.Count>0).Select(i=>i.Text).ToArray();
  Check(groups.SequenceEqual(new[]{"Controller","MIDI","Step sequencer","Help"}),"Tray groups are missing or out of order");
  Check(!Item(menu,"TraySettings").HasDropDownItems,"Settings must directly open the Settings page");
  Check(Item(menu,"TrayStandby").Text=="Controller standby"&&Item(menu,"TrayPause").Text=="Pause manager","Stable checkbox labels are missing");
  Check(!menu.Items.OfType<ToolStripMenuItem>().Any(i=>i.Text=="Basic mode"||i.Text=="Live control surface"),"Internal profiles must not appear as user modes");
  Check(!menu.Items.ContainsKey("TrayOpen")&&!menu.Items.ContainsKey("TrayStatus")&&!menu.Items.ContainsKey("TrayTimedPause"),"Tray must not repeat modes, window entry points or expose timed pause");
  Check(menu.Items.Cast<ToolStripItem>().Max(Depth)<=3,"Tray commands need more than two submenu levels");
  Check(Item(menu,"TrayMidi").DropDownItems.OfType<ToolStripMenuItem>().Single(i=>i.Text=="External input").HasDropDownItems,"External MIDI input must expose a submenu before discovery");
  Check(menu.Items[0].Name=="TraySettings"&&menu.Items[menu.Items.Count-1].Name=="TrayQuit","Settings and Quit must stay easy to find");
  var step=Item(menu,"TrayStep");Check(step.DropDownItems.OfType<ToolStripMenuItem>().Single(i=>i.Text=="MIDI pattern backups").Enabled,"Recordings folder must stay reachable without a controller");
  app.UpdateTrayPause(false,true);Check(Item(menu,"TrayPause").Available&&!Item(menu,"TrayPause").Checked&&Item(menu,"TrayRetryMidi").Available,"MIDI retry must not replace or check Pause manager");
  Item(menu,"TrayPause").PerformClick();Check(Item(menu,"TrayPause").Checked&&Item(menu,"TrayPause").Text=="Pause manager","Tray pause must remain in place with its label");
  bool standby=Item(menu,"TrayStandby").Checked;Item(menu,"TrayStandby").PerformClick();Check(Item(menu,"TrayPause").Checked&&Item(menu,"TrayStandby").Checked!=standby,"Standby must not clear manager pause");
  Item(menu,"TrayStandby").PerformClick();Item(menu,"TrayPause").PerformClick();Check(!Item(menu,"TrayPause").Checked,"Tray pause checkbox did not resume");
  Check(!menu.Items.ContainsKey("TrayResume"),"Separate Resume entry must be removed");
  Check(!menu.Items.Cast<ToolStripItem>().Any(item=>item.Name=="TrayLanguage"),"Language selection belongs in the app");

 }
 static void Save(Control menu,string file){using(var bitmap=new Bitmap(menu.Width,menu.Height)){menu.DrawToBitmap(bitmap,new Rectangle(Point.Empty,menu.Size));bitmap.Save(file);}}
}
