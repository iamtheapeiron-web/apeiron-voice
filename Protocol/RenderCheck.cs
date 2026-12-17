using System;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using Apeiron.GlobalMute;
class Smoke {
 [STAThread]static void Main(){
 Application.EnableVisualStyles();
 var f=new MainForm(new Settings(),false,"");
 Console.WriteLine("constructed");
 var flags=BindingFlags.NonPublic|BindingFlags.Instance;
 var t=typeof(MainForm);
 var pages=(TabControl)t.GetField("pages",flags).GetValue(f);
 var host=new Form(){ClientSize=new Size(860,570)};
 host.Controls.Add(pages);host.Show();Application.DoEvents();
 t.GetMethod("ArrangeDashboard",flags).Invoke(f,null);
 foreach(string n in new[]{"winCard","obsCard","discord"}){
 var card=(Control)t.GetField(n,flags).GetValue(f);
 Console.WriteLine(card.Bounds);
 object[] data=n=="winCard"?new object[]{true,"Logitech G432 Gaming Headset","Микрофон включён",true,0.23f,"Переключить     F9","Удерживать     F10   ·   Инверсия",false}:
 n=="obsCard"?new object[]{true,"●  Микр/доп","Микрофон выключен",false,0f,"Переключить     Назначить","Удерживать     Ё   ·   Говорить",false}:
 new object[]{true,"Только индикатор клавиши","Ё   отпущена",null,-1f,"Push to Mute     Ё","Как настроить Discord?",false};
 card.GetType().GetMethod("View").Invoke(card,data);
 foreach(Control b in card.Controls){
 if(!(b is Button))continue;
 var paint=b.GetType().GetMethod("OnPaint",flags);
 using(var img=new Bitmap(b.Width,b.Height))
 using(var g=Graphics.FromImage(img)){
  g.Clear(Color.Magenta);
  paint.Invoke(b,new object[]{new PaintEventArgs(g,b.ClientRectangle)});
  using(var baseline=(Bitmap)img.Clone()){
    g.Clear(Color.Lime);
    paint.Invoke(b,new object[]{new PaintEventArgs(g,b.ClientRectangle)});
    for(int x=0;x<img.Width;x++)for(int y=0;y<img.Height;y++)
      if(img.GetPixel(x,y)!=baseline.GetPixel(x,y))throw new Exception("Stale pixels "+b.Text);
  }
 }
 }
 Console.WriteLine("PASS full repaint "+n);
 }
 var line=(Label)t.GetField("statusLine",flags).GetValue(f);
 line.Text="Чтобы говорить на стриме, удерживайте Ё. Звук Discord проверьте отдельно.";
 Application.DoEvents();
 var bm=new Bitmap(860,570);using(var g=Graphics.FromImage(bm))g.CopyFromScreen(pages.PointToScreen(Point.Empty),Point.Empty,bm.Size);bm.Save("../test-panel.png");
 using(var pic=new Bitmap(860,176))
 using(var g=Graphics.FromImage(pic)){
 g.Clear(Color.FromArgb(23,30,46));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 int i=0;
 string[] titles={"Только Windows","Удержание Ё","Включён тумблер","Нет связи с OBS","Оба выключены"};
 foreach(string cap in new[]{"WIN ON\nOBS OFF","WIN ON\nOBS ON","WIN ON\nOBS ON*","WIN ON\nOBS ?","WIN OFF\nOBS OFF"}){
  using(var item=new Bitmap(96,96))
  using(var gi=Graphics.FromImage(item))
  using(var mask=Ink.Box(0,0,96,96,19)){
    Ink.Badge(gi,cap,96);
    var saved=g.Save();g.TranslateTransform(38+172*i,20);g.SetClip(mask);g.DrawImageUnscaled(item,0,0);g.Restore(saved);
  }
  Ink.Text(g,titles[i],Color.White,15,172*i,120,172,36,false,true);i++;
 }
 pic.Save("../test-indicator.png");
 }
 using(var overlay=new ApeironOverlayForm()){
 foreach(int size in new[]{56,72,120,220})
 foreach(string cap in new[]{"WIN ?\nOBS ?","WIN ON\nOBS ON*","WIN OFF\nOBS OFF","WIN ON\nOBS OFF","WIN ON",""}){
 overlay.Size=new Size(size,size);overlay.Caption=cap;
 using(var img=new Bitmap(size,size))using(var g=Graphics.FromImage(img)){
 overlay.GetType().GetMethod("OnPaint",flags).Invoke(overlay,new object[]{new PaintEventArgs(g,overlay.ClientRectangle)});
 }
 }
 }
 Console.WriteLine("PASS 24 overlay paints");Environment.Exit(0);
 }
}
