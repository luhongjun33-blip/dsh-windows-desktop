using System;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;

sealed class Gate {
    internal int Child=-1,Generation;
    internal bool Paired,Granted;
    internal DateTime Last;
    internal void Pause(){Generation++;Granted=false;}
    internal void Detach(){Pause();Paired=false;}
    internal void Enable(){if(Child<=0||!Paired)throw new Exception("请先在子桌面选择工作目录。");Generation++;Granted=true;Last=DateTime.UtcNow;}
    internal bool Allows(int generation,int actual) {
        return actual>0&&Child==actual&&Paired&&Granted&&generation==Generation&&DateTime.UtcNow-Last<TimeSpan.FromMinutes(10);
    }
}

sealed class PanelWindow:Form {
    readonly Gate gate=new Gate();
    readonly Panel body=new Panel {Dock=DockStyle.Fill,BackColor=Color.FromArgb(239,245,248)};
    readonly Label banner=new Label {AutoSize=false,TextAlign=ContentAlignment.MiddleCenter,Dock=DockStyle.Fill};
    readonly Label stage=new Label {Text="启动中",Width=178,Height=37,TextAlign=ContentAlignment.MiddleLeft};
    readonly Label tip=new Label {Dock=DockStyle.Bottom,Height=55,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(14,0,14,0),AutoEllipsis=true};
    readonly Button connect,grant;
    readonly Timer timer=new Timer{Interval=1000};
    NamedPipeServerStream channel;
    StreamReader input;
    StreamWriter output;
    DesktopView screen;
    bool disposed,busy,connecting,offline;
    DateTime started;
    internal static Button Make(string text,Action click,int width) {
        var b=new Button {Text=text,Width=width,Height=36,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(24,92,109),ForeColor=Color.White};
        b.FlatAppearance.BorderSize=0;b.Click+=delegate{click();};return b;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    internal PanelWindow(){
        Text=Pro.Title;Font=new Font("Microsoft YaHei UI",10);BackColor=Color.White;ForeColor=Color.FromArgb(24,45,62);
        AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(680,430);ClientSize=new Size(1030,690);
        var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=59,Padding=new Padding(10,8,0,0),WrapContents=false};
        connect=Make("连接本机",Connect,110);grant=Make("交给 AI",Toggle,112);
        bar.Controls.AddRange(new Control[]{stage,connect,grant,Make("接管",Pause,76),Make("工作面板路径",PathHint,139)});
        banner.Font=new Font(Font.FontFamily,12);
        banner.Text="Windows 工作桌面\r\n\r\n连接后，你可以直接操作完整桌面。\r\n要让 DSH 处理 Office 文件，请在子桌面中打开工作面板并选择文件夹。\r\n\r\n子桌面与本机共用磁盘，操作会写入真实文件。";
        body.Controls.Add(banner);Controls.Add(body);Controls.Add(tip);Controls.Add(bar);
        timer.Tick+=delegate{
            if(connecting && DateTime.UtcNow-started>TimeSpan.FromSeconds(65)){Stop("连接超时，未授予 AI 权限。");return;}
            if(gate.Child<=0)return;
            try {
                if(!Live()){Stop("子桌面状态发生变化，已断开。");return;}
                if(gate.Granted&&!gate.Allows(gate.Generation,gate.Child))Pause();
            }catch(Exception e){Stop(e.Message);}
        };
        Shown+=delegate{
            try{
                bool enabled=Pro.Enabled();
                connect.Enabled=enabled && Pro.Child()==-1;
                tip.Text=!enabled?"Windows 子会话开关未启用，本插件不修改系统设置。":connect.Enabled?
                   "开关已启用。家庭版兼容性需实际连接确认，只有点击连接后才会登录。":"已有其他子桌面，拒绝接入。请先在原程序内保存并注销子桌面。";
            }catch(Exception e){connect.Enabled=false;tip.Text=e.Message;}
            UpdateState();timer.Start();Pro.Report(new{ready=true});Listen();
        };
        FormClosing+=(s,e)=>{
            if(gate.Child>0 && e.CloseReason==CloseReason.UserClosing) {
                Pause();
                if(MessageBox.Show(this,"关闭窗口只断开连接，不会注销。建议先在子桌面保存工作并从开始菜单注销，以便下次新建。仍要断开吗？",
                  Pro.Title,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){e.Cancel=true;return;}
            }
            disposed=true;timer.Stop();Stop("已断开");
        };
    }
    void PathHint(){
        Pause();
        using(var f=new Form{Text="在子桌面内启动工作面板",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(640,190),Font=Font}){
            var l=new Label{Text="在子桌面的资源管理器地址栏打开以下文件。可用共享磁盘定位，不能在主桌面启动它。\\n\\n在工作面板中选择文件夹后，回来点击「交给 AI」。".Replace("\\n","\r\n"),Dock=DockStyle.Top,Height=105,Padding=new Padding(14)};
            var path=new TextBox{Text=Application.ExecutablePath,Multiline=true,ReadOnly=true,Dock=DockStyle.Bottom,Height=74};
            f.Controls.Add(l);f.Controls.Add(path);f.ShowDialog(this);
        }
    }
    void UpdateState(){
        stage.Text=offline?"DSH 已断开":connecting?"连接 Windows…":gate.Granted?"●  AI 操作中":gate.Paired?"●  手动控制":gate.Child>0?"●  等待选择文件夹":"○  未连接";
        grant.Enabled=!offline&&gate.Paired;
        grant.Text=gate.Granted?"暂停 AI":"交给 AI";
        grant.BackColor=gate.Granted?Color.FromArgb(163,61,52):Color.FromArgb(15,109,97);
    }
    bool Live(){return gate.Child>0 && screen!=null && screen.Connected && screen.IsLocal && Pro.Child()==gate.Child && Pro.Session!=gate.Child;}
    void Pause(){gate.Pause();UpdateState();tip.Text="已接管。不会再派发任务，已经提交的文件操作可能仍会完成。";}
    void Toggle(){
        if(gate.Granted){Pause();return;}
        try{
            if(!Live()||channel==null||!channel.IsConnected||offline)throw new Exception("请重新连接工作面板。");
            gate.Enable();UpdateState();tip.Text="AI 可以读取选定目录并创建文件。需要手动操作时先点击「接管」。";
        }catch(Exception e){Pause();tip.Text=e.Message;}
    }
    void Connect(){
        if(connecting||gate.Child>0||offline)return;
        connect.Enabled=false;connecting=true;started=DateTime.UtcNow;UpdateState();
        try{
            var view=screen=new DesktopView();
            body.Controls.Add(view);view.BringToFront();view.CreateControl();view.Configure();
            view.LoginComplete+=delegate{if(!disposed)BeginInvoke((Action)(()=>LoggedIn(view)));};
            view.Lost+=delegate(int reason){if(!disposed)BeginInvoke((Action)(()=>{if(screen==view)Stop("Windows 断开了连接，代码 "+reason+"。请确认系统版本和本机策略支持子会话。");}));};
            tip.Text="仅连接本机子会话。请在 Windows 自己的界面内完成登录。";view.Open();
        }catch(Exception e){Stop(e.GetBaseException().Message);}
    }
    async void LoggedIn(DesktopView view){
        if(screen!=view||!connecting)return;
        try{
            int id=Pro.Child();
            if(id<=0||id==Pro.Session||!view.Connected||!view.IsLocal)throw new Exception("无法验证新建子桌面，已停止。");
            gate.Child=id;connecting=false;UpdateState();
            tip.Text="已登录。点击「工作面板路径」，按提示在子桌面内打开 DesktopPro.exe。";
            while(screen==view && !disposed&&!offline){
                var acl=new PipeSecurity();
                acl.SetAccessRuleProtection(true,false);
                acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
                acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
                var pipe=channel=new NamedPipeServerStream(Pro.PipeName(id),PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl);
                try{
                    await pipe.WaitForConnectionAsync();
                    if(screen!=view||!Live()||Pro.Peer(pipe,true)!=id) throw new Exception("面板所在的桌面无法验证。");
                    input=new StreamReader(pipe,Pro.Utf8);output=new StreamWriter(pipe,Pro.Utf8){AutoFlush=true};
                    if(await input.ReadLineAsync()!="WORKSPACE/1"||!Live()||pipe!=channel)throw new Exception("工作面板未就绪。");
                    gate.Paired=true;UpdateState();tip.Text="已配对，手动控制中。点击「交给 AI」以允许当前 DSH 对话操作选定文件夹。";
                    // Replies and closure are read here, even while the model is idle.
                    while(pipe==channel){
                        var line=await input.ReadLineAsync();
                        if(line==null)break;
                        if(line=="CONFIRM"){
                            bool ok=pending!=null && gate.Allows(requestGeneration,id) && Live();
                            await output.WriteLineAsync(ok?"OK":"STOP");
                        } else if(pending!=null)pending.TrySetResult(line);
                    }
                } finally {
                    pipe.Dispose();
                    if(pipe==channel){
                        channel=null;gate.Detach();UpdateState();
                        if(pending!=null)pending.TrySetException(new IOException("工作面板已关闭。"));
                        tip.Text="工作面板已关闭。可以在此子桌面内重新打开。";
                    }
                }
            }
        }catch(Exception e){if(screen==view&&!disposed&&!offline){gate.Detach();UpdateState();tip.Text=e.GetBaseException().Message;}}
    }
    void Stop(string message){
        gate.Detach();gate.Child=-1;connecting=false;
        if(channel!=null){channel.Dispose();channel=null;}
        if(pending!=null)pending.TrySetException(new IOException("会话已中止。"));
        var prev=screen;screen=null;
        if(prev!=null){prev.Release();prev.Dispose();}
        if(!disposed){banner.BringToFront();tip.Text=message;connect.Enabled=!offline;UpdateState();}
    }
    TaskCompletionSource<string> pending;
    int requestGeneration;
    async void ProcessRequest(Map m) {
        var id=m.S("id");
        try{
            string op=m.S("action");
            if(op=="pause")Pause();
            if(op=="show"){WindowState=FormWindowState.Normal;Show();Activate();}
            if(op=="pause"||op=="status"||op=="show"){
                Pro.Report(new{id,result=new{connected=Live(),paired=gate.Paired,control=gate.Granted?"agent":"user",busy}});return;
            }
            if(busy)throw new Exception("请等待当前文件操作完成。");
            int ticket=gate.Generation;
            if(!Live()||!gate.Allows(ticket,gate.Child)||channel==null||!channel.IsConnected)
                throw new Exception("请先在专用 Windows 子桌面打开工作面板、选择文件夹并点击「交给 AI」。");
            busy=true;
            try {
                requestGeneration=ticket;
                pending=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                gate.Last=DateTime.UtcNow;
                tip.Text="正在处理 · "+op+"     点击接管可停止后续任务";
                await output.WriteLineAsync(Pro.Json.Serialize(m));
                if(await Task.WhenAny(pending.Task,Task.Delay(55000))!=pending.Task){
                    Pause();channel.Dispose();throw new Exception("任务超时，请在桌面核查已有输出，不要重复提交。");
                }
                string reply=await pending.Task;
                if(!Live()||!gate.Allows(ticket,gate.Child))throw new Exception("已接管，本次结果不再返回。请在子桌面核查文件。");
                var result=Pro.Json.Deserialize<Map>(reply);
                if(result.S("id")!=id)throw new Exception("响应编号不匹配。");
                Pro.Report(result);
                tip.Text=result.ContainsKey("error")?result.S("error"):"已完成 · "+op+"     可手动接管并在桌面内检查结果";
            }finally{busy=false;pending=null;}
        }catch(Exception e){Pro.Report(new{id,error=e.GetBaseException().Message});}
    }
    async void Listen(){
        try{
            using(var reader=new StreamReader(Console.OpenStandardInput(),Pro.Utf8)){
                while(!disposed){
                    var line=await Task.Run(()=>reader.ReadLine());
                    if(line==null)break;
                    if(line.Length>400000)break;
                    ProcessRequest(Pro.Json.Deserialize<Map>(line));
                }
            }
        }catch(Exception e){Pro.Report(new{fatal=true,error=e.Message});}
        if(!disposed){
            offline=true;Pause();connect.Enabled=false;
            if(channel!=null)channel.Dispose();
            if(gate.Child<=0)Close();else tip.Text="DSH 已退出，已交还手动控制。请先保存文件，再在子桌面内注销。";
        }
    }
}
