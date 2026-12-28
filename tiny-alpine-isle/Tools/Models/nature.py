"""Nordic nature kit in millimetres. Convert to metres at export."""
import sys,json,struct
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from pathlib import Path
from math import pi,cos,sin
A=np.asarray
rng=np.random.default_rng(64)
u=rng.uniform
names=['Pine_Tall','Pine_Short','Stream_Bridge','Campfire_Set','Lantern_Post','Fire_Glow','Lamp_Glow']
groups=[[] for _ in names]
tall,short,bridge,camp,lamp,fire,light=groups
honey='B97A50'; end='CE9665'; log='9C6644'; bark='7F5539'; dark='533527'; walnut='67402B'; oak='A46D48'
trunk='6B4423';snow='EAECEF';iron='443D39';brass='B77B42'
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
def prism(a,b,c,tip=None,g=bridge):
    tip=tip or c
    add(g,cap(a,tip)+cap(b,tip)+strip(a,b,c))
def xy(p,z):return np.column_stack((p,np.full(len(p),z)))
def xz(p,y):return np.insert(A(p,float),1,y,axis=1)
def rect(x0,x1,y0,y1):
    return A([(x0,y0),(x1,y0),(x1,y1),(x0,y1)])

def fan(r,p,col):
    return [(r[i-1],r[i],p,col if isinstance(col,str) else col[i]) for i in range(len(r))]
def ring(n,r,y,x=0,z=0,phase=0):
    t=phase+np.arange(n)*2*pi/n
    return np.column_stack((x+r*np.cos(t),np.broadcast_to(y,n),z+r*np.sin(t)))
def loft(g,rings,cols,bottom,top):
    t=cap(rings[0],bottom)+cap(rings[-1],top)
    for a,b,c in zip(rings,rings[1:],cols):t+=strip(a,b,c)
    add(g,t)
def beam(g,a,b,w,d,c,tip=None):
    a=A(a,float);b=A(b,float)
    vec=b-a
    x=np.cross(vec,[0,0,1])
    x*=w*.5/np.linalg.norm(x)
    z=A([0,0,d*.5])
    p=A([x-z,x+z,-x+z,-x-z])
    prism(a+p,b+p,c,tip,g)
