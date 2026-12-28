"""Alpine overshot watermill, millimetres until glTF serialisation."""
import sys,json,struct
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from pathlib import Path
A=np.asarray
body=[];rotor=[]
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
def prism(a,b,c,tip=None,g=body):
    tip=tip or c
    add(g,cap(a,tip)+cap(b,tip)+strip(a,b,c))
def xy(p,z):return np.column_stack((p,np.full(len(p),z)))
def xz(p,y):return np.insert(A(p,float),1,y,axis=1)
def rect(x0,x1,y0,y1):
    return A([(x0,y0),(x1,y0),(x1,y1),(x0,y1)])
def box(x0,x1,y0,y1,z0,z1,c,g=body,side=False):
    p=rect(x0,x1,y0,y1)
    a,b=xy(p,z0),xy(p,z1)
    if side:
        a,b=[v[:,[2,1,0]]*[-1,1,1] for v in (a,b)]
    prism(a,b,c,g=g)
def beam(p,q,width,z0,z1,c):
    p=A(p);q=A(q)
    vec=q-p; perp=A([-vec[1],vec[0]])*(.5*width/np.linalg.norm(vec))
    r=A([p+perp,q+perp,q-perp,p-perp])
    prism(xy(r,z0),xy(r,z1),c)
def chamfer(x0,x1,z0,z1,b):
    return A([(x0+b,z0),(x1-b,z0),(x1,z0+b),(x1,z1-b),(x1-b,z1),(x0+b,z1),(x0,z1-b),(x0,z0+b)])

# The waterway runs along X, in between two sills.  All rotary parts
# are authored about the local Z axis; only the glTF node carries the offset.
cy=15.
pivot=A([0.,cy,0.])
def poly(r,z,y=0,phase=0):
    t=np.arange(8)*np.pi/4+phase
    return xy(np.column_stack((r*np.cos(t),r*np.sin(t)+y)),z)
def hoop(g,r1,r2,z0,z1,y,face,outer,inner,phase=0):
    a,b=poly(r1,z0,y,phase),poly(r2,z0,y,phase)
    c,d=poly(r1,z1,y,phase),poly(r2,z1,y,phase)
    add(g,strip(a,b,face)+strip(b,d,outer)+strip(d,c,face)+strip(c,a,inner))
# Chamfered feet and planed A frames
for s in [-1,1]:
    p=chamfer(-2.50,2.50,-10.95,10.95,.67)+[s*15.5,0]
    prism(xz(p,0),xz(p,2.24),walnut,bark)
    z=s*8.48
    for dx in [-1,1]:
        def leg(x,y):
            section=A([(-1.60,-1.07),(1.60,-1.07),(1.60,.64),(1.16,1.13),(-1.16,1.13),(-1.60,.64)])
            return xz(section*[1,s]+[dx*x,z],y)
        prism(leg(14.75,1.82),leg(2.12,13.29),bark,oak)
    box(-7.29,7.29,8.84,10.35,z+s*.57,z+s*1.74,oak)
    for x in [-6.12,6.12]:
        box(x-.38,x+.38,9.20,9.96,z+s*1.65,z+s*1.93,dark)
    hoop(body,1.77,3.50,s*6.99,s*10.01,cy,walnut,bark,dark,np.pi/8)
# Trestle and wooden flume. Its floor slopes down towards the top-left paddles.
for s in [-1,1]:
    z=4.08*s
    box(-16.95,-14.76,2.10,31.03,z-1.07,z+1.07,bark)
    beam((-15.74,23.2),(-9.35,30.38),1.52,z-.68,z+.68,bark)
box(-17.58,-14.13,29.95,31.49,-5.98,5.98,walnut)
def chute(z,low,hi):
    return xy([(-18,low),(-4.8,low-2.29),(-4.8,hi-2.29),(-18,hi)],z)
prism(chute(-5.02,31.50,32.70),chute(5.02,31.50,32.70),bark,oak)
for s in [-1,1]:
    prism(chute(s*4.25,31.71,36),chute(s*5.48,31.71,36),bark,bark)
# Wheel rings, eight radial spokes and eight broad blades with clipped tips.
for s in [-1,1]:
    hoop(rotor,9.04,11.22,s*3.20,s*4.53,0,'B9784D',bark,walnut,np.pi/16)
outer=np.sqrt(14.**2-.86**2)
for j in range(8):
    t=j*np.pi/4+np.pi/16
    rot=A([[np.cos(t),np.sin(t),0],[-np.sin(t),np.cos(t),0],[0,0,1]])
    def blade(y):
        return xz([(9.91,-5.91),(outer-.71,-5.91),(outer,-5.2),(outer,5.2),(outer-.71,5.91),(9.91,5.91)],y)@rot
    prism(blade(-.86),blade(.86),[bark,oak,end,honey,end,oak],log if j%2 else oak,rotor)
    arm=A([(1.82,-.94),(10.23,-.66),(10.23,.66),(1.82,.94)])
    prism(xy(arm,-1.06)@rot,xy(arm,1.06)@rot,walnut,oak,rotor)
# Barrel, through-shaft, and retaining bosses. Bore inradius > shaft circumradius.
prism(poly(2.95,-4.59),poly(2.95,4.59),log,end,rotor)
prism(poly(1.50,-11.45),poly(1.50,11.45),dark,walnut,rotor)
for s in [-1,1]:
    a,b,c=[poly(r,z*s,0,np.pi/8) for r,z in [(2.39,10.29),(2.39,11.30),(1.81,11.78)]]
    add(rotor,cap(a,bark)+strip(a,b,log)+strip(b,c,honey)+cap(c,end))
    pin=A([(-.95,.46),(-.46,-.95),(.95,-.46),(.46,.95)])
    prism(xy(pin,11.53*s),xy(pin,12*s),dark,walnut,rotor)
print('tris',[sum(len(m.faces) for m,col in g) for g in (body,rotor)])

buf=bytearray()
doc=dict(asset=dict(version="2.0",generator="Alpine / Python + trimesh"),scene=0,
    scenes=[dict(name="Alpine_Watermill",nodes=[0,1])],nodes=[],meshes=[],bufferViews=[],accessors=[],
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

for i,(name,g) in enumerate([('Mill_Frame',body),('Wheel_Rotor',rotor)]):
    v=np.vstack([m.triangles.reshape(-1,3) for m,c in g])*.001
    n=np.repeat(np.vstack([m.face_normals for m,c in g]),3,axis=0)
    attrs=dict(POSITION=accessor(v,True),NORMAL=accessor(n))
    col=np.repeat(A([lin(h) for m,c in g for h in c]),3,axis=0)
    attrs['COLOR_0']=accessor(col)
    doc['nodes'].append(dict(name=name,mesh=i,**(dict(translation=(pivot*.001).tolist()) if i else {})))
    doc['meshes'].append(dict(name=name,primitives=[dict(attributes=attrs,mode=4,material=0)]))
doc['buffers']=[dict(byteLength=len(buf))]
data=json.dumps(doc,separators=(',',':')).encode()
data+=b' '*(-len(data)%4)
Path('Alpine_Watermill.glb').write_bytes(struct.pack('<4sIII4s',b'glTF',2,len(data)+len(buf)+28,len(data),b'JSON')+data+struct.pack('<I4s',len(buf),b'BIN\x00')+buf)





