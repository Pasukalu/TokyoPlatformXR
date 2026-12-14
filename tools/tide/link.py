"""Install art in both existing local Unity trees. Editor Bind bakes the final prefab and scene copy."""
from pathlib import Path
from shutil import copyfile
from hashlib import sha256
base=Path(__file__).resolve().parents[2]
a=base/'shared-assets/Tide'
def copy(src,dst):
 dst.parent.mkdir(exist_ok=True,parents=True)
 if not dst.exists() or sha256(dst.read_bytes()).digest()!=sha256(src.read_bytes()).digest():copyfile(src,dst)
for pico,project in [(True,'pico-unity'),(False,'research/ASTRA-02-worktree/vrc-world-test')]:
 assets=base/project/'Assets'
 target=assets/'Tide'
 for d in [a/'Editor',a/'Src']:
  for f in d.glob('*.*'):
   if pico and f.name in ('TideKey.cs','PostalReel.cs'):continue
   if f.name.startswith('Grove') and not pico:continue
   copy(f,target/('Editor' if d.name=='Editor' else '')/f.name)
 for d in [a,a/'Print',a/'Score']:
  for f in d.glob('*.*'):
   if f.suffix not in ['.png','.wav']:continue
   if f.stem in ['title','watch'] and pico:copy(f,assets/'Resources/Brand'/f.name)
   elif f.stem not in ['title','watch']:copy(f,target/'Media'/f.name)
 if pico:
  copy(a/'mark.png',assets/'Koenji/Textures/AppIcon.png')
 print(target)
