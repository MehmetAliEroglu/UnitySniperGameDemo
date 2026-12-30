def stock():
 # Distinct load-bearing silhouettes and back plates
 profiles=[
 [(1,2),(25,1.6),(25,-1.3),(21,-3.5),(12,-3.1),(4,-8),(4,-10),(1,-10)],
 [(1,1),(25,1),(25,-1.6),(11,-1.6),(8,-4),(5,-5),(4,-10),(1,-10)],
 [(1,2),(25,1.5),(29,-3),(24,-5),(14,-4.5),(6,-9.9),(1,-10)],
 [(1,2),(27,1.4),(30,-4.6),(21,-3.5),(14,-5.3),(6,-10.2),(1,-10.4)],
 [(1,1.7),(25,1.5),(25,-2.3),(20,-2.3),(10,-2.1),(6,-4),(6,-9.5),(1,-9.5)],
 [(1,2),(25,1.5),(25,-4.1),(20,-5.1),(18,-3.9),(7,-3.9),(6,-10.3),(1,-10.3)]]
 plate('butt','sand' if iD in [2,3,4] else 'slate',profiles[iD],1.94,.26,corner=.28)
 if iD in [0,4,5]:
  p=pick([(3,-10.4),(9,-10.4),(23,-3.6),(23,-2),(18,-3),(8,-8.2),(3,-8.2)],0,0,0,[(2,-9),(6,-9),(23,-3.1),(23,-1.7),(6,-7),(2,-7)],[(3,-10.5),(14,-10.5),(18,-5),(16,-3),(12,-8),(3,-8)])
  plate('keel','black',p,1.54,.23)
  side('brace','orange' if E else 'steel',[(4,-10),(8,-10),(10,-9),(4,-9)],1.53,.08,.03) if iD!=4 else None
 if iD==1:
  cyl('post','steel',5,25,1.5,-1)
  box('runner','black',4,18,1.03,-4.4,-3.6)
  plate('web','sand',[(2,-10),(6,-10),(15,-4),(12,-4),(4,-8)],1.39,.16)
 if iD==3:
  plate('wrist','sand',[(19,-2),(28,1.5),(35,-4.7),(31,-10),(25,-6.1)],1.88,.21,corner=.25)
 panelmat='carbon' if E or iD==4 else 'grip'
 side('insert',panelmat,[(2.3,1),(5,.7),(7,-2),(4,-7.83),(2.4,-8.3)],1.92,.19,.09,corner=.24,q=1.45)
 side('stocktrim','orange',[(2.23,1.34),(4.88,1.34),(7.74,-1.58),(7.41,-1.78)],1.95,.13,.034)
 if lod<2:
  for j in range(5):
   x=8+j*2.5
   side('rear'+str(j),'pit',rect(x,x+1.84,-1.53,-.85),1.935,.1,.025,corner=.22)
  for j,x in enumerate([3.4,22.3]):pin('stk'+str(j),x,-.62,2.12 if not j else 1.94,.44)
 if E:
  for j in range(3):
   x=9.5+j*1.3
   side('spline'+str(j),'orange',[(x,-9.26+j*.64),(x+.4,-9.06+j*.64),(x+1.08,-7.8+j*.64),(x+.67,-8+j*.64)],1.528,.07,.025)
 if iD in [4,5]:
  cyl('shoe','steel',-12.25,-7.85,.77,0,4.4,axis='Z')
  cyl('foot','rubber',-12.88,-12.16,1.57,0,4.4,axis='Z')
