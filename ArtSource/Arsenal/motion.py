"""Time-normalized first-person animation keys and non-musical original Foley."""
import numpy as np, json, wave
from scipy.signal import butter,sosfilt
from design import models
from pathlib import Path
src=Path(__file__).resolve().parent
dest=src.parents[1]/'Assets/_Game/Arsenal'
def generate(i,key):
 rng=np.random.default_rng(4912+i)
 audio=dest/'Audio/Resources/Arsenal'/key;audio.mkdir(exist_ok=True,parents=True)
 rate=32000
 pitch=[.82,1.22,.74,1.4,.97,.62][i]
 for kind in ['Fire','Quiet','Reload','Bolt','Equip','Seat']:
  t=np.arange(int(rate*(1.55 if kind in ('Fire','Quiet') else .53)))/rate
  s=np.zeros_like(t)
  def pulse(start,lo,hi,decay,amp):
   a=t-start
   noise=sosfilt(butter(3,[lo*pitch,hi*pitch],btype='band',fs=rate,output='sos'),rng.normal(size=len(t)))
   s[:]+=noise/np.std(noise)*np.exp(-np.maximum(a,0)/decay)*np.clip(a*3400,0,1)*amp
  if kind in ('Fire','Quiet'):
   q=kind=='Quiet' or i==2
   pulse(0,320,2000 if q else 8700,.009 if q else .024,1)
   pulse(.004,68,198,.049 if q else .096/pitch,1.02)
   for j in range(6):pulse(.042+j*.05+i*.003,100,1350,.12 if q else .18,(.036 if q else .16)/(j+1))
   pulse(.08,1700,5500,.016,.18)
  else:
   for j,offset in enumerate({'Bolt':[0,.061,.136],'Equip':[0,.137,.205,.24],'Reload':[0,.052,.128,.258],'Seat':[0,.027,.068]}[kind]):
    pulse(offset/pitch,750,7000,.012,.55)
    pulse(offset/pitch+.004,82,410,.026,.76)
    pulse(offset/pitch+.005,1300+i*97,1360+i*97,.019,.14)
   if kind in ('Equip','Reload'):pulse(.01,520,2900,.082,.24)
  s*=np.clip((t[-1]-t)*75,0,1)
  with wave.open(str(audio/(kind+'.wav')),'wb') as f:
   f.setparams((1,2,rate,0,'NONE',''));f.writeframes((np.tanh(s*1.25)*27900).astype('<i2').tobytes())
 # normalized key time, shift (metres), rotation (degrees), magazine travel, bolt, trigger
 heft=[1.18,.74,.87,.62,1.14,1.41][i]
 roll=[-32,25,-21,34,-27,18][i]
 tracks=[]
 def add(name,length,*keys):
  frames=[]
  for row in keys:
   t,x,y,z,rx,ry,rz,mag,bolt,trig=(*row,*([0]*(10-len(row))))
   frames.append(dict(t=t,p=dict(x=x*.01,y=y*.01,z=z*.01),r=dict(x=rx,y=ry,z=rz),mag=mag,bolt=bolt,trigger=trig))
  tracks.append(dict(name=name,length=round(length,4),keys=frames))
 start=(0,);end=(1,)
 add('Idle',3.9*heft,start,(.49,0,.055,0,0,0,.25/heft),end)
 down=(3,-17,-7,32,4,roll)
 add('Equip',.46*heft,(0,*down),(.62,0,1,1,-2,-1,roll*.23),end)
 add('Unequip',.34*heft,start,(.37,1,-1,0,5,2,roll*.3),(1,*down))
 add('Fire',.28 if i==1 else .54*heft,start,(.06,0,0,-.62*heft,0,0,0,0,.16,1),(.26,0,0,0,0,0,0,0,1 if i==1 else 0,.6),(.62,0,0,0,0,0,0,0,0 if i==1 else 1),end)
 for empty in [False,True]:
  add('EmptyReload' if empty else 'Reload',1,start,(.13,0,0,0,0,0,roll*.21,.03),(.29,0,0,0,0,0,roll*.29,1),(.36,0,0,0,0,0,roll*.33,1),(.47,0,0,0,0,0,roll*.2,0),(.68,0,0,0,0,0,roll*.18),(.78,0,0,0,0,0,-3,0,1 if empty else .4),(.9,),end)
 if i==0:add('Inspect',3.6,start,(.21,-9,5,18,12,-55,-26),(.4,-8,6,17,8,-61,-19),(.62,-13,3,4,-2,10,28),(.79,-7,4,5,2,15,15),end)
 else:add('Inspect',2.1*heft,start,(.26,-10,6,16,6,-49,roll),(.64,-8,4,18,11,-57,-roll*.52),end)
 add('Sprint',.26*heft,start,(1,-5,-6,-3,18,-32,roll*.54))
 add('AimDownSight',1,start,(.4,0,0,0,0,0,roll*.08),end)
 add('AimExit',1,start,(.47,0,0,0,0,0,-roll*.065),end)
 path=dest/'Animations'/key;path.mkdir(parents=True,exist_ok=True)
 (path/'Actions.json').write_text(json.dumps(dict(tracks=tracks),indent=1))
if __name__=='__main__':
 for i,key in enumerate(models):generate(i,key)
if __name__=='__main__':
 from PIL import Image
 y,x=np.mgrid[-1:1:128j,-1:1:128j]
 a=np.clip(1-x**2-y**2,0,1)**3
 Image.fromarray(np.dstack([255+0*a]*3+[a*255]).astype('uint8')).save(dest/'Textures/Plume.png')
