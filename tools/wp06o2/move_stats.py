import re,math,json
from pathlib import Path
root=Path(r"E:\TokyoPlatformXR")
def parse(path):
    txt=path.read_text(encoding="utf-8",errors="replace"); samples=[]
    for line in txt.splitlines():
        m=re.search(r'R6TEST.* S (\S+) ([0-9,;]+)$',line)
        if not m: continue
        for tok in m.group(2).split(';'):
            v=tok.split(',')
            if len(v)>=4:
                try:samples.append(int(v[0]))
                except:pass
    if not samples: return None
    s=sorted(samples); n=len(s)
    pct=lambda q: round(s[min(n-1,max(0,math.ceil(q*n)-1))]/1e6,3)
    return {"n":n,"Hz":round(n*1e9/sum(samples),3),"P50":pct(.5),"P95":pct(.95),"P99":pct(.99),"max":round(max(samples)/1e6,3),
            ">50ms":sum(1 for x in samples if x>50e6),">100ms":sum(1 for x in samples if x>100e6),
            ">200ms":sum(1 for x in samples if x>200e6),">500ms":sum(1 for x in samples if x>500e6)}
for p in [root/"logs/WP-06O-1/raw/fixed_moving.log", root/"logs/WP-06O-1/raw/fixed_idle_1.log",
          root/"logs/WP-06R/evidence/a3_move0.log", root/"logs/WP-06R/evidence/a3_move1.log"]:
    print(p.name, parse(p) if p.exists() else "missing")
