"""Run from the asset directory. All design coordinates below in mm."""
import sys, struct, json
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm, shapely as sh
from scipy.spatial import Delaunay
from math import sin,cos,pi
from pathlib import Path
rng=np.random.default_rng(896)
u=rng.uniform
A=np.asarray
names=['Tabletop_Tray_Base','DayNight_Dial_Knob','Rock_Cliff_Base','Grass_Terrain','Stream_Water','Stone_Path']
tray,dial,rock,lawn,river,path=[[] for _ in names]
nut='4A3525'; oak='A46D48'; dark='825536'; maple='D5A674'
stone='7A746E'; shade='5C5752'; green='749B62'; moss='587A4A'; blue='66B6E2'
def ring(n,rx,rz,x=0,z=0,a=0):
    t=np.arange(n)*2*pi/n+a
    return np.column_stack((x+rx*np.cos(t),z+rz*np.sin(t)))
def xyz(p,y):
    p=A(p)
    return np.column_stack((p[:,0],np.broadcast_to(y,len(p)),p[:,1]))
def cap(p,c):
    return [(p[0],p[j],p[j+1],c) for j in range(1,len(p)-1)]
def side(a,b,c):
    out=[]
    for i in range(len(a)):
        h=c if type(c)==str else c[i]
        out.extend([(a[i-1],a[i],b[i],h),(b[i],b[i-1],a[i-1],h)])
    return out
def solid(group,t):
    v=A([q[:3] for q in t]).reshape(-1,3)
    m=tm.Trimesh(v,np.arange(len(v)).reshape(-1,3),process=False)
    m.merge_vertices()
    m.fix_normals()
    assert m.is_volume and m.body_count==1 and m.area_faces.min()>1e-5,(m,m.volume,m.area_faces.min())
    group.append((m,[q[3] for q in t]))
def loft(group,sections,colors,top,bottom):
    t=cap(sections[0],bottom)+cap(sections[-1],top)
    for a,b,c in zip(sections,sections[1:],colors): t+=side(a,b,c)
    solid(group,t)
def cdt(poly):
    assert poly.is_valid,sh.is_valid_reason(poly)
    return [np.array(t.exterior.coords)[:3] for t in sh.get_parts(sh.constrained_delaunay_triangles(poly))]
def fill(poly,extra):
    pts=np.vstack([np.array(r.coords)[:-1] for r in [poly.exterior,*poly.interiors]]+[extra])
    tris=[pts[i] for i in Delaunay(pts).simplices if poly.covers(sh.Polygon(pts[i]))]
    gaps=poly.difference(sh.union_all([sh.Polygon(t) for t in tris]))
    for g in sh.get_parts(gaps):
        if g.area>1e-6: tris+=cdt(g)
    return tris

# Turned walnut with a narrow bevel, exposed edge and light flush inlay
loft(tray,[xyz(ring(32,140-d,110-d),h) for h,d in [(0,3),(1.8,1),(3.6,0),(9,0),(12,2.6),(12,5.3),(12,7.4)]],
    ['362419',nut,nut,'674733',nut,maple],nut,nut)

# coin, with true recessed two-sided intarsia. Local centre remains (0,0,0).
origin=A([0,26,103.5])
def disk(p,z):return np.column_stack((p,np.full(len(p),z)))
R=[disk(ring(20,r,r),z) for z,r in [(-6.5,10.6),(-5.7,11.85),(-3.6,13),(3.6,13),(5.7,11.85),(6.5,10.6)]]
t=[]
for a,b,c in zip(R,R[1:],[maple,oak,[dark if j%2 else '946040' for j in range(20)],oak,maple]):t+=side(a,b,c)
sun=[ring(12,4.35,4.35)]
for r in ring(8,1,1):
    tangent=A([-r[1],r[0]])
    sun.append(A([r*5.45-tangent*1.19,r*8.8,r*5.45+tangent*1.19]))
