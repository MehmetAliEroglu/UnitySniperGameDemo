"""Kuzgun in-place gait profiles. Units are metres, +X left, -Y forward.
A phase starts at left contact. The right leg is half a cycle behind.
The animation driver advances one cycle per stride length travelled.
"""
from math import pi, sin, cos, sqrt, radians, floor, tau
from mathutils import Vector as V, Quaternion

# stride, contact fraction, samples at 30 Hz, flat ankle intercept
PROFILES={
 'RifleWalk':(1.50,.60,30,.374), 'SniperWalk':(1.44,.59375,32,.368),
 'RifleRun':(2.80,.30,20,.302), 'Sprint':(2.52,5/18,18,.248),
 'WalkBackward':(1.17,15/26,26,.327), 'CrouchWalk':(1.10,16/26,26,.334),
 'StrafeLeft':(.74,14/24,24,.216), 'StrafeRight':(.74,14/24,24,.216)}
# Sagittal convex hull of the shared rigid outsole, relative to Foot.
SOLE=((.0766,-.09),(-.13245,-.09),(-.14748,-.08995),(-.162525,-.088717),
      (-.181828,-.085577),(-.192948,-.082913),(-.1966,-.081902),(-.2025,-.0767))

def roll(angle):
 # Transport the ankle around successive instantaneous contact points.
 # Integrate dY/d(angle) = -sole height. No artificial toe skinning.
 a=radians(angle)
 def depth(t):return -min(y*sin(t)+z*cos(t) for y,z in SOLE)
 return -a*sum(depth(a*(i+.5)/32) for i in range(32))/32,depth(a)

def spline(x,*knots):
 for (a,y,u),(b,z,v) in zip(knots,knots[1:]):
  if x<=b:
   t=(x-a)/(b-a)
   return y+(z-y)*t*t*(3-2*t)+(b-a)*t*(1-t)*(u*(1-t)-v*t)
 return knots[-1][1]

def target(key,p,s):
 length,stance,_,front=PROFILES[key]
 run=key in ('RifleRun','Sprint')
 back=key=='WalkBackward'
 side=key.startswith('Strafe')
 low=key=='CrouchWalk'
 width=.065 if run else .142 if low else .086
 # Swing returns with stance velocity before the next contact.
 u=max(0,(p-stance)/(1-stance))
 step=length*p-front
 gap=0
 if side:
  d=1 if key=='StrafeLeft' else -1
  step=spline(u,(0,length*stance-front,length*(1-stance)),(.5,0,-.80),(1,-front,length*(1-stance))) if u else step
  return V((s*.28-d*step,.048*s,.0915+.069*sin(pi*u)**2)),0
 if p<=stance:
  if run:
   angle=spline(p,(0,-5,0),(.069,0,0),(.15,13,207),(stance,52,202))
  elif back:
   angle=spline(p,(0,23,0),(.16,0,0),(.45,0,0),(stance,-7,0))
  elif low:
   angle=spline(p,(0,-3,0),(.09,0,0),(.175,0,0),(stance,46,85))
  else:
   angle=spline(p,(0,-14,0),(.12,0,0),(.28,0,0),(.48,15,161),(stance,44,198))
 else:
  if run:
   # Flight, heel recovery under the pack, knee drive and reach for landing.
   angle=spline(u,(0,52,202*(1-stance)),(.28,81,0),(.48,68,-130),(.72,22,-205),(.94,-6,0),(1,-5,0))
   dy0,h0=roll(52)
   dy1,h1=roll(-5)
   y=spline(u,(0,length*stance-front+dy0,(length-radians(202)*h0)*(1-stance)),
              (.204,.506 if key=='RifleRun' else .455,0),(.51,.208,-1.98),
              (.805,-front-.018,-.92),(.894,-front-.064,0),(1,-front+dy1,length*(1-stance)))
   z=spline(u,(0,h0,.15),(.34,.43 if key=='Sprint' else .399,0),(.61,.313,-.60),
              (.87,.151 if key=='RifleRun' else .166,-.60),(1,h1,0))
   return V((s*(width+.014*sin(pi*u)**2),y,max(z,roll(angle)[1])+.0015)),angle
  elif back:
   gap=.063*sin(pi*u)**2
   angle=spline(u,(0,-7,0),(.67,24,0),(1,23,0))
   step=spline(u,(0,length*stance-front,length*(1-stance)),(1,-front,length*(1-stance)))
  else:
   angle=spline(u,(0,46 if low else 44,(85 if low else 198)*(1-stance)),(.14,51 if low else 50,0),(.58,8,-90),(.87,-5 if low else -15,0),(1,-3 if low else -14,0))
   gap=spline(u,(0,0,0),(.29,.066 if low else .051,0),(.62,.031,0),(.83,.042,0),(1,0,0))
   step=spline(u,(0,length*stance-front,length*(1-stance)),(.125,length*stance-front+.036,0),(.55,-.022,-1.6),(.92,-front-.015,0),(1,-front,length*(1-stance)))
 dy,h=roll(angle)
 return V((s*(width+.018*sin(pi*u)**2),(-step if back else step)+dy,h+.0015+gap)),angle

def cycle(key,t,R):
 run=key in ('RifleRun','Sprint')
 low=key=='CrouchWalk'
 side=key.startswith('Strafe')
 a=t*tau
 load=cos(a-(.97 if run else 1.58))
 turn=cos(a-.22)*(-1 if key=='WalkBackward' else 1)
 tilt=19 if low else 18 if key=='Sprint' else 13 if run else 6
 bank=-load*(2.1 if run else 2.6)
 yaw=turn*(2 if side else 6.1 if run else 4.6)
 pelvis=R(tilt*.49,bank,-yaw)
 hip=V((load*(.014 if run else .032),0,0))
 if run: hip.z=.871-.029*cos(2*a-1.55)
 elif low:hip.z=.637-.016*cos(2*a-.64)
 else:hip.z=.904-.016*cos(2*a-.81)
 goals={}
 for s,l in [(1,'.L'),(-1,'.R')]:
  point,pitch=target(key,(t+(.5 if s<0 else 0))%1,s)
  offset=pelvis@V((s*.096,0,0))
  d=hip+offset-point
  # Smooth upper bound on extension keeps both pole solutions well conditioned.
  limit=point.z-offset.z+sqrt(max(.01,.845**2-d.x*d.x-d.y*d.y))
  hip.z=min(hip.z,limit)-max(0,.019-abs(hip.z-limit))**2/.076
  goals[l]=(point,pitch)
 return hip,pelvis,goals,tilt,-bank*.61,5+yaw*.76
