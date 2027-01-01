# Hand-shaped cowl with a recessed face opening and asymmetrical drawcord
part('Cowl'+str(rank),'Head','Cloth')
r=rank
def fabric(x,y,z,t,j):
 f=.51*cos(8*t+j*.66)+.38*sin(t*13-j*.8)
 return x+sin(t)*f,y-.27*f,z+.47*sin(6*t+j*.84)
rings=[]
for j,(y,xrad,h,zc) in enumerate([(-13.7,8.64,8.68,166.23),(-14.08,9.54,9.31,166.61),(-12.6,10.92,11.47,166.9),(-10,11.46,12.71,167),(-6.44,12.36,14.36,166.55),(-2.14,12.5,15.45,166.3),(3,12.9,15.32,165.73),(7,12.31,14.93,165.4),(11,9.86,13.14,164.37),(14,7,9,163),(15.02,4,5,163),(15.64,1.51,2,163)]):
 row=[]
 for q in range(32):
  a=2*pi*q/32
  x,y1,z=fabric(sin(a)*xrad*(1+r*.035),y,zc+cos(a)*h,a,j)
  row.append((x,y1-min(r,2)*ramp(cos(a))**3*ramp((5-j)/4),z))
 rings.append(row)
loft('cam',rings,False)
for j in [0,2]:tube('web' if j else 'strap',rings[j]+[rings[j][0]],.43,6)
for s,l in sides:
 tube('strap',[(s*8.92,-14,164),(s*9,-14.66,159),(s*7.3,-15.28,155),(s*7.96,-15.33,151)],.24)
 oval('dark',(s*7.91,-15.29,152.61),(.69,.69,1.31),8,5)
part('Ruff'+str(rank),'Torso','Cloth')
section('pack',[(138,0,0,24.35,17),(142,0,0,26,17.33),(147,0,0,22.73,17.02),(151,0,-.63,16.5,15.6),(154,0,-1,12.34,13.77)],28,.83,func=fabric)
for j in range(3):
 tube('field',[(sin(t)*(14+j),-cos(t)*16,148+j*2.14-3*cos(t)+sin(t*3+j)) for t in [-1.25+i*.156 for i in range(17)]],1.11)
# stitched diamond net over the cape
part('Vines','Torso')
for j in range(-7,8):
 for s in [-1,1]:
  points=[]
  for k in range(7):
   a=j*.156+s*k*.089
   points.append((sin(a)*(13.6+k*2.15),-17.1*cos(a),152-k*2.01+.34*sin(j+k)))
  tube('straw' if j%3 else 'web',points,.123,4)
# Split ribbons with jagged ends. LOD1 uses alpha-test cards on the same mounts.
def fray(start,direction,down,width,length,bone,number):
 u=direction.normalized();v=down.normalized()
 right=u.cross(v).normalized()
 for j in range(number):
  key=rng.choice(['web','leaf','straw','field','leaf'])
  m=rand(.61,1.43)*length;w=rand(.41,1.35)*width
  offset=right*rand(-1,1)
  def at(t):return start+offset+v*(t*m)+right*(sin(t*3+j)*w*.61)+u*(.26+sin(2.53*t)*m*.24+t*rand(.93,1.61))
  part('Fringe'+str(r),bone)
  ps=[at(t)for t in (0,.36,.72,1)]
  if j%2:
   rings=[]
   for i,(q,a)in enumerate(zip(ps,[.31,1,.79,.034])):
    rings.append([q+right*w*t*a-u*(abs(t)*.33) for t in (-1,0,1)])
   loft(key,rings,False,True,openring=True)
  else:
   rings=[]
   for i,q in enumerate(ps):rings.append([q+right*w*(t-.42)+v*rand(-.78,.78)for t in (0,1)])
   loft(key,rings,False,True,openring=True)
  if j==0:
   part('Scrim'+str(r),bone,'Scrim')
   loft(rng.randrange(4),[[q-right*1.73*w,q+right*1.73*w]for q in ps[::2]+[ps[-1]]],False,True,openring=True)
for j in range(81+17*r):
 a=j*2.4
 top=rand(-.76,1.2);n=V((sin(a)*cos(top),cos(a)*cos(top),sin(top)))
 p=V((n.x*(13+.17*r),n.y*14.34,166+n.z*16.1))
 if n.y<-.36 and abs(p.x)<10.6 and p.z<174:continue
 fray(p,n,V((n.x*.4,n.y*.29,-1)),1.18,5.93+r*.93,'Head',3)
for j in range(141+r*31):
 a=j*2.4;z=rand(138.2,150)
 n=V((sin(a),-cos(a),.31))
 p=V((n.x*(20+(147-z)*.6),n.y*17,z))
 fray(p,n,V((n.x*.52,n.y*.39,-1)),1.3,7+r*2.3,'Torso',3)
for s,l in sides:
 for j in range(20+r*10):
  a=rand(-1.32,1.63);x=rand(20,36+r*3)
  fray(V((s*x,8*sin(a),143+9*cos(a))),V((.14*s,sin(a),cos(a))),V((s,.39*sin(a),-.35)),1.09,5+r*2,'UpperArm'+l,2)
 for j in range(6+11*r):
  a=rand(.45,2.53)
  fray(V((s*(10+10*sin(a)),-12*cos(a),rand(58,88))),V((s*sin(a),-cos(a),.15)),V((.12,0,-1)),1.27,5+1.91*r,'UpperLeg'+l,2)
 if rank>=2:
  for j in range(18):
   x=rand(54,67);a=rand(-1.4,1.3)
   fray(V((s*x,6*sin(a),143+6*cos(a))),V((.1,sin(a),cos(a))),V((s,0,-.35)),1.1,6,'LowerArm'+l,2)
 if rank==3:
  for j in range(24):
   a=rand(.5,2.54)
   fray(V((s*(10+7*sin(a)),-8*cos(a),rand(26,43))),V((s*sin(a),-cos(a),.15)),V((.18,0,-1)),1.15,8,'LowerLeg'+l,3)
part('SniperCrest','Torso')
pad('dark',(0,-15.29,126.2),(8,1.65,7),.71)
tube('ivory' if r<3 else 'gold',[(3,-16.32,128),(0,-16.32,124.61),(-3,-16.32,128)],.28,6)
for j in range(r):bar('straw',(-2+j*1.83,-16.3,123.3),(-2+j*1.83,-16.3,124.46),.26,6)
