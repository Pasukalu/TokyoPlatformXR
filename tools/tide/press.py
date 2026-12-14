"""Raster typesetting for physical letterpress inserts. No font files embedded."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import math,random
root=Path(__file__).resolve().parents[2]/'shared-assets/Tide/Print'
root.mkdir(exist_ok=True)
ink='#10243B';red='#BC3925';ivory='#FFF2D1';gold='#EDB56A';sea='#145660'
def line(x,y,s,h,c,font='yumin',align='mm',limit=9999,angle=0):
 while True:
  f=ImageFont.truetype('C:/Windows/Fonts/'+font+('.ttc' if font in ('simsun','msyh','msyhbd','meiryo','msmincho') else '.ttf'),h)
  if d.textlength(s,font=f)<limit or h<13:break
  h-=1
 d.text((x,y),s,c,font=f,anchor=align)
def card(w,h,c):
 global im,d
 im=Image.new('RGB',(w,h),c);d=ImageDraw.Draw(im)
def save(n):im.save(root/(n+'.png'))
card(1152,512,ink)
line(576,68,'P  A  S  U  K  A  L  U     /     2 0 2 6    +    2 1 2 6',29,gold,'georgia')
for j,c in enumerate('百年の残響'):
 line([159,370,556,745,973][j],[239,230,252,218,237][j],c,[190,217,125,209,222][j],ivory,'yumindb')
d.line((78,396,1074,396),gold,2);d.line((78,402,1074,402),red,4)
line(576,458,'E C H O E S    O F    A    C E N T U R Y',42,ivory,'georgia')
save('title')
card(1024,448,'#EC6B3E')
for x in range(14,1024,15):
 for y in (9,435):d.ellipse((x,y,x+5,y+5),'#88261E')
for x in (20,23): d.rectangle((x,x,1023-x,447-x),outline='#772D22',width=2)
for j in range(25):d.ellipse((800,30+16*j,805,35+16*j),ink)
line(401,83,'潮 汐 郵 便 局    /    片 道',44,ink,'yumindb')
line(400,194,'高円寺    →    帰り道',75,ink,'yumindb')
d.line((67,267,750,267),ink,3)
line(410,305,'23 : 59    /    31  AUG  2026        000  010',34,ink,'georgiab')
line(418,375,'M. MIKAZUKI     •     LAST SHIFT',35,ink,'georgia')
for j,c in enumerate('入鋏済'):line(901,106+112*j,c,76,ivory,'yumindb')
save('fare')
# The same paper slot moves through ten states. Keep the action in a separate line of type.
stories=[
('潮汐邮局，末班收信','潮汐郵便局　最終集荷','Last collection at the Tide Post Office','集齐十枚残响，在 2126 年投递','残響を十個集めて、2126年に投函','Gather ten echoes and return in 2126'),
('留给最后一个下班的人','最後に帰る人へ','For the last one to leave','按下车票，拆开澪的信','切符を押して、澪の手紙を開く','Press the ticket to open Mio’s letter'),
('我送走了所有人。今天是最后一次。','みんなを見送った。今日で最後。','I saw everyone off. Today was the last time.','再按一次，听完这面磁带','もう一度押して、テープの続きを聴く','Press again to hear the rest of the tape'),
('轮到我回家时，谁来喊我一声呢？','私が帰るとき、誰が迎えてくれるかな。','When I go home, who will be there to greet me?','替アオイ选一段声音。左边是海，右边是车。','アオイの返事を選ぶ。左は海、右は電車。','Choose Aoi’s reply. Sea on the left, train on the right.'),
('我把海装进车票了。澪，跟着潮声走。','切符に海を入れたよ。澪さん、波の音の方へ。','I put the sea in your ticket. Follow the tide, Mio.','按下纸船，把潮声送回 2026','舟を押して、波の音を2026年へ','Press the boat to send the tide back to 2026'),
('末班车开走了。这一班，专程来接你。','終電のあとに、あなたを迎えに来たよ。','The last train left. This one is just for you.','按下纸船，把列车送回 2026','舟を押して、迎えの電車を2026年へ','Press the boat to send the train back to 2026'),
('收件人　三日月澪　　高圆寺站夜班室','宛先　三日月 澪 様　高円寺駅 宿直室','To Mio Mikazuki, night office, Kōenji','寄件人　アオイ　　百年后的同一个夏夜','差出人　アオイ　百年後の同じ夏の夜','From Aoi, on the same summer night a century later'),
('澪，欢迎回家。','澪さん、おかえりなさい。','Welcome home, Mio.','アオイ　／　2126 年 8 月 31 日','アオイ　／　2126年8月31日','AOI    /    31 AUG 2126'),
('我回来了。鞋里还进了点沙子。','ただいま。靴にね、砂が入っちゃった。','I’m home. I’ve got a little sand in my shoes.','三日月澪　／　2026 年 8 月 31 日','三日月 澪　／　2026年8月31日','MIO    /    31 AUG 2026'),
('我回来了。这次，我也坐到了靠窗那一侧。','ただいま。今度は私も窓側に座れたよ。','I’m home. I finally got the window seat.','三日月澪　／　2026 年 8 月 31 日','三日月 澪　／　2026年8月31日','MIO    /    31 AUG 2026'),
('那晚的合照，背面有两个人的笔迹。','あの夜の写真の裏に、二人の筆跡がある。','Two hands wrote on the back of this photo.','轻触照片收好回信，随时可以再读','写真を押して手紙をしまう。再読できます','Press the photograph to file the letter. Replay anytime.')]
for lang in range(3):
 f=['simsun','yumindb','georgia'][lang]
 card(1536,288*len(stories),ivory)
 for i,q in enumerate(stories):
  y=i*288
  d.rectangle((0,y+6,1535,y+281),fill=ivory,outline='#C49C69',width=3)
  d.rectangle((24,y+27,33,y+258),fill=red)
  line(75,y+52,['T I D E     P O S T      /      2 1 2 6','K O E N J I      /      2 0 2 6','M I O      /      2 3 : 5 8','M I O      /      2 3 : 5 9','A O I      /      A','A O I      /      B','R E T U R N     T O     S E N D E R','A O I     /     0 0 : 0 0','M I O     /     0 0 : 0 0','M I O     /     0 0 : 0 0','P A S U K A L U      /      T I D E     P O S T'][i],36,red,'georgiab','lm')
  line(1454,y+52,'№  %02d'%(i+1),37,red,'georgia','rm')
  line(768,y+138,q[lang],78,ink,f,limit=1400)
  d.line((76,y+190,1460,y+190),'#CFB588',2)
  line(768,y+231,q[lang+3],55,sea,['msyh','meiryo','georgia'][lang],limit=1396)
 save('letter'+str(lang))
card(1536,224,ink)
line(768,76,'潮　汐　郵　便　局',98,ivory,'yumindb')
line(768,175,'T H E    T I D E    P O S T    O F F I C E      /      2 1 2 6',36,gold,'georgia')
for x in (122,1414):
 for r in (45,52):d.ellipse((x-r,98-r,x+r,98+r),outline=gold,width=3)
 d.ellipse((x-29,69,x+29,127),gold);d.ellipse((x-17,61,x+41,119),ink)
save('plate')
