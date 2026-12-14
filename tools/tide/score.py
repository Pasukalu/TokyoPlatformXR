"""The last person home • 6/8 • modal glass / felt / bowed harmonium. No sampled recordings."""
import math,wave
import numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[2]/'shared-assets/Tide/Score'
root.mkdir(exist_ok=True)
R=32000; tau=np.pi*2; rng=np.random.default_rng(2126); beat=.38
def new(sec):
 global mix
 mix=np.zeros((round(sec*R),2))
def add(at,x,pan=0):
 j=round(R*at); n=min(len(x),len(mix)-j)
 if n>0:mix[j:j+n]+=x[:n,None]*np.sqrt([.5-.48*pan,.5+.48*pan])
def times(d):return np.arange(int(d*R))/R
def note(a,k,g=.15,d=3.4,p=0,v='felt'):
 if k<0:return
 t=times(d); f=440*2**((k-69)/12);u=t*tau*f
 if v=='reed':
  u=u+.25*np.sin(t*30+f)*np.minimum(1,t*2)
  x=sum(np.sin(u*(1+c)+c*4030)+.23*np.sin(2*u*(1+c))+.19*np.sin(3*u*(1+c))+.049*np.sin(5*u*(1+c)) for c in [-.002,0,.0021])/3
  x*=np.minimum(t/.47,1)**1.7*np.minimum(1,(d-t)/.82)**2*(1+.07*np.sin(14*t))
 elif v=='bell':
  x=sum(w*np.sin(u*r)*np.exp(-t*z) for r,w,z in [(1,1,1.9),(2.72,.29,3.2),(4.18,.18,5.5),(6.33,.075,7.9)])*(1-np.exp(-t*290))
 else:
  x=np.zeros_like(t)
  for h,w in enumerate([1,.49,.26,.095,.11,.062,.028,.015],1):
   b=u*h*(1+.000103*h*h)
   x+=w*(np.sin(b)+.68*np.sin(b*1.0017))*np.exp(-t*(1.18+f*.00055+h*.51))/1.68
  x*=1-np.exp(-t*250)
  x+=rng.normal(size=len(x))*.026*np.exp(-t*67)
 add(a,x*g*np.minimum(1,(d-t)*10),p)
def noise(a,d,g,p,lo,hi,attack=.01):
 t=times(d); f=np.fft.rfftfreq(len(t),1/R)
 x=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*np.exp(-(f/hi)**2)*(1-np.exp(-(f/lo)**2)),n=len(t))
 add(a,x/np.std(x)*g*np.minimum(t/attack,1)*np.maximum(0,(d-t)/(d-attack)).clip(0,1)**2,p)
def train(a):
 for j in range(16):
  pos=a+j*.274;g=.052*np.sin((j+1)*np.pi/17)
  for k in (0,.081):
   noise(pos+k,.17,g,j/9-.8,50,480);noise(pos+k,.083,g*.36,j/9-.8,600,3800)
 for k in (56,63):note(a+.33,k,.058,2.4,-.3,'reed')
def surf(a):
 for i in range(4):
  noise(a+i*.84,3.2,.019,(-1)**i*.85,100,1510+i*430,1.43)
def finish(name,level=.8,fade=.26):
 n=int(fade*R);mix[-n:]*=np.linspace(1,0,n)[:,None]**2
 for d,g in [(.037,.16),(.059,.15),(.111,.14),(.171,.18),(.29,.145),(.43,.09),(.64,.067),(.79,.05)]:
  j=int(d*R);mix[j:]+=g*mix[:-j,::-1]
 mix[-int(.09*R):]*=np.linspace(1,0,int(.09*R))[:,None]
 x=np.tanh(mix*1.35);x*=level/max(np.max(np.abs(x)),1e-5)
 with wave.open(str(root/(name+'.wav')),'wb') as out:
  out.setparams((2,2,R,0,'NONE',''));out.writeframes((x*32766).astype('<i2').tobytes())
 print(name,len(x)/R, round(20*np.log10(np.mean(x*x)**.5),2))
