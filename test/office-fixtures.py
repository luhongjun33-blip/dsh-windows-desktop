"""Optional reader test. Requires python-docx, openpyxl and python-pptx.
Generates small disposable examples. No Office instances or logons are started.
"""
import os
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

import docx
import openpyxl
import pptx

root = Path(__file__).resolve().parents[1]
compiler = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
with TemporaryDirectory(prefix="office-check-", dir=root) as tmp:
    folder = Path(tmp)
    word = docx.Document()
    word.add_heading("春季任务")
    word.add_paragraph("总结")
    word.save(folder / "test.docx")
    book = openpyxl.Workbook()
    book.active.append(["项目", "件数"])
    book.active.append(["笔记本", 8])
    book.save(folder / "test.xlsx")
    slides = pptx.Presentation()
    slide = slides.slides.add_slide(slides.slide_layouts[1])
    slide.shapes.title.text = "工作回顾"
    slides.save(folder / "test.pptx")
    (folder / "fixture.cs").write_text('''
using System;
using Map=System.Collections.Generic.Dictionary<string,object>;
static class Pro {
    internal static System.Text.UTF8Encoding Utf8=new System.Text.UTF8Encoding(false,true);
    internal static string S(this Map m,string key){return "";}
    static int Main(){
        if(!Workspace.ReadData("test.docx").Contains("春季任务"))return 1;
        if(!Workspace.ReadData("test.xlsx").Contains("A2=笔记本"))return 2;
        if(!Workspace.ReadData("test.xlsx").Contains("B2=8"))return 3;
        if(!Workspace.ReadData("test.pptx").Contains("工作回顾"))return 4;
        Console.WriteLine("PASS docx, xlsx, pptx");
        return 0;
    }
}''', encoding="utf-8")
    subprocess.run([str(compiler), "/nologo", "/codepage:65001", "/r:System.IO.Compression.dll",
                    "/r:System.IO.Compression.FileSystem.dll", "/r:System.Xml.Linq.dll",
                    "/r:Microsoft.CSharp.dll", "fixture.cs", str(root / "pro/native/Workspace.cs")],
                   cwd=folder, check=True)
    subprocess.run([str(folder / "fixture.exe")], cwd=folder, check=True)
