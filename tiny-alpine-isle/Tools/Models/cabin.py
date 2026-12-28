"""Alpine log cabin, millimetres until glTF serialisation."""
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
# Foundation and solid core terminate behind the window pockets.
p=chamfer(-22.15,22.15,-17,17,.95)
prism(xz(p,0),xz(p,2.65),'68605A')
box(-18.7,18.7,2.62,27,-13.72,13.72,dark)
# The longer ends alternate from one wall to the next.
def timber(i,lo,hi,d,axis,sign,exposed):
    y=4.35+i*3.5
    if exposed:
        profile=[(-1.96,-.86),(-1,-1.79),(1,-1.79),(2,-.86),(2,.86),(1,1.79),(-1,1.79),(-1.96,.86)]
    else:
        profile=[(-1.92,-1.79),(1,-1.79),(2,-.86),(2,.86),(1,1.79),(-1.92,1.79)]
    def plane(t):
        r=A([(t,y+dy,sign*(d+w)) for w,dy in profile])
        return r if axis==0 else r[:,[2,1,0]]
    c=[log,bark,log,log,bark,log,bark][i]
    prism(plane(lo),plane(hi),c,end if exposed else c)
for i in range(7):
    longx=i%2==0
    a=(22.42 if i==6 else 23.2) if longx else 19.47
    b=14.75 if longx else 18.0
    for sign in [-1,1]:
        cuts=[-a,a]
        if sign>0:
            if i<6:cuts[1:1]=[-13.9,-3.1]
            if 2<=i<=4:cuts[-1:-1]=[3.35,13.85]
        for j in range(0,len(cuts),2):timber(i,*cuts[j:j+2],14.6,0,sign,longx)
        cuts=[-b,b]
        if sign<0 and 2<=i<=4:cuts[1:1]=[-5.25,5.25]
        for j in range(0,len(cuts),2):timber(i,*cuts[j:j+2],19.5,1,sign,not longx)
print('logs',sum(len(m.faces) for m,c in body))
# Gable, horizontal boards, collar ties and truss joinery
gable=[(-21.1,26.8),(21.1,26.8),(0,45.85)]
prism(xy(gable,-15.18),xy(gable,15.18),bark)
for sign in [-1,1]:
    for j in range(5):
        y=26.88+3.69*j
        a=(45.85-y)/.9
        p=[(-a,y),(a,y),(a-4.05,y+3.61),(-a+4.05,y+3.61)]
        prism(xy(p,15.05*sign),xy(p,sign*(15.96-.13*(j%2))),[log,oak][j%2])
    def zz(a,b):return sorted([a*sign,b*sign])
    box(-20.55,20.55,26.45,28.22,*zz(15.45,17.41),walnut)
    box(-1.05,1.05,28.1,45.2,*zz(15.42,17.14),walnut)
    for dx in [-1,1]:beam((dx*4.1,28),(dx*10.45,35.75),1.56,*zz(15.54,17),walnut)
# Deep window linings and crossed muntins
for side,c,d in [(False,8.6,16.6),(True,0,21.5)]:
    def win(a,b,y0,y1,l,r,col,g=body):
        box(c+a,c+b,y0,y1,d+l,d+r,col,g,side)
    win(-5.32,5.32,9.54,20.16,-3.27,-2.50,amber,glass)
    for x in [-6.45,4.94]:win(x,x+1.51,9.12,20.48,-2.57,.93,dark)
    win(-6.84,6.84,19.68,21.19,-2.57,1.25,walnut)
    win(-7,7,8.19,9.99,-2.58,2.12,walnut)
    win(-.38,.38,9.93,19.73,-2.51,-1.67,dark)
    win(-4.99,4.99,14.43,15.23,-2.51,-1.83,dark)
# Board door with two battens and iron latch
for j in range(4):
    x=-14.04+j*2.76
    box(x,x+2.72,3.13,21.11,13.57,16.23-.09*(j%2),['925734','A5683C'][j%2])
for x in [-15.36,-3.72]:
    box(x,x+1.94,3,21.65,14.3,17.47,dark)
