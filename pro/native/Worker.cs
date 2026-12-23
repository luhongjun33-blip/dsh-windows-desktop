using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;
using Map=System.Collections.Generic.Dictionary<string,object>;

// This window is launched by the user from Explorer inside the new desktop.
// It deliberately exposes no arbitrary execution, clipboard or keyboard endpoints.
sealed class Worker:Form {
    readonly Label title=new Label{Dock=DockStyle.Top,Height=56,TextAlign=ContentAlignment.MiddleLeft};
    readonly Label status=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly Button choose,stop,pick;
    readonly WindowAccess access=new WindowAccess();
    NamedPipeClientStream pipe;
    bool closing;
    int parent=-1;
    internal Worker(){
        Text="DSH · 子桌面工作面板";
        Font=new Font("Microsoft YaHei UI",10);
        BackColor=Color.White;ForeColor=Color.FromArgb(26,47,67);
        ClientSize=new Size(580,265);Padding=new Padding(22);
        MinimumSize=new Size(470,300);StartPosition=FormStartPosition.CenterScreen;
        title.Text="选择一个工作文件夹";title.Font=new Font(Font.FontFamily,14,FontStyle.Bold);
        status.Text="仅在 DSH 新建的 Windows 子桌面内使用。授权后，当前对话可以读取文件、创建文件夹、新建 Office 文档。请先选择不含敏感资料的文件夹。";
        var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52,WrapContents=false};
        choose=PanelWindow.Make("选择文件夹并配对",Choose,190);
        stop=PanelWindow.Make("解除配对",Disconnect,130);stop.Enabled=false;
        pick=PanelWindow.Make("授权窗口",Pick,132);
        pick.Enabled=false;
        bar.Controls.AddRange(new Control[]{choose,pick,stop});
        Controls.Add(status);Controls.Add(title);Controls.Add(bar);
        FormClosing+=delegate{closing=true;Disconnect();};
    }
    void Pick(){
        try{if(pipe!=null&&Verified(pipe))status.Text=access.Pick(this);}
        catch(Exception e){status.Text=e.GetBaseException().Message;}
    }
    void Disconnect(){
        access.Clear();pick.Enabled=false;
        var old=pipe;pipe=null;
        if(old!=null)old.Dispose();
        if(!closing){
            parent=-1;choose.Enabled=true;stop.Enabled=false;
            title.Text="未连接";status.Text="已停止接收命令。";
        }
    }
    bool Verified(NamedPipeClientStream c){
        return !closing&&c==pipe&&c.IsConnected&&parent>0&&Pro.Peer(c,false)==parent;
    }
    async void Choose(){
        string folder;
        using(var dlg=new FolderBrowserDialog {Description="只允许本次对话处理所选文件夹内的资料。"}){
            if(dlg.ShowDialog(this)!=DialogResult.OK)return;
            folder=dlg.SelectedPath;
        }
        choose.Enabled=false;
        var client=pipe=new NamedPipeClientStream(".",Pro.PipeName(Pro.Session),PipeDirection.InOut,PipeOptions.Asynchronous,
            System.Security.Principal.TokenImpersonationLevel.Identification);
        string message="DSH 已断开。";
        try{
            var workspace=new Workspace(folder,()=>Verified(client));
            await client.ConnectAsync(2500);
            if(client!=pipe)return;
            parent=Pro.Peer(client,false);
            if(!Verified(client))throw new Exception("无法确认子桌面。");
            var rx=new StreamReader(client,Pro.Utf8);
            var tx=new StreamWriter(client,Pro.Utf8){AutoFlush=true};
            await tx.WriteLineAsync("WORKSPACE/1");
            title.Text="已配对 · 可以在主窗口交给 AI";stop.Enabled=pick.Enabled=true;
            status.Text=folder+"\r\n\r\n解除配对后不再接收任务。";
            while(Verified(client)){
                string line=await rx.ReadLineAsync();
                if(line==null||line.Length>400000||!Verified(client))break;
                var m=Pro.Json.Deserialize<Map>(line);
                string id=m.S("id"),op=m.S("action");
                status.Text=folder+"\r\n正在处理 "+op+"  "+m.S("path");
                await Task.Yield();
                if(!Verified(client))break;
                object reply;
                try{
                    object result;
                    if(op=="controls")result=access.Snapshot();
                    else if(op=="press")result=access.Press(m.S("control"),this,()=>{
                        if(!Verified(client))return false;
                        tx.WriteLine("CONFIRM");
                        return rx.ReadLine()=="OK";
                    });
                    else result=workspace.Execute(m);
                    reply=new{id,result};status.Text=folder+"\r\n已处理 "+op+"  "+m.S("path");
                }catch(Exception e){
                    reply=new{id,error=e.GetBaseException().Message};
                    status.Text=folder+"\r\n"+e.GetBaseException().Message;
                }
                if(Verified(client))await tx.WriteLineAsync(Pro.Json.Serialize(reply));
            }
        }catch(TimeoutException){message="没有对应的子桌面。请在 DSH 新建的 Windows 桌面内打开此面板。";}
        catch(Exception e){message=e.GetBaseException().Message;}
        finally{if(pipe==client){Disconnect();if(!closing)status.Text=message;}}
    }
}
