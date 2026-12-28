from weather_view import *
import shapely as sh
def shells(v):
    m=tm.Trimesh(v,np.arange(len(v)).reshape(-1,3),process=False)
    m.merge_vertices()
    return sorted(m.split(only_watertight=False,repair=False),key=lambda m:-len(m.faces))
def dot(a,b):return np.einsum('ij,ij->i',a,b)
def intersects(a,b):
    t=b.triangles
    e=a.vertices[a.edges_unique]
    i,j=np.where(np.all((e.max(1)[:,None,:]>=t.min(1))&(e.min(1)[:,None,:]<=t.max(1)),axis=2))
    f=e[i,1]-e[i,0]; p=e[i,0]-t[j,0]
    x=t[j,1]-t[j,0]; y=t[j,2]-t[j,0]
    h=np.cross(f,y); g=np.cross(p,x)
    det=dot(x,h);den=np.where(abs(det)>1.e-8,det,np.nan)
    u=dot(p,h)/den;v=dot(f,g)/den;w=dot(y,g)/den
    eps=1.e-6
    return np.sum((u>eps)&(v>eps)&(u+v<1-eps)&(w>eps)&(w<1-eps))
groups=[shells(v) for v in vs]
for i,grp in enumerate(groups):
    for j,m in enumerate(grp):
        k=intersects(m,m)
        if k: print('self',i,j,k)
        assert not k

parts=sum(groups,[])
floor={0} if cloud else set(i for i,m in enumerate(parts) if np.isclose(m.bounds[0,1],0))
for i in ([] if cloud else floor):
    m=parts[i]
    assert (m.face_normals[m.triangles[:,:,1].max(1)<.001,1]<-.9999).all()
edges=[]
for i,a in enumerate(parts):
    for j,b in enumerate(parts[:i]):
        if np.any(a.bounds[1]<b.bounds[0]) or np.any(b.bounds[1]<a.bounds[0]):continue
        if intersects(a,b) or intersects(b,a):edges.append((i,j))
seen=len(floor)
while True:
    for i,j in edges:
        if i in floor or j in floor: floor.update((i,j))
    if len(floor)==seen:break
    seen=len(floor)
print('connected to floor via intersections',len(floor),'of',len(parts))
for i,m in enumerate(parts):
    if i not in floor and not cloud:print('recheck',i,m.bounds.round(3))
assert len(floor)==(7 if cloud else len(parts))
print('readback',tm.load_scene(name+'.glb').graph.nodes)
if cloud:
    assert all(i<7 for i,j in edges)
    assert [n['name'] for n in doc['nodes']]==['Cloud_Body']+['Rain_Drop_%02d'%j for j in range(1,7)]
else:
    foot=V[V[:,1]==0]
    assert np.allclose(foot.max(0)+foot.min(0),0,atol=1e-6)
    neck,=[part for part in groups[0] if part.bounds[1,1]>11]
    collar=max(part.bounds[1,1] for part in groups[0] if part is not neck)
    from scipy.optimize import linprog
    # Separating plane for the head and parasol, allowing for angular motion.
    head=vs[1]-origins[2]
    samples=[]
    for a in np.deg2rad(np.arange(0,45.01,.5)):
        c,s=np.cos(a),np.sin(a)
        samples.append(head@A([[1,0,0],[0,c,-s],[0,s,c]])+origins[2])
    from scipy.spatial import ConvexHull
    heads=np.vstack(samples)
    h=heads[ConvexHull(heads).vertices];p=vs[4]
    constraints=np.r_[np.c_[h,np.ones(len(h))],-np.c_[p,np.ones(len(p))]]
    pr=linprog(np.zeros(4),A_ub=constraints,b_ub=-np.ones(len(constraints)),bounds=(None,None))
    err=np.linalg.norm(head[:,1:],axis=1).max()*np.deg2rad(.25)
    print('upper body clearance',heads[:,1].min()-collar-err,'safe separation from umbrella',2/np.linalg.norm(pr.x[:3])-err)
    assert heads[:,1].min()-collar>err and 2/np.linalg.norm(pr.x[:3])>err
    for h in samples:
        mesh=tm.Trimesh(h,np.arange(len(h)).reshape(-1,3),process=False)
        assert intersects(mesh,neck) or intersects(neck,mesh)
    print('91 poses connected')
    print('hand pivot',origins[5])


for angle in range(0,360,5):
    rad=np.radians(angle)
    mid=A([0,0 if cloud else 13,0])
    eye=A([[np.sin(rad)*125,y,np.cos(rad)*125] for y in [-92,-41,3,34,88,130]])
    aims=.90*V[::21]+.10*mid
    pos=np.repeat(eye,len(aims),axis=0)
    d=unit(np.tile(aims,(len(eye),1))-pos)
    k=cast(pos,d)
    for j in np.flatnonzero((k>=0)&((N[k]*d).sum(1)>0)):precise(pos[j],d[j])
print('72 directions checked')

