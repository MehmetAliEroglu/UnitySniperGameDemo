# Geometry modules run inside build.py
def arch(cave,l):
 for s in [-1,1]:
  for i in range(5):
   peb((s*3.3,1.55*i-3,1.52),(1.65,1.59,2.54),22,9-l,.29,5)
  for i in range(4):
   peb((s*1.65,1.85*i-2.5,3.96),(2.42,2,1.35),23,10-l,.23,5)
 if cave:peb((0,3.47,1.4),(3.7,.86,3.38),22,10,.25)
def house(k,l):
 if k in ['Arch','Cave']:arch(k=='Cave',l);return
 industrial=k in ['Mill','Depot','Power','Hangar','Station']
 floors=3 if k=='Flats' else 2 if k in ['Farm','Mill','Station','Archive','Power'] else 1
 h=floors*3.36
 wall=21 if industrial else 16 if k=='Barn' else 22 if k=='Ruin' else 24
 roof=26 if industrial else 20
 pitch=.22 if industrial else .64 if k in ['Chapel','Barn'] else .47
 box((0,0,.02),(8.15,7.2,.14),22)
 box((0,0,.11),(7.78,6.95,.045),18)
 for s in [-1,1]:
  box((s*3.95,0,h*.5),(.21,7,h),wall)
  for y in [-3.54,3.54]:box((s*3.94,y,h*.5),(.3,.28,h+.16),17)
  for y in [-3.61,3.61]:
   if l<2:
    pipe((3.69*s,y,.17),(3.69*s,y,h+.04),.068,26)
    pipe((3.69*s,y,h+.04),(4.37*s,y,h),.065,26)
  if l==0:
   for j in range(9):box((s*4.07,0,.18+j*.13),(.035,6.98,.04),22)
  if l<2:
   # Shallow reveals on the party walls, staggered flues and brickwork repairs.
   for floor in range(floors):
    z=floor*3.36+1.74
    for y in [-1.71,1.71]:
     box((4.07*s,y,z),(.08,1.46,1.64),17)
     box((4.119*s,y,z),(.045,1.31,1.49),27 if k!='Ruin' else 31)
     for off in [-.65,0,.65]:box((4.16*s,y+off,z),(.084,.056,1.51),25)
     for off in [-.79,.23,.79]:box((4.15*s,y,z+off),(.21,1.59,.083),28)
   for j in range(15 if k=='Ruin' else 5):
    box((4.09*s,-2.74+.214*(j%4)+.103*(j//4%2),.49+.11*(j//4)),(.033,.207,.106),21)
   if k in ['Ruin','Farm','House','Chapel']:
    for j in range(6):
     p=V((4.16*s,2.53+j*.09,h))
     for m in range(12-j):
      end=p+V((.008,R(-.16,.16),-.201))
      pipe(p,end,.017,13,n=3)
      quad(end,(0,.43,.13),(.043,0,.53),5 if j%2==0 else 7)
      p=end
 for back in [False,True]:
  y=3.48 if back else -3.48
  sign=1 if back else -1
  for f in range(floors):
   z=f*3.36
   if f:box((0,0,z),(8.19,7.26,.18),22)
   for s in [-1,1]:
    x=s*2.42
    box((s*1.34,y,z+1.68),(.68,.22,3.36),wall)
    box((s*3.58,y,z+1.68),(.84,.22,3.36),wall)
    box((x,y,z+.46),(1.48,.22,.92),wall)
    box((x,y,z+2.91),(1.48,.22,.90),wall)
    if f>0 or back:box((x,y,z+1.69),(1.46,.04,1.53),27 if k!='Ruin' else 31)
    if l<3:
     for dx in [-.74,0,.74]:box((x+dx,y+.11*sign,z+1.69),(.084,.16,1.65),25 if not industrial else 26)
     for p in [.9,1.96,2.48]:box((x,y+.09*sign,z+p),(1.66,.32 if p==.9 else .17,.098),28)
    if not industrial and l<2:
     for a in [-1,1]:
      box((x+a*.99,y+sign*.14,z+1.69),(.39,.09,1.56),25)
      for b in [1.13,2.16]:box((x+a*.99,y+sign*.2,z+b),(.43,.042,.074),17)
   if f or back:box((0,y,z+1.68),(2,.22,3.36),wall)
   else:
    box((0,y,2.95),(2,.22,.82),wall)
    for s in [-1,1]:box((s*1.01,y-.08,1.32),(.11,.29,2.64),17)
    box((0,y-.21,2.62),(2.36,.31,.17),17)
    box((0,y-.63,2.83),(2.69,1.35,.12),roof,0,.15)
    for s in [-1,1]:pipe((s*1.1,y-.2,2.03),(s*1.1,y-1.14,2.72),.055,17)
 if floors>1 and l<3:
  box((0,-4,3.39),(6,1.34,.14),22)
  for j in range(-12,13):pipe((j*.245,-4.58,3.44),(j*.245,-4.58,4.43),.032,26,n=4)
  box((0,-4.58,4.44),(6,.1,.09),17)
 for s in [-1,1]:
  face([(4*s,-3.5,h),(4*s,3.5,h),(4*s,0,h+tan(pitch)*3.5)],wall)
  box((0,s*1.96,h+tan(pitch)*1.54),(8.9,3.96/cos(pitch),.2),roof,0,-s*pitch)
  box((0,s*3.96,h-tan(pitch)*.42),(9,.16,.17),26)
  if l<2:
   for j in range(-12,13):pipe((j*.36,0,h+tan(pitch)*3.5+.114),(j*.36,s*3.93,h-.43*tan(pitch)+.114),.04,30 if roof==20 else 26,n=5)
  if l==0:
   for j in range(-6,7):box((j*.64,s*3.64,h-.15),(.13,.72,.19),17,0,-s*pitch)
 pipe((-4.55,0,h+tan(pitch)*3.5+.1),(4.55,0,h+tan(pitch)*3.5+.1),.148,roof)
 if l<2:
  # Doorstep, number plaque, masonry trim and rain chains
  box((0,-3.79,.058),(2.39,.66,.119),22)
  box((1.33,-3.609,1.85),(.413,.07,.268),25)
  for off in [-.081,.081]:box((1.33+off,-3.648,1.85),(.04,.019,.162),28)
  for side in [-1,1]:
   for j in range(6):
    box((side*3.88,-3.641,.24+.53*j),(.374 if j%2 else .514,.136,.484),22 if industrial else 28)
  if k in ['Flats','Farm','House']:
   # Rear washing line
   for side in [-1,1]:pipe((side*2.3,4.63,0),(side*2.3,4.63,2.23),.046,17)
   for j in range(8):
    a=j/8;b=(j+1)/8
    pipe((-2.3+4.6*a,4.63,2.18-.94*a*(1-a)),(-2.3+4.6*b,4.63,2.18-.94*b*(1-b)),.014,26,n=3)
    if j in [1,2,4,6]:box((-2.04+4.6*a,4.64,1.69-.94*a*(1-a)),(.49,.029,.92),[28,24,25][j%3],0,.083)
  if k in ['Ruin','Station','Mill','Hangar','Flats','Market']:
   # Ragged paper notices and painted chevrons
   for j in range(4):
    y=-.88+j*.43
    box((4.086,y,1.57-.09*(j%2)),(.023,.38,.68),28)
    box((4.101,y,1.71-.09*(j%2)),(.018,.29,.24),30 if j%2 else 25)
    for a in range(3):box((4.105,y,1.34+a*.065-.09*(j%2)),(.022,.25,.016),17)
   for y in [.55,.89,1.23]:
    for sign in [-1,1]:pipe((-4.102,y,1.51),(-4.102,y-.27,1.51+sign*.34),.05,30,n=4)
 if k=='Chapel':
  box((0,-2,h+2.06),(2.54,2.36,4.2),24)
  for x in [-.48,.48]:
   box((x,-3.2,h+3.08),(.54,.12,1.13),31)
   pipe((x,-3.2,h+3.62),(x,-3.28,h+3.62),.27,31,n=12)
  pipe((0,-2,h+4.11),(0,-2,h+7.8),2.02,25,.06,8)
  box((0,-2,h+8.1),(.098,.098,1.21),26);box((0,-2,h+8.26),(.68,.11,.084),26)
 elif industrial:
  for x in [-2.5,2.5]:
   pipe((x,1,h),(x,1,h+3.9),.44,21,.32,12)
   for j in range(4):pipe((x,1,h+j+.26),(x,1,h+j+.39),.46,26,n=12)
  box((0,-3.63,h-.3),(3,.44,.52),26)
  for j in range(20):box((j*.14-1.36,-3.87,h-.3),(.06,.04,.48),23)
 else:
  box((2.6,.8,h+2.04),(.68,.72,1.89),21);box((2.6,.8,h+2.99),(.84,.86,.22),22)
 if k in ['Pump','Market','Station']:
  for j in range(14):box((j*.59-3.84,-4.34,2.82),(.588,1.64,.18),28 if j%2 else 30,0,.22)
 if k=='Pump':
  for x in [-2.5,2.5]:
   box((x,-5,1),(.68,.59,2),30);box((x,-5.31,1.53),(.54,.05,.34),27)
 if k=='Station':
  for j in range(-6,7):box((.81*j,-5.6,.078),(.27,1.64,.13),17)
  for a in [-1,1]:box((0,-5.6+a*.59,.19),(10.5,.095,.11),26)
 if l<2:
  for i in range(3 if k!='Ruin' else 28):
   x=R(-3.64,3.64);z=R(.25,h*.91)
   if abs(x)<1.1 or 1.6<abs(x)<3.25:continue
   face([(x,-3.6,z),(x+.144,-3.6,z+.29),(x-.085,-3.6,z+.11)],22)
   for j in range(4):
    a=x+R(-.083,.083);pipe((x,-3.61,z),(a,-3.61,z+.14),.012,17,n=3);x=a;z+=.14
def room(k,l):
 # Negative Y is the entrance. Retain a 2.4 m central path.
 box((0,.34,.139),(2.5,3.18,.017),30 if k!='Store' else 23)
 for s in [-1,1]:
  box((s*2.97,2.55,1.31),(1.43,.64,2.36),17)
  for j in range(5 if l<3 else 0):
   box((s*2.97,2.16,.35+j*.47),(1.51,.48,.063),18)
   for a in range([6,2,0,0][l]):box((s*2.97+a*.18-.44,2.11,.54+j*.47),(.135,.25,R(.19,.33)),random.choice([28,25,30,18]))
 # Back partition with an offset opening and a personal shelf.
 if k not in ['Store','Office']:
  box((-1.76,1.73,1.65),(4.14,.118,3.16),24)
  box((3.09,1.73,1.65),(1.49,.118,3.16),24)
  box((1.32,1.73,2.96),(2.12,.118,.59),17)
  box((-1.51,1.62,1.98),(1.51,.096,1.04),17)
  box((-1.51,1.555,1.98),(1.38,.04,.91),25)
  for j in range(6):
   a=-2.07+.19*j
   face([(a-.144,1.53,1.69),(a+.123,1.53,1.69),(a,1.53,1.98+.18*sin(j))],28)
 if k=='Bedroom':
  box((-2.61,-.61,.42),(1.74,2.67,.61),17);box((-2.61,-.61,.79),(1.74,2.66,.29),28);box((-2.61,-1,.96),(1.78,1.94,.1),25)
  peb((-2.61,.37,1),(.69,.36,.16),28)
 elif k=='Bath':
  for s in [-1,1]:box((-2.66+s*.55,0,.45),(.12,2.54,.61),28)
  for s in [-1,1]:box((-2.66,s*1.2,.45),(1.04,.12,.61),28)
  pipe((-2.58,1.08,.59),(-2.58,1.08,1.19),.044,26)
 elif k=='Kitchen':
  box((-3.29,-.49,.69),(.9,3.33,1.13),25);box((-3.28,-.49,1.29),(1,3.42,.085),28)
  for j in range(4):pipe((-3.32,j*.55-1.44,1.32),(-3.32,j*.55-1.44,1.37),.22,26)
 elif k=='Lounge':
  box((-3.55,0,1.44),(.13,1.87,1.07),31);box((-3.08,0,.48),(1,2.66,.72),16)
 else:
  for i in range(3):box((-2.56,.1+i*.54,.63+i*.39),(1.42,.93,1+i*.42),16)
 box((2.69,-.56,1.02),(1.7,2.28,.126),16)
 for s in [-1,1]:
  for e in [-1,1]:box((2.69+s*.7,-.56+e*.92,.58),(.13,.13,.88),17)
 for j in range(4):
  box((3.11,-.958,1.136+j*.058),(.42,.29,.057),[17,28,25,30][j],.094*j)
 pipe((2.44,-.44,1.091),(2.44,-.44,1.242),.079,28,n=10)
 pipe((2.44,-.44,1.242),(2.44,-.44,1.247),.066,17,n=10)
 for j in range([7,4,2,1][l]):box((R(2.24,3.01),R(-1.19,.16),1.09+j*.004),(.27,.39,.006),28,R(-.8,.8))
 for x in [2.14,3.02]:
  box((x,-2.23,.65),(.62,.62,.086),18);box((x,-2.5,1.01),(.62,.095,.71),16)
  for s in [-1,1]:
   for e in [-1,1]:box((x+s*.25,-2.23+e*.25,.4),(.071,.071,.55),17)
 pipe((2.96,-.14,1.07),(2.96,-.14,1.65),.037,26);pipe((2.96,-.14,1.54),(2.96,-.14,1.86),.31,29,.16,12)
 box((0,3.33,1.91),(1.64,.09,1.11),17);box((0,3.26,1.91),(1.5,.04,.98),25)
def detail(k,l):
 if k=='Bridge':
  box((0,0,-.31),(10.44,7.3,.62),22)
  for s in [-1,1]:
   box((0,3.48*s,.47),(10.44,.32,.95),22)
   box((0,3.48*s,.98),(10.44,.46,.14),23)
   for j in (range(-5,6) if l<2 else []):box((1.01*j,3.48*s,.49),(.94,.353,.87),22)
   for j in range(16-l*4):
    a=j*pi/(16-l*4);b=(j+1)*pi/(16-l*4)
    face([(r*cos(t),s*3.52,-3.72+r*sin(t)*.69) for t,r in [(a,4.3),(a,5.09),(b,5.09),(b,4.3)]],23)
  for s in [-1,1]:box((4.78*s,0,-1.92),(.88,6.94,3.84),22)
 elif k=='Door':
  box((.94,0,1.31),(1.88,.127,2.38),16)
  for z in ([.8,1.81] if l<2 else []):box((.94,-.067,z),(1.54,.036,.87),17);box((.94,-.093,z),(1.41,.038,.75),25)
  pipe((1.43,-.16,1.22),(1.69,-.16,1.22),.041,29)
 elif k=='Pane':box((0,0,0),(1.45,.023,1.5),27)
 elif k in ['Curtain','Flag']:
  for j in range(15-l*4):
   x=j*1.095/(15-l*4);quad((x,.067*cos(j*1.25),0),(1.1/(15-l*4),-.075*sin(j*1.25),0),(0,0,1.42 if k=='Curtain' else .67),28 if k=='Curtain' else 30)
 elif k=='Tower':
  for j in range(4):
   a=pi*.5*j;pipe(radial(a,2.48),radial(a,1.78,6.8),.14,26)
   pipe(radial(a,2.32,.7),radial(a+pi/2,1.85,5.88),.063,26)
  pipe((0,0,6),(0,0,9.85),2.23,25,n=20-l*4);pipe((0,0,9.85),(0,0,11),2.58,30,.08,16)
 elif k in ['Lamp','Pole','Sign','Mail']:
  h={'Lamp':4.42,'Pole':6.24,'Mail':1.13,'Sign':2.34}[k]
  pipe((0,0,-.34),(0,0,h),.112,17 if k!='Lamp' else 26,.072)
  if k=='Lamp':
   pipe((0,0,h),(0,.74,h+.32),.064,26);pipe((0,.74,h+.32),(0,.74,h+.15),.13,26,.36,10)
   peb((0,.74,h+.14),(.25,.23,.11),29)
  if k=='Pole':
   box((0,0,h-.51),(2,.16,.14),17)
   for j in [-1,1]:pipe((j*.83,0,h-.54),(j*.83,0,h-.22),.086,27)
  if k=='Mail':box((0,0,h),(.62,.48,.42),30);box((0,-.244,h),(.42,.024,.05),31)
  if k=='Sign':box((0,0,h),(1.44,.1,.55),25);box((0,-.068,h),(1.01,.04,.08),28)
 elif k=='Wreck':
  box((0,0,.61),(1.84,4,.79),30);box((0,-.11,1.21),(1.67,2.09,.64),27);box((0,-.11,1.59),(1.73,2.23,.12),30)
  for s in [-1,1]:
   box((s*.87,0,1.21),(.066,.08,.73),26)
   for a in [-1,1]:
    pipe((s*.72,1.29*a,.38),(s*1,1.29*a,.38),.395,31,n=13-3*l);pipe((s*.92,1.29*a,.38),(s*1.02,1.29*a,.38),.247,23,n=10)
    box((s*.59,a*2.02,.74),(.38,.12,.24),28)
 elif k=='Fence':
  for j in range(9):box((.33*j,0,.56),(.264,.121,R(.79,1.42)),16)
  for z in [.27,.87]:box((1.32,.077,z),(3,.09,.12),17)
 elif k=='Pallet':
  for j in range(7):box((j*.18-.54,0,.18),(.15,1.12,.048),18)
  for x in [-.44,0,.44]:box((x,0,.08),(.138,1.1,.16),16)
 elif k=='Drain':
  for i in range(8):box((i*.075,0,.012),(.052,.67,.017),26)
 else:
  pipe((0,0,0),(0,0,1),.37,30 if k=='Barrel' else 25,n=14-l*3)
  for z in [.09,.31,.74,.97]:pipe((0,0,z-.03),(0,0,z+.028),.388,26,n=14-l*3)
def wildlife(k,l):
 if k in ['Deer','Hare']:
  h=1 if k=='Deer' else .3
  def p(x,y,z):return V((x*h,y*h,z*h))
  def ball(c,d,t):peb(c,d,t,10-l*2,.05,5 if l==0 else 4)
  ball(p(0,0,.91),p(.232,.56,.29),16)
  pipe(p(0,.3,.84),p(0,.59,1.41),.194*h,16,.097*h)
  ball(p(0,.64,1.38),p(.139,.227,.173),18)
  ball(p(0,.82,1.33),p(.092,.089,.06),31)
  for s in [-1,1]:
   ball(p(s*.117,.713,1.42),p(.027,.031,.03),31)
   pipe(p(s*.048,.57,1.46),p(.21*s,.48,1.71 if h==1 else 2.04),h*.069,18,.019*h)
   for e in [-1,1]:
    pipe(p(.13*s,e*.33,.87),p(.154*s,e*.39,.38),.111*h,16,.046*h)
    pipe(p(.154*s,e*.39,.38),p(.154*s,e*.34,.047),.046*h,17,.034*h)
    ball(p(.154*s,e*.34+.036,.047),p(.05,.077,.052),31)
   if h==1:
    for j in range(3):pipe(p(.14*s,.61,1.52),p((.22+j*.091)*s,.56-j*.093,1.87-j*.036),.023,17,.004)
 else:
  r={'Bird':.19,'Crow':.24,'Moth':.05,'Insect':.024,'Fish':.16}[k];t=31 if k=='Crow' else 25 if k=='Fish' else 29 if k=='Moth' else 17
  peb((0,0,0),(.41*r,r,.37*r),t,7,.05)
  if k in ['Bird','Crow']:
   peb((0,r*.77,r*.23),(.36*r,.4*r,.37*r),t,7,.03);pipe((0,r,r*.22),(0,1.54*r,.17*r),.13*r,26,.003)
  for s in [-1,1]:
   face([(x*r*s,y*r,z*r) for x,y,z in ([(0,-.6,0),(0,-1.62,.57*s),(.08,-1.56,0)] if k=='Fish' else [(0,.54,0),(1.17,.65,.38),(2,-.45,.22),(.07,-.64,0)])],t)
groups=['House Flats Farm Mill Depot Station Hangar Arch Cave Chapel Ruin Archive Barn Market Pump Power','Office Store Kitchen Bedroom Bath Lounge','Bridge Tower Door Pane Curtain Flag Lamp Pole Sign Mail Wreck Fence Pallet Drain Barrel Bin','Deer Hare Crow Bird Moth Insect Fish']
index=['Village','Rooms','Street','Wild'].index(group)
for k in groups[index].split():
 for l in range(4):
  start(k);[house,room,detail,wildlife][index](k,l);finish(k,l)
