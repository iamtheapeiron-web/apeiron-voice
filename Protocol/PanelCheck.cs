using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using Apeiron.GlobalMute;
class PanelCheck{
 static MainForm f;
 static BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Field(string s){return typeof(MainForm).GetField(s,flags).GetValue(f);}
 static Button Btn(string n,string b){object c=Field(n);return (Button)c.GetType().GetField(b).GetValue(c);}
 static void Check(bool ok){if(!ok)throw new Exception("Panel assertion failed");}
 static void Paint(){typeof(MainForm).GetMethod("PaintTiles",flags).Invoke(f,null);}
 [STAThread]static void Main(){
 Application.EnableVisualStyles();
 var cfg=new Settings{ActionObs=3,KeyObs=49,Port=18455};
 f=new MainForm(cfg,false,"");
 var tabs=(TabControl)Field("pages");
 var host=new Form{ClientSize=new Size(860,570)};
 host.Controls.Add(tabs);host.Show();Application.DoEvents();
 typeof(MainForm).GetField("ReadIndicator",flags).SetValue(f,new Func<int,bool>(k=>k==192));
 foreach(int mode in new[]{3,0,1,2,4}){
 ((ComboBox)Field("mode")).SelectedIndex=mode;
 Paint();Check(cfg.DiscordIndicatorKey==192&&Btn("discord","state").Text.Contains(Ui.LanguageCode=="RU"?"нажата":"down"));
 Check(!Btn("discord","first").Text.Contains("OBS"));
 }
 Console.WriteLine("PASS Discord indicator independent of all five OBS modes");
 ((ComboBox)Field("mode")).SelectedIndex=1;
 foreach(int expected in new[]{5,1,2,2}){
 ((TextBox)Field("secret")).Text=expected==5?"":"testpw";
 var combo=(ComboBox)Field("source");combo.Items.Clear();
 if(expected==2){combo.Items.Add("Mic");combo.SelectedIndex=0;}
 Btn("obsCard",expected==1?"state":"power").PerformClick();
 var o=Field("obs");Check(o!=null&&tabs.SelectedIndex==0);
 for(int i=0;i<250&&(int)o.GetType().GetField("Status").GetValue(o)!=expected;i++)System.Threading.Thread.Sleep(20);
 Paint();Check((int)o.GetType().GetField("Status").GetValue(o)==expected&&tabs.SelectedIndex==0);
 Console.WriteLine("PASS stayed on dashboard "+expected+" "+Btn("obsCard","state").Text);
 Btn("obsCard","power").PerformClick();Check(Field("obs")==null&&tabs.SelectedIndex==0);
 }
 Environment.Exit(0);
 }
}
