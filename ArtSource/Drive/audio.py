"""Vehicle foley synthesized from filtered noise, combustion impulses and resonances."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write
dest=Path(__file__).resolve().parents[2]/'Assets/_Game/Vehicles/Resources/Drive'
sr=24000
rng=np.random.default_rng(431)
def vec(d):return np.arange(round(d*sr))/sr
def noise(t,lo,hi):
 s=sosfilt(butter(3,(lo,hi),fs=sr,btype='band',output='sos'),rng.normal(size=t.size));return s/s.std()
def save(n,v,loop=False):
 if loop:
  k=sr//15;f=np.linspace(0,1,k);v[:k]=v[:k]*f+v[-k:]*(1-f);v=v[:-k]
 else:
  v[:128]*=np.linspace(0,1,128);v[-255:]*=np.linspace(1,0,255)
 write(dest/(n+'.wav'),sr,(np.tanh(v/np.std(v)*.38)*28500).astype('<i2'))
for i,b in enumerate([67,52,59,77,89]):
 t=vec(3+1/15);x=t*b+.04*np.sin(4*np.pi*t)
 p=np.exp(-10*(x%1))*(.82+.22*np.sin(x*np.pi))
 save('Motor'+str(i),.49*np.sin(x*np.pi)+np.sin(x*2*np.pi)+p*(2.5+noise(t,142,690))+.35*noise(t,24,122)+.09*noise(t,450,3120),True)
t=vec(2+1/15)
save('Horn',np.tanh(np.sin(t*2*np.pi*347)+.62*np.sin(t*2*np.pi*425)),True)
for n,a,b in [('Air',52,610),('Gravel',310,5300),('Pavement',80,890),('Spray',735,7000),('Exhaust',21,105)]:
 save(n,noise(t,a,b)*(.91+.17*noise(t,1,7)),True)
save('Skid',noise(t,1700,3800)*.51+np.sin(t*4901+6*np.sin(43*t))+.5*noise(t,330,700),True)
for n,d,b in [('Door',.51,85),('Impact',.72,63),('Shift',.22,184),('Spring',.31,140),('Glass',.81,2600)]:
 t=vec(d);env=np.exp(-t*10/d)+np.where(t>d*.24,np.exp(-(t-d*.24)*7/d),0)
 save(n,(noise(t,b*.55,b*1.7)+.4*noise(t,640,6400)+np.sin(t*6.28*b))*env)
for n in ['Start','Off']:
 t=vec(.65);p=t if n=='Start' else .65-t
 save(n,(np.sin(2*np.pi*(20*p+44*p*p))+.5*noise(t,73,250)+.24*noise(t,235,2200))*(.7+.26*np.sin(t*81))*p)
