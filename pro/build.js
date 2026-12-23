import { spawn } from 'node:child_process'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { join, resolve, dirname } from 'node:path'
import { mkdir, access } from 'node:fs/promises'
const here=fileURLToPath(new URL('.',import.meta.url))
export const executable=join(here,'bin','DesktopPro.exe')
function run(file,args) {
  return new Promise((accept,reject)=>{
    const proc=spawn(file,args,{cwd:here,windowsHide:true,stdio:['ignore','pipe','pipe']})
    let messages=''
    for(const pipe of [proc.stdout,proc.stderr])pipe.on('data',part=>{messages+=part.toString()})
    proc.once('error',reject)
    proc.once('close',code=>code===0?accept(messages):reject(Error('Windows build/test failed '+code+' '+messages.slice(-1800))))
  })
}
export async function build(rebuild=false) {
  if(process.platform!=='win32'||process.arch!=='x64') throw Error('需要 Windows x64')
  if(!rebuild)try {await access(executable);return executable}catch{}
  await mkdir(join(here,'bin'),{recursive:true})
  const compiler=join(process.env.SystemRoot||'C:\\Windows','Microsoft.NET','Framework64','v4.0.30319','csc.exe')
  const refs=['System.Windows.Forms','System.Drawing','System.Web.Extensions','System.Xml.Linq','System.IO.Compression','System.IO.Compression.FileSystem','Microsoft.CSharp']
  const accessibility=['UIAutomationClient','UIAutomationTypes','WindowsBase'].map(x=>'/r:'+join(dirname(compiler),'WPF',x+'.dll'))
  const sources=['LocalDesktop','Panel','Workspace','Worker','Checks','Accessibility'].map(name=>join(here,'native',name+'.cs'))
  const log=await run(compiler,['/nologo','/utf8output','/codepage:65001','/platform:x64','/target:winexe','/optimize+','/warnaserror+','/out:'+executable,...refs.map(x=>'/r:'+x+'.dll'),...accessibility,...sources])
  if(log)console.log(log)
  return executable
}
if(process.argv[1] && pathToFileURL(resolve(process.argv[1])).href===import.meta.url){
  const exe=await build(true)
  console.log('Built DesktopPro.exe')
  if(process.argv.includes('--verify'))console.log(await run(exe,['--check']))
  if(process.argv.includes('--probe'))console.log(await run(exe,['--probe']))
}
