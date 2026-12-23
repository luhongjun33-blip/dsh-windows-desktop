import assert from 'node:assert/strict'
import {pathToFileURL} from 'node:url'
import {join} from 'node:path'
import plugin from '../pro/index.js'
const dir=process.env.DSH_ASAR
if(!dir)throw Error('Set DSH_ASAR to app.asar, then run this script with the desktop Electron Node runtime.')
const load=n=>import(pathToFileURL(join(dir,'dsh','node_modules','@deepseek-ai',n,'lib','index.js')))
const {Context}=await load('cordis')
const c=new Context()
c.provide('systemPrompt',{tools:()=>()=>{}})
for(const name of ['dsh-commands','dsh-tools','dsh-tool-registry-native']){
  const m=await load(name);await c.plugin(m.default||m,{})
}
const f=await c.plugin(plugin)
try{
  const agent={session:{id:'desk-validation'}}
  const cmd=c.get('commands').find(agent,'vdp')
  const list=c.get('tools').getAll()
  assert.equal(list.length,7)
  console.log('registered',cmd.name,...list.map(t=>t.name))
  const call=rawInput=>cmd.handler({agent,rawInput,signal:new AbortController().signal})
  assert.match((await call(' status')).text,/未打开/)
  if(process.argv.includes('--window')){
    const r=await call('')
    assert.equal(r.kind,'success',r.text)
    const current=await c.get('tools').get('vdp_status').execute({},{agent})
    assert.equal(current.connected,false)
    assert.equal(current.control,'user')
    await assert.rejects(c.get('tools').get('vdp_folder').execute({action:'list'},{agent}),/子桌面/)
    assert.match((await call(' pause')).text,/手动控制/)
    console.log('unconnected controls denied')
  }
} finally {
  await f.dispose()
  assert.equal(c.get('tools').getAll().length,0)
  assert.equal(c.get('commands').list().length,0)
  console.log('disposed')
}