# Staggered triangular branch tips with closed, inset lower faces.
for g,h,r,n,green,accent,shade,tiers in [
 (tall,58,2.58,18,'2D4F3E','355A46','213F32',[(8,15,31),(17,12.7,40.5),(26.7,10.35,50.1),(36.25,7.95,58)]),
 (short,36,2.34,16,'3B634E','466F57','2B4E3F',[(5,13.6,22.4),(12,11.4,29.4),(20.1,8.05,36)])]:
    loft(g,[ring(8,r*1.15,0),ring(8,r,2.1),ring(8,r*.82,tiers[0][0]+5)], [trunk,trunk],trunk,trunk)
    for i,(low,width,peak) in enumerate(tiers):
        phase=i*.34+.05
        deep=np.arange(n)%2==0
        radii=width*np.where(deep,1,.835)*u(.96,1.035,n)
        # Opposite radial pairs keep the base centred on the trunk.
        radii[n//2:]=radii[:n//2] if n%4==0 else radii[n//2:]
        lip=ring(n,radii,low+np.where(deep,0,2.26)+u(-.48,.48,n),phase=phase)
        shoulder=ring(n,width*np.where(deep,.66,.595),low+(peak-low)*.346+u(-.48,.48,n),phase=phase+.07)
        t=fan(lip,[0,low+1.36,0],shade)
        cols=rng.choice([green,green,green,green,accent],n)
        t+=strip(lip,shoulder,cols)
        if g is tall and i==3:
            rim=ring(n,width*np.where(deep,.29,.236),np.where(deep,51.1,52.85)+u(-.67,.67,n),phase=phase+.1)
            t+=strip(shoulder,rim,cols)+fan(rim,[0,h,0],snow)
        else:t+=fan(shoulder,[0,peak,0],green)
        add(g,t)

# Two curved stringers on flat bearing pads; individual transverse planks.
def arch(x):return 3.20*(1-(x/21)**2)
for side in [-1,1]:
    z=side*7.33
    xs=np.linspace(-21,21,11)

    sections=[A([(x,k,z+offset) for k,offset in [(arch(x),-1.24),(arch(x),1.24),(arch(x)+1.98,1.24),(arch(x)+1.98,-1.24)]]) for x in xs]
    loft(bridge,sections,[walnut]*10,bark,bark)
    for a,b in [(-20.95,-15.4),(15.4,20.95)]:
        prism(xy(rect(a,b,0,1.58),z-1.46),xy(rect(a,b,0,1.58),z+1.46),bark)
for i in range(9):
    a=-21+i*42/9+(.10 if i else 0)
    b=-21+(i+1)*42/9-(.10 if i<8 else 0)
    p=[(a,arch(a)+1.73),(b,arch(b)+1.73),(b,arch(b)+3.22),(a,arch(a)+3.22)]
    w=11 if i==4 else u(10.4,10.96)
    prism(xy(p,-w),xy(p,w),[oak,'AC754D','9D6946'][i%3],honey)
for side in [-1,1]:
    z=side*9.03
    for x in [-17.6,0,17.6]:
        h=arch(x)
        loft(bridge,[ring(7,1.64,h+1.79,x,z),ring(7,1.64,h+12.24,x,z),ring(7,1.28,h+12.7,x,z)], [bark,oak],dark,end)
    for s in [-1,1]:
        beam(bridge,[0,13.56,z],[18.67*s,10.91,z],1.76,1.85,oak,end)

# Stone ring. Two positions on the back left are reserved for the stump seat.
for i in range(16):
    if i in [9,10,11]:continue
    a=2*pi*i/16
    radial=A([cos(a),sin(a)]);tang=A([-sin(a),cos(a)])
    c=radial*9.86
    rh=u(2.74,3.52)
    n=6
    s=np.arange(n)*2*pi/n+u(-.19,.19)
    pts=(np.cos(s)[:,None]*radial*2.22+np.sin(s)[:,None]*tang*1.89)*u(.94,1.04,(n,1))
    mid=c+pts
    mid*=np.minimum(1,12/np.linalg.norm(mid,axis=1))[:,None]
    if i%4==0:mid[0]=radial*12
    col=rng.choice(['7A746E','86817A','938C83','817B74'])
    foot=c+pts*.79
    if i%4==0:foot[0]=radial*11.75
    loft(camp,[xz(foot,0),xz(mid,rh*.47),xz(c+pts*.63,rh+u(-.24,.24,n))],['5C5752',col],'5C5752','A19B92')
# Cut stump with irregular bark and growth rings.
cx=cz=-6.12
rad=u(3.04,3.29,10)
rings=[ring(10,rad,0,cx,cz),ring(10,rad*.83,1.6,cx,cz),ring(10,rad*.86,5.48,cx,cz)]
rings.extend(ring(10,r,5.48,cx,cz) for r in [2.50,1.7,1.44,.68])
loft(camp,rings,[walnut,[bark,walnut]*5,bark,end,'B58054',end,'DCA875'],walnut,'AE7349')
# Ash bed and crossed logs
loft(camp,[ring(10,5.09,0),ring(10,4.96,1.21)],['483D33'],'443833','513C2E')
def stick(a,b,r):
    a=A(a);b=A(b);v=b-a;v=v/np.linalg.norm(v)
    x=np.cross(v,[0,1,0]);x/=np.linalg.norm(x)
    z=np.cross(v,x)
    theta=np.arange(7)*2*pi/7
    profile=r*(np.cos(theta)[:,None]*x+np.sin(theta)[:,None]*z)
    prism(profile+a,profile+b,[trunk,bark,walnut,bark,trunk,walnut,bark],end,camp)
stick([-6.65,1.58,2.47],[6.46,1.59,-2.92],1.48)
stick([-1.35,2.37,-6.17],[3.23,3.73,6.22],1.47)
stick([-3.95,3.23,-1.86],[5.97,4.16,2.84],1.31)
# Three distinct folded flame tongues, anchored in the fuel.
flame_origin=A([0,3.18,0])
for x,z,r,tip,sway,angle in [(0,-.69,2.93,15.5,1.72,.05),(-3,1.1,1.97,11.56,-1.51,.61),(3,1.05,1.78,10.0,1.68,1.37)]:
    a=ring(5,r*.55,3.18,x,z,angle)
    b=ring(5,r,6.35,x,z,angle+.26)
    c=ring(5,r*.59,tip*.78,x-sway*.23,z+.26,angle+.48)
    add(fire,cap(a,'FF8C24')+strip(a,b,'FF8C24')+strip(b,c,'FF8C24')+fan(c,[x+sway,tip,z-.54],'FF8C24'))

# Hexagonal lantern with a timber bracket and a top eye.
loft(lamp,[ring(8,3.4,0),ring(8,3.4,1.77),ring(8,2.72,2.54)],['625D59','837D76'],'5C5752','958E85')
loft(lamp,[ring(8,1.94,2.2),ring(8,1.60,27.49),ring(8,1.19,28)],[bark,oak],trunk,end)
beam(lamp,[-2.96,25.57,0],[12.41,25.57,0],2.24,2.39,oak,end)
beam(lamp,[0,18.94,0],[5.81,25.06,0],1.52,1.74,walnut)
x=9.45
lamp_origin=A([x,16.67,0])
for y0,y1,r,col in [(22.31,24.67,.53,iron),(21.37,22.66,1.09,brass),(10.27,11.4,.86,brass)]:
    loft(lamp,[ring(6,r,y0,x),ring(6,r,y1,x)],[col],col,col)
loft(lamp,[ring(6,4.65,20.13,x),ring(6,4.65,20.73,x),ring(6,1.12,22.22,x)],[brass,iron],iron,iron)
loft(lamp,[ring(6,1.64,11.01,x),ring(6,3.38,11.96,x),ring(6,3.38,12.73,x)],[iron,brass],iron,iron)
loft(light,[ring(6,2.61,12.58,x),ring(6,3.54,20.24,x)],['FFB84D'],'FFB84D','FFB84D')
for a in np.arange(6)*pi/3:
    def rib(r,y):return ring(4,.43,y,x+r*cos(a),r*sin(a),a)
    loft(lamp,[rib(2.79,12.56),rib(3.73,20.36)],[iron],iron,iron)
counts=[sum(len(m.faces) for m,c in g) for g in groups]
print(counts,sum(counts))

buf=bytearray()
doc=dict(asset=dict(version="2.0",generator="Alpine / Python + trimesh"),scene=0,
    scenes=[dict(name="Alpine_Nature_Props",nodes=list(range(5)))],nodes=[],meshes=[],bufferViews=[],accessors=[],
    materials=[dict(name=label,pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],metallicFactor=0.,roughnessFactor=r),doubleSided=False)
    for label,r in [('Alpine_Matte',.8),('Fire_Amber',.8),('Lamp_Warm',.8)]])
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

