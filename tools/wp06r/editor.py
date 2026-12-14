"""调用已有 MCP stdio 客户端，复制既有小型项目，询问材质支持并验证本地打包。"""
import subprocess,os,sys,runpy,shutil,json,time
from pathlib import Path
h=runpy.run_path('tools/pico/probe-editor-mcp.py')
work=Path('research/WP-06R-worktree/editor').resolve()
logs=Path('logs/WP-06R/raw/editor').resolve();logs.mkdir(parents=True,exist_ok=True)
src=Path('pico-spatial/editor-scene')
shutil.copytree(src/'Sources',work/'Sources',dirs_exist_ok=True)
proj=work/'TokyoPlatformXR.spatialproject';shutil.copyfile(src/proj.name,proj)
env=dict(os.environ,VK_DRIVER_FILES=h['NV_ICD'],VK_ICD_FILENAMES=h['NV_ICD'])
p=subprocess.Popen(['cmd','/c',h['PICO_CLI'],'editor','start','--install-path',r'E:\XR-Dev\PICO\sdk\6.3\editor','--project',str(proj),'--headless','--wait-timeout','90','--log-file',str(logs/'editor.log')],stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,encoding='utf8',errors='replace',env=env)
m=h['McpStdio'](p)
def save(n,v):
    (logs/(n+'.json')).write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def call(n,args={}):
    ret=m.request('tools/call',dict(name=n,arguments=args),timeout=50)
    save(n,ret)
    s=str(ret.get('result',{}).get('content',[ret])[0].get('text',ret))
    print(n,s[:140],flush=True);return s
try:
    res=m.request('initialize',dict(protocolVersion='2024-11-05',capabilities={},clientInfo=dict(name='wp06r',version='1.0')),timeout=110)
    save('init',res); assert 'result' in res,res
    m.notify('notifications/initialized',{})
    tools=m.request('tools/list',{})['result']['tools'];save('inventory',[v['name'] for v in tools])
    for name in ['get_editor_capabilities','list_project_scenes','get_material_capabilities','material_list_templates']:
        call(name)
    call('add_asset_to_scene',dict(asset_path='Sources/Assets/feature-test.glb',entity_name='R6Sample'))
    time.sleep(3);call('analyze_scene_performance')
    call('pack_project',dict(project_dir=str(work),output_bundle=str(work/'r6.bundle'),compress_textures=False))
    for i in range(18):
        time.sleep(2)
        status=call('get_pack_status').lower()
        if any(q in status for q in ['completed','failed','succeeded','cancelled','not running']):break
finally:
    (logs/'stderr.txt').write_text('\n'.join(m.stderr_lines),encoding='utf8')
    p.stdin.close()
    try:p.wait(timeout=10)
    except subprocess.TimeoutExpired:p.terminate()

