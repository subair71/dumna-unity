"""Run from project root with Python, NumPy and SciPy. Outputs the packed two-stride track."""
import numpy as np,struct,sys
sprint="--sprint" in sys.argv
out_path=next((a.split('=',1)[1] for a in sys.argv if a.startswith('--out=')),None)

root='Assets/Resources/Wild/'
f=open(root+'Bengal.bytes','rb')
def integer():return struct.unpack('<i',f.read(4))[0]
assert integer()==4301
n=integer();parents=[];offset=[];rest=[]
for i in range(n):
 k=integer();parents.append(k);o=np.fromfile(f,'<f4',3);offset.append(o);rest.append(o+(rest[k] if k>=0 else 0))
f.close()

from scipy.interpolate import CubicSpline,CubicHermiteSpline
from math import sin,cos,pi,atan2,acos,sqrt,radians
import base64
from pathlib import Path
def seq(values,t):
 a=np.array(values+[values[0]])
 return CubicSpline(np.linspace(0,1,len(a)),a,bc_type='periodic')(t%1)
def rota(a):
 return np.array([[cos(a),-sin(a)],[sin(a),cos(a)]])
def path(fore,u):
 # Each paw travels backwards at exactly the ground speed from contact until breakover.
 L=5.12
 if fore:
  pts=[(0,.855,.067,0),(.105,.855-L*.105,.067,0),(.178,.855-L*.178,.067,0),(.217,-.218,.119,-.32),(.30,-.39,.249,-1.18),(.43,-.19,.318,-1.65),(.57,.19,.335,-1.52),(.69,.61,.365,-1.15),(.82,1.012,.34,-.47),(.92,1.107,.19,-.08),(1,.855,.067,0)]
 else:
  pts=[(0,-.045,.067,0),(.11,-.045-L*.11,.067,0),(.176,-.045-L*.176,.067,0),(.227,-1.155,.149,-.51),(.327,-1.387,.261,-1.0),(.43,-1.29,.32,-1.25),(.56,-1.014,.32,-1.37),(.69,-.59,.31,-1.22),(.83,-.103,.277,-.69),(.922,.112,.165,-.16),(1,-.045,.067,0)]
 a=np.array(pts)
 if sprint:
  # Re-solve the joints for longer reach and extension on the fast stride.
  delta=6.81-L
  a[:,1]+=delta*np.array([.088,.088-a[1,0],.088-a[2,0],-.116,-.091,-.056,0,.043,.079,.115,.088])
  L=6.81
 slopes=CubicSpline(a[:,0],a[:,1:],bc_type='periodic')(a[:,0],1)
 slopes[[0,1,2,-1]]=[-L,0,0]
 return CubicHermiteSpline(a[:,0],a[:,1:],slopes)(u%1)
