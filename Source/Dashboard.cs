using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Apeiron.GlobalMute {
 public sealed partial class MainForm {
    readonly CoreAudio endpoint=new CoreAudio();
    double nextDash;
    TabPage home;
    TabControl pages;
    Card winCard,obsCard,discord;
    Label statusLine;
    bool ExtraActive(){return settings.ExtraOn && mode.SelectedIndex>0 && mode.SelectedIndex!=2;}
    string K(int k){return k==192?L("Ё","\u0060"):KeyName(k);}
    static Color C(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
    class MeterBar:Control {
        public int value=-1;
        public MeterBar(){DoubleBuffered=true;TabStop=false;}
        protected override void OnPaint(PaintEventArgs e){
            using(var dim=new SolidBrush(C(0x414b5d)))
            using(var lit=new SolidBrush(ForeColor)){
                float dx=Width/32f;
                for(int i=0;i<32;i++)e.Graphics.FillRectangle(i<value?lit:dim,i*dx,0,Math.Max(1,dx-3),Height);
            }
        }
    }
    class Face:Button{
        public Face(){
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Opaque,true);
            UseVisualStyleBackColor=false;
        }
        public Action<Graphics,Face> Draw;
        public bool hover;
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var saved=g.Save();
            try{Draw(g,this);}finally{g.Restore(saved);}
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),Color.White,BackColor);
        }
    }
    class Card:Panel{
        string title,info="";
        public Button power,gear,state,first,second;
        MeterBar meter;
        bool? position;
        Color accent,ground;
        bool active=true,held;
        int icon;
        static void Put(Control c,string s){if(c.Text!=s)c.Text=s;}
        public Card(string name,int fg,int bg){
            DoubleBuffered=true;ResizeRedraw=true;accent=C(fg);ground=C(bg);BackColor=C(0x0d131e);ForeColor=Color.White;
            Size=new Size(378,216);title=name;icon=name=="Discord"?3:name=="OBS Studio"?2:0;
            power=Make("");gear=Make("⚙");gear.AccessibleName=name+" "+L("Настройки","Settings");
            state=Make("");first=Make("");second=Make("");meter=new MeterBar();Controls.Add(meter);Arrange();
        }
        Button Make(string text){
            var b=new Face{FlatStyle=FlatStyle.Flat,Text=text,UseMnemonic=false,Cursor=Cursors.Hand,BackColor=C(0x191e2b),ForeColor=Color.White,Draw=DrawFace};
            b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
        }
        Color Tone{get{return active?accent:C(0xb9bfcb);}}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=Height/216f,w=Width/s;g.ScaleTransform(s,s);
            using(var path=Ink.Box(1,1,w-2,214,16))
            using(var fill=new LinearGradientBrush(new RectangleF(0,0,w,216),active?ground:C(0x252934),C(0x191e2b),38f))
            using(var edge=new Pen(Color.FromArgb(94,Tone))){
                g.FillPath(fill,path);g.DrawPath(edge,path);g.DrawLine(edge,18,163,w-18,163);
            }
            using(var tint=new SolidBrush(Color.FromArgb(32,Tone)))
            using(var box=Ink.Box(18,13,38,38,11))g.FillPath(tint,box);
            Ink.Icon(g,icon,Tone,26,21,22);
            Ink.Text(g,title,Color.White,17,64,8,w-158,25,true);
            Ink.Text(g,info,C(0xc0ccdd),12,64,32,w-148,21);
        }
        void DrawFace(Graphics g,Face b){
            // Each button paints its entire background, including margins and rounded corners.
            g.Clear(b.BackColor);
            if(Height<1 || Width<1 || b.Width<1 || b.Height<1)return;
            float s=Height/216f,w=b.Width/s,h=b.Height/s;g.ScaleTransform(s,s);
            using(var fill=new LinearGradientBrush(new RectangleF(-b.Left/s,-b.Top/s,Width/s,216),active?ground:C(0x252934),C(0x191e2b),38f)){
                g.FillRectangle(fill,0,0,w+1,h+1);
            }
            Color tone=Tone,ink=b.Enabled?C(0xeff4ff):C(0x949baa);
            if(b==gear){Ink.Icon(g,4,b.hover?Color.White:C(0xaebaca),4,7,21);return;}
            if(b==power){
                using(var bg=new SolidBrush(Color.FromArgb(b.hover?62:18,tone)))
                using(var edge=new Pen(Color.FromArgb(135,tone))){
                    g.FillEllipse(bg,1,1,w-2,h-2);g.DrawEllipse(edge,1,1,w-2,h-2);
                }
                Ink.Text(g,b.Text,tone,10,0,0,w,h,true,true);return;
            }
            bool down=b==second&&held;
            if(b==state||b.hover||down){
                using(var path=Ink.Box(0,0,w,h,9))
                using(var bg=new SolidBrush(b.hover||down?Color.FromArgb(38,tone):Color.FromArgb(94,C(0x090e16))))g.FillPath(bg,path);
            }
            if(b==state){
                if(!position.HasValue){Ink.Text(g,b.Text,tone,14,6,0,w-12,h,true,true);return;}
                bool on=position.Value;
                Ink.Icon(g,on?0:1,b.ForeColor,10,10,21);
                Ink.Text(g,b.Text,b.ForeColor,15,37,0,w-98,h,true);
                using(var track=Ink.Box(w-52,10,40,21,11))
                using(var bg=new SolidBrush(on?C(0x218666):C(0x52586b)))g.FillPath(bg,track);
                g.FillEllipse(Brushes.White,on?w-31:w-49,13,15,15);return;
            }
            string[] parts=b.Text.Split(new[]{"     "},StringSplitOptions.None);
            if(parts.Length<2){Ink.Text(g,b.Text,tone,14,3,0,w-6,h);return;}
            string[] pair=parts[1].Split(new[]{"   ·   "},StringSplitOptions.None);
            float key=Math.Max(46,Math.Min(125,17+8*pair[0].Length));
            using(var path=Ink.Box(w-key-2,5,key,26,6))
            using(var edge=new Pen(Color.FromArgb(125,tone)))
            using(var bg=new SolidBrush(down?tone:C(0x101723))){g.FillPath(bg,path);g.DrawPath(edge,path);}
            Ink.Text(g,pair[0],down?C(0x0b1021):tone,13,w-key-2,5,key,26,true,true);
            float limit=w-key-8;
            if(pair.Length>1){
                float n=Math.Min(96,16+8*pair[1].Length);
                using(var path=Ink.Box(limit-n,5,n,26,6))
                using(var bg=new SolidBrush(Color.FromArgb(32,tone)))g.FillPath(bg,path);
                Ink.Text(g,pair[1],tone,13,limit-n,5,n,26,false,true);limit-=n+5;
            }
            Ink.Text(g,parts[0],ink,14,2,0,limit-2,h);
        }
        protected override void OnResize(EventArgs e){base.OnResize(e);if(meter!=null)Arrange();}
        void Arrange(){
            float s=Height/216f;
            int m=(int)(18*s),w=Width-2*m;
            gear.SetBounds(Width-(int)(41*s),(int)(15*s),(int)(30*s),(int)(35*s));
            power.SetBounds(Width-(int)(82*s),(int)(13*s),(int)(39*s),(int)(39*s));
            state.SetBounds(m,(int)(61*s),w,(int)(41*s));
            meter.SetBounds(m,(int)(112*s),w,(int)(8*s));
            first.SetBounds(m,(int)(126*s),w,(int)(36*s));
            second.SetBounds(m,(int)(166*s),w,(int)(36*s));
        }
        public void View(bool enabled,string desc,string main,bool? on,float peak,string a,string b,bool pressed){
            if(active!=enabled||info!=desc){active=enabled;info=desc;Invalidate(true);}
            if(held!=pressed){held=pressed;second.Invalidate();}
            meter.ForeColor=Tone;meter.BackColor=active?ground:C(0x252934);Put(power,enabled?L("Выкл","Off"):L("Вкл","On"));
            if(position!=on){position=on;state.Invalidate();}
            Put(state,main);state.ForeColor=!enabled||on==null?Tone:on.Value?C(0x7ceabe):C(0xffaaa4);
            Put(first,a);Put(second,b);
            int bars=peak<0?-1:peak<=0?0:(int)Math.Min(32,Math.Max(0,32+12*Math.Log10(peak)));
            meter.Visible=bars>=0;
            if(meter.value!=bars){meter.value=bars;meter.Invalidate();}
        }
    }
    void BuildDashboard(TabControl tabs){
        pages=tabs;
        home=new TabPage(L("Панель","Dashboard")){BackColor=C(0x0d131e),AutoScroll=true};
        tabs.TabPages.Add(home);
        winCard=new Card(L("Глобальная","Windows"),0x76ecce,0x153632);
        obsCard=new Card("OBS Studio",0xc7b2ff,0x2b2547);
        discord=new Card("Discord",0x97c7ff,0x1a3051);
        statusLine=new Label{TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.White,BackColor=C(0x1b2639),UseMnemonic=false};
        home.Controls.AddRange(new Control[]{winCard,obsCard,discord,statusLine});
        home.Resize+=delegate{ArrangeDashboard();};
        home.Paint+=delegate(object sender,PaintEventArgs e){
            int x=winCard.Left+winCard.Width/2,y=(winCard.Bottom+obsCard.Top)/2;
            int l=obsCard.Left+obsCard.Width/2,r=discord.Left+discord.Width/2;
            if(y<=winCard.Bottom)return;
            using(var pen=new Pen(C(0x526178),1.5f)){
                e.Graphics.DrawLines(pen,new[]{new Point(l,obsCard.Top),new Point(l,y),new Point(r,y),new Point(r,discord.Top)});
                e.Graphics.DrawLine(pen,x,winCard.Bottom,x,y);
            }
            using(var brush=new SolidBrush(C(0x76ecce)))e.Graphics.FillEllipse(brush,x-3,y-3,6,6);
        };
        Shown+=delegate{ArrangeDashboard();PaintDashboard();};
        tabs.SelectedIndexChanged+=delegate{if(!initializing){ArrangeDashboard();PaintDashboard();}};
        winCard.gear.Click+=delegate{pages.SelectedIndex=1;};
        winCard.power.Click+=delegate{controller.ReleaseHold();settings.WinKeys=!settings.WinKeys;SyncInput();Render();UpdateStatus();PaintDashboard();};
        winCard.state.Click+=delegate{if(!controller.Ready)pages.SelectedIndex=1;else if(settings.WinKeys && toggleNow.Enabled){controller.Toggle();TickObs();Render();UpdateStatus();PaintDashboard();}};
        winCard.first.Click+=delegate{if(!settings.ToggleEnabled)pages.SelectedIndex=2;else AssignKey(false);};
        winCard.second.Click+=delegate{if(!settings.HoldEnabled)pages.SelectedIndex=2;else AssignKey(true);};
        obsCard.gear.Click+=delegate{pages.SelectedIndex=1;};
        obsCard.power.Click+=delegate{
            if(obs==null)OpenObs(false);
            else{autoObs.Checked=false;StopObs();}
            PaintDashboard();
        };
        obsCard.state.Click+=delegate{
            if(obs==null){OpenObs(false);PaintDashboard();return;}
            int st=obs.Status;
            if(st==1||st==5||st==6){pages.SelectedIndex=1;if(st==5)secret.Focus();else source.Focus();return;}
            if(st==4){OpenObs(false);PaintDashboard();return;}
            if(st==0||obs.Mode==VoiceMode.Monitor)return;
            if(Conflict(obsKey)){ResolveConflict();return;}
            TickObs();
            if(CanOpen()&&!input.Paused&&!previous&&!Conflict(obsKey)&&!disarm)obs.Switch();
            else footer.Text=L("Проверьте микрофон Windows и клавиши во вкладке «Микрофоны».","Check Windows and hotkeys in Microphones.");
        };
        obsCard.first.Click+=delegate{if(mode.SelectedIndex==2)ChangeObsKey();else if(mode.SelectedIndex==0)pages.SelectedIndex=1;else ExtraKey();};
        obsCard.second.Click+=delegate{if(mode.SelectedIndex==2||mode.SelectedIndex==0)pages.SelectedIndex=1;else if(Conflict(obsKey))ResolveConflict();else ChangeObsKey();};
        discord.power.Click+=delegate{settings.ShowLink=!settings.ShowLink;PaintDashboard();};
        discord.first.Click+=delegate{ChangeIndicatorKey();};
        discord.gear.Click+=delegate{ChangeIndicatorKey();};
        discord.state.Click+=delegate{settings.ShowLink=!settings.ShowLink;PaintDashboard();};discord.second.Click+=delegate{DiscordHelp();};
        Hint(winCard.power,L("Включить или отключить управление с клавиатуры. Звук не меняется.","Enable or disable Windows hotkeys. Mute is unchanged."));
        Hint(obsCard.power,L("Подключить или отключить OBS. При отключении проверьте микшер.","Connect or disconnect OBS. Check the mixer after disconnecting."));
        Hint(obsCard.first,L("Назначить клавишу переключения OBS","Assign OBS toggle"));
        Hint(discord.state,L("Включить или выключить индикатор клавиши","Toggle the key indicator"));
        Hint(discord.power,L("Показать или скрыть индикатор клавиши. Discord управляет звуком сам.","Show or hide the key indicator. Discord controls its own audio."));
        Hint(winCard.gear,L("Выбрать микрофон","Choose microphone"));Hint(obsCard.gear,L("Подключение и режим OBS","Connection and OBS mode"));
    }
    void ArrangeDashboard(){
        if(!home.Visible)return;
        float scale=Font.Height/15f;
        scale=Math.Max(scale*0.82f,Math.Min(scale,Math.Min((home.ClientSize.Height-4)/525f,(home.ClientSize.Width-6)/712f)));
        int h=(int)(216*scale),gap=(int)(14*scale);
        int w=Math.Max((int)(335*scale),Math.Min((int)(415*scale),(home.ClientSize.Width-3*gap)/2));
        int x=Math.Max(gap,(home.ClientSize.Width-2*w-gap)/2)+home.AutoScrollPosition.X,y=gap+home.AutoScrollPosition.Y;
        winCard.SetBounds(x+(w+gap)/2,y,w,h);
        obsCard.SetBounds(x,y+h+2*gap,w,h);discord.SetBounds(x+w+gap,y+h+2*gap,w,h);
        statusLine.SetBounds(x,y+2*h+3*gap,2*w+gap,(int)(34*scale));home.Invalidate();
    }
    void ResolveConflict(){
        if(settings.HoldEnabled&&settings.HoldKey==obsKey && MessageBox.Show(this,
            K(obsKey)+L(" уже меняет звук во всей системе. Оставить эту клавишу только для OBS и Discord?"," already controls Windows. Use it only for OBS and Discord?"),
            "OBS",MessageBoxButtons.YesNo)==DialogResult.Yes){
            holdEnabled.Checked=false;disarm=true;PaintDashboard();return;
        }
        pages.SelectedIndex=2;
    }
    internal Func<int,bool> ReadIndicator=ApeironGlobalInput.IsDown;
    int IndicatorKey(){
        if(settings.DiscordIndicatorKey<3||settings.DiscordIndicatorKey>254)
            settings.DiscordIndicatorKey=mode.SelectedIndex==1?obsKey:192;
        return settings.DiscordIndicatorKey;
    }
    void ChangeIndicatorKey(){
        EndTest();capturing=true;controller.ReleaseHold();ApeironGlobalInput.SetSuppressionBypass(true);
        try{
            int k=KeyCapture.Capture(this,L("Нажмите клавишу Push to Mute из Discord","Press your Discord Push to Mute key"));
            if(k<3)return;
            settings.DiscordIndicatorKey=k;settings.ShowLink=true;
            footer.Text=L("Индикатор отслеживает ","The indicator tracks ")+K(k)+L(". Назначьте эту клавишу в самом Discord.",". Assign this key in Discord.");
        }finally{capturing=false;ApeironGlobalInput.SetSuppressionBypass(false);SyncInput();PaintDashboard();}
    }
    void DiscordHelp(){
        MessageBox.Show(this,L("В Discord откройте настройки пользователя и выберите «Горячие клавиши». Выберите «Обратная рация». Укажите клавишу ","Open Discord user settings, then Keybinds. Add Push to Mute and assign ")+K(IndicatorKey())+L(". Включите голосовую активацию.\n\nЕсли вы уже назначили другую клавишу, укажите её на плитке Discord. Voice показывает только нажатие. Проверить, выключился ли звук, можно в самом Discord.",". Enable voice activity.\n\nIf you already use another key, select it on the Discord tile. Voice shows key presses only. Check your mute status in Discord."),"Discord");
    }
    void ExtraKey(){
        if(settings.ExtraOn){
            var answer=MessageBox.Show(this,L("Назначить другую клавишу? «Нет» отключит клавишу переключения OBS.","Assign a new key? No disables the OBS toggle key."),"OBS",MessageBoxButtons.YesNoCancel);
            if(answer==DialogResult.Cancel)return;
            if(answer==DialogResult.No){settings.ExtraOn=false;return;}
        }
        EndTest();if(obs!=null)obs.Signal(false,false,true);
        capturing=true;controller.ReleaseHold();ApeironGlobalInput.SetSuppressionBypass(true);
        try{
            int k=KeyCapture.Capture(this,L("Переключать OBS","Toggle OBS"));
            if(k<=0)return;
            if(k<3||k==obsKey||Conflict(k)){footer.Text=L("Клавиша занята. Выберите другую.","Key in use. Choose another.");return;}
            settings.ExtraKey=k;settings.ExtraOn=true;
        }finally{capturing=false;ApeironGlobalInput.SetSuppressionBypass(false);SyncInput();disarm=extraDown=true;}
    }
    string Mic(bool on){return on?L("Микрофон включён","Mic on"):L("Микрофон выключен","Mic off");}
    void PaintDashboard(){
        bool show=Visible&&home.Visible&&WindowState!=FormWindowState.Minimized;
        if(obs!=null)obs.Meter(show);
        if(!show)return;
        PaintTiles();
    }
    void PaintTiles(){
        string toggle=L("Переключить     ","Toggle     "),hold=L("Удерживать     ","Hold     "),off=L("Выкл","Off");
        bool win=CanOpen(),keys=settings.WinKeys;
        winCard.View(keys,controller.Ready?settings.DeviceName:L("Устройство не выбрано","Select a device"),
            !controller.Ready?L("Выбрать микрофон","Choose microphone"):Mic(win),controller.Ready?(bool?)win:null,
            !keys||!controller.Ready?-1:win?endpoint.Peak():0,
            toggle+(settings.ToggleEnabled?K(settings.ToggleKey):off),hold+(settings.HoldEnabled?K(settings.HoldKey):off)+L("   ·   Инверсия","   ·   Invert"),controller.HoldActive);
        winCard.first.Enabled=winCard.second.Enabled=keys;
        winCard.state.Enabled=keys||!controller.Ready;
        int st=obs==null?-1:obs.Status,m=mode.SelectedIndex;
        bool ready=st==2||st==3,conflict=m!=0&&Conflict(obsKey),pressed=settings.ShowLink&&!capturing&&ReadIndicator(IndicatorKey());
        string desc=ready?(st==3&&obs.Pinned?L("До выключения  ·  ","Latched  ·  "):"●  ")+obs.Target:st<0?L("Нет подключения","Offline"):st==0?L("Подключение…","Connecting…"):st==5?L("Проверьте пароль","Check password"):st==4?L("Нет связи с OBS","Connection lost"):L("Выберите микрофон","Choose input");
        string act=m==1?L("Говорить","Talk"):m==3?L("Инверсия","Invert"):L("Молчать","Mute");
        float peak=ready&&unchecked(Environment.TickCount-obs.PeakAt)<600?obs.Peak:-1;
        string action=st<0?L("Подключить OBS","Connect OBS"):st==0?L("Подключение…","Connecting…"):st==5?L("Ввести пароль","Enter password"):st==4?L("Повторить подключение","Retry connection"):L("Выбрать микрофон","Choose input");
        obsCard.state.Enabled=st!=0&&(!ready||m!=0);
        obsCard.View(obs!=null,desc,!ready?action:m==0?L("Наблюдение · ","Monitor · ")+(st==3?L("Вкл","On"):off):Mic(st==3),ready&&m!=0?(bool?)(st==3):null,
            st==2?0:peak,m==0?L("Только наблюдение","Monitor only"):toggle+(m==2?K(obsKey):ExtraActive()?K(settings.ExtraKey):L("Назначить","Assign")),
            m==2||m==0?L("Настроить удержание","Set up hold"):hold+K(obsKey)+"   ·   "+act,ready&&previous&&m!=2);
        discord.View(settings.ShowLink,L("Только индикатор клавиши","Key indicator only"),
            !settings.ShowLink?L("Индикатор выключен","Indicator off"):K(IndicatorKey())+(pressed?L("   нажата","   down"):L("   отпущена","   up")),null,-1,
            L("Клавиша индикатора     ","Indicator key     ")+K(IndicatorKey()),L("Как настроить Push to Mute?","How to set up Push to Mute?"),pressed);
        string note=input.Paused?L("Горячие клавиши на паузе","Hotkeys paused"):!controller.Ready?L("Выберите устройство на вкладке «Микрофоны».","Select a device in Microphones."):!win?L("Микрофон Windows выключен.","Windows mic is off."):conflict?L("Клавиша OBS занята в Windows. Нажмите на неё для замены.","OBS key in use. Click it to change."):!ready?(st<0?L("Нажмите «Подключить OBS». Параметры подключения открываются шестерёнкой.","Click Connect OBS. Use the gear for settings."):st==4?L("Проверьте, запущен ли сервер WebSocket в OBS.","Check the OBS WebSocket server."):desc):st==3&&obs.Pinned?L("OBS включён до следующего нажатия. Отпускание клавиши его не выключит.","OBS stays on until toggled off. Releasing the key will not mute it."):st==3?L("Микрофон в OBS включён. Проверьте Discord отдельно.","OBS mic on. Check Discord separately."):m==1?L("Чтобы говорить на стриме, удерживайте ","Hold to stream  ")+K(obsKey):L("Микрофон в OBS выключен.","OBS mic off.");
        if(ready&&m==1&&st==2&&win&&!conflict&&!input.Paused&&settings.ShowLink)note+=IndicatorKey()==obsKey?L(". Звук Discord проверьте отдельно.",". Check Discord separately."):L(". На индикаторе Discord выбрана другая клавиша.",". The Discord indicator uses another key.");
        if(statusLine.Text!=note)statusLine.Text=note;
    }
 }
}