def magazine():
 drop=pick(13,19,10,12,14,16)
 rake=pick(-.85,3.6,.32,1,0,-1)
 width=pick(8.7,8.9,8.2,7.6,9,10)
 x=48-width/2;u=x+width
 plate('mag','black',[(x,-6.35),(u,-6.35),(u+rake,-drop),(x+rake,-drop)],1.98,.15)
 plate('base','slate',[(x+rake-.35,-drop+.25),(u+rake+.35,-drop+.25),(u+rake+.35,-drop-.59),(x+rake-.35,-drop-.59)],2.24,.13,corner=.13)
 n=pick(4,3,1,2,5,3)
 for j in range(n):
  a=x+.42+(width-.5)*j/n;b=a+(width-.5)/n-.36
  p=[(a,-7.54),(b,-7.54),(b+.88*rake,-drop+.66),(a+.88*rake,-drop+.66)]
  side('flute'+str(j),'carbon' if E else 'steel' if iD!=2 else 'sand',p,1.965,.14,.055,corner=.22)
 if lod<2:
  side('heeltrim','orange',rect(x+rake+.37,u+rake-.37,-drop-.27,-drop-.08),2.23,.042,.02)
  if iD==5:
   for j in range(4):side('band'+str(j),'slate',rect(x-.5,u-.55,-9-1.5*j,-8.6-1.5*j),2.095,.18,.06)
def flank():
 # Paired rails and a protective screen bezel. The display faces the eye.
 if E:
  side('sweep','orange',[(27.8,-1.25),(30,-1.25),(32,-2.57),(38,-2.57),(39.3,-1.41),(52,-1.41),(51.8,-1.17),(39.3,-1.17),(37.9,-2.31),(32.13,-2.31),(30.22,-1.03),(27.8,-1.03)],2.47,.069,.02)
  box('console','black',23.4,30.8,3.22,-1.27,2.67,.24,corner=.28)
  panel('dash','orange',[(-3.34,-1),(3.34,-1),(3.34,2.66),(-3.34,2.66)],23.11,23.64,.12,'X',corner=.44)
  panel('glass','screen',[(-3.19,-.87),(3.19,-.87),(3.19,2.52),(-3.19,2.52)],22.96,23.16,.06,'X',corner=.36)
  panel('wing','slate',[(2,1.03),(6.92,1.03),(7.3,1.51),(7.3,3.67),(6.73,4.14),(2,4.14)],25.34,29,.19,'X',corner=.14)
  panel('bezel','orange',[(2.87,1.12),(6.91,1.12),(7.18,1.49),(7.18,3.63),(6.73,4.03),(2.87,4.03)],25.16,25.42,.09,'X',corner=.12)
  panel('lcd','screen',[(2.98,1.29),(6.76,1.29),(7,1.57),(7,3.53),(6.64,3.87),(2.98,3.87)],24.97,25.2,.08,'X',corner=.1,q=3.1,label='lcd')
  if lod<2:
   for j in range(3):side('led'+str(j),'orange',rect(26.65+j*.92,27.06+j*.92,-.51,1.72),3.19,.1,.02)
   for j in range(10):
    x=43.4+j*.87
    side('skirt'+str(j),'steel',[(x,-6.47),(x+.31,-6.47),(x+.62,-5.95),(x+.31,-5.95)],2.54,.09,.03)
 else:
  p=pick(None,[(27,-2),(33,-4),(31,-5),(26,-3)],[(23,-1),(30,-1),(33,-4.6),(29,-5),(22,-3)],[(25,-1),(32,-2),(33,-5.5),(27,-5.4)],[(24,0),(29,0),(31,-3),(32,-5.7),(27,-4)],[(22,1.8),(27,1.8),(32,-4),(26,-5),(22,-4)])
  side('shield','sand',p,1.85,.84,.14,corner=.24)
  pin('joint',27,-1.43,2.71,.46)