box(-15.73,-1.51,20.64,22.49,14.43,17.65,walnut)
for y in [6.5,16.8]:box(-13.5,-3.53,y,y+1.42,16.04,16.91,walnut)
box(-5.91,-4.69,11.35,12.62,16.08,17.4,'423937')
# Two-step timber porch, posts and a pitched hood with knee braces
box(-16.44,-.59,.72,3.25,15.87,22.29,walnut)
for y in [6.85,17.15]:
    box(-13.78,-11.12,y,y+.77,16.78,17.16,'473630')
for z in [17.35,19.13,20.91]:
    box(-14.24,-2.83,3.15,3.46,z-1.01,z+.68,oak)
for sign in [1,-1]:
    for x in [-8,0,8]:
        r=A([(x-.62,27.32),(x,26.73),(x+.62,27.32),(x,27.94)])
        prism(xy(r,17.33*sign),xy(r,17.64*sign),honey)
box(-16.64,-.39,0,1.63,19.72,24,oak)
for x in [-16.01,-2.94]:
    box(x,x+1.88,3.2,23.46,19.97,21.97,oak)
    dx=1 if x<-5 else -1
    beam((x+.94,18.83),(x+.94+dx*4.36,23.3),1.22,20.28,21.66,bark)
box(-16.48,-.47,22.65,24.22,19.75,22.23,walnut)
def shed(x):
    return A([(x,26.55,15.22),(x,22.93,23.88),(x,24.5,23.88),(x,28.12,15.22)])
prism(shed(-17.49),shed(.52),red)
box(-17.57,.6,22.98,23.92,23.29,24,honey)
print('walls',sum(len(m.faces) for m,c in body))
# Roof: join both slopes at the ridge. Each shingle course is a stepped strip.
roof=[]
fascias=[[],[]]
for sign in [-1,1]:
    rng=np.random.default_rng(500)
    front=21.7;rear=-23.65; count=6
    def coord(x,y,z):return np.array([sign*x,45.8-.90*x+y,z])
    def row(x,y,zs):return [coord(x,y,z) for z in zs]
    def line(x,y):return row(x,y,[rear,front])
    B0=line(29,0)
    t=[]
    last=[]
    # Subdivide the upper faces into alternating runs of shingles.
    for j in range(count):
        x0=29*j/count; x1=29*(j+1)/count
        zs=np.linspace(rear,front,7)
        zs[1:-1]+=(-1 if j%2 else 1)*1.61+rng.uniform(-.65,.65,5)
        top=row(x0,1.86,zs)
        bot=row(x1,2.80,zs)
        for k in range(6):
            tint=rng.choice([red,red,red,'79473F','75413B','623732'])
            t+=quad(top[k],top[k+1],bot[k+1],bot[k],tint)
        # Triangulate the small riser using a monotone walk along both edges.
        i=k=0
        while j and (i+1<len(last) or k+1<len(top)):
            if k+1==len(top) or (i+1<len(last) and last[i+1][2]<top[k+1][2]):
                t.append((last[i],last[i+1],top[k],edge));i+=1
            else:
                t.append((last[i],top[k],top[k+1],edge));k+=1
        for k in [0,-1]:
            u0=coord(x0,0,zs[k]);u1=coord(x1,0,zs[k])
            t+=quad(u0,u1,bot[k],top[k],red)
        last=bot
        t+=quad(*line(x0,0),*line(x1,0)[::-1],edge)
    t+=cap([B0[0],*last,B0[1]],edge)
    # Split the descending rake edges at the base of the next course.
    refined=[]
    for a,b,c,col in t:
        if col==red and a[2]==b[2]==c[2] and b[0]==c[0] and 0<abs(b[0])<28.99 and c[1]>b[1]:
            m=coord(abs(b[0]),1.86,b[2])
            refined+= [(a,b,m,col),(a,m,c,col)]
        else:refined.append((a,b,c,col))
    roof.extend(refined)
    for ii,(z0,z1) in enumerate([(21.21,22.2),(-24,-23.45)]):
        p=[(0,44.85),(sign*28.95,18.795),(sign*28.95,20.45),(0,46.505)]
        a,b=xy(p,z0),xy(p,z1)
        fascias[ii]+=cap(a,bark)+cap(b,bark)+strip(a,b,bark)[2:]
