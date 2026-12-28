import numpy as np, struct, csv
D='/home/claude/GoFaCell/Assets/Resources/GoFaMeshes/'
def load(n):
    b=open(D+n+'.bytes','rb').read(); nv=struct.unpack('<i',b[4:8])[0]
    return np.frombuffer(b,np.float32,nv*3,12).reshape(-1,3).astype(float)
M=[load(f'LINK0{i}') for i in range(7)]
M=[m[::7] for m in M]        # subsample for speed
PIV=[(0,0,0),(0,0,0),(.15,.4,0),(.15,1.107,0),(.15,1.217,0),(.787,1.217,0),(.787,1.297,0)]
AX=[None,(0,1,0),(0,0,1),(0,0,1),(1,0,0),(0,0,1),(1,0,0)]
def rot(a,ang):
    a=np.array(a,float);a/=np.linalg.norm(a);c,s=np.cos(ang),np.sin(ang);t=1-c;x,y,z=a
    return np.array([[t*x*x+c,t*x*y-s*z,t*x*z+s*y],[t*x*y+s*z,t*y*y+c,t*y*z-s*x],[t*x*z-s*y,t*y*z+s*x,t*z*z+c]])
def frames(q):
    f=[(np.zeros(3),np.eye(3))]  # link0
    p=np.zeros(3);R=np.eye(3);prev=np.zeros(3)
    for i in range(6):
        p=p+R@(np.array(PIV[i+1])-prev); R=R@rot(AX[i+1],-q[i]); f.append((p.copy(),R.copy())); prev=np.array(PIV[i+1])
    return f
# gripper samples in link6 frame (x tool axis), half gap open .05
def gripper_pts():
    pts=[]
    for x in np.linspace(.101,.175,8):
        for y in (-.035,.035):
            for z in (-.07,0,.07): pts.append((x,y,z))
    for sgn in (1,-1):
        for x in np.linspace(.175,.261,8):
            for y in (-.015,.015):
                for zz in (0.05,0.062): pts.append((x,y,sgn*zz))
    return np.array(pts)
G=gripper_pts()
BASEY=0.02
obst={'belt':((0.44,0,0.26),(0.80,0.55,2.95)),'railL':((0.44,0.55,0.26),(0.46,0.58,2.95)),'railR':((0.78,0.55,0.26),(0.80,0.58,2.95)),
      'pallet table':((0.39,0,-0.63),(0.85,0.47,-0.17)),
      'cage left wall':((-1.12,0,-1.3),(-1.08,2.0,1.5)),'cage right wall':((1.48,0,-1.3),(1.52,2.0,1.5)),
      'cage front':((-1.1,0,-1.32),(1.5,2.0,-1.28)),'cage back':((-1.1,0,1.48),(0.36,2.0,1.52)),'cage roof':((-1.1,1.98,-1.3),(1.5,2.02,1.5))}
def dist(P,lo,hi):
    lo=np.array(lo);hi=np.array(hi); d=np.maximum(np.maximum(lo-P,P-hi),0); return np.linalg.norm(d,axis=1)
res={}
with open('/home/claude/test/cycle.csv') as fh:
    for row in csv.reader(fh):
        label=row[0]; q=np.radians([float(v) for v in row[2:8]]); f=frames(q)
        pts=[]
        for i in range(1,7): # skip base
            p,R=f[i]; pts.append((M[i]@R.T)+p)
        p6,R6=f[6]; pts.append((G@R6.T)+p6)
        P=np.vstack(pts)+np.array([0,BASEY,0])
        for name,(lo,hi) in obst.items():
            d=dist(P,lo,hi).min()
            k=(name)
            if k not in res or d<res[k][0]: res[k]=(d,label)
for k,v in res.items(): print(f'{k:16s} min clearance {v[0]*1000:7.1f} mm  at {v[1]}')
