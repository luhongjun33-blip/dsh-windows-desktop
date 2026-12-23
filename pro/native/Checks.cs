using System;
using System.IO;
using System.IO.Compression;
using Map=System.Collections.Generic.Dictionary<string,object>;

static class Checks {
    static int count;
    static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);count++;}
    static void Deny(Action a){try{a();}catch{count++;return;}throw new Exception("Unexpectedly accepted");}
    static void Fixture(string file,string part,string xml){
        using(var zip=ZipFile.Open(file,ZipArchiveMode.Create))
        using(var w=new StreamWriter(zip.CreateEntry(part).Open(),Pro.Utf8))w.Write(xml);
    }
    internal static void Run(){
        var gate=new Gate();
        Deny(()=>gate.Enable());gate.Child=15;Deny(()=>gate.Enable());gate.Paired=true;gate.Enable();
        int original=gate.Generation;
        Require(gate.Allows(original,15)&&!gate.Allows(original,16),"wrong child");
        gate.Pause();gate.Enable();Require(!gate.Allows(original,15),"stale request");
        gate.Last=DateTime.UtcNow.AddMinutes(-15);Require(!gate.Allows(gate.Generation,15),"timeout");
        gate.Detach();Require(!gate.Granted&&!gate.Paired,"detach");
        var location=Path.Combine(Environment.CurrentDirectory,"dsh-pro-check-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(location);
        try{
            bool active=true;
            var w=new Workspace(location,()=>active);
            foreach(string bad in new[]{@"..\x",@".\x",@"C:\other",@"\\server\share",@"a:b","NUL.txt","CON","a.","foo/../bar",""})Deny(()=>w.Resolve(bad,true));
            w.Execute(new Map{{"action","mkdir"},{"path","成果"}});
            var write=new Map{{"action","write"},{"path","成果/整理.txt"},{"text","报告 🐳"}};
            w.Execute(write);Deny(()=>w.Execute(write));
            Require(Workspace.ReadData(w.Resolve("成果/整理.txt",false))=="报告 🐳","UTF-8");
            var doc=Path.Combine(location,"样例.docx");
            Fixture(doc,"word/document.xml","<document><p><t>说明</t></p></document>");
            Require(Workspace.ReadData(doc).Contains("说明"),"Word");
            var xls=Path.Combine(location,"样例.xlsx");
            Fixture(xls,"xl/worksheets/sheet1.xml","<sheet><row><c r='A1'><v>82</v></c></row></sheet>");
            Require(Workspace.ReadData(xls).Contains("A1=82"),"Excel");
            var ppt=Path.Combine(location,"样例.pptx");
            Fixture(ppt,"ppt/slides/slide1.xml","<slide><p><t>季度</t></p></slide>");
            Require(Workspace.ReadData(ppt).Contains("季度"),"PowerPoint");
            Require(Workspace.Rows("品类\t数量\n书\t12")[1][1]=="12","TSV");
            Require(Workspace.Slides("标题一\n内容\n---\n标题二").Length==2,"slides");
            Deny(()=>w.Execute(new Map{{"action","write"},{"path","a.cmd"}}));
            Deny(()=>w.Execute(new Map{{"action","delete"},{"path","样例.docx"}}));
            active=false;Deny(()=>w.Execute(new Map{{"action","list"}}));
            Pro.Report(new{passed=count,liveOffice=false,connected=false});
        } finally {
            // Remove only the synthetic files this test created, never recursively.
            foreach(string name in new[]{@"成果\整理.txt","样例.docx","样例.xlsx","样例.pptx"}) {
                string file=Path.Combine(location,name);
                if(File.Exists(file))File.Delete(file);
            }
            var sub=Path.Combine(location,"成果");if(Directory.Exists(sub))Directory.Delete(sub);
            Directory.Delete(location);
        }
    }
}