aa=np.linspace(1.1,2*pi-1.1,13)
arc=np.column_stack([7.4*np.cos(aa),7.4*np.sin(aa)])
a,b=arc[0]
moon=np.vstack([arc,[(a-5.2*sin(f),-b*cos(f)) for f in np.linspace(0,pi,10)[1:-1]]])
star=ring(8,2.35,2.7)*np.tile([1,.33],4)[:,None]+[4.4,1]
for sign,icons,col in [(1,sun,'FFC15E'),(-1,[moon,star],'B8C9E6')]:
    for p in cdt(sh.Polygon(R[0][:,:2],icons)): t.append((*disk(p,sign*6.5),nut))
    for icon in icons:
        t+=side(disk(icon,sign*6.5),disk(icon,sign*6.05),dark)
        for p in cdt(sh.Polygon(icon)): t.append((*disk(p,sign*6.05),col))
solid(dial,t)
loft(dial,[xyz(ring(10,r,r),y) for y,r in [(-14,3.5),(-12.7,3.5),(-11.6,2.5)]],[dark,maple],dark,nut)

# Shoreline proceeding from right, via front, to left and rear
shore=A([(120,-3),(116,16),(103,29),(93,48),(75,61),(60,69),(39,72),(21,68),(3,74),(-22,72),(-39,77),(-63,68),(-77,57),(-97,52),(-107,34),(-120,22),(-117,2),(-121,-16),(-109,-32),(-101,-49),(-78,-60),(-62,-74),(-39,-80),(-18,-78),(2,-86),(22,-81),(45,-81),(62,-70),(83,-64),(96,-50),(111,-37),(110,-21)],float)
N=len(shore)
def terrain(p):
    x,z=A(p).T
    return 74.6-5.9*np.tanh((x*.6+z*.94+4)/44)+.62*np.cos(.08*x)*np.sin(.09*z)
h=terrain(shore)+u(-1,1,N)
h[21]=85
lip=shore*(1+u(.004,.045,(N,1)))
seamH=np.minimum(h-u(8.3,12,N),68)
seam=xyz(lip,seamH)
def crag(s,lo,hi):
    return xyz(shore*(s+u(-.049,.049,(N,1)))+u(-3,3,(N,2)),u(lo,hi,N))
foot=xyz(shore*(.952+u(-.055,.03,(N,1))),12)
def palette(n,colors):return rng.choice(colors,n).tolist()
def centre_cap(p,h,c):return [(p[i-1],p[i],[0,h,0],c) for i in range(len(p))]
def cliff(group,sections,colors,top,bottom):
    t=centre_cap(sections[0],12,bottom)+centre_cap(sections[-1],57,top)
    for a,b,c in zip(sections,sections[1:],colors): t+=side(a,b,c)
    solid(group,t)
cliff(rock,[foot,crag(1.016,19,32),crag(.983,34,52),seam],
     [palette(N,[shade,shade,'67605A']),palette(N,[stone,stone,'706A65',shade]),palette(N,[stone,'847E77',stone,shade])],shade,shade)

# hand-laid channel sections, depth and water elevation controlled along its length
sections=A([[-33,-70,2,79],[-30,-66,6,78.9],[-24,-60,8,78.6],[-14,-57,7,78.1],[-5,-54,6,77.5],[3,-47,6,76.8],[6,-38,7,76.1],[4,-30,7,75.5],[-2,-21,6.5,74.9],[-6,-12,5.4,74.4],[-6,-4,5.6,73.9],[-5,5,6,73.3],[0,13,6,72.3],[8,19,6.8,71.5],[18,21,6,70.6],[27,24,6,69.7],[34,30,7,68.7],[38,38,9,67.8],[41,44,14,67.6],[43,52,16,67.6],[45,59,12,67.6],[46,63,7,67.6],[46,65,3,67.6]])
mid=sections[:,:2]; w=sections[:,2,None]; water=sections[:,3]
d=np.gradient(mid,axis=0);d=d/np.linalg.norm(d,axis=1)[:,None]; n=np.column_stack([-d[:,1],d[:,0]])
def banks(inflate):
    m=mid.copy()
    m[0]-=d[0]*inflate;m[-1]+=d[-1]*inflate
    return np.vstack([m+n*(w+inflate),(m-n*(w+inflate))[::-1]])
