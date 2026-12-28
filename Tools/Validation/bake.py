import numpy as np, struct, re, json
SRC='/mnt/user-data/uploads/'; OUT='/home/claude/GoFaCell/Assets/Resources/GoFaMeshes/'
# joint pivots in CAD mm (x,y,z); link i mesh is expressed relative to PIVOT[i]
PIVOT={0:(0,0,0),1:(0,0,0),2:(150,0,400),3:(150,0,1107),4:(150,0,1217),5:(787,0,1217),6:(787,0,1297)}
info={}
def cad2u(a): return np.stack([a[:,0],a[:,2],a[:,1]],1)*0.001   # (x,y,z)cad -> (x,z,y) m
for i in range(7):
    name=f'LINK0{i}'
    V=[];N=[];F=[]
    for l in open(SRC+name+'.obj'):
        if l.startswith('v '): V.append(l.split()[1:4])
        elif l.startswith('vn '): N.append(l.split()[1:4])
        elif l.startswith('f '): F.append([t for t in l.split()[1:]])
    V=np.array(V,float); N=np.array(N,float) if N else None
    key={}; pos=[]; nor=[]; idx=[]
    piv=cad2u(np.array([PIVOT[i]],float))[0]
    Vu=cad2u(V)-piv
    Nu=cad2u(N)*1000 if N is not None else None
    for f in F:
        tri=[]
        for t in f:
            p=t.split('/'); vi=int(p[0])-1; ni=int(p[2])-1 if len(p)>2 and p[2] else -1
            k=(vi,ni)
            if k not in key:
                key[k]=len(pos); pos.append(Vu[vi]); nor.append(Nu[ni] if ni>=0 else (0,1,0))
            tri.append(key[k])
        for j in range(1,len(tri)-1): idx+= [tri[0],tri[j+1],tri[j]]   # reversed winding (reflection)
    pos=np.array(pos,np.float32); nor=np.array(nor,np.float64)
    nor/= np.maximum(np.linalg.norm(nor,axis=1,keepdims=True),1e-12); nor=nor.astype(np.float32)
    idx=np.array(idx,np.int32)
    with open(OUT+name+'.bytes','wb') as fo:
        fo.write(b'GOFA'); fo.write(struct.pack('<ii',len(pos),len(idx))); fo.write(pos.tobytes()); fo.write(nor.tobytes()); fo.write(idx.tobytes())
    kd=re.search(r'Kd ([\d.]+) ([\d.]+) ([\d.]+)',open(SRC+name+'.mtl').read()).groups()
    info[name]={'verts':len(pos),'tris':len(idx)//3,'color':[float(c) for c in kd],'pivotCadMm':PIVOT[i],'bboxMin':pos.min(0).tolist(),'bboxMax':pos.max(0).tolist()}
    print(name,len(pos),len(idx)//3,info[name]['color'])
json.dump(info,open(OUT+'links.json','w'),indent=1)
open(OUT+'links.txt','w').write('\n'.join(f"{k} {v['color'][0]} {v['color'][1]} {v['color'][2]}" for k,v in info.items()))