def sample(t):
 # absolute positions and sagittal rotation. Each sample is converted to local bone transforms at export.
 out=np.zeros((24,4));out[:,2]=np.array(rest)[:,2]
 def put(i,x,y,a):out[i,[0,1,3]]=x,y,a
 back=seq([.83,.794,.733,.756,.824,.798,.722,.768],t)
 # Spine flexion: hollow and long at full extension, rounded and short when the legs gather.
 flex=seq([-.24,-.06,.17,.38,.5,.37,.09,-.17],t)*(1.15 if sprint else 1)
 pitch=seq([-.04,-.095,-.128,-.072,.025,.098,.113,.054],t)
 put(0,0,back,pitch)
 put(1,-.34+.045*sin(2*pi*(t-.2)),back-.32*pitch-.012,flex+pitch)
 put(2,.22+.035*cos(2*pi*t),back+.24*pitch+.014,pitch-flex*.67)
 # Head low and level with the back, neck stretched forward; it barely bobs while the body flexes.
 put(3,.71+.03*cos(2*pi*t),.762+.026*cos(4*pi*t-.16)-.016*sin(2*pi*t),-.13+.03*sin(2*pi*t+.32))
 # Tip follows the momentum of the croup. Straighten the strongly curled rest tail.
 for j in range(4):
  x,y=out[1,:2]+rota(flex+pitch)@np.array([-.555,0])
  x-=j*.234
  y+=-.066*j+.058*(sin(2*pi*t-.63*j)-sin(2*pi*t))+.014*j*j
  put(4+j,x,y,[-.46,-.64,-.43,.125][j]+.11*sin(2*pi*t-.70*j))
  out[4+j,2]=.046*j*sin(2*pi*t*.5-.44*j)-.018*j
 for leg in range(4):
  fore=leg>=2; side=leg%2;idx=8+leg*4
  u=(t-(.08 if fore else .565)-(.088 if side==fore else 0))%1
  px,py,pa=path(fore,u)
  if fore:
   sx=seq([.436,.31,.207,.206,.245,.328,.407,.49],u)
   sy=seq([.708,.617,.655,.77,.78,.736,.766,.813],u)
   lower=seq([.39,.11,-.44,-.75,-1.04,-.92,.006,.44],u)
  else:
   sx=seq([-.506,-.599,-.708,-.739,-.693,-.575,-.466,-.442],u)
   sy=seq([.669,.603,.685,.787,.805,.768,.738,.703],u)
   lower=seq([.91,.49,-.21,-.89,-1.02,-.21,.71,1.24],u)
  foot=np.array([px,py]);start=np.array([sx,sy]);lens=[np.linalg.norm(offset[idx+k][:2]) for k in [1,2,3]]
  # Solve the elbow or stifle with a fixed wrist / hock direction.
  end=foot-lens[2]*np.array([sin(lower),-cos(lower)])
  diff=end-start;dist=np.linalg.norm(diff);unit=diff/dist
  # Allow the scapula to glide with the reaching limb.
  if dist>sum(lens[:2])*.987:
   start+=unit*(dist-sum(lens[:2])*.987)
   dist=sum(lens[:2])*.987
  along=(lens[0]**2-lens[1]**2+dist**2)/(2*dist)
  elbow=start+unit*along+np.array([-unit[1],unit[0]])*sqrt(max(0,lens[0]**2-along**2))*(-1 if fore else 1)
  points=[start,elbow,end,foot]
  for j in range(4):
   if j<3:
    delta=points[j+1]-points[j];orig=offset[idx+j+1]
    ang=(atan2(delta[1],delta[0])-atan2(orig[1],orig[0])+pi)%(2*pi)-pi
   else:ang=pa
   put(idx+j,*points[j],ang)
   out[idx+j,2]=(1 if side else -1)*(.211-.051*(j/3)+.015*cos(2*pi*u)+(.037 if not fore else .012)*sin(pi*u)**2)
 return out
def attach(t,out):
 # The pelvis carries the hind leg roots and the chest carries the fore roots (with some
 # scapula glide), so the croup and shoulders move with the legs and the back curves between.
 R=np.array(rest)
 hip_a=out[1,3];chest_a=out[2,3]
 hind=(out[8,:2]+out[12,:2])/2;fore=(out[16,:2]+out[20,:2])/2
 hip=hind-rota(hip_a)@(R[8,:2]-R[1,:2])
 chest=out[2,:2]+.85*((fore-rota(chest_a)@(R[16,:2]-R[2,:2]))-out[2,:2])
 old_hip=out[1,:2].copy()
 out[1,:2]=hip;out[2,:2]=chest
 # Back bone sits between them on the line they define.
 span=chest-hip;k=(R[0,0]-R[1,0])/(R[2,0]-R[1,0])
 out[0,:2]=hip+span*k+np.array([0,.012])
 rest_slope=atan2(R[2,1]-R[1,1],R[2,0]-R[1,0])
 out[0,3]=atan2(span[1],span[0])-rest_slope
 # The tail rides on the pelvis.
 for j in range(4,8):out[j,:2]+=hip-old_hip
 return out
samples=np.array([attach(i/96,sample(i/96)) for i in range(192)])
# Store relative positions and angles, 0.1 mm and 0.0001 radian precision
local=samples.copy()
for j,k in enumerate(parents):
 if k<0:continue
 for f,pose in enumerate(samples):
  local[f,j,:2]=rota(-pose[k,3])@(pose[j,:2]-pose[k,:2])
  local[f,j,2:]=pose[j,2:]-pose[k,2:]
print('max',abs(local).max(),'max frame changes',abs(np.diff(local,axis=0)).max(axis=(0,1)))
for i in range(0,96,8):
 print(i, np.round(samples[i,[8,11,16,19],:2].flatten(),2))
assert abs(local).max()<3.27
Path(out_path or ('Assets/Resources/Sprint.txt' if sprint else 'Assets/Resources/Gallop.txt')).write_text(base64.b64encode(np.round(local*10000).astype('<i2').tobytes()).decode()+'\n')

