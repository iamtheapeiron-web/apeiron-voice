using System;
using System.Drawing;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
namespace Apeiron.GlobalMute {
 public sealed partial class MainForm {
    ObsLink obs;
    Label obsStatus,tipObs,feedback;
    TextBox secret;
    ComboBox source,mode;
    NumericUpDown portBox;
    CheckBox remember,autoObs,badge;
    Button bind,connect,disconnect,testButton;
    FlowLayoutPanel login,more,actions;
    int obsKey;
    string[] loaded;
    bool disarm=true,cancelSent,testing,previous,building=true;
    double lastPress=-10;
    int baseline;
    bool pressedOnScreen, extraDown=true;
    static string L(string ru,string en){return Ui.LanguageCode=="RU"?ru:en;}
    static string LabelKey(int vk){return vk==192?"Ё / `":KeyName(vk);}
    private void BuildOBS(TableLayoutPanel page) {
        var box=Group(page,L("2    Микрофон OBS   ·   только для стрима и записи","2    OBS microphone   ·   stream and recording"));
        obsStatus=TextLabel("");obsStatus.Font=new Font(Font,FontStyle.Bold);Add(box,obsStatus);
        login=Flow();
        portBox=Number(1,65535,Math.Max(1,Math.Min(65535,settings.Port)),0,1);
        secret=new TextBox{Width=200,UseSystemPasswordChar=true};
        try {
            if(!String.IsNullOrEmpty(settings.Cipher))secret.Text=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(settings.Cipher),null,DataProtectionScope.CurrentUser));
        } catch {settings.Cipher="";}
        login.Controls.Add(new Label{Text=L("Пароль OBS","OBS password"),AutoSize=true,Margin=new Padding(0,6,6,0)});
        login.Controls.Add(secret);
        connect=Button(L("Подключить OBS","Connect OBS"),delegate {OpenObs(false);});
        login.Controls.Add(connect);Add(box,login);
        secret.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;OpenObs(false);}};
        source=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=540,Width=325};
        if(!String.IsNullOrEmpty(settings.SourceName)){source.Items.Add(settings.SourceName);source.SelectedIndex=0;}
        Row(box,L("Микрофон из микшера","Mixer input"),source);
        source.SelectionChangeCommitted+=delegate {if(!building)BeginInvoke((Action)delegate{OpenObs(false);});};
        mode=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=325};
        mode.Items.AddRange(new object[]{L("Только показывать состояние","Monitor only"),L("Говорить в эфир, пока держу кнопку","Hold to stream"),L("Включать и выключать нажатием","Press to toggle"),L("Менять состояние при удержании","Invert while held"),L("Выключать, пока держу кнопку","Hold to mute")});
        mode.SelectedIndex=Math.Max(0,Math.Min(4,settings.ActionObs));
        Row(box,L("Как работает клавиша","Key action"),mode);
        mode.SelectionChangeCommitted+=delegate {BeginInvoke((Action)RefreshMode);};
        obsKey=settings.KeyObs>2 && settings.KeyObs<255?settings.KeyObs:192;
        bind=Button("",ChangeObsKey);
        testButton=Button("",delegate{});
        testButton.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button!=MouseButtons.Left || obs==null || !testButton.Enabled)return;
            testing=true;obs.Testing=true;testButton.Capture=true;TickObs();UpdateObs();
        };
        testButton.MouseUp+=delegate { EndTest(); };
        testButton.MouseCaptureChanged+=delegate {if(!testButton.Capture)EndTest();};
        Deactivate+=delegate {EndTest();};
        actions=Flow();actions.Controls.Add(bind);actions.Controls.Add(testButton);Add(box,actions);
        feedback=TextLabel("");Add(box,feedback);
        tipObs=TextLabel("");Add(box,tipObs);
        var tools=Flow();
        tools.Controls.Add(Button(L("Параметры подключения","Connection options"),delegate{more.Visible=!more.Visible;}));
        disconnect=Button(L("Отключить OBS","Disconnect OBS"),delegate{autoObs.Checked=false;StopObs();});
        tools.Controls.Add(disconnect);Add(box,tools);
        more=Flow();more.Visible=false;
        remember=Check(L("Запомнить пароль","Remember password"),!String.IsNullOrEmpty(settings.Cipher));
        autoObs=Check(L("Подключать при запуске","Connect on startup"),settings.ConnectObs);
        badge=Check(L("Индикатор","Overlay"),settings.Badge);
        more.Controls.Add(new Label{Text=L("Порт","Port"),AutoSize=true,Margin=new Padding(0,6,4,0)});
        more.Controls.Add(portBox);more.Controls.Add(remember);more.Controls.Add(autoObs);more.Controls.Add(badge);
        Add(box,more);
        building=false;UpdateObs();
    }
    void RefreshMode(){
        EndTest();
        if(obs!=null && source.Text.Length>0 && obs.Status!=5 && obs.Status!=4)OpenObs(false);
        else UpdateObs();
    }
    void EndTest(){
        if(!testing)return;
        testing=false;
        if(obs!=null){obs.Testing=false;obs.Signal(false,CanOpen(),false);}
        disarm=true;
    }
    bool CanOpen(){return controller.Ready && controller.Muted==false;}
    void ChangeObsKey() {
        EndTest();
        if(obs!=null)obs.Signal(false,false,true);
        capturing=true;controller.ReleaseHold();ApeironGlobalInput.SetSuppressionBypass(true);
        try {
            int key=KeyCapture.Capture(this,L("Нажмите клавишу для OBS","Press a key for OBS"));
            if(key<=0)return;
            if(Conflict(key) || ExtraActive() && key==settings.ExtraKey || key==1 || key==2){
                footer.Text=L("Эта клавиша занята или служит для кликов. Выберите другую.","This key is reserved. Pick another.");return;}
            obsKey=key;RefreshMode();
        } finally {capturing=false;ApeironGlobalInput.SetSuppressionBypass(false);SyncInput();disarm=true;}
    }
    bool Conflict(int k) {
        return settings.WinKeys && (settings.ToggleEnabled && k==settings.ToggleKey || settings.HoldEnabled && k==settings.HoldKey) ||
            settings.BlockingShortcutEnabled && (k==settings.BlockingShortcutKey || k==settings.BlockingShortcutSecondKey ||
            BlockingShortcut.ConflictsWithAction(k,settings.BlockingShortcutKey,settings.BlockingShortcutModifiers,settings.BlockingShortcutSecondKey));
    }
    void PersistObs() {
        settings.Port=(int)portBox.Value;settings.SourceName=source.Text;
        settings.ActionObs=mode.SelectedIndex;settings.KeyObs=obsKey;
        settings.Badge=badge.Checked;settings.ConnectObs=autoObs.Checked;
        settings.Cipher=remember.Checked && secret.Text.Length>0?Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret.Text),null,DataProtectionScope.CurrentUser)):"";
    }
    void StopObs(){
        EndTest();
        if(obs!=null){var old=obs;obs=null;old.Dispose();}
        loaded=null;extraDown=true;disarm=true;previous=false;lastPress=-10;UpdateObs();
    }
    void OpenObs(bool discover) {
        string src=discover?"":source.Text;
        StopObs();
        obs=new ObsLink("127.0.0.1",(int)portBox.Value,secret.Text,src,src.Length==0?VoiceMode.Monitor:(VoiceMode)mode.SelectedIndex,obsKey);
        disarm=true;cancelSent=false;UpdateObs();
    }
    void TickObs() {
        if(obs==null || obs.Mode==VoiceMode.Monitor)return;
        bool physical=ApeironGlobalInput.IsDown(obs.Key);
        bool blocked=shuttingDown || restarting || capturing || administratorPromptOpen || controller.Placement || input.Paused || Conflict(obs.Key) || secret.Focused;
        bool ready=obs.Status==2 || obs.Status==3;
        bool canOpen=CanOpen();
        bool signal=physical || testing;
        if(blocked || !canOpen || !ready)disarm=true;
        else if(!signal)disarm=false;
        if(signal && !previous && ready && !secret.Focused){
            lastPress=watch.Elapsed.TotalSeconds;baseline=obs.Confirmed;pressedOnScreen=testing;
        }
        previous=signal;
        obs.Signal(!blocked && !disarm && signal,canOpen && !blocked,blocked && !cancelSent);
        cancelSent=blocked;
        bool pressed=ExtraActive() && ApeironGlobalInput.IsDown(settings.ExtraKey);
        if(pressed && !extraDown && ready && !disarm && !signal && !blocked && !Conflict(settings.ExtraKey) && settings.ExtraKey!=obsKey)obs.Switch();
        extraDown=pressed;
    }
    bool mActive(){return mode.SelectedIndex!=0;}
    void UpdateObs() {
        int st=obs==null?-1:obs.Status;
        bool ready=st==2||st==3;
        bool online=ready || st==1 || st==6;
        if(online && loaded!=obs.Sources && obs.Sources.Length>0 && !source.DroppedDown) {
            loaded=obs.Sources;string keep=source.Text;
            source.BeginUpdate();source.Items.Clear();source.Items.AddRange(loaded);
            source.SelectedIndex=source.Items.IndexOf(keep);source.EndUpdate();
        }
        login.Visible=!online;disconnect.Visible=obs!=null;
        source.Enabled=online && source.Items.Count>0;
        source.Parent.Visible=online || (source.Text!="" && st==-1);
        actions.Visible=online || st==-1;
        testButton.Visible=ready && mActive();

        connect.Enabled=st!=0;
        int m=mode.SelectedIndex;
        bind.Text=L("Клавиша OBS   ","OBS key   ")+LabelKey(obsKey)+L("    ·    Изменить","    ·    Change");
        bind.Enabled=m!=0;
        testButton.Text=m==2?L("Переключить OBS","Toggle OBS"):m==1?L("Удерживать для эфира","Hold to stream"):L("Удерживать для проверки","Hold to test");
        string t;
        switch(st) {
          case -1:t=L("В OBS включите сервер WebSocket в меню «Инструменты».","Enable WebSocket in OBS under Tools.");break;
          case 1:t=source.Items.Count==0?L("Нет источников. Добавьте микрофон в OBS и подключитесь снова.","No sources. Add an OBS input and reconnect."):L("Подключено. Выберите микрофон из списка ниже.","Connected. Select your microphone below.");break;
          case 2:t=L("OBS   ·   микрофон выключен","OBS   ·   muted");break;
          case 3:t=L("OBS   ·   микрофон включён","OBS   ·   unmuted");break;
          case 4:t=L("Нет связи. Проверьте OBS и порт ","Check OBS and port ")+portBox.Value+"  ·  "+obs.Detail;break;
          case 5:t=L("OBS отклонила пароль. Введите пароль WebSocket ещё раз.","OBS rejected the password. Enter the WebSocket password again.");break;
          case 6:t=L("Этот вход недоступен. Выберите другой микрофон. ","Input unavailable. Select a different microphone. ")+obs.Detail;break;
          default:t=L("Подключаюсь к OBS…","Connecting to OBS…");break;
        }
        if(ready)t+="   ·   "+obs.Target.Replace("&","&&");
        if(obsStatus.Text!=t)obsStatus.Text=t;
        obsStatus.ForeColor=st==3?Color.DarkGreen:st>=4?Color.Firebrick:Color.FromArgb(37,65,99);
        string reason="";
        if(ready) {
            if(m==0)reason=L("Только наблюдение. Чтобы управлять звуком, смените режим.","Monitor only. Choose another mode to control the mic.");
            else if(Conflict(obsKey))reason=L("Эта клавиша уже управляет Windows. Измените клавишу OBS.","Already used by Windows controls. Change the OBS key.");
            else if(input.Paused)reason=L("Клавиши на паузе. Возобновите их в трее.","Resume hotkeys in the tray.");
            else if(!controller.Ready)reason=L("Выберите рабочий микрофон Windows вверху.","Select a working Windows microphone above.");
            else if(!CanOpen())reason=L("Сначала включите микрофон Windows кнопкой вверху.","Unmute the Windows microphone above first.");
            else if(disarm && previous)reason=L("Отпустите клавишу и нажмите снова.","Release and press again.");
        }
        testButton.Enabled=ready && reason=="" && !controller.Placement && !capturing;
        feedback.ForeColor=reason==""?Color.FromArgb(29,88,103):Color.Firebrick;
        string code=LabelKey(obsKey);
        if(reason!="")feedback.Text=reason;
        else if(!ready)feedback.Text=m==1?L("При подключении вход выключится. Включите его на панели или удерживайте клавишу.","Starts muted. Use the dashboard switch or hold the key."):"";
        else if(watch.Elapsed.TotalSeconds-lastPress<3)
            feedback.Text=(pressedOnScreen?L("Кнопка нажата","Button pressed"):L("Нажатие получено","Press detected"))+"   ·   "+
                (obs.LastAction=="changed"?L("Состояние изменено извне","State changed externally"):obs.Confirmed>baseline?(obs.LastAction=="on"?L("OBS подтвердила включение","OBS confirmed on"):L("OBS подтвердила выключение","OBS confirmed off")):L("Нет подтверждения смены состояния","No change confirmed"));
        else feedback.Text=m==1?L("Держите ","Hold ")+code+L(", чтобы говорить на стриме. При включённом тумблере звук останется включён.", " to speak on stream. The dashboard switch can keep the input on."):m==2?L("Для переключения нажмите ","Press to toggle: ")+code:L("Для проверки удерживайте ","Hold to test: ")+code;
        tipObs.Text=m==1?L("Discord: назначьте ту же клавишу на Push to Mute. Экранная кнопка управляет только OBS.","In Discord assign the same key to Push to Mute. The on-screen button controls OBS only."):"";
        tipObs.Visible=m==1 && ready;
    }
    string BadgeText(){
        if(obs==null || !badge.Checked)return "";
        string win=!controller.Ready?"WIN ?":controller.Muted==true?"WIN OFF":"WIN ON";
        return win+"\n"+(obs.Status==2?"OBS OFF":obs.Status==3?(obs.Pinned?"OBS ON*":"OBS ON"):"OBS ?");
    }
 }
}
