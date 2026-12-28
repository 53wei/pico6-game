from nature_preview import *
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
floor=set(i for i,m in enumerate(parts) if np.isclose(m.bounds[0,1],0))
for i in floor:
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
    if i not in floor:print('recheck',i,m.bounds.round(3))
assert len(floor)==len(parts)

import nature_preview as npv
for i in range(5):
    select(i)
    V=npv.V;N0=npv.N
    centre=(V.min(0)+V.max(0))/2
    # Ray bundles from all sides including underneath, culling outward faces.
    for a in range(0,360,5):
        phi=np.deg2rad(a)
        pts=A([[np.cos(phi)*100,y,np.sin(phi)*100] for y in [-90,-35,2,10,25,45,96,190]])
        aims=V[::15]
        eye=np.repeat(pts,len(aims),axis=0)
        d=unit(np.tile(.95*aims+.05*centre,(len(pts),1))-eye)
        hits=cast(eye,d)
        bad=(hits>=0)&((N0[hits]*d).sum(1)>0)
        for j in np.flatnonzero(bad):precise(eye[j],d[j])
print('all clear')

