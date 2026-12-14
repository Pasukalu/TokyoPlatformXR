import fs from 'node:fs';import {createHash} from 'node:crypto';import path from 'node:path';import {fileURLToPath} from 'node:url';import {execFileSync,spawn} from 'node:child_process';import {createRequire} from 'node:module';
const kit=path.dirname(fileURLToPath(import.meta.url));const root=path.resolve(process.argv[2]??'E:/TokyoPlatformXR');
const era=process.argv[3];if(!['2026','2126'].includes(era))throw Error('Usage: node run-wp05.mjs <root> <2026|2126>');
const src=path.join(root,'upstream','tokyo-platform');const work=path.join(root,'research','wp05-full-'+era);const out=path.join(root,'reports','WP-05-full',era);const sha='77e10dba6e52ea762614c1d0130e032cb2667e5c';
const git=(...args)=>execFileSync('git',['-C',src,...args],{encoding:'utf8'}).trim();
const cleanBefore=git('status','--porcelain');if(git('rev-parse','HEAD')!==sha||cleanBefore)throw Error('Upstream must match pinned SHA and be clean');
if(fs.existsSync(work))throw Error('Probe worktree exists; do not overwrite. Inspect or create a fresh worktree manually.');
if(!fs.existsSync(path.join(src,'node_modules','vite','bin','vite.js')))throw Error('Existing WP-01 node_modules missing');
fs.mkdirSync(path.dirname(work),{recursive:true});fs.mkdirSync(out,{recursive:true});
if(fs.readdirSync(out).length)throw Error('Output directory is nonempty; archive it before rerun');
git('worktree','add','--detach',work,sha);
fs.symlinkSync(path.join(src,'node_modules'),path.join(work,'node_modules'),process.platform==='win32'?'junction':'dir');
fs.copyFileSync(path.join(kit,'wp05-export.ts'),path.join(work,'src','wp05-export.ts'));

const assets=JSON.parse(fs.readFileSync(path.join(kit,'texture-sources-manifest.json'),'utf8'));
const textureDir=path.join(work,'public','wp04-source');fs.mkdirSync(textureDir,{recursive:true});
const index={};
for(const a of assets){
  if(!/^texture-sources\/(?:surfaces|rails)\/[A-Za-z0-9_.-]+\.jpg$/.test(a.path))continue;
  const input=path.join(src,...a.path.split('/'));const bytes=fs.readFileSync(input);
  if(bytes.length!==a.bytes||createHash('sha256').update(bytes).digest('hex')!==a.sha256)throw Error('Source texture verification failed: '+a.path);
  const file=path.basename(a.path);fs.writeFileSync(path.join(textureDir,file),bytes,{flag:'wx'});
  let name,role;
  if(a.path.includes('/rails/')){
    name='ballast';role=({'Diffuse.jpg':'color','AO.jpg':'ao','nor_gl.jpg':'normal'})[file];
  }else{
    const m=file.match(/^(.+)_(diff|rough|nor_gl)_\d+k\.jpg$/);
    if(!m)throw Error('Unrecognized source texture '+file);
    name=m[1];role=({diff:'color',rough:'roughness',nor_gl:'normal'})[m[2]];
  }
  if(!role)throw Error('Unmapped texture '+a.path);
  const e=index[name]??={};if(e[role])throw Error('Duplicate texture role '+name+'/'+role);
  e[role]=file;
}
fs.writeFileSync(path.join(textureDir,'index.json'),JSON.stringify(index,null,2));
fs.writeFileSync(path.join(out,'texture-index.json'),JSON.stringify(index,null,2));

