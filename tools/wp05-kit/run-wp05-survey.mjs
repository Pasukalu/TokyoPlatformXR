// WP-05 survey runner. Mirrors the proven WP-04A harness (pinned upstream, separate worktree,
// shared node_modules junction, anchor injection, typecheck, Vite + Playwright) but only
// collects statistics. No GLB is exported and the upstream working tree is never modified.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync, spawn } from 'node:child_process';
import { createRequire } from 'node:module';

const kit = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(process.argv[2] ?? 'E:/TokyoPlatformXR');
const src = path.join(root, 'upstream', 'tokyo-platform');
const work = path.join(root, 'research', 'wp05-survey-worktree');
const out = path.join(root, 'reports', 'WP-05-survey');
const sha = '77e10dba6e52ea762614c1d0130e032cb2667e5c';

const git = (...a) => execFileSync('git', ['-C', src, ...a], { encoding: 'utf8' }).trim();
const cleanBefore = git('status', '--porcelain');
if (git('rev-parse', 'HEAD') !== sha || cleanBefore) throw new Error('Upstream must match pinned SHA and be clean');
if (fs.existsSync(work)) throw new Error('Survey worktree exists; do not overwrite.');
if (!fs.existsSync(path.join(src, 'node_modules', 'vite', 'bin', 'vite.js'))) throw new Error('node_modules missing');
fs.mkdirSync(path.join(root, 'logs', 'WP-05'), { recursive: true });
fs.mkdirSync(out, { recursive: true });
if (fs.readdirSync(out).length) throw new Error('Output directory is nonempty; archive it before rerun');

git('worktree', 'add', '--detach', work, sha);
fs.symlinkSync(path.join(src, 'node_modules'), path.join(work, 'node_modules'), process.platform === 'win32' ? 'junction' : 'dir');
fs.copyFileSync(path.join(kit, 'wp05-survey.ts'), path.join(work, 'src', 'wp05-survey.ts'));

function edit(file, old, next) {
  const p = path.join(work, file);
  const s = fs.readFileSync(p, 'utf8');
  if (s.split(old).length !== 2) throw new Error(`Anchor mismatch: ${file}`);
  fs.writeFileSync(p, s.replace(old, next));
}
edit('src/main.ts', "import * as T from 'three'", "import * as T from 'three'\nimport { wp05Survey } from './wp05-survey'");
edit('src/main.ts', 'const raw=await buildModel()', "const raw=await buildModel()\n  await wp05Survey(raw,'2026')");
edit('src/model.ts', "import * as T from 'three'", "import * as T from 'three'\nimport { wp05Survey } from './wp05-survey'");
edit('src/model.ts', 'const model=await batchScene(raw)', "await wp05Survey(raw,'2126')\n  const model=await batchScene(raw)");
edit('vite.config.ts', "base: './',", "base: './',\n  cacheDir: '.cache/wp05-vite',");

const typeLog = fs.openSync(path.join(root, 'logs', 'WP-05', 'typecheck.log'), 'w');
let typeOk = true;
try {
  execFileSync(process.execPath, [path.join(work, 'node_modules', 'typescript', 'bin', 'tsc'), '--noEmit'], { cwd: work, stdio: ['ignore', typeLog, typeLog], windowsHide: true });
} catch { typeOk = false; } finally { fs.closeSync(typeLog); }
if (!typeOk) throw new Error('TypeScript typecheck failed; see logs/WP-05/typecheck.log');

const require = createRequire(path.join(src, 'package.json'));
const { chromium } = require('playwright-core');
const chrome = [process.env.WP02_CHROME, process.env.ProgramFiles && path.join(process.env.ProgramFiles, 'Google', 'Chrome', 'Application', 'chrome.exe'), process.env['ProgramFiles(x86)'] && path.join(process.env['ProgramFiles(x86)'], 'Google', 'Chrome', 'Application', 'chrome.exe'), process.env.LOCALAPPDATA && path.join(process.env.LOCALAPPDATA, 'Google', 'Chrome', 'Application', 'chrome.exe')].find((p) => p && fs.existsSync(p));
if (!chrome) throw new Error('Chrome not found');

const port = 5348;
const url = `http://127.0.0.1:${port}/`;
const log = fs.openSync(path.join(root, 'logs', 'WP-05', 'vite.log'), 'w');
const server = spawn(process.execPath, [path.join(work, 'node_modules', 'vite', 'bin', 'vite.js'), '--host', '127.0.0.1', '--port', String(port), '--strictPort'], { cwd: work, stdio: ['ignore', log, log], windowsHide: true });
const errors = [];
let browser;
try {
  let ready = false;
  for (let i = 0; i < 120; i++) {
    if (server.exitCode !== null) throw new Error('Vite exited');
    try { if ((await fetch(url)).ok) { ready = true; break; } } catch {}
    await new Promise((r) => setTimeout(r, 300));
  }
  if (!ready) throw new Error('Vite not ready');
  browser = await chromium.launch({ executablePath: chrome, headless: false });
  const page = await browser.newPage({ viewport: { width: 640, height: 360 } });
  page.on('pageerror', (e) => errors.push(String(e)));
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  await page.exposeFunction('__wp05Save', (name, json) => {
    if (!/^(2026|2126)-survey\.json$/.test(name)) throw new Error('Unexpected output ' + name);
    fs.writeFileSync(path.join(out, name), json, { flag: 'wx' });
  });
  await page.goto(url + '?wp05=1', { waitUntil: 'domcontentloaded' });
  await page.waitForFunction(() => window.__wp05Done?.length === 2, {}, { timeout: 600000 });

  // Cross-era comparison: both surveys ran in the same page, so UUIDs are comparable.
  const a = JSON.parse(fs.readFileSync(path.join(out, '2026-survey.json'), 'utf8'));
  const b = JSON.parse(fs.readFileSync(path.join(out, '2126-survey.json'), 'utf8'));
  const matsA = new Map(a.materials.map((m) => [m.uuid, m]));
  const matsB = new Map(b.materials.map((m) => [m.uuid, m]));
  const texA = new Set(a.textures.map((t) => t.uuid));
  const texB = new Set(b.textures.map((t) => t.uuid));
  const sharedMats = [...matsA.keys()].filter((u) => matsB.has(u));
  const sharedTex = [...texA].filter((u) => texB.has(u));
  const comparison = {
    note: 'Both surveys ran in one page session, so UUID identity is meaningful across eras.',
    materials: { era2026: matsA.size, era2126: matsB.size, shared: sharedMats.length, only2026: matsA.size - sharedMats.length, only2126: matsB.size - sharedMats.length },
    textures: { era2026: texA.size, era2126: texB.size, shared: sharedTex.length, only2026: texA.size - sharedTex.length, only2126: texB.size - sharedTex.length },
    counts2026: a.counts, counts2126: b.counts,
    sharedMaterialTriangles2026: sharedMats.reduce((s, u) => s + (matsA.get(u).triangles ?? 0), 0),
    sharedMaterialTriangles2126: sharedMats.reduce((s, u) => s + (matsB.get(u).triangles ?? 0), 0),
    upstreamCleanAfter: git('status', '--porcelain') === cleanBefore,
    browserErrors: errors,
  };
  fs.writeFileSync(path.join(out, 'cross-era-comparison.json'), JSON.stringify(comparison, null, 2));
  console.log(JSON.stringify(comparison, null, 2));
} finally {
  if (browser) await browser.close();
  server.kill();
  fs.closeSync(log);
}