wh=np.r_[water,water[::-1]]
rim=banks(2.25); rimH=np.maximum(terrain(rim)+.4,wh+1.55)
print('bank',sh.Polygon(shore).contains(sh.Polygon(rim)),sh.is_valid_reason(sh.Polygon(rim)))
def strip(p,c):
    out=[]
    for i in range(len(mid)-1):
        out.extend([(p[i],p[-i-1],p[i+1],c),(p[i+1],p[-i-1],p[-i-2],c)])
    return out
wt=xyz(banks(1.58),wh); wb=xyz(banks(1.72),wh-1.42)
water_faces=strip(wt,blue)
for j in [2,8,13,21,27,31,36,39,42]:
    water_faces[j]=(*water_faces[j][:3],'6DBCE6')
solid(river,water_faces+side(wt,wb,blue)+strip(wb,blue))
bank=xyz(rim,rimH); bed=xyz(banks(-.85),wh-2.3)
top=xyz(shore,h)
edge=xyz(shore*(1+u(.025,.052,(N,1))),h-u(2,4,N))
t=side(seam,edge,palette(N,[moss,moss,'638651']))+side(edge,top,'6B9159')+centre_cap(seam,57,moss)
t+=side(bank,bed,moss)+strip(bed,shade)
ground=sh.Polygon(shore,[rim])
pts=[(x+u(-5,5),z+u(-5,5)) for x in range(-106,110,19) for z in range(-67,70,18)]
pts=A([p for p in pts if ground.contains(sh.Point(p)) and ground.boundary.distance(sh.Point(p))>6])
height={tuple(v):y for v,y in zip(np.vstack([shore,rim,pts]),np.r_[h,rimH,terrain(pts)+u(-.64,.64,len(pts))])}
surf=[]
for q in fill(ground,pts):
    tri=xyz(q,[height[tuple(p)] for p in q])
    surf.append(tri)
    t.append((*tri,rng.choice([green,green,green,green,'70965F','789F65'])))
solid(lawn,t)
def level(p):
    for tri in surf:
        v=tri[:,[0,2]]
        b=np.linalg.solve((v[:2]-v[2]).T,p-v[2])
        if min(b)>-1e-6 and b.sum()<1.000001:return b@(tri[:2,1]-tri[2,1])+tri[2,1]
    raise ValueError(p)
# Curved approach, leaving the channel clear for a future bridge
for i,(x,z) in enumerate([(-67,-28),(-60,-16),(-50,-7),(-37,-2),(-23,0),(11,-1),(25,-3),(39,0),(52,6),(63,15)]):
    a=u(-.5,.5)+(.6 if i<3 else 0)
    pp=ring(7,5.7,7.55,a=u(0,1))*u(.84,1.1,(7,1))@A([[cos(a),sin(a)],[-sin(a),cos(a)]])
    p=pp+[x,z]
    ys=A([level(q) for q in p]); m=level([x,z])
    plane=np.linalg.lstsq(pp,ys-m,rcond=None)[0]
    plane=pp@plane
    k=max((ys-plane).max(),m)+u(1.25,1.85)
    loft(path,[xyz(p,ys-1.55),xyz(p,k+plane-.75),xyz(pp*.83+[x,z],k+plane*.83)],['766F69','88827C'],'948E88',shade)
