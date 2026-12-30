"""Metres. X right, Y nose, Z up. Run with Blender 4.3.2 in background."""
import bpy,sys,math,json,os,random
from pathlib import Path
from mathutils import Vector as V, Euler, Matrix
from math import pi,tau,cos,sin,sqrt
src=Path(__file__).resolve().parent
dest=src.parents[1]/'Assets/_Game/Vehicles/Resources/Drive'
name=sys.argv[-1];id=['Ranger','Titan','Nomad','Vortex','Falcon'].index(name)
r=[.436,.414,.468,.327,.345][id];ax=[1.42,1.53,1.59,.723,.756][id];track=[.916,.956,.954,.494,0][id]
width=[1.0,1.054,1.044,.535,.239][id]
bike=id==4;small=id>=3;truck=id==2;titan=id==1
front=ax+(.23 if small else .83);rear=-ax-(.25 if small else 1.04 if truck else .91)
wheelz=r
sx=-.46 if not small else 0
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0
def material(n):
 m=bpy.data.materials.new(n);m.use_nodes=True
 nodes=m.node_tree.nodes;link=m.node_tree.links.new
 b=nodes['Principled BSDF']
 def texture(key,x,y):
  t=nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(dest/(key+'.png')),check_existing=True);t.location=(x,y)
  if key!='Finish':t.image.colorspace_settings.name='Non-Color'
  return t
 a=texture('Finish',-720,400);d=texture('Packed',-850,80)
 split=nodes.new('ShaderNodeSeparateColor');split.location=(-420,60);link(d.outputs[0],split.inputs[0])
 link(split.outputs[0],b.inputs['Metallic']);sub=nodes.new('ShaderNodeMath');sub.operation='SUBTRACT';sub.inputs[0].default_value=1;sub.location=(-340,-100);link(d.outputs[1],sub.inputs[1]);link(sub.outputs[0],b.inputs['Roughness'])
 link(a.outputs[0],b.inputs['Base Color'])
 t=texture('Detail',-710,-330);nm=nodes.new('ShaderNodeNormalMap');nm.location=(-340,-360);link(t.outputs[0],nm.inputs[1]);link(nm.outputs[0],b.inputs['Normal'])
 if n=='Glass':
  b.inputs['Alpha'].default_value=.235;b.inputs['Metallic'].default_value=.4
 if n in ['Beam','Tail','Dash','Reverse']:
  link(a.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value={'Beam':1.6,'Tail':1.15,'Dash':.67,'Reverse':.05}[n]
 return m
mats={k:material(k) for k in ['Shell','Glass','Beam','Tail','Dash','Reverse']}
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def part(key,p=(0,0,0),shader='Shell'):
 global current
 current=key
 if key not in parts:parts[key]=[V(p),shader,[],[],[],[]]
def face(v,t,sm=False,uv=None):
 p,sh,vs,fs,uvs,smooth=parts[current];k=len(vs);vs.extend([V(a)-p for a in v]);fs.append(tuple(range(k,k+len(v))))
 smooth.append(sm)
 if uv==None:uv=[(0,0),(1,0),(1,1),(0,1)] if len(v)==4 else [(.5+.49*cos(tau*j/len(v)),.5+.49*sin(tau*j/len(v))) for j in range(len(v))]
 uvs.extend([((t%4+.014+u*.972)/4,1-(t//4+.986-a*.972)/8) for u,a in uv])
def quad(p,u,v,t):
 p=V(p);u=V(u)/2;v=V(v)/2;face([p-u-v,p+u-v,p+u+v,p-u+v],t)
def span(A,B,t,sm=False):
 for j in range(len(A)):face([A[j-1],A[j],B[j],B[j-1]],t,sm)
def join(rings,t,sm=False,cap=True):
 for a,b in zip(rings,rings[1:]):span(a,b,t,sm)
 if cap:face(rings[0][::-1],t);face(rings[-1],t)
def tile(p,d,t,rot=(0,0,0),bevel=.0):
 a,b,c=[i*.5 for i in d];mat=Euler(rot).to_matrix();p=V(p)
 h=min(a*.64,b*.64,c*.74,bevel) if lod<2 else 0
 def ring(x,y,z,f):
  q=[(-x,-y),(x,-y),(x,y),(-x,y)] if not f else [(-x+f,-y),(x-f,-y),(x,-y+f),(x,y-f),(x-f,y),(-x+f,y),(-x,y-f),(-x,-y+f)]
  return [p+mat@V((u,v,z)) for u,v in q]
 rings=[ring(a,b,-c,0),ring(a,b,c,0)] if not h else [ring(a-h,b-h,-c,h*.24),ring(a,b,-c+h,h),ring(a,b,c-h,h),ring(a-h,b-h,c,h*.24)]
 join(rings,t)
def pipe(p,q,a,t,b=None,n=10):
 p=V(p);q=V(q);axis=(q-p).normalized();u=axis.orthogonal().normalized();v=axis.cross(u);n=max(4,n//[1,1,2,3][lod])
 join([[o+(u*cos(tau*i/n)+v*sin(tau*i/n))*s for i in range(n)] for o,s in [(p,a),(q,a if b==None else b)]],t,True)
def ring(p,axis,radius,thick,t,count=36):
 p=V(p);w=V(axis).normalized();a=w.orthogonal().normalized();b=w.cross(a);count=max(9,count//(lod+1))
 m=8 if lod==0 else 5
 join([[p+(a*cos(tau*j/count)+b*sin(tau*j/count))*(radius+thick*cos(tau*i/m))+w*thick*sin(tau*i/m) for i in range(m)] for j in range(count+1)],t,True,False)
def lathe(p,s,profile,n,t):
 out=[]
 for x,d in profile:out.append([p+V((s*x,d*cos(i*tau/n),d*sin(i*tau/n))) for i in range(n)])
 if s>0:out.reverse()
 join(out,t,True,False)
def wheel(s,e):
 c=V((s*track,e*ax,r));w=(.071 if bike else .128 if small else .146)*(.92 if bike and e==1 else 1)
 part('Wheel'+('F' if e>0 else 'B')+('L' if s<0 else 'R'),c)
 n=[52,32,20,12][lod]
 profile=[(-w*.7,r*.53),(-w,r*.64),(-w*.99,r*.79),(-w*.8,r*.937),(-w*.55,r*.966),(w*.55,r*.966),(w*.8,r*.937),(w,r*.79),(w,r*.64),(w*.7,r*.53)]
 if lod>=2:profile=[(-w,r*.53),(-w,r*.86),(-w*.71,r),(w*.71,r),(w,r*.86),(w,r*.53)]
 lathe(c,s,profile,n,5)
 if lod<2:
  for j in range(44 if not lod else 26):
   a=tau*j/(44 if not lod else 26)
   for b in ([1,-1] if lod==0 else [0]):
    q=a+b*.022
    tile(c+V((b*w*.385,-r*.969*sin(q),r*.969*cos(q))),(w*(.99 if b else 1.7),.084*r,.062*r),5,(q,0,b*.19))
 for f in ([s,-s] if bike else [s]):
  p=c+X*(f*w)
  lathe(c,f,[(0,r*.52),(.91*w,r*.581),(w,r*.576),(w,r*.515),(.57*w,r*.448)],n,8 if titan or bike else 6)
  if lod<2:
   for size in [.61,.806,.827]:ring(p,X,r*size,.0037,9,n)
  if not bike or lod<2:pipe(c+X*(f*w*.12),c+X*(f*w*.29),r*.43,25,n=n)
  pipe(p-X*f*w,p+X*f*.008,r*.172,6,n=14)
  for j in range(24 if bike and lod<2 else 10 if titan else 7 if truck else 6):
   a=tau*j/(24 if bike and lod<2 else 10 if titan else 7 if truck else 6)
   pipe(p+V((.007*f,r*.116*cos(a),r*.116*sin(a))),p+V((-f*w*.21,r*.531*cos(a+.17),r*.531*sin(a+.17))),.007 if bike else .048 if not titan else .028,8 if bike or titan else 9,.006 if bike else .027,n=5)
   if lod==0 and not bike:
    pt=p+V((.01*f,r*.12*cos(a),r*.12*sin(a)));pipe(pt,pt+X*f*.014,.011,8,n=6)
  if lod<2:pipe(p+X*f*.008,p+X*f*.017,r*.072,15,n=10)
 if not bike:
  part('Strut'+('F' if e==1 else 'B')+('L' if s<0 else 'R'),c)
  a=c-X*s*w*1.25;b=a+V((-.13*s,0,r*.96))
  pipe(a,b,.05,25,.029)
  if lod==0:
   for j in range(7):ring(a.lerp(b,.15+.1*j),b-a,.067,.011,24,12)
  pipe(c,c-X*s*track*.74,.048,9)
def dash():
 p=V((sx,.502,1.18)) if not small else V((0,.46,1.132 if bike else 1.006))
 part('Cabin')
 if not small:
  tile((0,.733,1.075),(1.78,.55,.318),6,bevel=.082)
  tile((0,.447,1.146),(1.766,.067,.144),14,bevel=.023)
  tile((sx,.496,1.302),(.546,.196,.079),5,bevel=.04)
  tile((sx,.411,1.155),(.493,.09,.266),9,bevel=.03)
  tile((0,.47,.979),(.506,.216,.521),6,(.16,0,0),.06)
  for x in [-.796,-.192,.188,.778]:
   tile((x,.388,1.107),(.103,.069,.158),8,bevel=.009)
   tile((x,.349,1.11),(.095,.015,.14),5)
   for j in range(6):tile((x,.337,1.052+.022*j),(.089,.023,.008),25)
  for j in range(3):
   a=V((-.61+.123*j,.696,.561));tile(a,(.083,.05,.121),5,(-.27,0,0));pipe(a,a+V((0,.09,.198)),.012,25)
  tile((.477,.448,.935),(.452,.054,.227),9,bevel=.024);tile((.478,.413,.991),(.141,.022,.031),8)
  tile((0,-.01,.635),(.29,.94,.22),9,bevel=.056)
  for x in [-.071,.071]:ring((x,-.221,.743),Z,.055,.007,25)
  pipe((.108,-.11,.701),(.108,.061,.82),.019,7)
  for x in [-.095,0,.095]:
   pipe((x,.372,.918),(x,.319,.918),.029,8,n=18);pipe((x,.319,.918),(x,.31,.918),.025,5,n=16)
  pipe((-.268,.391,1.048),(-.268,.374,1.048),.021,15,n=14)
  part('Shifter',(0,.156,.727));pipe((0,.156,.727),(0,.156,.91),.014,8);tile((0,.156,.908),(.077,.087,.082),7,bevel=.026)
  part('Mirror',(0,.48,1.783));tile((0,.48,1.783),(.278,.053,.089),9,bevel=.022);quad((0,.452,1.783),X*.25,Z*.07,10);pipe((0,.48,1.783),(0,.563,1.896),.013,6)
  part('Instruments',shader='Dash');quad((0,.336,1.105),X*.259,Z*.15,18)
  for j in range(6):quad((-.097+j*.039,.332,.992),X*.03,Z*.015,11 if j!=2 else 12)
 else:
  tile(p,(.337,.132,.178),9,bevel=.028)
 for k in range(2):
  c=p+V(((2*k-1)*(.078 if small else .115),-.075 if small else -.149,0))
  d=.062 if small else .088
  part('Instruments',shader='Dash');quad(c,X*d*2,Z*d*2,k+16)
  part('Cabin');ring(c,X*0+Y,d,.006,8)
  c-=Y*.006;part(['Speed','RPM'][k],c);tile(c+Z*d*.342,(.006,.006,d*.862),12);pipe(c,c-Y*.008,.011,8)
 part('Steering',(sx,.208,1.002) if not small else (0,.442,p.z-.06))
 if not small:
  c=V((sx,.208,1.002))
  ring(c,Y,.19,.021,7,64);ring(c,Y,.168,.004,25,54)
  pipe(c+Y*.142,c-Y*.015,.066,6,n=24)
  for i in [-1,1]:
   tile(c+X*i*.115,(.12,.039,.045),6,bevel=.011)
   for j in range(3):tile(c+V((i*(.084+j*.021),-.023,0)),(.016,.012,.021),8)
  for i in [-1,1]:pipe(c+X*i*.031-Z*.048,c+X*i*.021-Z*.18,.014,8)
  quad(c-Y*.018,X*.071,Z*.071,20);tile(c+Z*.189,(.018,.047,.044),15)
 else:
  for s in [-1,1]:
   a=V((0,.442,p.z-.06));b=a+V((s*.284,-.092,.125));c=b+V((s*.156,-.046,-.011))
   pipe(a,b,.023,8);pipe(b,c,.029,5);pipe(b,c+Y*.091,.009,8)
   for j in range(8):ring(b.lerp(c,j/8),c-b,.029,.002,9,12)
def auto():
 W=width;f=front;b=rear
 roof=1.952 if not titan else 2.01
 tail=-.681 if truck else b+.173
 part('Body')
 tile((0,(b+f)/2,.464),(1.51,f-b-.13,.133),9,bevel=.058)
 # shaped bonnet and rear sill
 def section(y,z,w,lo):
  return [V((x*w,y,v)) for x,v in [(-.97,lo),(-1,z-.16),(-.93,z-.055),(-.66,z),(.66,z),(.93,z-.055),(1,z-.16),(.97,lo)]]
 join([section(y,z,w,lo) for y,z,w,lo in [(.861,1.293,W,.98),(1.18,1.32,W,.997),(f-.216,1.214,W,.982),(f-.053,1.149,W*.984,.903),(f,1.057,W*.918,.829)]],id)
 for sign in [-1,1]:
  a=V((sign*W*.592,.965,1.303));pipe(a,(sign*W*.576,f-.241,1.223),.015,id,.012)
 tile((0,b+.143,.881),(W*1.86,.292,.655),id,bevel=.073)
 if truck:
  tile((0,(b+tail)/2,.788),(1.73,tail-b,.067),9)
  for j in range(13):tile((-.712+j*.119,(b+tail)/2,.834),(.053,tail-b,.038),6)
  for s in [-1,1]:pipe((s*.765,tail-.12,1.51),(s*.765,tail-.783,1.156),.057,25)
 tile((0,(tail+.5)/2,roof),(W*1.706,.633-tail,.113),id,bevel=.053)
 for s in [-1,1]:
  # Side sheets use an actual wheel opening along the lower boundary.
  samples=[(b,.513)]
  for a in [-ax,ax]:
   for j in range(17):samples.append((a-(r+.109)*cos(j*pi/16),r+(r+.109)*sin(j*pi/16)))
   for j in range(16):
    lo=j*pi/16;hi=(j+1)*pi/16
    pt=lambda ang,rad,x:V((s*x,a-rad*cos(ang),r+rad*sin(ang)))
    for k,m,u,v,t in [(r+.054,r+.066,W-.19,W+.096,9),(r+.066,r+.144,W+.096,W+.1,5),(r+.144,r+.16,W+.1,W-.01,id)]:
     face([pt(lo,k,u),pt(hi,k,u),pt(hi,m,v),pt(lo,m,v)],t)
  samples.extend([(-.42,.506),(.816,.506),(f,.485)]);samples.sort()
  for (y,z),(u,v) in zip(samples,samples[1:]):
   if y>=-.42 and u<=.816:continue
   def top(q):return 1.219-.095*max(0,q-1.2)
   face([(s*W,y,z),(s*W,u,v),(s*W,u,top(u)),(s*W,y,top(y))],id)
  tile((s*.926,.01,.445),(.273,ax*2-1.091,.121),5,bevel=.04)
  if lod<2:
   for j in range(16):tile((s*1.034,-.632+j*.082,.504),(.106,.039,.017),25)
  def side(y,z):return V((s*(W-.023-.165*max(0,z-1.204)),y,z))
  top=roof-.056
  for y0,y1 in [(.966,.571),(tail,tail+.119),(-.426,-.397)]:
   pipe(side(y0,1.19),side(y1,top),.068,id,.057,8)
  pipe(side(tail,1.187),side(-.41,1.187),.051,id)
  if not truck:
   mid=tail*.59
   pipe(side(mid,1.19),side(mid,top),.049,9)
   part('Glass',shader='Glass')
   face([side(tail,1.21),side(-.415,1.21),side(-.392,top),side(tail+.11,top)],10)
   part('Body');tile((s*(W+.017),-.93,1.101),(.053,.189,.039),9,bevel=.016)
  if lod<2 and not truck:
   pipe((.721*s,tail+.152,roof+.106),(.721*s,.444,roof+.106),.029,9)
   for j in range(3):pipe((s*.72,tail+.18+j*.977,roof+.04),(s*.72,tail+.18+j*.977,roof+.109),.034,9)
  # front door origin at the leading hinge
  pivot=side(.882,.84);D='L' if s<0 else 'R';part('Door'+D,pivot)
  outline=[(-.42,.509),(.806,.509),(.816,.712),(.912,.865),(.916,1.207),(-.42,1.207)]
  join([[side(y,z)+X*s*dx for y,z in outline] for dx in [-.078,.035]],id)
  tile((s*(W+.021),.212,.641),(.036,1.154,.101),5,bevel=.014)
  tile((s*(W+.042),.225,1.153),(.021,1.221,.014),15 if not titan else 8)
  tile((s*(W+.041),-.218,1.097),(.077,.194,.043),9,bevel=.017)
  tile((s*(W-.113),.171,.873),(.073,1.09,.51),7,bevel=.032)
  tile((s*(W-.166),.134,.927),(.135,.474,.077),9,bevel=.026)
  for a,b1 in [((-.405,1.196),(-.386,top)),((-.386,top),(.573,top)),((.573,top),(.934,1.196)),((.934,1.196),(-.405,1.196))]:
   pipe(side(*a),side(*b1),.032,5)
  pipe(side(.76,1.285),(s*(W+.23),.681,1.367),.033,9)
  tile((s*(W+.189),.66,1.391),(.243,.141,.143),id,bevel=.049)
  tile((s*(W+.189),.589,1.39),(.199,.012,.107),10,bevel=.005)
  if lod<2:quad((s*(W+.017),.35,.827),Y*s*.36,Z*.084,28+id)
  part('Pane'+D,pivot,'Glass');face([side(-.41,1.194),side(.937,1.194),side(.574,top),side(-.393,top)],10)
  part('Body')
  pipe((s*W,.898,.602),(s*W,.898,1.178),.046,id)
  pipe((s*W,-.43,.509),(s*W,-.43,1.187),.038,5)
 part('Glass',shader='Glass')
 face([(-W+.053,.965,1.242),(W-.053,.965,1.242),(W-.134,.566,top),(-W+.134,.566,top)],10)
 face([(-W+.048,tail,1.204),(W-.048,tail,1.204),(W-.169,tail+.11,top),(-W+.169,tail+.11,top)],10)
 part('Body')
 if truck:tile((0,tail,.905),(1.846,.113,.68),id)
 tile((0,b-.027,.56),(2*W+.044,.205,.228),9,bevel=.08)
 part('Bumper',(0,f,.575));tile((0,f+.016,.575),(2*W+.044,.205,.228),9,bevel=.08)
 part('Body')
 tile((0,f+.073,.784),(W*1.993,.131,.313),9,bevel=.056)
 tile((0,f+.151,.938),(W*1.22,.075,.395),5,bevel=.037)
 for j in range(11):
  if titan:tile((0,f+.192,.776+j*.032),(1.154,.022,.014),25)
  else:tile((-.54+j*.108,f+.194,.925),(.059,.029,.314),25 if truck else 6,bevel=.011)
 tile((0,f+.209,.93),(.187,.021,.182),8,bevel=.01)
 quad((0,f+.223,.931),-X*.177,Z*.177,20)
 for y,d in [(f+.137,-1),(b-.111,1)]:
  quad((0,y,.587),X*d*.44,Z*.119,19)
 quad((0,b-.008,.998),X*.47,Z*.099,28+id)
 tile((0,b-.044,.817),(.369,.13,.072),9,bevel=.023)
 tile((0,b-.023,.689),(.525,.041,.165),6,bevel=.016)
 quad((0,b-.046,.691),X*.464,Z*.118,19)
 if titan:
  for a in [-1,1]:
   tile((a*W*.969,-.991,.616),(.093,1.027,.059),8)
  tile((0,-.532,roof+.052),(1.267,1.66,.043),10,bevel=.02)
  for y in [-1.56,.266]:pipe((-.78,y,roof+.113),(.78,y,roof+.113),.037,6)
 if truck:
  for sig in [-1,1]:
   tile((sig*.94,(b+tail)*.5,1.184),(.184,tail-b,.12),5,bevel=.038)
   tile((sig*.865,(b+tail)*.5,1.023),(.06,tail-b,.433),9)
   pipe((sig*.774,tail-.106,1.704),(sig*.774,tail-.106,1.146),.064,25)
  pipe((-.774,tail-.106,1.704),(.774,tail-.106,1.704),.064,25)
 if not truck:
  tile((0,tail+.084,roof+.026),(1.802,.371,.096),9,bevel=.032)
  tile((0,tail-.101,roof+.016),(.512,.038,.042),12)
  pipe((-.19,tail-.039,1.22),(.346,tail-.011,1.362),.014,9)
  pipe((.126,tail-.026,1.336),(.692,tail-.03,1.336),.016,5)
 for s in [-1,1]:
  pipe((.699*s,b-.017,.722),(.699*s,b-.017,1.16),.009,5)
  tile((s*(W+.017),-.898,1.153),(.027,.878,.014),15 if not titan else 8)
 for s in [-1,1]:
  si='L' if s<0 else 'R'
  part('Body')
  tile((s*.786,f+.109,.951),(.396,.12,.223),6,bevel=.049)
  tile((s*.825,b-.023,.935),(.189,.116,.431),5,bevel=.042)
  if not titan:pipe((s*.635,f+.173,.471),(s*.635,f+.173,.662),.031,24)
  if lod<2:
   pipe((s*.65,b+.29,.408),(s*.65,b-.12,.408),.061,8,n=18)
   pipe((s*.65,b-.124,.408),(s*.65,b-.13,.408),.047,5,n=18)
  part('Lamp'+si,shader='Beam')
  for a in [-1,1]:
   if titan:tile((s*.784,f+.175,.947+a*.043),(.323,.016,.035),11,bevel=.007)
   else:
    p=V((s*.782+a*.081,f+.17,.955));pipe(p,p+Y*.023,.068,10,n=18);ring(p+Y*.028,Y,.064,.009,11,24)
  tile((s*.872,f+.143,.717),(.122,.03,.039),11)
  part('Stop'+si,shader='Tail');tile((s*.825,b-.089,.997),(.141,.027,.221),12,bevel=.012)
  part('Reverse',shader='Reverse');tile((s*.825,b-.09,.834),(.141,.026,.073),11)
  if lod<2:
   c=V((s*.408+.22,.985,1.284));part('Wiper'+si,c)
   pipe(c,c-X*.42+Z*.031,.009,5);pipe(c-X*.12+Z*.032,c-X*.634+Z*.057-Y*.018,.012,9)
  part('Body')
 if id==0:
  for j in range(7):pipe((-.75,-1.79+j*.339,2.086),(.75,-1.79+j*.339,2.086),.024,6)
  for s in [-1,1]:
   pipe((.728*s,-1.83,2.159),(.728*s,.349,2.159),.021,9)
   for y in [-1.72,-.78,.241]:pipe((.728*s,y,2.072),(.728*s,y,2.159),.023,9)
  tile((0,-1.151,2.201),(1.14,.842,.209),6,bevel=.065)
  for a in [-.412,.412]:tile((a,-1.151,2.309),(.047,.849,.024),17-2)
 if lod<2:
  part('Cabin')
  for seat in ([-.233] if truck else [-.233,-1.25]):
   for x in [-.459,.459]:
    tile((x,seat,.701),(.644,.603,.219),7,bevel=.085)
    tile((x,seat-.286,1.063),(.638,.187,.713),7,(.119,0,0),.071)
    for d in [-1,1]:
     tile((x+d*.263,seat-.201,1.056),(.129,.171,.55),9,(.119,0,0),.054)
     pipe((x+d*.117,seat-.315,1.386),(x+d*.117,seat-.315,1.568),.014,8)
    tile((x,seat-.339,1.559),(.407,.177,.221),7,bevel=.065)
    tile((x+.25*(1 if x>0 else -1),seat-.111,1.101),(.046,.026,.66),5)
    for j in range(6):tile((x,seat-.177, .878+j*.078),(.371,.029,.058),22 if titan else 6,bevel=.012)
  dash()
if small:exec((src/'trails.py').read_text())
report={}
for lod in range(4):
 parts={}
 col=bpy.data.collections.new('Level '+str(lod));bpy.context.scene.collection.children.link(col)
 if small:trails()
 else:auto()
 for s in ([1] if bike else [-1,1]):
  for e in [-1,1]:wheel(s,e)
 if lod==0:
  # Finger segments and wrist cuffs for the driver-only steering pose.
  for sign in [-1,1]:
   pt=V((sign*.365,.331,1.185 if bike else 1.067)) if small else V((sx+sign*.175,.208,1.068))
   part('Grip'+('L' if sign<0 else 'R'),pt)
   wrist=pt+V((sign*.041,-.086,-.077))
   pipe(wrist,wrist+V((sign*.074,-.235,-.164)),.056,21,.081,13)
   pipe(wrist,wrist+V((0,.046,.032)),.058,9,.057,12)
   tile(pt+V((0,-.031,0)),(.087,.068,.106),7,bevel=.028)
   for j in range(4):
    a=pt+V((sign*.029,-.033,-.04+j*.024))
    b=a+V((sign*.012,.064,-.004))
    pipe(a,b,.015,9,.013,8);pipe(b,b-X*sign*.055,.013,5,.009,8)
   pipe(wrist,pt+V((-sign*.041,-.012,.017)),.023,7,.016,9)
 if id==0 and lod==0:
  part("Service")
  tile((0,0,.06),(1.031,.866,.12),25,bevel=.045)
  tile((0,0,.853),(.791,.57,1.49),3,bevel=.067)
  tile((0,0,1.451),(.817,.611,.851),28,bevel=.057)
  tile((0,-.32,1.548),(.688,.113,.407),5,bevel=.035)
  quad((0,-.381,1.551),X*.625,Z*.302,18)
  quad((0,-.295,.561),X*.481,Z*.5,20)
  for j in range(4):tile((-.224+.151*j,-.323,1.209),(.091,.06,.059),9)
  for j in range(19):
   def hose(a):return (.404+.296*sin(a),0,1.011+.703*cos(a))
   pipe(hose(j*pi/19),hose((j+1)*pi/19),.032,5)
  pipe((.451,0,1.34),(.464,0,1.681),.061,21)
  part("Can")
  tile((0,0,.184),(.251,.151,.367),0,bevel=.021)
  for j in [-1,1]:pipe((-.095*j,-.081,.073),(.095*j,-.081,.291),.011,21)
  pipe((.088,0,.359),(.088,0,.402),.03,3)
  tile((-.044,0,.392),(.111,.04,.039),9,bevel=.01)
  part("Kit");tile((0,0,.108),(.446,.227,.21),25,bevel=.029)
  tile((0,0,.177),(.454,.239,.027),5)
  for j in [-1,1]:tile((j*.143,-.118,.169),(.037,.025,.062),8)
  tile((0,0,.234),(.163,.047,.039),5,bevel=.014)
 for key,(p,sh,vs,fs,uvs,smooth) in parts.items():
  if not vs:continue
  nm='L'+str(lod)+'_'+key;m=bpy.data.meshes.new(nm);m.from_pydata(vs,[],fs);m.update()
  m.uv_layers.new().data.foreach_set('uv',[q for pair in uvs for q in pair])
  for pol,v in zip(m.polygons,smooth):pol.use_smooth=v
  m.materials.append(mats[sh]);o=bpy.data.objects.new(nm,m);o.location=p;col.objects.link(o)
  m.calc_loop_triangles()
  report[nm]=[len(m.loop_triangles),list(p),sh]
for key,p in {'Right':X,'Up':Z,'North':Y,'CabView':(sx,-.185,1.614) if not small else (0,-.345,1.617 if bike else 1.53),'NoseView':(0,front-.55,1.435 if not small else 1.24),'Seat':(sx,-.19,1.072 if not small else 1.12)}.items():
 o=bpy.data.objects.new(key,None);o.location=p;bpy.context.scene.collection.objects.link(o)
file=str(dest/(name+'.fbx'))
bpy.ops.export_scene.fbx(filepath=file,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_mesh_modifiers=False)
for col in bpy.data.collections:
 if col.name!='Level 0':col.hide_viewport=True;col.hide_render=True
for g in ['L0_GripL','L0_GripR']+(['L0_Service','L0_Kit','L0_Can'] if id==0 else []):bpy.data.objects[g].hide_render=True;bpy.data.objects[g].hide_set(True)
for im in bpy.data.images:
 if im.source=='FILE':im.filepath='//../../Assets/_Game/Vehicles/Resources/Drive/'+Path(im.filepath).name
bpy.ops.wm.save_as_mainfile(filepath=str(src/(name+'.blend')),compress=True,relative_remap=False)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=file,use_anim=False)
for key,(count,center,sh) in report.items():
 o=bpy.data.objects[key];m=o.data;m.calc_loop_triangles()
 assert len(m.loop_triangles)==count and m.uv_layers and m.materials
 assert (o.matrix_world.translation-V(center)).length<.0001,key
 assert all(math.isfinite(a) for v in m.vertices for a in v.co)
 assert all(0<=a<=1 for t in m.uv_layers[0].data for a in t.uv)
for key in ['Right','North','Up','Seat','NoseView','CabView']:assert bpy.data.objects.get(key)
(src/(name+'.json')).write_text(json.dumps(report,indent=1))
print('PASS',name,len(report),[sum(v[0] for k,v in report.items() if k.startswith('L'+str(i))) for i in range(4)])
