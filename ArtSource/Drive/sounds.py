"""Cuts the CC0 recordings in ArtSource/Drive/CC0 into the game's vehicle sounds (see SES_LISANSLARI.md).

Loops: the engine line is tracked, the recording is stretched so that the revs stay constant, loudness is evened out and the
end is crossfaded into the start at the best matching length. One-shots: trimmed with short fades.
    python3 ArtSource/Drive/sounds.py        needs numpy, scipy and ffmpeg (or 44.1 kHz mono WAV copies in the folder $CC0_WAV)
"""
import os,subprocess,sys,uuid
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter,sosfiltfilt,find_peaks
ROOT=Path(__file__).resolve().parents[2];SRC=Path(__file__).resolve().parent/'CC0'
DEST=ROOT/'Assets/_Game/Vehicles/Resources/Drive/Sounds';SR=44100
report=[]

def load(i):
    wav=os.environ.get('CC0_WAV')
    if wav:_,x=wavfile.read(Path(wav)/f'{i}.wav');return x/32768
    f=next(SRC.glob(f'{i}_*.mp3'))
    raw=subprocess.run(['ffmpeg','-v','error','-i',str(f),'-ac','1','-ar',str(SR),'-f','s16le','-'],stdout=subprocess.PIPE,check=True).stdout
    return np.frombuffer(raw,'<i2')/32768
def cut(i,a,b):x=load(i);return x[int(a*SR):int(b*SR)].copy()
def high(x,f):return sosfiltfilt(butter(2,f,fs=SR,btype='high',output='sos'),x)
def low(x,f):return sosfiltfilt(butter(2,f,fs=SR,btype='low',output='sos'),x)
def rms(x):return float(np.sqrt(np.mean(x*x)))

