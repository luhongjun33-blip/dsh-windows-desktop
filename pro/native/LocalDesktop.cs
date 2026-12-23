using System;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

static class Pro {
    internal const string Title="DSH  ·  Windows 工作桌面";
    internal static JavaScriptSerializer Json {get{return new JavaScriptSerializer{MaxJsonLength=2000000};}}
    internal static string S(this Map m,string key) {
        object x; return m.TryGetValue(key,out x) && x!=null ? Convert.ToString(x) : "";
    }
    internal static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    internal static readonly StreamWriter Output=new StreamWriter(Console.OpenStandardOutput(),Utf8){AutoFlush=true};
    internal static void Report(object value){try{Output.WriteLine(Json.Serialize(value));}catch(IOException){}}
    internal static int Session {get{using(var me=Process.GetCurrentProcess())return me.SessionId;}}
    internal static string PipeName(int child){return "DSH.Workspace.Pro.v2."+child;}
    [DllImport("wtsapi32.dll",SetLastError=true)] static extern bool WTSIsChildSessionsEnabled(out bool enabled);
    [DllImport("wtsapi32.dll",SetLastError=true)] static extern bool WTSGetChildSessionId(out uint id);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetNamedPipeClientProcessId(IntPtr h,out uint pid);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetNamedPipeServerProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
    internal static int Child() {
        uint id;
        if(!WTSGetChildSessionId(out id)) {
            int error=Marshal.GetLastWin32Error();
            if(error==1168)return -1; // ERROR_NOT_FOUND, no child on this parent
            throw new Exception("Windows 无法确认子会话状态，错误码 "+error);
        }
        return id==uint.MaxValue ? -1 : checked((int)id);
    }
    internal static bool Enabled(){
        bool flag;
        if(!WTSIsChildSessionsEnabled(out flag))throw new Exception("无法读取子会话开关，错误码 "+Marshal.GetLastWin32Error());
        return flag;
    }
    internal static int Peer(PipeStream pipe,bool parent) {
        uint id;
        var h=pipe.SafePipeHandle.DangerousGetHandle();
        if(!(parent?GetNamedPipeClientProcessId(h,out id):GetNamedPipeServerProcessId(h,out id)))throw new Exception("无法验证本机工作面板。");
        using(var p=Process.GetProcessById((int)id)){
            if(!string.Equals(p.MainModule.FileName,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase)
                || p.SessionId==Session || p.SessionId<=0)throw new Exception("工作面板必须在同一台电脑的另一个专用会话内运行。");
            return p.SessionId;
        }
    }
    [STAThread]
    static int Main(string[] args){
        try{
            if(args.Length==1 && args[0]=="--check"){Checks.Run();return 0;}
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==1&&args[0]=="--probe") {
                using(var form=new Form())using(var client=new DesktopView()){
                    form.ShowInTaskbar=false;form.Opacity=0;form.Controls.Add(client);form.Show();
                    client.CreateControl();client.Configure();
                    Pro.Report(new{activex=true,childOnly=client.IsLocal,enabled=Enabled(),existingChild=Child()>0,connected=client.Connected});
                }
                return 0;
            }
            if(args.Length==1&&args[0]=="--host") Application.Run(new PanelWindow());
            else if(args.Length==0) Application.Run(new Worker());
            else return 2;
            return 0;
        }catch(Exception e){Report(new{fatal=true,error=e.GetBaseException().Message});return 1;}
    }
}
[ComImport,Guid("302d8188-0052-4807-806a-362b628f9ac5"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface LocalOptions {
    void Put([MarshalAs(UnmanagedType.BStr)] string key,[In,MarshalAs(UnmanagedType.Struct)] ref object value);
    void Get([MarshalAs(UnmanagedType.BStr)] string key,[Out,MarshalAs(UnmanagedType.Struct)] out object value);
}

// This plugin has no remote server, username, password or synthetic key input parameter.
sealed class DesktopView : AxHost {
    static readonly Guid EventId=new Guid("336d5562-efa8-482e-8cb3-c5c0fc7a7db6");
    dynamic client;
    LocalOptions options;
    Action loggedIn;
    Action<int> disconnected;
    internal event Action LoginComplete;
    internal event Action<int> Lost;
    public DesktopView():base("A0C63C30-F08D-4AB4-907C-34905D770C7D"){Dock=DockStyle.Fill;}
    internal bool IsLocal { get{object flag; options.Get("ConnectToChildSession",out flag);return flag is bool && (bool)flag;} }
    internal bool Connected {get{return client!=null && (int)client.Connected==1;}}
    internal void Configure() {
        if(client!=null)return;
        var obj=GetOcx();
        if(obj==null)throw new Exception("本机 Windows RDP 控件未就绪。");
        options=(LocalOptions)obj;
        object flag=true;options.Put("ConnectToChildSession",ref flag);
        if(!IsLocal)throw new Exception("无法锁定本机子会话，已取消。");
        dynamic ax=obj;
        ax.Server="localhost";ax.DesktopWidth=1440;ax.DesktopHeight=900;ax.ColorDepth=32;
        dynamic adv=ax.AdvancedSettings7;
        adv.SmartSizing=true;
        adv.RedirectClipboard=false;adv.RedirectDrives=false;adv.RedirectPrinters=false;
        adv.RedirectSmartCards=false;adv.RedirectPorts=false;adv.EnableAutoReconnect=false;
        adv.DisplayConnectionBar=false;
        loggedIn=delegate{if(LoginComplete!=null)LoginComplete();};
        disconnected=delegate(int code){if(Lost!=null)Lost(code);};
        ComEventsHelper.Combine(obj,EventId,3,loggedIn);
        ComEventsHelper.Combine(obj,EventId,4,disconnected);
        client=obj;
    }
    internal void Open() {
        if(!Pro.Enabled()||!IsLocal||!String.Equals((string)client.Server,"localhost",StringComparison.OrdinalIgnoreCase))
            throw new Exception("Windows 本机子会话不可用。");
        if(Pro.Child()!=-1) throw new Exception("系统已有子桌面。为防止影响其他任务，本插件不会连接已有会话。请先在原应用中保存并注销该子桌面。");
        client.Connect();
    }
    internal void Release(){
        if(client==null)return;
        try{ComEventsHelper.Remove((object)client,EventId,3,loggedIn);ComEventsHelper.Remove((object)client,EventId,4,disconnected);}catch(COMException){}
        try{if((int)client.Connected!=0)client.Disconnect();}catch(COMException){}
    }
}
