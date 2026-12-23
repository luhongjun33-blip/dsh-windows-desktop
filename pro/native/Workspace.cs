using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Runtime.InteropServices;
using Map=System.Collections.Generic.Dictionary<string,object>;

sealed class Workspace {
    readonly string root;
    readonly Func<bool> approved;
    internal Workspace(string folder,Func<bool> grant){
        root=Path.GetFullPath(folder);
        if(root.StartsWith(@"\\")||!Directory.Exists(root)||new DriveInfo(root).DriveType!=DriveType.Fixed)
            throw new Exception("仅支持本机固定磁盘中的文件夹。");
        if(new DirectoryInfo(root).Parent==null)throw new Exception("请选择具体项目文件夹，不能授权整块磁盘。");
        approved=grant;
        CheckFolder();
    }
    void CheckFolder(){
        for(var dir=new DirectoryInfo(root);dir!=null;dir=dir.Parent)
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("不允许目录链接或已失效路径。");
    }
    static bool Link(string p){return (File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0;}
    internal string Resolve(string path,bool create){
        CheckFolder();
        string here=root;
        if(path==""&&!create)return root;
        if(path.Length>200||Path.IsPathRooted(path))throw new Exception("需要工作文件夹内的相对路径。");
        var parts=path.Split('/','\\');
        for(int i=0;i<parts.Length;i++){
            string s=parts[i];
            if(string.IsNullOrWhiteSpace(s)||s!=s.Trim()||s.EndsWith(".")||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0
                 ||Regex.IsMatch(s,@"^(con|prn|aux|nul|conin\$|conout\$|com[0-9¹²³]|lpt[0-9¹²³])(\s*\.|$)",RegexOptions.IgnoreCase))
                throw new Exception("文件名无效或包含保留名称。");
            here=Path.Combine(here,s);
            bool dir=Directory.Exists(here),exists=dir||File.Exists(here);
            if(exists&&Link(here))throw new Exception("无法访问链接。");
            if(i!=parts.Length-1&&!dir)throw new Exception("上级目录不存在。");
            if(i==parts.Length-1&&create&&exists)throw new Exception("目标已存在，请换一个新文件名。");
            if(!exists&&!create)throw new Exception("找不到该路径。");
        }
        if(!Path.GetFullPath(here).StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("路径越界。");
        return here;
    }
    static string Short(string text){return text.Length<=16000?text:text.Substring(0,16000)+"\n（内容已截断）";}
    static XDocument Part(ZipArchive z,string name) {
        var entry=z.GetEntry(name);
        if(entry==null)return null;
        if(entry.Length>8000000)throw new Exception("文档分片超过 8 MB。");
        using(var s=entry.Open())using(var reader=XmlReader.Create(s,new XmlReaderSettings{
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000}))
            return XDocument.Load(reader);
    }
    static string Text(XElement e){return string.Concat(e.Descendants().Where(x=>x.Name.LocalName=="t").Select(x=>x.Value));}
    static string ReadOffice(Stream stream,string ext){
        using(var z=new ZipArchive(stream,ZipArchiveMode.Read)){
            if(z.Entries.Count>3000||z.Entries.Sum(e=>e.Length)>100000000)throw new Exception("文档解压后过大。");
            var result=new StringBuilder();
            if(ext==".xlsx"){
                var table=Part(z,"xl/sharedStrings.xml");
                var shared=table==null?new string[0]:table.Descendants().Where(x=>x.Name.LocalName=="si").Select(Text).ToArray();
                foreach(var part in z.Entries.Where(x=>Regex.IsMatch(x.FullName,@"^xl/worksheets/sheet[0-9]+\.xml$")).Take(20)){
                    result.AppendLine("["+part.Name+"]");
                    foreach(var row in Part(z,part.FullName).Descendants().Where(x=>x.Name.LocalName=="row")){
                        foreach(var cell in row.Elements().Where(x=>x.Name.LocalName=="c")){
                            string kind=(string)cell.Attribute("t");
                            var v=cell.Element(cell.Name.Namespace+"v");
                            string value=kind=="inlineStr"?Text(cell):v==null?"":v.Value;
                            int index;
                            if(kind=="s"&&int.TryParse(value,out index)&&index>=0&&index<shared.Length)value=shared[index];
                            result.Append((string)cell.Attribute("r")).Append('=').Append(value).Append('\t');
                            if(result.Length>16000)return Short(result.ToString());
                        }
                        result.AppendLine();
                    }
                }
            } else {
                var names=ext==".docx"?new[]{"word/document.xml"}:z.Entries.Select(e=>e.FullName)
                    .Where(n=>Regex.IsMatch(n,@"^ppt/slides/slide[0-9]+\.xml$")).OrderBy(n=>n.Length).ThenBy(n=>n).Take(80).ToArray();
                foreach(var name in names){
                    var doc=Part(z,name);
                    if(doc==null)throw new Exception("无法读取文档内容。");
                    if(ext==".pptx")result.AppendLine("["+name+"]");
                    foreach(var para in doc.Descendants().Where(x=>x.Name.LocalName=="p")){
                        result.AppendLine(Text(para));
                        if(result.Length>16000)return Short(result.ToString());
                    }
                }
            }
            return Short(result.ToString());
        }
    }
    internal static string ReadData(string file) {
        string ext=Path.GetExtension(file).ToLowerInvariant();
        using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
            if(stream.Length>20000000)throw new Exception("文件超过 20 MB。");
            if(new[]{".docx",".xlsx",".pptx"}.Contains(ext))return ReadOffice(stream,ext);
            if(!new[]{".txt",".csv",".tsv",".md"}.Contains(ext)) throw new Exception("只支持普通文本、表格和非宏 Office 文档。");
            using(var r=new StreamReader(stream,Pro.Utf8,true)){
                var buf=new char[16001];int n=r.ReadBlock(buf,0,buf.Length);return Short(new string(buf,0,n));
            }
        }
    }
    internal static string[][] Rows(string text){
        var rows=text.Replace("\r\n","\n").Replace('\r','\n').TrimEnd('\n').Split('\n').Select(l=>l.Split('\t')).ToArray();
        if(rows.Length>500||rows.Any(r=>r.Length>52||r.Any(v=>v.Length>4096)))throw new Exception("单次最多 500 行、52 列，每格不超过 4096 字。");
        return rows;
    }
    internal static string[] Slides(string text){
        var items=Regex.Split(text.Replace("\r\n","\n"),@"(?m)^---[ \t]*$").Select(v=>v.Trim()).Where(v=>v!="").ToArray();
        if(items.Length==0||items.Length>25)throw new Exception("请提供 1 至 25 页内容。");
        return items;
    }
    void Demand(){if(!approved())throw new Exception("子桌面连接已关闭，或用户已暂停。");}
    // Only the visible worker inside a verified child session can call this method.
    void Office(string dest,string text){
        string ext=Path.GetExtension(dest).ToLowerInvariant(), prog;
        switch(ext){
            case ".docx":prog="Word.Application";break;
            case ".xlsx":prog="Excel.Application";Rows(text);break;
            case ".pptx":prog="PowerPoint.Application";Slides(text);break;
            default:throw new Exception("新文件应为 docx、xlsx 或 pptx。");
        }
        var type=Type.GetTypeFromProgID(prog);
        if(type==null)throw new Exception("子桌面未检测到对应的 Microsoft Office 应用。");
        Demand();
        dynamic app=Activator.CreateInstance(type);
        dynamic doc=null;
        try{
            Demand();
            if(ext==".docx"){
                app.Visible=true;doc=app.Documents.Add();
                doc.Content.Text=text.Replace("\r\n","\n").Replace('\n','\r');
            } else if(ext==".xlsx"){
                app.Visible=true;doc=app.Workbooks.Add();
                var rows=Rows(text);int cols=rows.Max(r=>r.Length);
                var values=new object[rows.Length,cols];
                for(int r=0;r<rows.Length;r++)for(int c=0;c<rows[r].Length;c++)values[r,c]=rows[r][c];
                dynamic tab=doc.Worksheets[1];
                dynamic range=tab.Range[tab.Cells[1,1],tab.Cells[rows.Length,cols]];
                range.NumberFormat="@";range.Value2=values;
                range.Columns.AutoFit();range.Rows[1].Font.Bold=true;
            } else {
                app.Visible=-1;doc=app.Presentations.Add(-1);
                int index=0;
                foreach(var page in Slides(text)){
                    Demand();
                    var pair=page.Split(new[]{'\n'},2);
                    dynamic slide=doc.Slides.Add(++index,2);
                    slide.Shapes.Title.TextFrame.TextRange.Text=pair[0];
                    slide.Shapes.Placeholders[2].TextFrame.TextRange.Text=pair.Length>1?pair[1]:"";
                }
            }
            Demand();CheckFolder();
            if(File.Exists(dest)||Directory.Exists(dest))throw new Exception("目标已存在，请在应用中手动另存。");
            if(ext==".docx")doc.SaveAs2(dest,16);
            else if(ext==".xlsx")doc.SaveAs(dest,51);
            else doc.SaveAs(dest,24);
            if(!File.Exists(dest))throw new Exception("尚未确认保存，请查看 Office 窗口。");
        } finally {
            if(doc!=null&&Marshal.IsComObject((object)doc))Marshal.ReleaseComObject((object)doc);
            if(Marshal.IsComObject((object)app))Marshal.ReleaseComObject((object)app);
        }
    }
    internal object Execute(Map m){
        Demand();
        string action=m.S("action"),rel=m.S("path"),text=m.S("text");
        if(text.Length>60000||text.IndexOf('\0')>=0)throw new Exception("文本不能超过 60000 字或含 NUL。");
        string target=Resolve(rel,action=="mkdir"||action=="office"||action=="write");
        switch(action){
            case "list":
                var entries=Directory.EnumerateFileSystemEntries(target).Where(p=>!Link(p)).Take(201).ToList();
                return new{path=rel,entries=entries.Take(200).Select(x=>new{name=Path.GetFileName(x),folder=Directory.Exists(x)}).ToArray(),truncated=entries.Count>200};
            case "read":return new{path=rel,text=ReadData(target)};
            case "mkdir":Directory.CreateDirectory(target);break;
            case "write":
                if(!new[]{".txt",".md"}.Contains(Path.GetExtension(target).ToLowerInvariant()))throw new Exception("仅可新建 txt、md。");
                using(var file=File.Open(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    byte[] data=Pro.Utf8.GetBytes(text);file.Write(data,0,data.Length);
                }break;
            case "office":Office(target,text);break;
            case "explore":
                if(!Directory.Exists(target))throw new Exception("请选择文件夹。");
                Demand();
                Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                    "\""+target+"\""){UseShellExecute=false});
                return new{path=rel,requested=true};
            default:throw new Exception("未提供此操作。");
        }
        return new{path=rel,created=true};
    }
}