# Buttresses, differing widths, clefts and tilted crowns
for i,width,peak in [(0,13,40),(2,15,51),(4,10,32),(6,14,44),(9,14,51),(10,10,35),(13,16,46),(15,10,31),(17,12,54),(19,16,40),(22,12,41),(24,10,50),(27,15,42),(29,12,52)]:
    center=shore[i]*(.963 if i==15 else .995)
    axis=shore[(i+1)%N]-shore[i-1];axis/=np.linalg.norm(axis)
    radial=A([axis[1],-axis[0]])
    pp=ring(6,width,10,a=u(-.4,.4))*u(.87,1.08,(6,1))@A([axis,radial])
    loft(rock,[xyz(center+pp,12),xyz(center+pp*1.1,u(16,peak-7,6)),xyz(center+pp*.69-radial*2,peak+u(-3,3,6))],
        [shade,palette(6,[stone,shade,'706B66'])],'8B847C',shade)
# Small clusters of granite
for x,z,r in [(-48,-64,6),(-41,-60,3.4),(-14,-43,3.6),(18,-37,5),(21,-30,3.2),(-22,13,4.1),(11,33,4),(20,34,2.5),(20,52,5),(65,43,5),(71,40,3),(-89,33,6),(-80,38,3.4),(81,-38,5)]:
    y=level([x,z])
    p=ring(5,r,.88*r,a=u(0,3))*u(.85,1.07,(5,1))
    loft(lawn,[xyz(p+[x,z],y-2.3),xyz(p*.99+[x,z],y+r*.32),xyz(p*.56+[x+.9,z+.25],np.minimum(84.94,y+r*.83+u(-.4,.4,5)))],[shade,stone],'948E88',shade)
for x,z in [(-53,-61),(-81,32),(18,46),(72,46),(20,-45),(-29,12)]:
    for j in [-1,0,1]:
        b=A([x+j*1.38,z+abs(j)*.65])
        y=level(b)
        a1,a2,a3=xyz(ring(3,1.34,1.09,*b,a=u(0,3)),y-1.05)
        tip=[b[0]+j*1.85,min(84.85,y+(4.5 if not j else u(2.3,3.6))),b[1]+u(-2,2)]
        solid(lawn,[(a1,a2,a3,moss),(a1,a2,tip,moss),(a2,a3,tip,'8FAA60'),(a3,a1,tip,'64864B')])
print([sum(len(m.faces) for m,c in g) for g in (tray,dial,rock,lawn,river,path)])



# Explicit unindexed glTF triangles keep every face discontinuity intact.
buf=bytearray()
doc=dict(asset=dict(version="2.0",generator="Alpine / Python + trimesh"),scene=0,
    scenes=[dict(name="Alpine_Island_Base",nodes=list(range(6)))],nodes=[],meshes=[],bufferViews=[],accessors=[],
    materials=[dict(name=label,pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],metallicFactor=0.,roughnessFactor=r),doubleSided=False)
    for label,r in [('Alpine_Matte',.8),('Glacier',.2)]])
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
for i,g in enumerate([tray,dial,rock,lawn,river,path]):
    v=np.vstack([m.triangles.reshape(-1,3) for m,c in g])*.001
    n=np.repeat(np.vstack([m.face_normals for m,c in g]),3,axis=0)
    col=np.repeat(A([lin(h) for m,c in g for h in c]),3,axis=0)
    attrs=dict(POSITION=accessor(v,True),NORMAL=accessor(n),COLOR_0=accessor(col))
    doc['meshes'].append(dict(name=names[i],primitives=[dict(attributes=attrs,mode=4,material=int(i==4))]))
    doc['nodes'].append(dict(name=names[i],mesh=i,**(dict(translation=(origin*.001).tolist()) if i==1 else {})))
doc['buffers']=[dict(byteLength=len(buf))]
data=json.dumps(doc,separators=(',',':')).encode()
data+=b' '*(-len(data)%4)
Path('Alpine_Island_Base.glb').write_bytes(
    struct.pack('<4sIII4s',b'glTF',2,len(data)+len(buf)+28,len(data),b'JSON')+data+struct.pack('<I4s',len(buf),b'BIN\x00')+buf)




