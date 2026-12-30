# Bartacks, bindings and field repair details
for s,l in sides:
 part('Sewing'+l,legs(s,l))
 for i in range(2):
  y=-5+i*10
  for j in range(13):
   z=65+j*1.13
   bar('stitch',(s*(10+11*build+.29),y,z),(s*(10+11*build+.3),y,z+.62),.073,4)
 for j in range(2):
  x=s*(10+11*build+.25);y=-3+6*j
  tube('strap',[(x,y,75),(x+.83*s,y,74.7),(x+.52*s,y,70.44),(x,y,68)],.34,5)
 part('BootTrim'+l,'Foot'+l)
 for j in range(5):
  for e in [-1,1]:
   y=-7.2-4*exp(-j)
   bar('steel',(s*10+e*2.7,y,8.62+1.88*j),(s*10+e*2.7,y-.62,8.62+1.88*j),.42,6)
 tube('black',[(s*10+x,-16.4+.065*x*x,7.31-.065*x*x)for x in range(-5,6)],.19,5)
 for x in [-1,1]:tube('strap',[(s*10+x*4.78,-3,16.82),(s*10+x*5.58,-3,9),(s*10+x*5.7,-6,4)],.42,5)
 part('Bindings'+l,'Torso')
 if vest:
  x=s*10;y=-15.98*build
  for t in [-1,1]:
   pad('black',(x+t*2.57,y-.56,141.43),(1.13,1.92,4.51),.49)
   pad('steel',(x+t*2.57,y-1.5,141.43),(.51,.48,2.1),.19)
  for j in range(7):bar('stitch',(s*(6.98+j*.94),y-1.49,143.05),(s*(7.48+j*.94),y-1.49,143.05),.087,4)
  w=[0,26,20.35,36][pack];dep=[0,14,10,21][pack];h=[0,34,26,45][pack];y=13.58*build+dep
  tube('boot',[(x,y+6.72,z)for x,z in [(0,124+h*.233),(w*.34*s,124+h*.233),(w*.375*s,124+h*.22),(w*.375*s,124-h*.23),(w*.33*s,124-h*.233),(0,124-h*.233)]],.36)
  for j in range(12):
   x=w*.377*s
   bar('stitch',(x,y+6.98,124+h*(j-6)*.036),(x,y+6.98,124+h*(j-6)*.036+.53),.1,4)
  for j in [-1,1]:pad('black',(s*w*.26+j*1.36,y+4.61,124),(.6,1.98,3.83),.27)
  for j in [0,1]:
   x=s*(w*.47+j*.79)
   tube('strap',[(x,y-1.4,130),(x,y+2.21,129),(x,y+3,123),(x,y+2.32,118)],.48,6)
  x=w*.5*s
  tube('steel',[(x,y-2,136),(x,y,138),(x,y+1,138.31),(x,y+2.5,137),(x,y+1,134),(x,y,133),(x,y-.89,135)],.22,6)
 if hat in (1,2,3,5):
  part('Retention'+l,'Head')
  h=1.12 if heavy else 1.05 if hat==2 else 1
  tube('strap',[(s*x*h,y*h,z)for x,y,z in [(3,-12,175),(6,-9.71,177),(8.58,-5.24,177),(9.14,0,177.6),(8.66,5,176.38),(6.12,9.21,174),(2,11.25,173.42)]],.54)
  pad('strap',(s*5,1,181.16),(4,9.64,.75),.31,(0,.47*s,0))
  for y in [-4.3,4.3]:
   bar('steel',(s*11.3*h,y,173),(s*11.83*h,y,173),.49,7)
  for j in range(3):pad('black',(s*12.58,-.4,164+j*1.14),(.59,4.41,.46),.19)
  for y in [-1,1]:bar('steel',(s*2,y-14.26,175.76),(s*2,y-14.85,175.76),.33,6)
if vest:
 part('Webbing','Torso')
 for j in range(num):
  x=(j-(num-1)*.5)*7.42;y=-(17.47 if vest==2 else 19.44)*g+.009*x*x;z=118+(j%2)*.8
  for e in [-1,1]:
   tube('strap',[(x+e*3.25,y-2.73,z+5.8),(x+e*3.28,y-3.33,z+3),(x+e*3.17,y-3.06,z-4.9),(x+e*2.36,y-2.9,z-6.61)],.155,5)
   for i in range(5):bar('stitch',(x+e*.93,y-4.11,z+1.27*i+1.3),(x+e*.93,y-4.11,z+1.27*i+1.86),.056,4)
  bar('dark',(x,y-4.67,z+.38),(x,y-4.8,z+.38),.32,7)
