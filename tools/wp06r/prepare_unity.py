from pathlib import Path
import shutil
t=Path(__file__).parent
v=Path('vrc-world-test/Assets/TokyoPlatform')
(v/'WP06R').mkdir(exist_ok=True)
src=(v/'Materials/TokyoPlatformStandardOpaque.shader').read_text(encoding='utf-8-sig')
s=src.replace('TokyoPlatform/StandardOpaque','TokyoPlatform/WP06R/Station').replace('_Color ("Color"', '''_StationField ("Station Field", 3D) = "" {}
        _EraGain ("Era gain", Float) = 1
        _Color ("Color"''').replace('surf Standard fullforwardshadows','surf Station fullforwardshadows exclude_path:deferred').replace('#pragma target 3.0','#pragma target 3.5\n        #include "StationField.cginc"')
assert 'surf Station ' in s and '_StationField' in s
(t/'Station.shader').write_text(s,encoding='utf-8')
for name in ['Station.shader','StationField.cginc','WP06RProbe.cs']:
    shutil.copyfile(t/name,v/('Editor' if name.endswith('.cs') else 'WP06R')/name)
