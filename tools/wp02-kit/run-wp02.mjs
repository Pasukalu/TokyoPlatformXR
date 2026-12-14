import fs from 'node:fs';import path from 'node:path';import {fileURLToPath} from 'node:url';import {execFileSync,spawn} from 'node:child_process';import {createRequire} from 'node:module';
const kit=path.dirname(fileURLToPath(import.meta.url));const root=path.resolve(process.argv[2]??'E:/TokyoPlatformXR');
const src=path.join(root,'upstream','tokyo-platform');const work=path.join(root,'research','wp02-probe-worktree');const out=path.join(root,'reports','WP-02-probe');const sha='77e10dba6e52ea762614c1d0130e032cb2667e5c';
const git=(...args)=>execFileSync('git',['-C',src,...args],{encoding:'utf8'}).trim();
const cleanBefore=git('status','--porcelain');if(git('rev-parse','HEAD')!==sha||cleanBefore)throw Error('Upstream must match pinned SHA and be clean');
if(fs.existsSync(work))throw Error('Probe worktree exists; do not overwrite. Inspect or create a fresh worktree manually.');
if(!fs.existsSync(path.join(src,'node_modules','vite','bin','vite.js')))throw Error('Existing WP-01 node_modules missing');
fs.mkdirSync(path.dirname(work),{recursive:true});fs.mkdirSync(out,{recursive:true});
if(fs.readdirSync(out).length)throw Error('Output directory is nonempty; archive it before rerun');
git('worktree','add','--detach',work,sha);
fs.symlinkSync(path.join(src,'node_modules'),path.join(work,'node_modules'),process.platform==='win32'?'junction':'dir');
fs.copyFileSync(path.join(kit,'wp02-probe.ts'),path.join(work,'src','wp02-probe.ts'));
function edit(file,old,next){const p=path.join(work,file);const s=fs.readFileSync(p,'utf8');if(s.split(old).length!==2)throw Error(`Anchor mismatch: ${file}`);fs.writeFileSync(p,s.replace(old,next))}
edit('src/main.ts',"import * as T from 'three'","import * as T from 'three'\nimport { wp02Probe } from './wp02-probe'");
edit('src/main.ts','const raw=await buildModel()','const raw=await buildModel()\n  await wp02Probe(raw,\'2026\')');
edit('src/model.ts',"import * as T from 'three'","import * as T from 'three'\nimport { wp02Probe } from './wp02-probe'");
edit('src/model.ts','const model=await batchScene(raw)','await wp02Probe(raw,\'2126\')\n  const model=await batchScene(raw)');
edit('vite.config.ts',"base: './',","base: './',\n  cacheDir: '.cache/wp02-vite',");
const require=createRequire(path.join(src,'package.json'));const {chromium}=require('playwright-core');
const chrome=[process.env.WP02_CHROME,process.env.ProgramFiles&&path.join(process.env.ProgramFiles,'Google','Chrome','Application','chrome.exe'),process.env['ProgramFiles(x86)']&&path.join(process.env['ProgramFiles(x86)'],'Google','Chrome','Application','chrome.exe'),process.env.LOCALAPPDATA&&path.join(process.env.LOCALAPPDATA,'Google','Chrome','Application','chrome.exe')].find(p=>p&&fs.existsSync(p));
if(!chrome)throw Error('Chrome not found; set WP02_CHROME to existing executable.');
const port=5337,url=`http://127.0.0.1:${port}/`;try{await fetch(url);throw Error('Port already in use')}catch(e){if(e.message==='Port already in use')throw e}
const log=fs.openSync(path.join(out,'vite.log'),'w');const server=spawn(process.execPath,[path.join(work,'node_modules','vite','bin','vite.js'),'--host','127.0.0.1','--port',String(port),'--strictPort'],{cwd:work,stdio:['ignore',log,log],windowsHide:true});
const errors=[];let browser;try{
  let ready=false;for(let i=0;i<100;i++){if(server.exitCode!==null)throw Error('Vite exited');try{if((await fetch(url)).ok){ready=true;break}}catch{}await new Promise(r=>setTimeout(r,300))}if(!ready)throw Error('Vite not ready');
  browser=await chromium.launch({executablePath:chrome,headless:false});const page=await browser.newPage({viewport:{width:1920,height:1080}});
  page.on('pageerror',e=>errors.push(String(e)));page.on('console',m=>{if(m.type()==='error')errors.push(m.text())});
  await page.exposeFunction('__wp02Save',(name,b64)=>{if(!/^(2026|2126)-(sample\.glb|manifest\.json)$/.test(name))throw Error('Unexpected output');fs.writeFileSync(path.join(out,name),Buffer.from(b64,'base64'),{flag:'wx'})});
  await page.goto(url+'?wp02=1',{waitUntil:'domcontentloaded'});await page.waitForFunction(()=>window.__wp02Done?.length===2,{},{timeout:180000});
  const report={sha,upstreamClean:git('status','--porcelain')===cleanBefore,outputs:{},errors};
  for(const era of ['2026','2126']){const glb=fs.readFileSync(path.join(out,`${era}-sample.glb`));const m=JSON.parse(fs.readFileSync(path.join(out,`${era}-manifest.json`),'utf8'));if(glb.toString('ascii',0,4)!=='glTF'||glb.readUInt32LE(4)!==2||glb.readUInt32LE(8)!==glb.length)throw Error('Invalid GLB header');report.outputs[era]={bytes:glb.length,selected:m.selected,counts:m.counts};}
  fs.writeFileSync(path.join(out,'probe-report.json'),JSON.stringify(report,null,2));console.log(JSON.stringify(report,null,2));
}finally{if(browser)await browser.close();server.kill();fs.closeSync(log);fs.writeFileSync(path.join(out,'browser-errors.json'),JSON.stringify(errors,null,2));}
