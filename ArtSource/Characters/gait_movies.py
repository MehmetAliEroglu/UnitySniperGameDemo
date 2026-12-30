"""Encode actual Cycles frames at 30fps, then at 50% speed, without interpolation."""
from pathlib import Path
import sys,subprocess
src,dest=map(Path,sys.argv[1:3])
font='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
tmp=src/'encoded';tmp.mkdir(exist_ok=True)
def ff(*args):
 subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-filter_complex_threads','1','-y',*map(str,args)],check=True)
def title(text,x,y,size=19,color='0xedf2ee'):
 return f"drawtext=fontfile={font}:text='{text}':x={x}:y={y}:fontsize={size}:fontcolor={color}"
def reel(tag,label,num,loops,compare=False):
 sources=[tag] if not compare else ['old_'+tag,tag]
 opts=[];filters=[]
 for i,name in enumerate(sources):
  assert len(list((src/name).glob('*.png')))==num,name
  opts+=['-framerate','30','-i',src/name/'%04d.png']
  filters.append(f'[{i}:v]hqdn3d=6:5:3:3,scale=500:600:flags=lanczos,setsar=1,format=yuv420p[c{i}]')
 prefix='[c0][c1]hstack, ' if compare else '[c0]'
 labels=title(label,18,14)
 if compare:
  labels+=','+title('ÖNCE',18,658,18,'0xe6b790')+','+title('SONRA',518,658,18,'0x92e5c2')
 else:
  labels+=','+title('KUZGUN    /    HAREKET',18,658,16,'0x92e5c2')
 base=prefix+'pad=iw:ih+90:0:46:0x14242b,'+labels+',split[a][b]'
 filters.append(base)
 for i,key,count,rate in [(1,'a',loops,1),(2,'b',max(1,loops//2),2)]:
  filters.append(f'[{key}]loop=loop={count-1}:size={num}:start=0,setpts={rate}*N/(30*TB),fps=30,'+
    title('1×' if rate==1 else '0.5×','w-tw-18',14,19,'0xf3c976')+f'[v{i}]')
 filters.append('[v1][v2]concat=n=2:v=1:a=0[out]')
 f=tmp/(tag+'_ab.mp4') if compare else dest/(str(index).zfill(2)+'_'+tag+'.mp4')
 ff(*opts,'-filter_complex',';'.join(filters),'-map','[out]','-c:v','libx264','-preset','veryfast','-crf','17','-threads','2','-pix_fmt','yuv420p','-movflags','+faststart',f)
 print(f,flush=True)
 return f
jobs=[('walk_side','Yürüyüş   /   Yan',30,4),('walk_front','Yürüyüş   /   Ön',30,4),('run_side','Koşu   /   Yan',20,6),('run_front','Koşu   /   Ön',20,6),('run_back','Koşu   /   Arka',20,6),('accelerate','Yürüyüşten koşuya',51,2),('stop','Koşudan duruşa',45,2)]
for index,job in enumerate(jobs,1):
 reel(*job)
pieces=[reel(*jobs[0],True),reel(*jobs[2],True)]
lst=tmp/'list.txt';lst.write_text(''.join("file '"+str(f.resolve())+"'\n"for f in pieces))
ff('-f','concat','-safe','0','-i',lst,'-c','copy','-movflags','+faststart',dest/'08_karsilastirma.mp4')
