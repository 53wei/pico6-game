from preview import *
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
for i,grp in enumerate(groups):
    if i in [1,3,4,5]:
        for j,m in enumerate(grp):
            if i in [1,3] and j==0:continue
            b=groups[1 if i==1 else 3][0]
            assert intersects(m,b) or intersects(b,m),(i,j)
print('all terrain details, stream banks, axle and stones seated, no internal self-crossings')
floor=groups[0][0]
bt=floor.triangles[np.all(floor.triangles[:,:,1]==0,axis=1)]
foot=sh.MultiPoint(bt[:,:,[0,2]].reshape(-1,2)).convex_hull
assert foot.centroid.distance(sh.Point(0,0))<1e-4
assert abs(foot.area-sum(sh.Polygon(t[:,[0,2]]).area for t in bt))<1.e-4
print('flat centered floor, mm2',foot.area)
rim=sh.MultiPoint(vs[0][vs[0][:,1]>11.99][:,[0,2]]).convex_hull
for q in [*groups[2],groups[1][1]]:
    assert np.isclose(q.bounds[0,1],12)
    assert rim.covers(sh.MultiPoint(q.vertices[q.vertices[:,1]<12.01][:,[0,2]]))
print('All cliff feet and knob spindle on tray')
assert all(np.allclose(m.face_normals[m.triangles[:,:,1].max(1)<.01],[0,-1,0]) for m in groups[0])
print(tm.load_scene('Alpine_Island_Base.glb'))

