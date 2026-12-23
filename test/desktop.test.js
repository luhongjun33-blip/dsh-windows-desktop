import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync,existsSync} from 'node:fs'
import {command,register} from '../pro/index.js'

function mock(){
  const tools=new Map(),events=[]
  let dispose,handler,launches=0
  const ctx={commands:{register:c=>{handler=c.handler}},tools:{register:x=>tools.set(x.name,x)},effect:init=>{dispose=init()}}
  register(ctx,clear=>{
    launches++
    const pane={ready:Promise.resolve(),close:()=>clear(pane),async request(op,data){events.push([op,data]);return {ok:true}}}
    return pane
  })
  const create=id=>({session:{id}})
  const cmd=(rawInput='',session='one')=>handler({agent:create(session),rawInput})
  const run=(name,args={},session='one',signal=new AbortController().signal)=>tools.get('vdp_'+name).execute(args,{agent:create(session),signal})
  return {count:()=>launches,events,cmd,run,dispose,tools}
}
test('manual startup, one owner, no opening by model',async()=>{
  const f=mock()
  assert.equal(f.tools.size,7)
  assert.equal((await f.run('status')).connected,false)
  await assert.rejects(f.run('folder',{action:'list'}))
  assert.equal(f.count(),0)
  assert.equal((await f.cmd()).kind,'success')
  assert.equal((await f.cmd('show','two')).kind,'error')
  assert.equal((await f.cmd('pause','two')).kind,'error')
  await assert.rejects(f.run('status',{},'two'))
  await assert.rejects(f.run('office',{path:'a.docx',text:'a'},'two'))
  assert.equal(f.events.length,0)
  await f.cmd(' pause')
  assert.deepEqual(f.events,[['pause',{}]])
  f.dispose()
  assert.equal((await f.run('status')).connected,false)
})
test('explicit capabilities only',()=>{
  for(const action of ['delete','launch','sendkeys','cmd','grant','connect','explorer.exe'])assert.throws(()=>command('folder',{action}))
  assert.throws(()=>command('press',{control:'window-handle'}))
  assert.deepEqual(command('press',{control:'04a9846af528',action:'connect'}),['press',{control:'04a9846af528'}])
  assert.deepEqual(command('controls',{app:'anything'}),['controls',{}])
  assert.deepEqual(command('office',{path:'文稿/报告.docx',text:'正文',action:'grant'}),['office',{path:'文稿/报告.docx',text:'正文'}])
})
test('relative paths stay within the user-selected directory',()=>{
  for(const path of ['..','../x','D:/x','//server/share','\\temp','a:b','foo//bar','x/aux.txt','x/con','foo/.. /bar','a.','a<','com1.txt','x\0'])assert.throws(()=>command('read',{path}))
  assert.deepEqual(command('folder',{action:'list'}),['list',{path:''}])
  assert.deepEqual(command('folder',{path:'数据',action:'mkdir'}),['mkdir',{path:'数据'}])
})
test('only plain documents can be created',()=>{
  for(const path of ['a.docm','x.xlsm','x.vbs','x.exe','x.txt','a.pptm','foo.docx.zip'])assert.throws(()=>command('office',{path,text:'a'}))
  for(const path of ['a.ps1','x.cmd','x.xlsx','link.lnk'])assert.throws(()=>command('write',{path,text:'a'}))
  for(const path of ['a.docx','x.xlsx','x.pptx'])assert.equal(command('office',{path,text:'a'})[1].path,path)
  assert.throws(()=>command('write',{path:'a.md',text:'a'.repeat(60001)}))
})
test('aborted calls are not delivered',async()=>{
  const f=mock();await f.cmd()
  await assert.rejects(f.run('read',{path:'abc.txt'},'one',AbortSignal.abort()))
  assert.equal(f.events.length,0)
})
test('DSH manifest excludes legacy helpers and host',()=>{
  const p=JSON.parse(readFileSync(new URL('../package.json',import.meta.url)))
  assert.equal(p.main,'./pro/index.js')
  assert.ok(p.private)
  assert.equal(p.files.some(path=>/^(tools|client\.js|index\.js|\*)/.test(path)),false)
  assert.ok(readFileSync(new URL('../cordis.patch.yml',import.meta.url),'utf8').includes('name: '+p.name))
})
test('source distribution builds the native helper locally',()=>{
  const pkg=JSON.parse(readFileSync(new URL('../package.json',import.meta.url)))
  assert.ok(pkg.files.includes('pro/native/*.cs'))
  assert.ok(!pkg.files.some(p=>/(\.(exe|dll|pdb)$|^pro\/(bin|\*\*|$))/i.test(p)))
  for(const file of ['pro/build.js','pro/native/LocalDesktop.cs','LICENSE','README.en.md']){
    assert.ok(existsSync(new URL('../'+file,import.meta.url)),file)
  }
  for(const file of ['index.js','client.js','tools/']){
    assert.equal(existsSync(new URL('../'+file,import.meta.url)),false,file)
  }
})
