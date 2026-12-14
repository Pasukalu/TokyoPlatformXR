from pathlib import Path
from statistics import median
import re,math,json,csv
L=Path('logs/WP-06R');E=L/'evidence';raw=L/'raw'
def pct(data,q):return round(sorted(data)[math.ceil(q*len(data))-1],4) if data else None
def q3(d):return [pct(d,x) for x in [.50,.95,.99]]
def write(name,value): (E/name).write_text(json.dumps(value,indent=2,ensure_ascii=False),encoding='utf8')
groups={};windows=[]
for f in sorted(E.glob('a[23]_*.log')):
    text=f.read_text('utf8')
    times=[s[:18] for s in text.splitlines() if 'BEGIN ' in s or 'END ' in s]
    assert len(times)==2,(f,times)
    if f.name.startswith('a2_') and (raw/'pxr2.txt').exists():
        lines=[s for s in (raw/'pxr2.txt').read_text('utf-8-sig').splitlines() if times[0]<=s[:18]<=times[1] and 'Pkg=com.pico.spatial.runtime,' in s]
        f.with_suffix('.pxr').write_text('\n'.join(lines)+'\n',encoding='utf8')
    samples=[[int(z)/1e6 for z in v] for v in re.findall(r'(\d+),(\d+),(\d+),(\d+);',text)]
    end=list(map(int,re.search(r'n=(\d+) commits=(\d+) casts=(\d+)',text).groups()))
    assert len(samples)==end[0],(f,len(samples),end)
    rows=re.findall('FPS=(\\d+)/\\d+.*?FrmCpu=([.0-9]+)ms,FrmGpu=([.0-9]+)ms,FrmTime=([.0-9]+)ms',f.with_suffix('.pxr').read_text('utf8'))
    pss,rss=map(int,re.search(r'TOTAL PSS:\s+(\d+)\s+TOTAL RSS:\s+(\d+)',f.with_suffix('.mem').read_text()).groups())
    key=re.sub(r'\d+$','',f.stem).rstrip('_')
    windows.append(dict(id=f.stem,begin=times[0],end=times[1],n=end[0],sideEffects=end[1],casts=end[2],pssKiB=pss,rssKiB=rss,rate=round(len(samples)*1000/sum(v[0] for v in samples),3),runtimeN=len(rows)))
    pool=groups.setdefault(key,[[],[],[],[],[]]);pool[0].extend(samples);pool[1].extend([list(map(float,r)) for r in rows]);pool[2].append(pss);pool[3].append(end[1]);pool[4].append(end[2])
write('windows.json',windows)
summary={}
for name,(arr,pxr,pss,side,rays) in groups.items():
    dt,wall,cpu,native=map(list,zip(*arr))
    fps,rcpu,rgpu,rt=map(list,zip(*pxr)) if pxr else ([],[],[],[])
    summary[name]=dict(n=len(dt),windows=len(pss),appHz=round(len(dt)*1000/sum(dt),2),dt=q3(dt),wall=q3(wall),threadCpu=q3(cpu),native=q3(native),commits=sum(side),casts=sum(rays),pssMiB=round(median(pss)/1024,1),runtimeN=len(fps),pxrFps=q3(fps),pxrCpu=q3(rcpu),pxrGpu=q3(rgpu),pxrFrame=q3(rt))
    print(name,summary[name]['appHz'],q3(dt),pct(wall,.95),pct(cpu,.95),pct(fps,.50),pct(rgpu,.50),sum(side),sum(rays))
write('performance.json',summary)
host=[r for r in csv.reader((E/'host.csv').read_text().splitlines()) if len(r)==4 and '08:55:30'<=r[0]<'08:58:01']
if host:print('host',len(host),*[q3([float(r[k]) for r in host]) for k in [1,2,3]])
if (E/'unity.jsonl').exists():
    stats=[json.loads(line) for line in (E/'unity.jsonl').read_text().splitlines()]
    write('editor-windows.json',[dict(label=x['label'],id=x['id'],wall=q3(x['camRenderWallMs']),used=x['usedBytes']) for x in stats])
    for label in ('vrc','field'):
        ds=[k for x in stats if x['label']==label for k in x['camRenderWallMs']];print(label,len(ds),q3(ds))

