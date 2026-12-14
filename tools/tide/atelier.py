"""Tide Post automaton, metre-scale mesh authoring. +Y up, +Z into stage. One draw per moving part / surface."""
import math,struct,random
from pathlib import Path
from collections import defaultdict
from math import sin,cos,pi
random.seed(2126)
root=Path(__file__).resolve().parents[2]/'shared-assets/Tide'
G=defaultdict(list)
part='Case'
E,B,W,P=0,1,2,3
r= random.random
def group(s):
 global part
 part=s
def poly(pts,mat=E,c='ffffff',art='lacquer',uv=None):
 if uv is None:uv=[(.02,.02),(.98,.02),(.98,.98),(.02,.98)][:len(pts)]
 if art=='lacquer':uv=[((mat%2+(.035+u*.93))*.5,(1-mat//2+.035+v*.93)*.5) for u,v in uv]
 col=bytes.fromhex(c+('ff' if len(c)==6 else ''))
 for i in range(2,len(pts)):
  for j in (0,i-1,i):
   G[(part,art)].append(struct.pack('<5f',*pts[j],*uv[j])+col)
def face(x,y,z,w,h,art,rect=(0,0,1,1),offset=0):
 l,b,u,t=rect
 poly([(x-w/2,y-h/2,z-offset),(x+w/2,y-h/2,z-offset),(x+w/2,y+h/2,z+offset),(x-w/2,y+h/2,z+offset)],art=art,uv=[(l,b),(u,b),(u,t),(l,t)])
def box(x,y,z,w,h,d,m=E,c='ffffff',rot=0):
 a=math.radians(rot)
 vs=[(x+i*w*.5*cos(a)-j*h*.5*sin(a),y+i*w*.5*sin(a)+j*h*.5*cos(a),z+k*d*.5) for k in (-1,1) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 for q in [(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:poly([vs[i] for i in q],m,c)
def turn(x,y,z,profile,m=B,c='ffffff',n=20,ax='z',arc=(0,2*pi)):
 # turn a lathe profile around a spindle, including flared caps, lips and fluting
 def p(j,u):
  d,h=profile[j];a=arc[0]+(arc[1]-arc[0])*u/n
  return (x+cos(a)*d,y+sin(a)*d,z+h) if ax=='z' else (x+cos(a)*d,y+h,z+sin(a)*d)
 for j in range(len(profile)-1):
  for i in range(n):
   q=[p(j,i),p(j,i+1),p(j+1,i+1),p(j+1,i)]
   if not profile[j][0]:q=q[1:]
   elif not profile[j+1][0]:q=q[:3]
   poly(q,m,c)
def edge(x,y,z,R,t,m=B,c='ffffff',n=44,arc=(0,2*pi)):
 turn(x,y,z,[(R-t,t*.7),(R-t,0),(R,-t*.65),(R+t,0),(R+t,t*.7)],m,c,n,'z',arc)
def pin(x,y,z,R,m=B,c='ffffff',n=12):
 turn(x,y,z,[(R,.006),(R,0),(.75*R,-.004),(0,-.005)],m,c,n)
# Scalloped mahogany carcass with eight brass-bound pigeonholes.
box(0,.445,.26,1.92,.89,.57,W,'b59576')
box(0,.083,.25,2,.12,.68,E)
box(0,.147,.25,2.01,.023,.68,B)
for s in (-1,1):
 for j in range(2):
  for k in range(2):
   x=s*(.417+j*.336);y=.301+k*.308
   box(x,y,-.062,.317,.286,.06,W)
   box(x,y,-.098,.27,.23,.015,E,'beccdf')
   box(x,y+.032,-.111,.182,.069,.016,B)
   box(x,y+.032,-.122,.156,.048,.008,P,'d7c4a6')
   for l in range(4):box(x-.04+.027*l,y+.033,-.128,.006,.024,.002,W)
   edge(x,y-.061,-.136,.038,.006,n=16)
   pin(x,y-.027,-.136,.019)
 for x in (.203,.929):
  turn(x*s,0,-.093,[(.053,.152),(.053,.195),(.037,.213),(.032,.675),(.047,.698),(.052,.74)],B,n=10,ax='y')
box(0,.45,-.065,.325,.575,.05,E)
face(0,.47,-.096,.31,.31,'mark')
# Adjustable apron, postal scales, key escutcheons and letter slot
for y,w,h,z,d,m in [(.764,2.1,.056,.056,.85,B),(.814,2.15,.08,.055,.91,W),(.861,2.12,.024,.049,.9,B),(.98,2.06,.232,.07,.73,E),(1.199,2.18,.248,.138,.685,W),(1.314,2.2,.023,.125,.704,B)]:
 box(0,y,z,w,h,d,m)
box(0,1.188,-.309,1.575,.307,.049,B)
face(0,1.188,-.335,1.52,.285,'letter')
for s in (-1,1):
 x=s*.916
 pin(x,1.186,-.22,.104,E,n=28)
 edge(x,1.186,-.231,.091,.006)
 for j in range(5):box(x,1.153+.017*j,-.239,.101,.006,.006,B)
 for i in range(5):
  pin(s*(.151+.103*i),.916,-.308,.019,B,n=10)
 box(.696*s,.965,-.315,.34,.14,.05,B)
 box(.696*s,.965,-.349,.303,.118,.039,E)
 # enamel waveform and miniature express keys
 if s<0:
  for j in range(23):
   x=-.696+(j-11)*.01
   for k in range(2):box(x,.946+.035*k+sin(j*.58)*.013,-.371,.012,.009,.006,P,'96faff',int(34*cos(j*.58)))
 else:
  box(.696,.972,-.374,.176,.05,.004,P,'f1996a')
  for j in range(5):box(.638+j*.029,.977,-.377,.019,.022,.006,E)
  for j in range(2):pin(.638+j*.117,.94,-.374,.014,P)
# Three-centred railway arch & twin fluted brass uprights
for s in (-1,1):
 x=1.058*s
 box(x,1.83,.302,.135,1.063,.94,E)
 box(x,1.83,-.179,.135,1.065,.023,B)
 box(x,1.834,-.204,.103,1.031,.03,E)
 for j in range(9):pin(x,1.385+j*.111,-.226,.012)
 for dx in (-.066,.066):
  turn(x+dx,0,-.198,[(.027,1.316),(.027,1.39),(.017,1.426),(.015,2.156),(.027,2.18),(.027,2.287)],B,n=10,ax='y')
 for j in range(3):
  u=1.095-j*.096
  # quatrefoil brackets
  for i in range(10):
   q=(i+.5)/10*.5*pi; X=s*(.718+u*.345*cos(q));Y=2.025+u*.345*sin(q)
   box(X,Y,-.167-j*.006,.066,.022,.035,B,rot=s*math.degrees(q)-90)
 for j in range(3):
  pin(s*(.969-j*.047),2.26+j*.012,-.199,.011,B)
box(0,2.385,.306,2.187,.22,.947,E)
box(0,2.489,.248,2.297,.052,1.077,B)
box(0,2.55,.255,2.326,.077,1.096,W)
box(0,2.596,.252,2.23,.018,1.012,B)
box(0,2.385,-.188,1.58,.245,.052,B)
face(0,2.385,-.218,1.53,.223,'plate')
for s in (-1,1):
 for i in range(3):box(.919*s,2.35+.04*i,-.181,.234-.045*i,.008,.029,B)
# Crown / escapement
pin(0,2.608,-.155,.19,W,n=48)
pin(0,2.608,-.17,.165,P,n=48)
edge(0,2.608,-.182,.17,.013)
for i in range(60):
 a=i*pi/30
 box(.137*sin(a),2.608+.137*cos(a),-.182,.007 if i%5 else .012,.014 if i%5 else .034,.006,E,rot=-i*6)
pin(0,2.608,-.211,.021)
for s in (-1,1):
 for i in range(3):box(s*(.294+i*.05),2.616+.032*i,-.139,.247+.105*i,.021,.041,B)
group('Hands')
box(0,.054,0,.011,.147,.009,E)
box(-.023,.032,-.004,.016,.108,.008,P,'bb3922',rot=38)
# A small world inside the instrument. A curved matte, true parallax water, steel piers.
group('World')
for i in range(36):
 def p(j,y):
  u=j/36;return ((u-.5)*2.107,y,.746-.137*(2*u-1)**2)
 u=i/36;v=(i+1)/36
 poly([p(i,1.274),p(i+1,1.274),p(i+1,2.334),p(i,2.334)],art='sky',uv=[(.144+u*.712,0),(.144+v*.712,0),(.144+v*.712,1),(.144+u*.712,1)])
poly([(-1.09,1.332,-.21),(1.09,1.332,-.21),(1.09,1.332,.979),(-1.09,1.332,.979)],art='sea')
for j in range(14):
 x=(j-6.5)*.15
 box(x,1.414,.57,.022,.17,.048,E)
 box(x,1.48,.57,.055,.032,.064,B,'967962')
box(0,1.504,.57,2.14,.018,.068,E)
box(0,1.518,.57,2.14,.011,.069,B)
box(0,1.825,.776,2.16,1.046,.036,W)
for i in range(13):
 box((i-6)*.156,1.827,.799,.013,1.02,.019,B,'857055')
group('Rapid')
for j in range(3):
 x=(j-1)*.283
 box(x,.057,0,.275,.082,.082,P,'ee5223')
 box(x,.103,0,.276,.012,.09,E)
 box(x,.034,-.043,.273,.009,.003,P)
 for k in range(7):
  box(x+(k-3)*.036,.07,-.042,.032,.042,.006,E)
  box(x+(k-3)*.036,.069,-.046,.026,.034,.003,P,'fde3b800')
  if k in (1,5):
   box(x+(k-3)*.036,.051,-.048,.002,.069,.002,E)
  else:
   box(x+(k-3)*.036,.069,-.048,.026,.0018,.002,E)
 box(x,.015,0,.202,.014,.069,E)
 for k in (-1,1):
  box(x+k*.128,.047,-.046,.002,.062,.004,B)
  box(x+k*.109,.114,0,.035,.006,.074,E)
 for s in (-1,1):
  pin(x+s*.095,.018,-.022,.018,E,n=10)
  box(x+s*.108,.116,0,.029,.019,.067,B,'866c5e')
for i in range(2):box(.389,.132+i*.03,0,.062,.004,.009,E,rot=30 if not i else -30)
# Two hinged photo leaves, backed by lacquer. Inked date strokes in the mat.
for k in range(2):
 group(['Mio','Aoi'][k])
 box(0,0,.014,.552,.641,.026,W)
 box(0,0,-.003,.538,.629,.01,B)
 box(0,0,-.014,.515,.604,.015,P)
 face(0,.037,-.025,.484,.484,'portraits',(k*.5+.002,.003,k*.5+.498,.997))
 for j in range(4):box((j-1.5)*.034,-.252,-.024,.023,.008,.004,E)
 pin(.208,-.251,-.028,.026,P,'c73621')
 for s in (-1,1):
  for v in (-1,1):box(s*.225,.037+v*.226,-.031,.062,.013,.006,B,rot=-v*s*45)
group('Print')
box(0,0,.011,1.235,.665,.03,P)
face(0,.012,-.008,1.196,.598,'duet')
for s in (-1,1):box(s*.541,.315,-.014,.079,.031,.005,B,rot=9*s)
group('Ticket')
box(0,0,.002,.378,.17,.008,P)
face(0,0,-.003,.378,.166,'fare')
group('Boat')
# Fold lines are real creases. Paired hulls, diamond cavity, keel & raised centre tent.
for s in (-1,1):
 a=(-.216,.123,0);b=(.216,.123,0);l=(-.119,0,.044*s);h=(.119,0,.044*s);q=(0,.08,.071*s)
 poly([l,h,b,q],P,'ff4724')
 poly([l,q,a],P,'ff9564')
 poly([a,q,(0,.065,0)],P,'ba2813')
 poly([b,q,(0,.065,0)],P,'ad2312')
 poly([l,(0,.165,0),(.006,.033,.061*s)],P,'ff4b20')
 poly([(.006,.033,.061*s),(0,.165,0),h],P,'ca2b15')
 poly([l,h,(0,0,0)],P,'f15327')
for j in range(5):box(-.128+j*.017,.059-j*.002,-.055-j*.001,.01,.012,.003,E,rot=-7)
group('Stamp')
turn(0,0,0,[(.082,0),(.08,-.038),(.058,-.048),(.047,-.091),(.061,-.106),(.054,-.121),(0,-.121)],W,n=24)
edge(0,0,-.109,.055,.008,n=24)
pin(0,0,-.125,.043,P,'ed4321')
# Letter flock. Each envelope has its own axis, crease, trajectory & depth.
group('Mail')
for i in range(89):
 c=bytes((int(255*r()),int(255*r()),int(255*r()))).hex()
 w=.009+.027*r();h=w*.56
 a,b,l,t=(-w,h,0),(w,h,0),(-w,-h,0),(w,-h,0)
 poly([l,t,b,a],c=c,art='mail')
 poly([a,b,(0,-.37*h,-.009)],c=c,art='mail')
with open(root/'atelier.bin','wb') as out:
 out.write(struct.pack('<i',len(G)))
 for (g,m),v in G.items():
  for s in (g,m):out.write(bytes([len(s)])+s.encode())
  out.write(struct.pack('<i',len(v)));out.write(b''.join(v))
print(len(G),'draw groups,',sum(len(v)//3 for v in G.values()),'triangles')