def track(x,f0,harm,jump=.035):
    """Frequency of the engine line every 512 samples, starting near f0."""
    n=8192;hop=512;pad=np.pad(x,n//2,mode='reflect');w=np.hanning(n);out=[];f=f0
    for s in range(0,len(x),hop):
        m=np.abs(np.fft.rfft(pad[s:s+n]*w,4*n));cand=f*np.linspace(1-jump,1+jump,41)
        if s==0:cand=f0*np.linspace(.93,1.07,61)
        score=sum(np.log(np.interp(cand*h,np.arange(len(m))*SR/(4*n),m)+1e-4) for h in harm)
        f=cand[int(np.argmax(score-np.abs(cand/f-1)*6))];out.append(f)
    k=np.hanning(13);k/=k.sum();return np.convolve(np.pad(out,6,mode='edge'),k,'valid')
def steady(x,f):
    """Stretches time so that the tracked line stays at its mean."""
    line=np.interp(np.arange(len(x)),np.arange(len(f))*512,f);mean=line.mean()
    phase=np.cumsum(line)/mean
    return np.interp(np.arange(int(phase[0])+1,int(phase[-1])),phase,x),mean
def even(x,win=.12):
    k=np.hanning(int(win*SR));k/=k.sum();e=np.sqrt(np.convolve(np.pad(x*x,len(k)//2,mode='reflect'),k,'same')[len(k)//2:len(k)//2+len(x)])
    return x/np.maximum(e,.25*e.max())*e.mean()
def seam(x,fade=.22,least=.55):
    """Loop length with the best match, then crossfade the surplus into the start. Returns loop and match (-1..1)."""
    k=min(int(fade*SR),len(x)//4);head=x[:k];first=int(len(x)*least);tail=x[first:]
    c=np.correlate(tail,head,'valid');p=np.cumsum(np.r_[0,tail*tail]);e=np.sqrt(np.maximum(1e-9,(p[k:]-p[:-k])[:len(c)]*np.sum(head*head)))
    r=c/e;best=int(np.argmax(r));L=first+best;q=max(0,float(r[best]))
    t=np.linspace(0,1,k);a=np.sin(t*np.pi/2);b=np.cos(t*np.pi/2)
    g=1/np.sqrt(a*a+b*b+2*a*b*q)                     # constant power for the measured similarity
    y=x[:L].copy();y[:k]=(x[:k]*a+x[L:L+k]*b)*g;return y,q
def write(name,x,level,loop):
    f=DEST/(name+'.wav');f.parent.mkdir(parents=True,exist_ok=True)
    x=x*level/rms(x);peak=np.abs(x).max()
    if peak>.97:x=np.tanh(x/peak*1.25)/np.tanh(1.25)*.97
    wavfile.write(f,SR,(x*32767).astype('<i2'))
    meta=f.with_suffix('.wav.meta')
    if not meta.exists():meta.write_text(META%uuid.uuid5(uuid.NAMESPACE_URL,'sniper/'+name).hex)
    return x
META="""fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
def loop(name,i,a,b,line=None,harm=(1,2,3),hp=28,level=.17,least=.55,fade=.22,speed=1):
    x=high(cut(i,a,b),hp);mean=None;span=''
    if line:
        f=track(x,line,harm);x,mean=steady(x,f);span=f'{f.min():.0f}-{f.max():.0f} -> {mean:.1f} Hz'
    if speed!=1:x=np.interp(np.arange(0,len(x)-1,speed),np.arange(len(x)),x)
    y,q=seam(even(x),fade,least);y=write(name,y,level,True)
    jump=abs(y[0]-y[-1]);usual=np.percentile(np.abs(np.diff(y)),99.5)
    report.append(f'{name:22} {i:>7} {a:6.1f}-{b:<6.1f} {len(y)/SR:5.2f} s  seam {jump:.3f} (usual step {usual:.3f})  match {q:.2f}  {span}')
    assert jump<=usual*1.5,name+' clicks'
def shot(name,i,a,b,hp=28,level=.16,rise=.006,fall=.15,tone=None,speed=1):
    x=high(cut(i,a,b),hp)
    if tone:x=low(x,tone)
    if speed!=1:x=np.interp(np.arange(0,len(x)-1,speed),np.arange(len(x)),x)
    n,m=int(rise*SR),int(fall*SR);x[:n]*=np.linspace(0,1,n);x[-m:]*=np.cos(np.linspace(0,np.pi/2,m))**2
    write(name,x,level,False);report.append(f'{name:22} {i:>7} {a:6.1f}-{b:<6.1f} {len(x)/SR:5.2f} s  one-shot')

def faster(name,i,a,b,over,line,harm,times,rate=1,top=.55,split=380,level=.17):
    """Higher revs of a single-cylinder engine: its recorded exhaust pulses are laid closer together instead of being pitched up,
    so the pipe keeps its size. The treble (intake, chain, valves) comes from a second recording at the same revs."""
    x=high(cut(i,a,b),30);e=low(np.abs(x),25)
    at,_=find_peaks(e,distance=int(.045*SR),prominence=.15*e.max());pre,post=int(.016*SR),int(.056*SR)
    w=np.ones(pre+post);n=int(.006*SR);m=int(.022*SR);w[:n]=np.sin(np.linspace(0,np.pi/2,n))**2;w[-m:]=np.cos(np.linspace(0,np.pi/2,m))**2
    grains=[x[p-pre:p+post]*w for p in at if p>pre and p+post<len(x)];grains=[g/rms(g) for g in grains]
    y=cut(*over);f=track(y,line,harm);y,mean=steady(y,f);y=np.interp(np.arange(0,len(y)-1,rate),np.arange(len(y)),y)
    y,_=seam(even(high(y,30)),.22,.6);hz=mean/times*rate;count=round(len(y)/SR*hz);z=np.zeros(len(y));rng=np.random.default_rng(7)
    for k in range(count):
        p=int((k+rng.normal(0,.012))*len(y)/count);g=grains[rng.integers(len(grains))]*rng.normal(1,.05)
        np.add.at(z,(np.arange(len(g))+p)%len(z),g)                          # wraps around: no seam at all
    z=np.tanh(z/rms(z)*.9);ring=np.concatenate([y,y,y]);y=high(ring,split)[len(y):2*len(y)]
    mix=write(name,z/rms(z)+y/rms(y)*top,level,True);jump=abs(mix[0]-mix[-1]);usual=np.percentile(np.abs(np.diff(mix)),99.5)
    report.append(f'{name:22} {i:>7} {len(grains)} pulses at {count/len(y)*SR:.1f} Hz + {over[0]}  {len(y)/SR:.2f} s  seam {jump:.3f} (usual step {usual:.3f})')
    assert jump<=usual*1.5,name+' clicks'

def build():
    # Ranger: petrol V6 off-roader. Line = firing frequency.
    shot('Ranger/Start',405322,.05,1.7,fall=.5);shot('Ranger/Off',405322,10.5,11.9,fall=.4)
    loop('Ranger/Idle',405322,7.2,10.5,50,(1,2,3,4),least=.6);loop('Ranger/Low',519577,20,27,112,(1,2));loop('Ranger/High',519577,3.3,4.95,104,(2/3,1,4/3,2),least=.6)
    # Titan: V8 (Chevrolet Caprice), the same engine at three speeds. Line = firing frequency.
    shot('Titan/Start',146832,3.3,5.5,fall=.9)
    loop('Titan/Idle',391671,48.9,53.1,47,(1,2,3),least=.55,fade=.3);loop('Titan/Low',391671,55.9,59.9,68,(1,1.5,2),least=.55);loop('Titan/High',391671,64.35,66.2,99,(1,2,3),least=.55)
    # Nomad: four-cylinder diesel pickup.
    shot('Nomad/Start',379914,22.85,24.3,fall=.45);shot('Nomad/Off',379914,33.3,34.6,fall=.5)
    loop('Nomad/Idle',379914,30.2,32.0,25,(1,2,3),hp=18);loop('Nomad/Low',448217,82,87,74,(1,2));loop('Nomad/High',448217,49.5,51.3,104,(1,2),least=.5)
    # Vortex: small single-cylinder quad. Line = second multiple of the firing frequency (the lowest clear one).
    shot('Vortex/Start',379915,.72,2.2,fall=.5);shot('Vortex/Off',379915,19.6,21.0,fall=.5)
    loop('Vortex/Idle',379915,9.1,11.9,least=.6);loop('Vortex/Low',419091,4.3,5.3,98,(1,1.5,2),least=.5);loop('Vortex/High',419091,3.0,4.25,104,(1,1.5,2),least=.5)
    # Falcon: single-cylinder enduro (Yamaha Tenere 250); treble of the higher revs from an on-board dirt bike recording.
    shot('Falcon/Start',379915,.72,2.2,fall=.5,speed=1.12);shot('Falcon/Off',510230,15.6,17.0,fall=.3)
    loop('Falcon/Idle',510230,2.0,9.0,least=.6,fade=.05)
    faster('Falcon/Low',510230,2,14,(450020,15.75,17.9),155,(1,4/3,2/3),3,rate=.8);faster('Falcon/High',510230,2,14,(450020,25.4,27.0),230,(1,.5,.75),4,top=.8)
    # Convoy and raid trucks: heavy diesel; the game plays it at .75 when idling.
    loop('Truck/Idle',637514,1,14,least=.6,speed=1/.75)
    # Everyone.
    shot('Common/Off',405322,10.5,11.9,fall=.4,speed=.9)
    loop('Common/Brake',104026,.24,1.0,hp=250,level=.13,least=.55,fade=.2);loop('Common/Skid',675281,5.0,7.2,hp=320,level=.15,least=.5,fade=.3)
    shot('Common/ImpactHeavy',237375,.40,3.4,level=.17,fall=.7);shot('Common/ImpactLight',332058,0,.9,hp=40,level=.2,fall=.4)
if __name__=='__main__':
    build();print('\n'.join(report))
