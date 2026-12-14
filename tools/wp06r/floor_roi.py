"""机位 03 左侧阴影铺装的局部观测，分开记录投影、像素矩形，勿跨端作逐像素差。"""
from pathlib import Path
from PIL import Image,ImageStat
import json, math
base=Path("logs/WP-06R")
out={}
for label in ["original","pico","vrc","field"]:
    with Image.open(base/"shots"/(label+"-03.png")) as img:
        w,h=img.size
        rect=(round(.25*w),round(.43*h),round(.38*w),round(.54*h))
        l=img.convert('L').crop(rect)
        hist=l.histogram()
        def rank(v):
            left=math.ceil(sum(hist)*v)
            for ix,n in enumerate(hist):
                left-=n
                if left<=0:return ix
        out[label]=dict(rect=rect,p05=rank(.05),p50=rank(.5),p95=rank(.95),darkPercent=round(sum(hist[:13])*100/sum(hist),3))
print(out)
(base/"evidence"/"floor-roi.json").write_text(json.dumps(out,indent=2),encoding="utf8")
