using System;
using System.Reflection;
using System.Threading;
using Apeiron.GlobalMute;
class Verify {
 static Type link=typeof(VoiceState).Assembly.GetType("Apeiron.GlobalMute.ObsLink");
 static int Status(object c){return (int)link.GetField("Status").GetValue(c);}
 static void Wait(object c,int n){
  for(int i=0;i<250;i++){if(Status(c)==n)return;Thread.Sleep(20);}
  throw new Exception("expected "+n+" got "+Status(c)+" "+link.GetField("Detail").GetValue(c));
 }
 static volatile bool physical;
 static void Signal(object c,bool down,bool can,bool cancel){
  physical=down;
  link.GetMethod("Signal").Invoke(c,new object[]{down,can,cancel});
 }
 static void Assert(bool condition){if(!condition)throw new Exception("Unexpected state");}
 static IDisposable Open(string src,string pw="testpw"){
  return (IDisposable)Activator.CreateInstance(link,new object[]{"127.0.0.1",18455,pw,src,VoiceMode.Stream,192});
 }
 static void Main(){
  using(var c=Open("Mic","incorrect")) Wait(c,5);
  using(var c=Open("")) {Wait(c,1);Assert(Array.IndexOf((string[])link.GetField("Sources").GetValue(c),"Микрофон Ё")>=0);}
  using(var c=Open("Gone")) Wait(c,6);
  using(var c=Open("Invalid")) {Wait(c,6);Assert(link.GetField("Detail").GetValue(c).ToString().Contains("604"));}
  Console.WriteLine("PASS challenge, incorrect password, discovery, missing source, OBS error code");
  using(var c=Open("Mic")){
   Wait(c,2);Thread.Sleep(90);
   link.GetField("Physical",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,new Func<int,bool>(k=>physical));
   Signal(c,false,true,false);
   Action flip=()=>link.GetMethod("Switch").Invoke(c,null);
   link.GetMethod("Meter").Invoke(c,new object[]{true});flip();Wait(c,3);Thread.Sleep(150);
   Assert((float)link.GetField("Peak").GetValue(c)==0.5f);
   Signal(c,true,true,false);Thread.Sleep(80);Signal(c,false,true,false);Thread.Sleep(80);Assert(Status(c)==3);
   flip();Wait(c,2);Signal(c,true,true,false);Wait(c,3);flip();Signal(c,false,true,false);Wait(c,2);
   Thread.Sleep(80);flip();Wait(c,3);
   Signal(c,false,false,true);Wait(c,2);
   link.GetMethod("Meter").Invoke(c,new object[]{false});Thread.Sleep(160);
   Assert((float)link.GetField("Peak").GetValue(c)<0);
   Console.WriteLine("PASS OBS toggle, hold, gate, meter and subscription changes");
  }
  foreach(string src in new[]{"Микрофон Ё","Drop"}){
   using(var c=Open(src)){
    Wait(c,2);Thread.Sleep(70);
    physical=false;
    var test=link.GetField("Testing");
    test.SetValue(c,true);
    link.GetMethod("Signal").Invoke(c,new object[]{true,true,false});
    if(src=="Drop"){Wait(c,4);test.SetValue(c,false);Signal(c,false,true,false);Wait(c,2);}
    else{
     Wait(c,3);test.SetValue(c,false);Signal(c,false,true,false);Wait(c,2);
     Thread.Sleep(80); Assert((int)link.GetField("Confirmed").GetValue(c)>=3);
    }
   }
  }
  Console.WriteLine("PASS button (no keyboard), Cyrillic name, loss and reconnect muted");

  foreach(VoiceMode m in Enum.GetValues(typeof(VoiceMode)))
  foreach(bool initial in new[]{true,false}){
    var s=new VoiceState{Mode=m};s.Connected(initial);
    if(m==VoiceMode.Stream)s.Observe(true);
    s.Press(true);
    if(m==VoiceMode.Monitor)Assert(!s.Desired.HasValue);
    else Assert(s.Desired==(m==VoiceMode.Stream?false:m==VoiceMode.Quiet?true:!initial));
    s.Release(true);
    if(m==VoiceMode.Stream)Assert(s.Desired==true);
    if(m==VoiceMode.Invert||m==VoiceMode.Quiet)Assert(s.Desired==initial);
    s.Connected(true);s.Press(false);Assert(s.Desired!=false);
  }
  var v=new VoiceState{Mode=VoiceMode.Stream};
  v.Connected(true);v.Press(true);v.Observe(false);v.Observe(true);Assert(!v.Held&&v.Desired==true);
  Console.WriteLine("PASS modes, release, manual mute and Windows guard");
  foreach(VoiceMode m in Enum.GetValues(typeof(VoiceMode))){
   using(var c=(IDisposable)Activator.CreateInstance(link,new object[]{"127.0.0.1",18455,"testpw","Mic",m,192})){
    link.GetField("Physical",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,new Func<int,bool>(k=>physical));
    int idle=m==VoiceMode.Stream?2:3;
    Wait(c,idle);Thread.Sleep(80);
    Signal(c,true,true,false);Wait(c,m==VoiceMode.Monitor?3:5-idle);
    Signal(c,false,true,false);Wait(c,m==VoiceMode.Toggle?2:idle);
    if(m==VoiceMode.Stream){
     Signal(c,true,false,false);Thread.Sleep(100);Wait(c,2);
     Signal(c,false,true,false);Signal(c,true,true,false);Wait(c,3);
     Signal(c,true,false,true);Wait(c,2);
    }
    Console.WriteLine("PASS WebSocket "+m);
   }
  }
 }
}
