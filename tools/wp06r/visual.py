"""读取未加工截图，输出描述性统计与离线对照页。全部数据来自原始像素，未做曝光补偿。"""
from PIL import Image, ImageChops, ImageStat
from pathlib import Path
import json, hashlib
D=Path('logs/WP-06R'); S=D/'shots'; E=D/'evidence'
def read(n):return Image.open(S/(n+'.png')).convert('RGB')
def av(im):return [round(v,3) for v in ImageStat.Stat(im).mean]
def box(im,x,y,r=54):return av(im.crop((x-r,y-r,x+r,y+r)))
v=json.loads(Path('tools/wp06r/views.json').read_text('utf8'))
data={};dif={}
for view in v:
    id=view['id']
    for label in ['original','pico','vrc','field']:
        key=label+'-'+id;im=read(key);l=im.convert('L');h=l.histogram();n=sum(h)
        data[key]=dict(size=im.size,mean=av(im),Y8mean=round(ImageStat.Stat(l).mean[0],2),pct0_12=round(100*sum(h[:13])/n,3),pct245_255=round(100*sum(h[245:])/n,3))
    ref=read('vrc-'+id);f=read('field-'+id);diff=ImageChops.difference(ref,f)
    dif[id]=dict(rgbAbs=av(diff),pixelChange=sum(diff.convert('L').histogram()[1:]))
    assert dif[id]['pixelChange']>5000
chart={};em=read('chart-emit')
for k in ['ref','emit','muted','reset','hdr']:
    im=read('chart-'+k);diff=ImageChops.difference(im,em)
    chart[k]=dict(diffFromEmit=av(diff),bbox=diff.getbbox(),meanRGB=[[box(im,x,y,38) for x in (279,611,936,1263,1589,1925)] for y in (752,1079,1407)])
cards={}
for k in ['on','off','restore']:
    im=read('cards-'+k)
    cards[k]=dict(sha256=hashlib.sha256((S/('cards-'+k+'.png')).read_bytes()).hexdigest(),meanRGB=[[box(im,x,y,58) for x in (498,745,992,1239,1486,1733)]for y in (726,957,1188,1419)])
(E/'pixels.json').write_text(json.dumps(dict(views=data,vrcDelta=dif,chart=chart,cards=cards),indent=1))
print('Y8/black',[(q['id'],[(data[k+'-'+q['id']]['Y8mean'],data[k+'-'+q['id']]['pct0_12']) for k in ('original','pico','vrc','field')])for q in v])
print('cards',cards['on']['meanRGB'])
print('chart',[(k,r['diffFromEmit'],r['meanRGB'][1][0],r['meanRGB'][1][5]) for k,r in chart.items()])
template=Path('tools/wp06r/viewer.template').read_text(encoding='utf8')
Path('reports/WP-06R-visual.html').write_text(template.replace('@@VIEWS@@',json.dumps(v,ensure_ascii=False)).replace('@@DATA@@',json.dumps(data)),encoding='utf8')

