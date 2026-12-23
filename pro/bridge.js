import {spawn} from 'node:child_process'
import {createInterface} from 'node:readline'
import {build} from './build.js'

export class WindowBridge {
  #next=0
  #pending=new Map()
  #ended=false
  #child
  constructor(onClose) {
    this.ready=this.#start(onClose)
  }
  async #start(onClose) {
    const stop=message=>{
      if(this.#ended)return
      this.#ended=true
      for(const pending of this.#pending.values())pending.finish(Error(message))
      onClose(this)
    }
    try{
      const exe=await build()
      if(this.#ended)throw Error('插件已退出。')
      const child=this.#child=spawn(exe,['--host'],{stdio:['pipe','pipe','ignore'],shell:false,windowsHide:false})
      child.once('error',e=>stop(e.message))
      child.once('exit',()=>stop('工作桌面已关闭。'))
      child.stdin.on('error',()=>stop('窗口连接不可用。'))
      const ready=this.#wait('ready')
      createInterface({input:child.stdout,crlfDelay:Infinity}).on('line',line=>{
        try {
          const obj=JSON.parse(line)
          if(obj.fatal){stop(obj.error);child.stdin.end();return}
          this.#pending.get(obj.ready?'ready':obj.id)?.finish(obj.error?Error(obj.error):null,obj.result)
        }catch{stop('本机窗口返回无效数据。');child.stdin.end()}
      })
      await ready
    }catch(e){stop(e.message);throw e}
  }
  #pause(){
    if(!this.#ended && this.#child?.stdin.writable)this.#child.stdin.write('{"action":"pause","id":"abort"}\n')
  }
  #wait(id,signal) {
    return new Promise((resolve,reject)=>{
      const finish=(err,value)=>{
        clearTimeout(timer)
        this.#pending.delete(id)
        signal?.removeEventListener('abort',cancel)
        if(err)reject(err)
        else resolve(value)
      }
      const cancel=()=>{this.#pause();finish(Error('任务已中止，请在子桌面核实文件，不要自动重试。'))}
      const timer=setTimeout(()=>{
        if(id==='ready')this.#child.stdin.end()
        this.#pause()
        finish(Error('操作超时，请在 Windows 子桌面人工确认。'))
      },id==='ready'?15000:62000)
      this.#pending.set(id,{finish})
      signal?.addEventListener('abort',cancel,{once:true})
    })
  }
  async request(action,payload={},signal) {
    await this.ready
    signal?.throwIfAborted()
    if(this.#ended)throw Error('工作桌面已关闭。')
    if(this.#pending.size&&!['status','pause','show'].includes(action))throw Error('请等待当前任务完成。')
    const id=String(++this.#next)
    const line=JSON.stringify({...payload,action,id})
    if(line.length>380000)throw Error('请求过大，未发送。')
    const answer=this.#wait(id,signal)
    this.#child.stdin.write(line+'\n')
    return answer
  }
  close() {
    if(this.#ended)return
    this.#pause()
    this.#ended=true
    for(const entry of this.#pending.values())entry.finish(Error('插件已停用。'))
    if(this.#child) {
      this.#child.stdin.end()
      this.#child.stdout.unref?.()
      this.#child.unref()
    }
  }
}
