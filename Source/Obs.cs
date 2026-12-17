using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Apeiron.GlobalMute {
 public enum VoiceMode { Monitor, Stream, Toggle, Invert, Quiet }
 // Only the connection worker changes the confirmed state.
 public sealed class VoiceState {
    public VoiceMode Mode;
    public bool? Muted, Desired;
    public bool Held, Blocked;
    bool original;
    public bool Pinned;
    public void Switch(bool allowed){
        if(!Muted.HasValue || Held || Mode==VoiceMode.Monitor || (Muted.Value && !allowed))return;
        Pinned=Mode==VoiceMode.Stream && Muted.Value;
        Desired=!Muted.Value;
    }
    public void Connected(bool muted) {
        Pinned=false; Muted=muted; Held=false; Blocked=false;
        Desired=Mode==VoiceMode.Stream ? (bool?)true : null;
    }
    public void Press(bool allowed) {
        if (Pinned || !Muted.HasValue || Held || Mode==VoiceMode.Monitor) return;
        original=Muted.Value;
        bool target=Mode==VoiceMode.Stream ? false : Mode==VoiceMode.Quiet ? true : !original;
        if(!target && !allowed) { Blocked=true; return; }
        Blocked=false;
        Held=Mode!=VoiceMode.Toggle;
        Desired=target;
    }
    public void Release(bool allowed) {
        if (Held) Desired=Mode==VoiceMode.Stream || original || !allowed;
        Held=false;
    }
    public void Observe(bool muted) {
        Muted=muted;
        if (muted && Held && Desired==false) { Held=false; Desired=true; }
        if(muted)Pinned=false;
        if(Mode==VoiceMode.Stream && !Held && !Pinned) Desired=true;
        else if(!Held) Desired=null;
    }
    public void CloseGate() {
        Pinned=false;
        if(Held || Mode==VoiceMode.Stream || Desired==false) Desired=true;
        Held=false;
    }
 }
 internal sealed class ObsLink : IDisposable {
    readonly string host,password,input;
    readonly int port;
    readonly VoiceState state=new VoiceState();
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    readonly Thread worker;
    readonly object gate=new object();
    bool down,edge,release,urgent,toggle,subscribed;
    volatile bool meters;
    public volatile float Peak=-1;
    public volatile int PeakAt;
    public void Meter(bool on){if(meters!=on){meters=on;wake.Set();}}
    public void Switch(){
        lock(gate){if(armed && !down && !urgent && !stop){toggle=!toggle;wake.Set();}}
    }
    void Levels(Map data){
        try{
            foreach(Map item in (System.Collections.IEnumerable)data["inputs"]){
                if((string)item["inputName"]!=input)continue;
                float peak=0;
                foreach(System.Collections.IList channel in (System.Collections.IEnumerable)item["inputLevelsMul"])
                    if(channel.Count>1)peak=Math.Max(peak,Convert.ToSingle(channel[1]));
                Peak=peak;PeakAt=Environment.TickCount;return;
            }
        }catch{Peak=-1;}
    }
    volatile bool stop,allowed,armed;
    public volatile int Status; // 0 connecting, 1 selecting, 2 muted, 3 open, 4 retry, 5 auth, 6 missing
    public volatile string[] Sources=new string[0];
    public volatile string Detail="";
    public readonly VoiceMode Mode;
    public readonly int Key;
    public readonly string Target;
    int counter;
    ClientWebSocket socket;
    Task<Map> incoming;
    public ObsLink(string h,int p,string pw,string src,VoiceMode mode,int key) {
        host=h;port=p;password=pw;Target=input=src;Mode=state.Mode=mode;Key=key;
        worker=new Thread(Run){IsBackground=true,Name="OBS WebSocket"};
        worker.Start();
    }
    public void Signal(bool held,bool canOpen,bool cancel) {
        lock(gate) {
            bool changed=down!=held || allowed!=canOpen;
            if(cancel || (!canOpen && allowed)) {urgent=true;edge=false;}
            if(!held && down) {release=true;if(Mode!=VoiceMode.Toggle)edge=false;}
            if(held && !down && armed && !cancel)edge=true;
            allowed=canOpen;down=held;
            if(changed || urgent) wake.Set();
        }
    }
    public static string Auth(string pw,string salt,string challenge) {
        using(var h=SHA256.Create()) {
            string secret=Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(pw+salt)));
            return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(secret+challenge)));
        }
    }
    void Send(int op,object data) {
        var bytes=new ArraySegment<byte>(Encoding.UTF8.GetBytes(json.Serialize(new {op=op,d=data})));
        using(var ct=new CancellationTokenSource(1500))
            socket.SendAsync(bytes,WebSocketMessageType.Text,true,ct.Token).GetAwaiter().GetResult();
    }
    async Task<Map> Read(ClientWebSocket ws) {
        var buf=new byte[8192];
        using(var ms=new System.IO.MemoryStream()) {
            while(true) {
                var r=await ws.ReceiveAsync(new ArraySegment<byte>(buf),CancellationToken.None).ConfigureAwait(false);
                if(r.MessageType==WebSocketMessageType.Close) {
                    if((int?)r.CloseStatus==4009)throw new UnauthorizedAccessException();
                    throw new InvalidOperationException("Closed");
                }
                if(r.MessageType!=WebSocketMessageType.Text || ms.Length+r.Count>2097152)throw new FormatException();
                ms.Write(buf,0,r.Count);
                if(r.EndOfMessage)return new JavaScriptSerializer().Deserialize<Map>(Encoding.UTF8.GetString(ms.ToArray()));
            }
        }
    }
    Map Next(int timeout) {
        if(incoming==null)incoming=Read(socket);
        if(!incoming.IsCompleted && Task.WaitAny(new Task[]{incoming},timeout)<0)throw new TimeoutException();
        var m=incoming.GetAwaiter().GetResult();incoming=null;return m;
    }
    void Identify() {
        var hello=Next(3000);
        if((int)hello["op"]!=0)throw new FormatException();
        var h=(Map)hello["d"];
        var id=new Map{{"rpcVersion",1},{"eventSubscriptions",8}};
        if(h.ContainsKey("authentication") && h["authentication"]!=null) {
            var a=(Map)h["authentication"];
            id.Add("authentication",Auth(password,(string)a["salt"],(string)a["challenge"]));
        }
        Send(1,id);if((int)Next(3000)["op"]!=2)throw new UnauthorizedAccessException();
    }
    void Event(Map e) {
        var type=(string)e["eventType"];
        if(!e.ContainsKey("eventData"))return;
        var d=(Map)e["eventData"];
        if(type=="InputVolumeMeters"){if(meters)Levels(d);return;}
        if(!d.ContainsKey("inputName"))return;
        if((string)d["inputName"]==input && type=="InputMuteStateChanged" && armed) {
            state.Observe((bool)d["inputMuted"]);Publish();
        }
        if(type=="InputNameChanged" || type=="InputRemoved") {
            if((string)d["inputName"]==input || (d.ContainsKey("oldInputName") && (string)d["oldInputName"]==input))
                throw new InvalidOperationException("Input changed");
        }
    }
    Map Request(string type,object data) {
        string n=(++counter).ToString();
        Send(6,new {requestType=type,requestId=n,requestData=data});
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(;;) {
            int left=1800-(int)watch.ElapsedMilliseconds;
            if(left<=0)throw new TimeoutException();
            var m=Next(left);var d=(Map)m["d"];
            if((int)m["op"]==2)continue;
            if((int)m["op"]==5){Event(d);continue;}
            if((int)m["op"]!=7 || (string)d["requestId"]!=n)throw new FormatException();
            var result=(Map)d["requestStatus"];
            if(!(bool)result["result"]) {
                Detail=type+(result.ContainsKey("code")?" #"+result["code"]:"");
                throw new ArgumentException(type);
            }
            return d.ContainsKey("responseData")?(Map)d["responseData"]:null;
        }
    }
    bool Get(){return (bool)Request("GetInputMute",new {inputName=input})["inputMuted"];}
    void Set(bool value){Request("SetInputMute",new {inputName=input,inputMuted=value});}
    public volatile bool Pinned;
    void Publish(){Pinned=state.Pinned;Status=state.Muted==true?2:3;}
    void Apply() {
        if(!state.Desired.HasValue || state.Desired==state.Muted)return;
        bool mute=state.Desired.Value;
        lock(gate) {
            if(!mute && (!allowed || urgent || stop || (state.Held && (!down || !StillDown())))) {state.CloseGate();return;}
        }
        Set(mute);
        state.Muted=mute;
        if(!mute && (!allowed || stop || (Mode==VoiceMode.Stream && !state.Pinned && !StillDown()))) {
            state.CloseGate();Set(true);mute=true;
        }
        state.Observe(Get());
        if(mute && state.Muted!=true)throw new InvalidOperationException("Mute not confirmed");
        if(state.Muted==mute) { LastAction=mute?"off":"on"; Confirmed++; }
        else LastAction="changed";
        Publish();
    }
    internal Func<int,bool> Physical=ApeironGlobalInput.IsDown;
    public volatile bool Testing;
    public volatile string LastAction="";
    public volatile int Confirmed;
    bool StillDown(){return Testing || Physical(Key);}
    void Session() {
        using(var ct=new CancellationTokenSource(2700))
            socket.ConnectAsync(new UriBuilder("ws",host,port).Uri,ct.Token).GetAwaiter().GetResult();
        Identify();
        if(stop)return;
        var list=(System.Collections.IEnumerable)Request("GetInputList",new {})["inputs"];
        Sources=list.Cast<Map>().OrderBy(x=>x.ContainsKey("inputKind") && Convert.ToString(x["inputKind"]).Contains("input_capture")?0:1).ThenBy(x=>(string)x["inputName"]).Select(x=>(string)x["inputName"]).ToArray();
        if(String.IsNullOrEmpty(input) || !Sources.Contains(input)) {
            Status=String.IsNullOrEmpty(input)?1:6;
            while(!stop)wake.WaitOne(500);
            return;
        }
        state.Connected(Get());if(stop)return;Apply();Publish();
        lock(gate){Peak=-1;subscribed=false;armed=true;toggle=false;edge=false;release=false;urgent=false;}
        var clock=System.Diagnostics.Stopwatch.StartNew();
        while(!stop) {
            lock(gate) {
                if(urgent)state.CloseGate();
                else {
                    if(release)state.Release(allowed);
                    if(edge && (down || Mode==VoiceMode.Toggle))state.Press(allowed);
                    else if(toggle && !down && !release)state.Switch(allowed);
                }
                toggle=edge=release=urgent=false;
            }
            Apply();
            if(subscribed!=meters){
                subscribed=meters;Peak=-1;
                Send(3,new {eventSubscriptions=subscribed?65544:8});
            }
            if(incoming==null) {
                incoming=Read(socket);
                incoming.ContinueWith(delegate(Task<Map> t){try{wake.Set();}catch(ObjectDisposedException){}},TaskScheduler.Default);
            }
            if(incoming.IsCompleted) {
                var m=Next(1);if((int)m["op"]==5)Event((Map)m["d"]);continue;
            }
            if(clock.ElapsedMilliseconds>=5000) {state.Observe(Get());Publish();clock.Restart();continue;}
            wake.WaitOne(Math.Max(1,5000-(int)clock.ElapsedMilliseconds));
        }
        if(state.Held || Mode==VoiceMode.Stream){state.CloseGate();Apply();}
    }
    void Run() {
        while(!stop) {
            try {
                Status=0;Detail="";incoming=null;socket=new ClientWebSocket();Session();
            } catch(UnauthorizedAccessException){Status=5;return;}
              catch(Exception ex){if(Detail=="")Detail=ex.GetType().Name;Status=ex is ArgumentException?6:4;}
            finally {
                armed=false;
                if(socket!=null){
                    try { if(socket.State==WebSocketState.Open)socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure,"",CancellationToken.None).Wait(200); } catch {}
                    socket.Dispose();
                }
            }
            if(Status==6)return;
            for(int i=0;i<30&&!stop;i++) Thread.Sleep(100);
        }
    }
    public void Dispose(){stop=true;wake.Set();if(worker.Join(300))wake.Dispose();}
 }
}