function edit(file,old,next){const p=path.join(work,file);const s=fs.readFileSync(p,'utf8').replace(/\r\n/g,'\n');if(s.split(old).length!==2)throw Error(`Anchor mismatch: ${file}`);fs.writeFileSync(p,s.replace(old,next))}
edit('src/main.ts',"import * as T from 'three'","import * as T from 'three'\nimport { wp05Export, wp05Era } from './wp05-export'");
edit('src/main.ts','const raw=await buildModel()',"const raw=await buildModel()\n  if(wp05Era==='2026'){await wp05Export(raw,'2026');return}");
edit('src/main.ts','const model=await batchScene(raw)',"const model=wp05Era==='2126'?raw:await batchScene(raw)");
edit('src/main.ts','const ruins=await futureModel(raw)',"const ruins=await futureModel(raw)\n  if(wp05Era==='2126')return");
edit('src/model.ts',"import * as T from 'three'","import * as T from 'three'\nimport { wp05Export, wp05Era } from './wp05-export'");
edit('src/model.ts','const model=await batchScene(raw)',"if(wp05Era==='2126'){await wp05Export(raw,'2126');return raw}\n  const model=await batchScene(raw)");
edit('vite.config.ts',"base: './',","base: './',\n  cacheDir: '.cache/wp05-vite',");
const typeLog=fs.openSync(path.join(out,'typecheck.log'),'w');try{execFileSync(process.execPath,[path.join(work,'node_modules','typescript','bin','tsc'),'--noEmit'],{cwd:work,stdio:['ignore',typeLog,typeLog],windowsHide:true});}finally{fs.closeSync(typeLog);}
const require=createRequire(path.join(src,'package.json'));const {chromium}=require('playwright-core');
const chrome=[process.env.WP02_CHROME,process.env.ProgramFiles&&path.join(process.env.ProgramFiles,'Google','Chrome','Application','chrome.exe'),process.env['ProgramFiles(x86)']&&path.join(process.env['ProgramFiles(x86)'],'Google','Chrome','Application','chrome.exe'),process.env.LOCALAPPDATA&&path.join(process.env.LOCALAPPDATA,'Google','Chrome','Application','chrome.exe')].find(p=>p&&fs.existsSync(p));
if(!chrome)throw Error('Chrome not found; set WP02_CHROME to existing executable.');
const port=era==='2026'?5351:5352,url=`http://127.0.0.1:${port}/`;try{await fetch(url);throw Error('Port already in use')}catch(e){if(e.message==='Port already in use')throw e}
const log=fs.openSync(path.join(out,'vite.log'),'w');const server=spawn(process.execPath,[path.join(work,'node_modules','vite','bin','vite.js'),'--host','127.0.0.1','--port',String(port),'--strictPort'],{cwd:work,stdio:['ignore',log,log],windowsHide:true});
const errors=[];let browser;const transfers=new Map();try{
 let ready=false;for(let i=0;i<100;i++){if(server.exitCode!==null)throw Error('Vite exited');try{if((await fetch(url)).ok){ready=true;break}}catch{}await new Promise(r=>setTimeout(r,300))}if(!ready)throw Error('Vite not ready');
 browser=await chromium.launch({executablePath:chrome,headless:false});const page=await browser.newPage({viewport:{width:1280,height:720}});
 page.on('pageerror',e=>errors.push(String(e)));page.on('console',m=>{if(m.type()==='error')errors.push(m.text());if(m.text().startsWith('WP05 '))console.log(m.text())});
 await page.exposeFunction('__wp05Chunk',(name,b64,first,last)=>{
  if(![`${era}-static.glb`,`${era}-manifest.json`].includes(name))throw Error('Unexpected output');const file=path.join(out,name),partial=file+'.partial';
  if(first){if(transfers.has(name)||fs.existsSync(file)||fs.existsSync(partial))throw Error('Refusing overwrite');fs.writeFileSync(partial,Buffer.from(b64,'base64'),{flag:'wx'});transfers.set(name,true)}else{if(!transfers.has(name))throw Error('Transfer not initialized');fs.appendFileSync(partial,Buffer.from(b64,'base64'))}
  if(last){fs.renameSync(partial,file);transfers.delete(name)}
 });
 await page.goto(url+'?wp05='+era,{waitUntil:'domcontentloaded'});await page.waitForFunction(()=>window.__wp05Done||window.__wp05Error,{},{timeout:1800000});
 const result=await page.evaluate(()=>({done:window.__wp05Done,error:window.__wp05Error}));if(result.done!==era)throw Error(result.error||'Incomplete export');
 const file=path.join(out,`${era}-static.glb`);const fd=fs.openSync(file,'r'),header=Buffer.alloc(12);try{fs.readSync(fd,header,0,12,0)}finally{fs.closeSync(fd)};const bytes=fs.statSync(file).size;
 if(header.toString('ascii',0,4)!=='glTF'||header.readUInt32LE(4)!==2||header.readUInt32LE(8)!==bytes)throw Error('Invalid GLB header');
 const manifest=JSON.parse(fs.readFileSync(path.join(out,`${era}-manifest.json`),'utf8'));const report={sha,era,bytes,upstreamClean:git('status','--porcelain')===cleanBefore,counts:manifest.counts,browserErrors:errors};fs.writeFileSync(path.join(out,'export-report.json'),JSON.stringify(report,null,2));console.log(JSON.stringify(report,null,2));
}finally{if(browser)await browser.close();server.kill();fs.closeSync(log);fs.writeFileSync(path.join(out,'browser-errors.json'),JSON.stringify(errors,null,2));}