# The ticket punch leaves two holes. A third note, missing on the tape, arrives in the reply.
for name in ['punch','fold','shore','rail','mio','aoi']:
 new(5 if name in ['shore','rail','mio','aoi'] else 1.5)
 if name=='punch':
  for a in [.01,.102]:
   noise(a,.121,.17,0,100,1080);noise(a,.066,.1,0,800,7100)
  note(.14,84,.15,1.25,.2,'bell')
 if name=='fold':
  for i in range(17):noise(i*.053,.106+.047*(i%3),.04+rng.random()*.06,i*.09-.78,1200,8200)
 if name=='shore':surf(0)
 if name=='rail':train(0)
 if name in ['mio','aoi']:
  yes=name=='aoi';noise(0,4.8,.005,0,400,7600,.2)
  for i,k in enumerate(([78,76,69,71,74] if yes else [69,76,-1,69,76])):
   note(.28+i*.54,k,.18,2.15,.43 if yes else -.43,'bell' if yes else 'felt')
 finish(name,.56 if name=='punch' else .46)
chords=[[38,45,54,61,64,69],[35,42,50,57,62,66],[31,38,47,54,57,62],[33,40,50,52,59,64],
 [42,49,57,61,64,69],[35,42,50,57,62,66],[31,38,47,54,59,62],[33,40,49,55,59,64],
 [38,45,54,61,64,69],[37,45,52,57,62,64],[35,42,50,57,61,66],[33,40,52,56,61,64],
 [31,38,47,54,57,62],[33,40,50,55,59,64],[38,45,54,57,62,64],[38,45,54,61,64,69]]
# Melody is answered at the sixth by a glass harmonic. Avoid quantized accompaniment.
tune=[[69,76,-1,-1,74,73],[71,-1,-1,66,-1,69],[71,74,-1,78,-1,76],[76,-1,-1,-1,-1,69],
 [73,-1,76,81,-1,80],[78,-1,-1,74,-1,71],[69,-1,71,74,-1,78],[76,-1,-1,-1,-1,-1],
 [81,-1,83,85,-1,81],[80,76,-1,73,-1,76],[78,-1,81,76,-1,74],[73,-1,-1,71,69,-1],
 [71,-1,74,78,-1,76],[76,-1,-1,69,76,-1],[74,-1,-1,-1,-1,-1],[-1]*6]
for ending in (False,True):
 seq=range(16) if not ending else [2,3,8,9,10,11,12,13,14,15]
 new(len(seq)*beat*6+3.0)
 surf(.01)
 if ending: train(2.1);surf(15.4)
 for i,b in enumerate(seq):
  at=i*6*beat+.12; c=chords[b]; amp=.77 if i<2 else (1.07 if b in [8,9,10] else .92)
  for j,k in enumerate(c[:5]):
   if j in (0,2,3,4):note(at+.03*j,k,.066*amp,3.45,(j-2)*.37,'reed')
  for j,k in enumerate([0,1,3,2,4,3]):
   if b==15 and j>2:break
   note(at+beat*j+rng.uniform(-.013,.013),c[k],(.145 if j==0 else .085)*amp,2.8,-.4+.1*j)
  for j,k in enumerate(tune[b]):
   if k<0:continue
   when=at+j*beat+.012*np.sin(i+j)
   note(when,k,.209*amp,3,.06)
   if j==0 or (j==3 and b>5):note(when+.018,k+12,.071*amp,2.8,.52,'bell')
   if b in [8,9,10,11,12,14] and j==0:note(when,k-12,.106,2.84,.27,'reed')
 note(at+.09,69,.094,3.6,-.5,'bell');note(at+.47,76,.08,3.1,.5,'bell');note(at+1.25,74,.085,3.5,0,'felt')
 finish('return' if ending else 'watch',.79,1.4)