def front():
 lathe('spine','steel',[(53,1.91),(57,1.91),(58,1.53),(L,1.53),(L+2,1.29),(tip-3,1.29)],N=(36,16,9))
 cyl('joint','black',53.8,55.75,3.1,bev=.14,N=10,phase=pi/10)
 cyl('choker','orange',55.68,56.11,2.96,N=10,phase=pi/10)
 low=pick(-3.55,-2.98,-3.3,-2.5,-4.05,-4.8)
 plate('fore','sand',[(55,2.64),(L,2.64),(L,low+1.53),(L-2.3,low),(57,low),(55,low+1)],2.19,.24,corner=.29,q=1.32)
 side('skin','carbon' if E else 'black',[(56,-1.28),(58,2.3),(L-1,2.3),(L-1,-.93),(L-3,-1.58),(58,-1.58)],2.18,.17,.069,corner=.16,q=1.48)
 count=pick(7,9,4,3,6,8)
 step=(L-59)/count
 for j in range(count):
  x=58+step*j;a=pick(.9,-.7,.12,.54,-.91,0)
  p=[(x,-.9),(x+step*.74,-.9),(x+step*.74+a,1.64),(x+a,1.64)]
  side('slot'+str(j),'steel' if E else 'sand',p,2.33,.21,.086,corner=.33)
  if lod<2:
   side('cut'+str(j),'pit',[(x+.31,-.57),(x+step*.74-.28,-.57),(x+step*.74+a-.3,1.32),(x+a+.31,1.32)],2.53,.041,.018,corner=.21)
   if iD==5 or E:
    for r in range(3):
     z=-.33+r*.46;u=x+.44+.164*r
     side('fin%d_%d'%(r,j),'black',rect(u,u+step*.43,z,z+.19),2.57,.05,.02)
  if not lod:
   side('vent'+str(j),'black',rect(x,x+step*.76,low+.52,low+1.01),2.176,.1,.04,corner=.21)
 side('fillet','orange',[(56,low+1.34),(L-2.46,low+1.34),(L,low+2.5),(L,low+2.72),(L-2.48,low+1.55),(56,low+1.55)],2.18,.23,.035)
 for j,x in enumerate([56,L-1.6]):
  side('end'+str(j),'slate',[(x,low+1.2),(x+1.18,low+1.63),(x+1.18,2.7),(x,2.7)],1.89,.91,.12)
  for q,z in enumerate([1.81,-.69]):pin('for%d_%d'%(j,q),x+.56,z,2.8)
 box('railbase','black',27,L,1.25,2.62,3.35 if lod<2 else 3.96)
 if lod<2:
  for j in range(int((L-27)/1.36)):
   x=27.11+j*1.36
   panel('rail'+str(j),'steel',[(-1.02,3.22),(1.02,3.22),(1.48,3.59),(1.18,3.98),(-1.18,3.98),(-1.48,3.59)],x,x+.81,.06,'X',q=.75)
 r=pick(1.68,1.29,2.2,1.21,1.62,2.19)
 cyl('sleeve','carbon' if E else 'grip',L-.21,tip-6,r,bev=.18,N=(40,18,10),q=1.54)
 for j,x in enumerate([L,L+1.6,tip-8]):
  cyl('wrap'+str(j),'orange' if j==1 else 'black',x,x+.41,r+.18,bev=.054)
 if E or iD==2:
  ridges('rib','black',L+2,tip-9,r,num=16,width=.082,height=.056)
 if iD in [1,4,5]:
  if iD==5:
   plate('brake','black',[(tip-10,1.5),(tip-4,2.59),(tip,2.59),(tip,-2.43),(tip-6,-2.43),(tip-10,-1.53)],3.28,.28)
   for j in range(3):side('port'+str(j),'steel',rect(tip-7.6+2.5*j,tip-6+2.5*j,-1.51,1.45),3.27,.1,.04,corner=.28)
  else:
   for j in range(4):cyl('brake'+str(j),'slate',tip-7+j*1.8,tip-5.88+j*1.8,r+.57,bev=.12,N=10)
 else:
  lathe('nose','slate',[(tip-6.21,r),(tip-5.61,r+.24),(tip-.3,r+.24),(tip,r),(tip,r*.72),(tip-1,r*.72)],N=(40,18,10))
  ridges('nose','black',tip-5.18,tip-.78,r+.24,num=16,width=.13)
 cyl('bore','pit',tip-.17,tip+.012,r*.71,bev=.02)