add(body,roof)
for f in fascias:add(body,f)
# A convex peaked ridge with a flat underside
p=[(-1.94,46.16),(1.94,46.16),(1.94,47.88),(0,49.45),(-1.94,47.88)]
prism(xy(p,-23.94),xy(p,22.26),edge)
print('roof on',sum(len(m.faces) for m,c in body))

# Rubble masonry with dark mortar joints. The flue is open at its lip.
cx,cz=23.52,-5.3
box(20.43,26.53,.36,49.8,-9.65,-.95,'797570',chim)
for j in range(10):
    y=j*4.98
    r=rng.uniform(-.12,.12)
    zmid=cz+(1.18 if j%2 else -1.18)
    for k,(z0,z1) in enumerate([(-9.96,zmid-.085),(zmid+.085,-.64)]):
        x=26.92+r+(.095 if k else -.095)
        col=rng.choice(['ACA79E','B6B0A7','A49E96','BFB9B1','AEA89F'])
        box(22.15 if j==0 else 20.02,x,y,y+4.82,z0,z1,col,chim)
def rim(w,h,y):
    return xz(rect(cx-w/2,cx+w/2,cz-h/2,cz+h/2),y)
outer=rim(8.52,10.94,49.67); bevel=rim(8.52,10.94,51.48)
lip=rim(7.77,10.19,52); opening=rim(4.51,6.6,52); floor=rim(4.51,6.6,49.96)
add(chim,cap(outer,'69635D')+strip(outer,bevel,'9C958C')+strip(bevel,lip,'C4BEB4')+strip(lip,opening,'BAB5AC')+strip(opening,floor,'49433F')+cap(floor,'332F2B'))
print('tris', [sum(len(m.faces) for m,c in g) for g in [body,chim,glass]])

buf=bytearray()
doc=dict(asset=dict(version="2.0",generator="Alpine / Python + trimesh"),scene=0,
    scenes=[dict(name="Alpine_Log_Cabin",nodes=list(range(4)))],nodes=[],meshes=[],bufferViews=[],accessors=[],
    materials=[dict(name=label,pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],metallicFactor=0.,roughnessFactor=r),doubleSided=False)
    for label,r in [('Alpine_Matte',.8),('Hearth_Amber',.8)]])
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

mat=doc['materials'][1]
mat['pbrMetallicRoughness']['baseColorFactor']=[*lin(amber),1.]
mat['emissiveFactor']=lin(amber).tolist()
for i,(name,g) in enumerate([('Cabin_Body',body),('Stone_Chimney',chim),('Chimney_Point',None),('Window_Glow',glass)]):
    if g is None:
        doc['nodes'].append(dict(name=name,translation=[cx*.001,.052,cz*.001]))
        continue
    v=np.vstack([m.triangles.reshape(-1,3) for m,c in g])*.001
    n=np.repeat(np.vstack([m.face_normals for m,c in g]),3,axis=0)
    attrs=dict(POSITION=accessor(v,True),NORMAL=accessor(n))
    if i!=3:
        col=np.repeat(A([lin(h) for m,c in g for h in c]),3,axis=0)
        attrs['COLOR_0']=accessor(col)
    doc['nodes'].append(dict(name=name,mesh=len(doc['meshes'])))
    doc['meshes'].append(dict(name=name,primitives=[dict(attributes=attrs,mode=4,material=int(i==3))]))
doc['buffers']=[dict(byteLength=len(buf))]
data=json.dumps(doc,separators=(',',':')).encode()
data+=b' '*(-len(data)%4)
Path('Alpine_Log_Cabin.glb').write_bytes(struct.pack('<4sIII4s',b'glTF',2,len(data)+len(buf)+28,len(data),b'JSON')+data+struct.pack('<I4s',len(buf),b'BIN\x00')+buf)



