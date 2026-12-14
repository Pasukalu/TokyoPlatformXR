// 在独立目录运行上游完整图形流程，仅在绘制前锁定相机。固定上游保持只读。
import {createRequire} from 'node:module'
import {resolve,join} from 'node:path'
import {readFileSync,writeFileSync,cpSync,mkdirSync,existsSync,symlinkSync} from 'node:fs'
import {execFileSync} from 'node:child_process'
const up=resolve('upstream/tokyo-platform'),root=resolve('research/WP-06R-worktree/original'),out=resolve('logs/WP-06R')
const req=createRequire(join(up,'package.json')), {chromium}=req('playwright-core')
if(execFileSync('git',['-C',up,'rev-parse','HEAD']).toString().trim()!=='77e10dba6e52ea762614c1d0130e032cb2667e5c')throw Error('SHA')
mkdirSync(root,{recursive:true})
for(const a of ['src','index.html','package.json','tsconfig.json'])cpSync(join(up,a),join(root,a),{recursive:true})
for(const a of ['public','node_modules'])if(!existsSync(join(root,a)))symlinkSync(join(up,a),join(root,a),'junction')
const {createServer}=await import(new URL('file:///'+up.replaceAll('\\','/')+'/node_modules/vite/dist/node/index.js'))
const server=await createServer({root,configFile:false,cacheDir:join(root,'vite-cache'),server:{host:'127.0.0.1',port:54361,strictPort:true},plugins:[{name:'wp06r-camera',enforce:'pre',transform(code,id){
if(id.endsWith('/src/main.ts'))return code.replace('film.draw(elapsed,speed)',`const v=(window as any).probeView
if(v){camera.position.fromArray(v.p);camera.up.set(0,1,0);camera.lookAt(...v.q);camera.fov=61;camera.updateProjectionMatrix()}
film.draw(elapsed,speed)
if(v)(window as any).probeDone=v.id`)
}}]})
await server.listen()
let browser
try{
browser=await chromium.launch({channel:'chrome',headless:true,args:['--enable-gpu','--use-gl=angle','--use-angle=d3d11']})
const views=JSON.parse(readFileSync('tools/wp06r/views.json','utf8'))
for(const era of [2026,2126]){
 const page=await browser.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1,locale:'ja-JP'})
 page.on('pageerror',e=>console.error(e));page.on('console',m=>{if(m.type()==='error')console.error(m.text().slice(0,400))})
 await page.goto('http://127.0.0.1:54361/?year='+era)
 await page.locator('body.ready').waitFor({timeout:150000})
 await page.addStyleTag({content:'body > :not(canvas){visibility:hidden!important}'})
 for(const v of views.filter(v=>v.era===era)){
  await page.evaluate(v=>window.probeView=v,v)
  await page.waitForFunction(id=>window.probeDone===id,v.id)
  await page.waitForTimeout(850)
  await page.screenshot({path:join(out,'shots/original-'+v.id+'.png')})
  console.log(v.id,await page.evaluate(()=>{let c=document.querySelector('canvas'),g=c.getContext('webgl2'),e=g.getExtension('WEBGL_debug_renderer_info');return [c.width,c.height,g.getError(),e&&g.getParameter(e.UNMASKED_RENDERER_WEBGL)]}))
 }
 await page.close()
}
}finally{await browser?.close();await server.close()}
