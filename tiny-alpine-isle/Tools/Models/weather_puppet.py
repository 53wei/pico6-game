"""Alpine set, standard local transforms and hard-edged vertex colours."""
from math import pi,sin,cos
import sys,json,struct
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from pathlib import Path
A=np.asarray
body=[];chim=[];glass=[]
honey='B97A50'; end='CE9665'; log='9C6644'; bark='7F5539'; dark='533527'; walnut='67402B'; oak='A46D48'
red='6B3E38'; edge='512F2A'; amber='FFC15E'
def add(g,faces):
    v=A([q[:3] for q in faces]).reshape(-1,3)
    m=tm.Trimesh(v,np.arange(len(v)).reshape(-1,3),process=False)
    m.merge_vertices()
    m.fix_normals()
    assert m.body_count==1 and m.is_volume and m.area_faces.min()>1e-6,(m,m.bounds,m.area_faces.min())
    g.append((m,[q[3] for q in faces]))
def cap(p,c):
    return [(p[0],p[j],p[j+1],c) for j in range(1,len(p)-1)]
def quad(a,b,c,d,h):return [(a,b,c,h),(a,c,d,h)]
def strip(a,b,c):
    out=[]
    for i in range(len(a)):
        out+=quad(a[i-1],a[i],b[i],b[i-1],c if isinstance(c,str) else c[i])
    return out

def ring(n,r,y,x=0,z=0,rz=None,phase=0):
    t=np.arange(n)*2*pi/n+phase
    if rz is None:rz=r
    return np.column_stack((x+r*np.cos(t),np.broadcast_to(y,(n,)),z+rz*np.sin(t)))
def fan(p,a,c):
    return [(p[j-1],p[j],a,c) for j in range(len(p))]
def loft(g,rings,colors,bot=None,top=None):
    faces=cap(rings[0],bot or colors[0])+cap(rings[-1],top or colors[-1])
    for a,b,c in zip(rings,rings[1:],colors):faces+=strip(a,b,c)
    add(g,faces)
def ball(g,centre,r,col,sub=0):
    m=tm.creation.icosphere(subdivisions=sub,radius=1)
    m.vertices=m.vertices*r+centre
    assert m.is_volume
    g.append((m,[col]*len(m.faces)))
def frame(v):
    v=A(v)/np.linalg.norm(v)
    x=np.cross(v,[0,0,1] if abs(v[2])<.92 else [0,1,0]);x/=np.linalg.norm(x)
    return A([x,v,np.cross(x,v)])
def stick(g,start,stop,r,c,n=6,end=None):
    basis=frame(A(stop)-start)
    p=ring(n,r,0)@basis
    loft(g,[p+start,p+stop],[c],end,end)
def box(g,x,y,z,dx,dy,dz,c):
    p=A([[x+i*dx*.5,y+j*dy*.5,z-dz*.5] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]])
    loft(g,[p,p+[0,0,dz]],[c])
def export(title,nodes):
    buf=bytearray()
    doc=dict(asset=dict(version="2.0",generator="Alpine / Python + trimesh"),scene=0,
        scenes=[dict(name=title,nodes=[0])],nodes=[],meshes=[],bufferViews=[],accessors=[],
        materials=[dict(name=label,pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],metallicFactor=0.,roughnessFactor=r),doubleSided=False)
        for label,r in [('Alpine_Matte',.8)]])
    def accessor(v,position=False):
        v=A(v,dtype='<f4')
        k=len(doc['accessors'])
        doc['bufferViews'].append(dict(buffer=0,byteOffset=len(buf),byteLength=v.nbytes,target=34962))
        params=dict(min=v.min(0).tolist(),max=v.max(0).tolist()) if position else {}
        doc['accessors'].append(dict(bufferView=k,componentType=5126,count=len(v),type='VEC3',**params))
        buf.extend(v.tobytes())
        return k
    def lin(hex):
        v=np.frombuffer(bytes.fromhex(hex),dtype='u1')/255.
        return np.where(v<.04045,v/12.92,((v+.055)/1.055)**2.4)
    
    for i,(name,g,origin,parent) in enumerate(nodes):
        offset=A(origin)-(A(nodes[parent][2]) if parent!=None else 0)
        node=dict(name=name,translation=(offset*.001).tolist())
        kids=[j for j,t in enumerate(nodes) if t[3]==i]
        if kids:node['children']=kids
        doc['nodes'].append(node)
        if not g:continue
        node['mesh']=len(doc['meshes'])
        v=(np.vstack([m.triangles.reshape(-1,3) for m,c in g])-origin)*.001
        n=np.repeat(np.vstack([m.face_normals for m,c in g]),3,axis=0)
        col=np.repeat(A([lin(h) for m,c in g for h in c]),3,axis=0)
        attrs=dict(POSITION=accessor(v,True),NORMAL=accessor(n),COLOR_0=accessor(col))
        doc['meshes'].append(dict(name=name,primitives=[dict(attributes=attrs,mode=4,material=0)]))
    print(title,[(name,sum(len(m.faces) for m,c in g)) for name,g,o,p in nodes])
    doc['buffers']=[dict(byteLength=len(buf))]
    data=json.dumps(doc,separators=(',',':')).encode()
    data+=b' '*(-len(data)%4)
    Path(title+'.glb').write_bytes(struct.pack('<4sIII4s',b'glTF',2,len(data)+len(buf)+28,len(data),b'JSON')+data+struct.pack('<I4s',len(buf),b'BIN\x00')+buf)