for index,col,power in [(1,'FF8C24',.5),(2,'FFB84D',.68)]:
    mat=doc['materials'][index]
    mat['pbrMetallicRoughness']['baseColorFactor']=[*lin(col),1.]
    mat['emissiveFactor']=(lin(col)*power).tolist()
for i,(name,g) in enumerate(zip(names,groups)):
    local=A([0.,0.,0.]) if i<5 else [flame_origin,lamp_origin][i-5]
    offset=A([80.*(i-2),0.,0.]) if i<5 else local
    v=(np.vstack([m.triangles.reshape(-1,3) for m,c in g])-local)*.001
    n=np.repeat(np.vstack([m.face_normals for m,c in g]),3,axis=0)
    attrs=dict(POSITION=accessor(v,True),NORMAL=accessor(n))
    if i<5:
        col=np.repeat(A([lin(h) for m,c in g for h in c]),3,axis=0)
        attrs['COLOR_0']=accessor(col)
    doc['nodes'].append(dict(name=name,mesh=i,translation=(offset*.001).tolist()))
    if i in (3,4):doc['nodes'][-1]['children']=[i+2]
    doc['meshes'].append(dict(name=name,primitives=[dict(attributes=attrs,mode=4,material=max(i-4,0))]))
doc['buffers']=[dict(byteLength=len(buf))]
data=json.dumps(doc,separators=(',',':')).encode()
data+=b' '*(-len(data)%4)
Path('Alpine_Nature_Props.glb').write_bytes(struct.pack('<4sIII4s',b'glTF',2,len(data)+len(buf)+28,len(data),b'JSON')+data+struct.pack('<I4s',len(buf),b'BIN\x00')+buf)