else:
 part('Service','Torso')
 for s,l in sides:
  tube('trim',[(s*8,-7.5,149),(s*9.7,-11,144),(s*4,-14.4,138),(0,-14.2,131)],.62,7)
  for j in range(3):
   x=s*(6+j*2)
   bar('gold',(x,-13.95,134.7),(x,-14.95,134.7),.53,9)
 for j in range(9):
  z=111+j*2.79
  bar('gold',(-1.66,-13.77,z),(1.66,-13.77,z),.21,6)
 for s,l in sides:
  for j in range(3):
   section('gold',[(s*x,0,143,6.2,5.87) for x in (66+j*2.65,67.15+j*2.65)],18,.93,'x',b='LowerArm'+l)
  for j in range(8):
   x=6+j*1.05
   tube('gold',[(s*x,-12.84,146-j*.21),(s*x,-14.11,144-j*.21),(s*x,-13.8,142-j*.21)],.26,5)

# Light recon harness, raised piping along the cargo seams.
if idx in (4,5):
 for s,l in sides:
  part('Piping'+l,legs(s,l))
  for y in [-1.98,-.68]:
   tube('web' if not vip else 'boot',[(s*(10+radius*build**.6),y+dy,z) for z,radius,dy in [(21,7.31,0),(27,7.9,0),(34,8,0),(40,7.62,-.5),(44,7.37,-1.55),(50,7.38,-2.66),(56,7.65,-2),(63,8.52,-1.7),(68,8.88,-1)]],.21,6)
  part('CuffBinding'+l,arms(s,l))
  for j in [0,1]:
   tube('strap' if not vip else 'gold',[(s*(72.44-j*2.16),5.35*sin(t),143+5.22*cos(t))for t in [tau*i/20 for i in range(21)]],.26,6)
  part('Laces'+l,'Foot'+l)
  for j in [0,1,2]:
   tube('boot',[(s*10+5.94*sin(t),-5.24-14.33*cos(t),3.26+j*.55) for t in [-1.04+i*.08 for i in range(27)]],.113,5)
 if vip:
  part('Braids','Torso')
  for j in range(3):
   pts=[]
   for i in range(43):
    t=i/42
    pts.append((16-8*t+.24*sin(i*1.92),-8.32-5.67*sin(t*2.08)-.27*cos(i*1.92),146.77-14*t-(8.4-j*1.47)*sin(pi*t)))
   tube('gold' if j!=1 else 'boot',pts,.26,6)
  for j in range(3):
   x=-6.72-2.88*j
   pad(['patch','gold','navy'][j],(x,-14.43,139),(2.68,.53,4),.23)
   for y,rad,key in [(-14.77,1.65,'gold'),(-15.11,1.32,'boot'),(-15.45,.93,'gold')]:bar(key,(x,y,136.11),(x,y-.31,136.11),rad,12)
  part('PeakBraid','Head')
  for j in range(2):tube('gold',[(8.6*sin(a),-1-11.6*cos(a),173+j*.41)for a in [-1.2+i*.08 for i in range(31)]],.16,6)
 else:
  part('Recon','Torso')
  for j in range(4):
   tube('field' if j%2 else 'web',[(10.6*sin(t),-10.38*cos(t),149+j*1.14-3*cos(t)+.47*sin(t*4+j))for t in [tau*i/32 for i in range(33)]],1.21,8)
  part('Gaiter','Head')
  for s,l in sides:
   oval('boot',(s*8.37,.25,164.86),(1.68,3.11,4.15),14,8)
   oval('trim',(s*9.01,.25,164.86),(1.38,2.78,3.66),14,8)
   tube('strap',[(s*9.18,0,164),(s*9.56,1,171),(s*7,2,178.06),(s*3,2,180.7),(0,2,181.1)],.84,7)
  tube('dark',[(9.51,1.41,165),(9.83,-3,162),(7.04,-11,161),(4.62,-13,160)],.22)
  oval('black',(4.62,-13,160),(1.42,.77,.61))