cloud=[]
# Largest billow is behind the smaller scallops at front and back.
for i,(x,y,z,a,b,c) in enumerate([(-21,-3,0,13,11,13),(-11,1,-5,13.5,13,13),(3,2.6,0,16.4,15.6,15),(21,-2.3,1,13,11,13),(-10,-4,10.7,13.5,10.8,12.3),(9,-4,11,12,10.6,11.8),(7,-3,-10,14.8,11,13)]):
    ball(cloud,[0,0,0],[a,b,c],'F5F7FA',1)
    m=cloud[-1][0]
    m.apply_transform(tm.transformations.rotation_matrix(i*.87,[0,1,0]))
    v=m.vertices.copy()+[x,y,z]
    v[:,1]=np.where(v[:,1]<-8,-8+.46*(v[:,1]+8),v[:,1])
    m.vertices=v
v=np.vstack([m.vertices for m,c in cloud])
for m,c in cloud:
    m.vertices=(m.vertices-(v.min(0)+v.max(0))/2)*([68,28,46]/np.ptp(v,axis=0))
nodes=[('Cloud_Body',cloud,[0,0,0],None)]
blue='7FC8F8'
for j,(x,y,z) in enumerate([(-24,-21,2),(-14.5,-27,-6),(-5,-20.1,9),(5.6,-29,4),(14,-21.4,-9),(24,-25,5)],1):
    g=[];o=A([x,y,z])
    a=ring(6,1.65,-2.36)+o
    b=ring(6,2.07,-1.17)+o
    c=ring(6,1.52,.28)+o
    add(g,fan(a,o+[0,-3,0],blue)+strip(a,b,blue)+strip(b,c,blue)+fan(c,o+[0,3,0],blue))
    nodes.append(('Rain_Drop_%02d'%j,g,o,0))
export('Alpine_Weather_Cloud',nodes)


# Body and shoes. The little block of neck above the scarf is the joint seat.
head=[];left=[];right=[];umbrella=[]
skin='E6A579';blush='D87C60'; hair='5B3626'; pine='2E5744';leaf='3E6E57';ox='963E34'
cream='F6E5BD';shoe='503528';gold='E9B361';darkgreen='244337'
for x in [-1.92,1.92]:
    loft(body,[ring(6,1.65,0,x,0,2.27),ring(6,1.83,.56,x,.07,2.41),ring(6,1.75,1.52,x,.22,2.4),ring(6,1.38,3.69,x,0,1.46)],['362821',shoe,'68412B'])
loft(body,[ring(12,4.5,2.72,rz=3.75),ring(12,4.78,3.45,rz=3.94),ring(12,3.8,8.97,rz=3.2),ring(12,2.56,10.56,rz=2.20)],[darkgreen,pine,leaf])
loft(body,[ring(10,3.01,9.65,rz=2.77),ring(10,3.38,10.14,rz=3.06),ring(10,2.61,10.98,rz=2.49)],['98512B','BF6935'])
loft(body,[ring(7,1.37,10.32,z=-.26),ring(7,1.32,11.78,z=-.26),ring(7,.72,13.0,z=-.26)],[skin,skin])
for y,z in [(5.8,3.55),(8.08,3.29)]:
    stick(body,[0,y,z-.3],[0,y,z+.36],.425,gold,4)
