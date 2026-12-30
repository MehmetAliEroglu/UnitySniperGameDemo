"""Original non-musical sound effects. No recordings or external assets."""
from pathlib import Path
from scipy import signal
from scipy.io.wavfile import write
import numpy as np
dest=Path(__file__).resolve().parents[2]/'Assets/_Game/LivingWorld/Resources/Living'
rng=np.random.default_rng(9713)
sr=24000
n=sr*8
t=np.arange(n)/sr
def band(a,b):
 return signal.sosfilt(signal.butter(3,(a,b),'bandpass',fs=sr,output='sos'),rng.normal(size=n))
def grains(count,rate):
 impulses=np.zeros(n);impulses[rng.integers(0,n,count)]=rng.uniform(.1,1,count)**2
 return signal.lfilter([1],[1,-np.exp(-rate/sr)],impulses)
def save(name,x):
 x=x/np.max(np.abs(x))
 x[:960]*=np.linspace(0,1,960);x[-960:]*=np.linspace(1,0,960)
 write(dest/(name+'.wav'),sr,(x*29800).astype('<i2'))
save('Downpour',band(270,6700)*(.37+grains(2200,150))+band(55,650)*1.1)
save('Canopy',band(1350,9600)*(.08+grains(375,38))*(.4+.35*np.cos(2*np.pi*t/4))+band(430,1200)*.24)
save('Rapids',band(100,1850)*1.8+band(1500,6000)*.43+band(660,2050)*grains(1450,110))
save('Thunder',(band(28,169)*4+band(160,720)*np.exp(-3*t)+band(42,95)*6)*np.exp(-.47*t)*(.6+grains(27,4)))
