"""V5.3 incremental edition for the existing V5.2 trees. Keep only curated, redacted log evidence."""
from pathlib import Path
import re,json,zipfile,hashlib
base=Path(__file__).resolve().parents[2]
rep=base/'reports'; name='UNITY-XR-V5.3'
files=set()
def include(rel):
 p=base/rel
 if p.is_dir():
  for f in p.rglob('*'):
   if f.is_file() and '__pycache__' not in f.parts:files.add(f)
 else:
  assert p.is_file(),p
  files.add(p)
 meta=Path(str(p)+'.meta')
 if meta.is_file():files.add(meta)
p='pico-unity/Assets/'
v='research/ASTRA-02-worktree/vrc-world-test/Assets/'
for d in ['shared-assets/Tide','tools/tide','handover/UNITY-XR-V5.3.md','AGENTS.md','STATUS.md','docs/ASSET-LICENSES.md','docs/V5.2-PERF-BASELINE.md','upstream/tokyo-platform/LICENSE','upstream/tokyo-platform/CREDITS.md','pico-unity/ThirdParty-Norio.txt',p+'Tide',v+'Tide',v+'TokyoPlatform/Scripts/CenturyMemoryArchive.cs']:
 include(d)
for f in ['StationGame','StationItems','RailBoard']:include(p+'Koenji/Runtime/'+f+'.cs')
for f in ['Koenji/Editor/V5EchoCheck.cs','Koenji/Textures/AppIcon.png','Resources/TidePost.prefab','Resources/TideGrove.asset','Resources/Brand/title.png','Resources/Brand/watch.wav']:
 include(p+f)
for a in ['TideKey','TidePost','../TokyoPlatform/Scripts/CenturyMemoryArchive']:
 meta=base/v/('Tide/'+a+'.asset.meta')
 if meta.is_file():
  guid=re.search('guid: ([a-f0-9]+)',meta.read_text())[1]
  include(v+'SerializedUdonPrograms/'+guid+'.asset')
for q in ['Title','Question','Boat0','Boat1','Welcome0','Home0','Home1','Journal','Frame1','Frame8','VR/Frame1','VR/Frame3','VR/Frame8']:
 include('builds/Tide/'+q+'.png')
include('builds/Tide/Contact.jpg')
log=[]
for path in ['vr-bind2','vr-proof','reel','pico-bind2','final-proof','movie-check']:
 log.append('['+path+']')
 for ln in (base/'builds/Tide'/(path+'.log')).read_text('utf-8',errors='replace').splitlines():
  if re.search(r'^(TIDE |GROVE |V5 ECHO SHOT|V5ECHO |ArgumentOutOfRangeException|  at UnityEditor.Search.SearchDatabase\+|  Duration:|  Stream #0:[01]\[|Exiting batchmode successfully|Exiting without the bug reporter|frame=.*Lsize=)|Compile of 35 scripts finished',ln): log.append(ln[:380])
proof=rep/(name+'-evidence.log')
proof.write_text('\n'.join(log),'utf8');include(proof)
assert any('TIDE BOTH REPLIES PASS' in x for x in log)
assert any('GROVE ready 136' in x for x in log)
assert any('TIDE RELOAD PROOF PASS' in x for x in log)
def sha(path):
 with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def rel(f):return f.relative_to(base).as_posix()
def write(p,data):p.write_text(json.dumps(data,ensure_ascii=False,indent=2),'utf8')
index=rep/(name+'-FILE-LIST.md')
index.write_text('# '+name+' · 潮汐邮局\n\n在现有 V5.2 工程根目录使用此增量。先读 handover/UNITY-XR-V5.3.md。宣传片另附。\n\n'+'\n'.join('- '+rel(p) for p in sorted(files)),'utf8')
include(index)
vid=base/'builds/Tide/Tide-Post.mp4'
manifest=rep/(name+'-MANIFEST.json')
records={rel(p):{'sha256':sha(p),'bytes':p.stat().st_size} for p in sorted(files)}
write(manifest,{'task':name,'movie_separate':{rel(vid):sha(vid)},'files':records})
include(manifest)
out=rep/(name+'-review-bundle.zip')
with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
 for path in sorted(files):z.write(path,rel(path))
with zipfile.ZipFile(out) as z:
 assert len(z.namelist())==len(files)
 assert json.loads(z.read(rel(manifest)))['files']==records
 for path,entry in records.items():assert hashlib.sha256(z.read(path)).hexdigest()==entry['sha256'],path
h=sha(out)
Path(str(out)+'.sha256').write_text(h+'  '+out.name+'\n')
result={'count':len(files),'size':out.stat().st_size,'sha256':h,'checked':True}
write(Path(str(out)+'.verify.json'),result)
print(result)