# Tapered leather pack, small transverse billets with pale cut ends.
loft(body,[ring(8,2.77,4.04,0,-4,1.46,pi/8),ring(8,3.04,7.2,0,-4,1.64,pi/8),ring(8,2.82,7.78,0,-4,1.5,pi/8)],[bark,walnut])
for y,z,dx in [(7.72,-4.95,3.69),(8.45,-3.91,3.37)]:
    stick(body,[-dx,y,z],[dx,y,z],.78,oak,7,end)
for x in [-1.54,1.54]:
    box(body,x,5.82,-5.34,.64,3.24,.54,dark)

# Pear-shaped head: generous cheeks, eyes, little nose, fringe and a folded cap.
neck=A([0,11.75,-.26])
loft(head,[ring(12,2.04,12.15,0,.92,2.05),ring(12,4.13,13.31,0,.98,3.56),ring(12,4.86,15.56,0,.94,4.22),ring(12,4.54,17.67,0,.76,3.99),ring(12,3.68,18.54,0,.75,3.34)],[skin]*4)
for s in [-1,1]:
    ball(head,[s*1.92,15.35,4.73],[.54,.76,.47],'271E1A')
    ball(head,[s*3.02,14.52,3.75],[.72,.42,.39],blush)
    ball(head,[s*4.61,14.86,.92],[.74,1.09,.79],skin)
    ball(head,[s*4.38,16.49,.95],[.79,1.66,1.61],hair)
ball(head,[0,14.68,5.01],[.69,.53,.52],'DD895C')
loft(head,[ring(10,4.78,17.11,0,.8,4.44),ring(10,5.38,17.52,0,.76,4.81),ring(10,5.31,18.73,0,.76,4.81),ring(10,4.82,19.07,0,.76,4.37)],['D6BD96',cream,cream])
hatbase=ring(10,4.92,18.94,0,.76,4.44)
hatmid=ring(10,4.03,21.08,.22,.65,3.51,phase=.06)
hattop=ring(10,1.87,23.42,1.33,.38,1.84,phase=.12)
add(head,cap(hatbase,ox)+strip(hatbase,hatmid,ox)+strip(hatmid,hattop,'AA4638')+fan(hattop,[2.72,24.98,.11],ox))
ball(head,[2.68,24.81,.12],[1.48,1.19/.85065080835204,1.45],cream)
# Anatomical right is viewer's left when facing the +Z side.
lp=A([3.29,9.08,.06]);rp=A([-3.29,9.08,.06]);hand=A([-7.58,8.35,3.25])
for g,origin,dest in [(left,lp,A([5.57,5.11,1.26])),(right,rp,hand)]:
    F=frame(dest-origin)
    rings=[ring(6,r,0)@F+origin+(dest-origin)*k for r,k in [(1.17,-.105),(1.69,.23),(1.29,.77),(1.32,.89)]]
    loft(g,rings,[leaf,pine,'B76837'])
    ball(g,dest,[1.38,1.51,1.35],skin)
# Mushroom parasol, with a cream underside, faceted cap and flush seed spots.
direction=A([-.35,.93,.115]);direction/=np.linalg.norm(direction)
F=frame(direction)
def world(p):return A(p)@F+hand
stick(umbrella,world([0,-2.82,0]),world([0,12.74,0]),.48,bark,7,end)
canred='CB4036';white='FFF0D4'
loft(umbrella,[world(ring(10,r,y)) for r,y in [(1.31,10.63),(6.88,10.39),(6.93,11.04),(5.33,13.35),(2.88,14.76),(1.04,15.18)]],[cream,'F2DBAD',canred,'DA4939',canred],cream,canred)
# Set each raised dot in the plane of one of the ten canopy panels.
for i in [0,1,3,4,6,7,9]:
    a=(i+.5)*pi/5
    radial=A([cos(a),0,sin(a)])
    if i%2:
        r,y,slope,size=6.11,12.224,1.60/2.31,.78
    else:
        r,y,slope,size=4.08,14.07,2.45/1.41,.83
    norm=radial+[0,slope*cos(pi/10),0];norm/=np.linalg.norm(norm)
    centre=radial*r*cos(pi/10)+[0,y,0]
    p=world(ring(5,size,0)@frame(norm)+centre+norm*.076)
    add(umbrella,cap(p,white)+fan(p,world(centre-norm*.36),white))
nodes=[('Villager_Root',[],[0,0,0],None),('Body',body,[0,0,0],0),('Head',head,neck,0),('Arm_L',left,lp,0),('Arm_R',right,rp,0),('Umbrella_Prop',umbrella,hand,4)]
export('Alpine_Villager_Puppet',nodes)