def optics(z):
 if E:
  for j,x in enumerate([32.9,48.9,54.72,59.86]):
   cyl('aurum'+str(j),'orange',x,x+.26,2.48 if j<2 else lenssizeGlobal()+.14,z,bev=.041,N=(52,22,10))
  side('visor','carbon',[(31.96,7),(36.75,5.33),(46,5.33),(51,7.44),(51,9.54),(47,10.16),(35,10.16),(31.96,9.61)],1.42,.94,.14,corner=.32)
  for j in range(5):
   x=36.7+j*1.94
   side('opt'+str(j),'orange',[(x,5.9),(x+.35,5.9),(x+1,6.65),(x+.65,6.65)],2.34,.092,.03)
  if lod<2:
   for j,x in enumerate([56.7,58.9,24.52,27.34]):
    ridges('ret'+str(j),'black',x,x+.66,3.862 if j<2 else 2.91,z,num=48,width=.082,height=.084)
   for j in range(8):
    x=33.1+j*2.2
    pin('eye'+str(j),x,7.51,2.39,.29)
  if not lod:
   for j in range(3):ridges('lock'+str(j),'steel',54.8+j*1.79,55.47+j*1.79,3.93,z,num=44,width=.068,height=.094)
 elif iD in [2,5]:
  box('hoodtop','sand',32,50,1.36,10.59,11.37,.16)
  side('visor','sand',[(32,7),(50,7),(50,10.32),(48,11.3),(34,11.3),(32,10.32)],1.62,.77,.17,corner=.22)
  for j in range(5):side('eyevent'+str(j),'black',rect(33+3.49*j,35+3.49*j,7.8,8.41),2.38,.085,.024,corner=.26)
 elif iD==4:
  ridges('sunshade','steel',56.4,59.7,4.16,z,num=28,height=.21,width=.176)
  cyl('snow','sand',50,51.7,2.56,z,bev=.14)
 elif iD==3:
  cyl('copper','sand',31.8,33.3,2.12,z,bev=.14)
 else:
  ridges('sight','sand',56.6,59.55,3.12,z,num=16,width=.181,height=.28)
def lenssizeGlobal():return 3.78

def ocular(z):
 # Custom near-camera shells and relief. The opening remains clear for the blue lens.
 if E:return
 sides=pick(0,8,12,6,16,8)
 r=pick(0,3.04,3.4,3.07,3.26,3.63)
 def ring(q,outer,inner,start,stop,mat):
  lathe(q,mat,[(start+.1,inner),(start,inner+.09),(start,outer-.13),(start+.14,outer),(stop,outer),(stop,inner),(start+.1,inner)],z,N=sides,phase=pi/sides)
 ring('eyeframe',r,2.39,23.74,24.69,'sand' if iD in [1,3,4] else 'black')
 if iD==1:
  side('sunwing','sand',[(24,8),(24.45,10.61),(27.9,10.85),(28.4,8)],2.67,.65,.17,corner=.14)
  side('eyefin','orange',rect(24.71,27.21,9.44,9.77),3.31,.075,.025)
 elif iD==2:
  for j in range(3):cyl('sil'+str(j),'rubber',25+j,25.6+j,3.32-j*.12,z,bev=.15,N=(24,12,8))
  box('nightbar','sand',24.18,29.4,1.8,11.96,12.67,.18)
 elif iD==3:
  ring('wood',2.89,2.43,23.4,23.79,'orange')
  box('shroud','rubber',24.69,27.26,1.4,11.73,12.18,.1)
 elif iD==4:
  box('index','sand',23.84,27.81,.47,12.09,12.8,.1)
  if lod<2:
   for j in range(12):
    a=pi*j/6;u=2.81*cos(a);v=z+2.81*sin(a)
    cyl('rivet'+str(j),'orange',23.68,23.8,.095,v,u,0,8)
 else:
  side('armour','sand',[(23.8,6.92),(31,7.6),(31,10.3),(24.2,11.37)],2.73,.81,.16)
  for j in range(2):
   pin('visor'+str(j),25+j*3.9,9.09,3.51,.43)
  box('crest','sand',24,28,1.66,12.03,12.88,.14)
