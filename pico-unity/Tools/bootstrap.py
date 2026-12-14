"""从本机官方模板创建独立工程。只用于空目录。"""
from pathlib import Path
import re, shutil, json, sys
proj=Path(__file__).resolve().parents[1]
tpl=Path(r'E:\XR-Dev\Templates\PICO-Unity-Project-Templates\PICOXR')
sdk=Path(sys.argv[1])
assert json.loads((sdk/'package.json').read_text(encoding='utf-8-sig'))['version']=='6.3.2'
ps=proj/'ProjectSettings'
a=proj/'Assets'
assert not (ps.exists() or a.exists() or (proj/'Packages').exists())
shutil.copytree(tpl/'ProjectSettings',ps,ignore=shutil.ignore_patterns('URPProjectSettings.asset','ShaderGraphSettings.asset','Packages'))
shutil.copytree(tpl/'Assets/XR',a/'XR')
(a/'Resources').mkdir()
for f in (tpl/'Assets/Resources').glob('PXR_ProjectSetting.asset*'):
    shutil.copy2(f,a/'Resources'/f.name)
shutil.copy2(tpl/'.gitignore',proj/'.gitignore')
shutil.copytree(sdk,proj/'Packages/com.bytedance.pico.xr')
deps=json.loads((tpl/'Packages/manifest.json').read_text())['dependencies']
deps={k:v for k,v in deps.items() if k.startswith(('com.unity.modules.','com.unity.xr.')) or k in ('com.unity.inputsystem','com.unity.ugui','com.unity.timeline','com.unity.test-framework')}
(proj/'Packages/manifest.json').write_text(json.dumps(dict(dependencies=deps),indent=2))
def edit(path,subs):
    s=path.read_text(encoding='utf-8-sig')
    for src,dst in subs:
        s=re.sub(src,dst,s)
    path.write_text(s,encoding='utf-8')
edit(ps/'GraphicsSettings.asset',[(r'm_CustomRenderPipeline: .*','m_CustomRenderPipeline: {fileID: 0}'),(r'm_RenderPipelineGlobalSettingsMap:\n    UnityEngine.*','m_RenderPipelineGlobalSettingsMap: {}')])
edit(ps/'QualitySettings.asset',[(r'customRenderPipeline: \{[^}]+\}','customRenderPipeline: {fileID: 0}'),(r'antiAliasing: \d+','antiAliasing: 2')])
edit(ps/'ProjectSettings.asset',[('DefaultCompany','Pasukalu'),('productName: PICO XR','productName: Tokyo Platform XR'),('com.pico.xr.template','com.pasukalu.tokyoplatform.xr'),('bundleVersion: .*','bundleVersion: 0.1.0'),('productGUID: .*','productGUID: 544f4b594f5852763130303230323631')])
edit(ps/'EditorBuildSettings.asset',[(r'  m_Scenes:[\s\S]*?  m_configObjects:',r'  m_Scenes: []\n  m_configObjects:'),(r'    com.unity.input.settings.actions: .*\n','')])
edit(a/'Resources/PXR_ProjectSetting.asset',[('handTracking: 0','handTracking: 1'),('openMRC: 1','openMRC: 0')])
print('已初始化官方 PICO XR 模板，已隔离渲染管线与应用标识')

