import sys,struct,json
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from pathlib import Path
from PIL import Image
A=np.asarray
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1.e-14)
data=Path('Alpine_Watermill.glb').read_bytes()
assert struct.unpack_from('<4sII',data)==(b'glTF',2,len(data))
l=struct.unpack_from('<I',data,12)[0]
doc=json.loads(data[20:20+l])
def read(idx):
    v=doc['bufferViews'][idx]
    return np.frombuffer(data,dtype='<f4',count=v['byteLength']//4,offset=28+l+v['byteOffset']).reshape(-1,3).astype(float)
vs=[];cs=[];ns=[];labels=[]
for i,node in enumerate(doc['nodes']):
    mesh=doc['meshes'][node['mesh']]
    assert mesh['name']==node['name']
    attr=mesh['primitives'][0]['attributes']
    V=(read(attr['POSITION'])+A(node.get('translation',[0,0,0])))*1000
    C=read(attr['COLOR_0'])[::3]; Norm=read(attr['NORMAL'])
    m=tm.Trimesh(V,np.arange(len(V)).reshape(-1,3),process=False)
    m.merge_vertices()
    pieces=m.split(only_watertight=False,repair=False)
    print('pieces',len(pieces),'bad',[(len(p.faces),p.bounds.round(2).tolist()) for p in pieces if not p.is_volume][:5])
    assert all(p.is_volume and p.is_winding_consistent and p.is_watertight for p in pieces)
    assert np.allclose(m.face_normals.repeat(3,axis=0),Norm,atol=.0001)
    print(node['name'],len(C),len(pieces),'closed',m.bounds.round(3).tolist())
    vs.append(V);cs.append(C);ns.append(Norm[::3]);labels.extend([i]*len(C))
V=np.vstack(vs);C=np.vstack(cs);N=np.vstack(ns); ID=A(labels)
assert np.allclose([V.min(0),V.max(0)],[[-18,0,-12],[18,36,12]],atol=1e-4)
assert len(C)<1000
print('tris',len(C))
def scene(V):
    s=EmbreeScene()
    TriangleMesh(scene=s,vertices=V.astype('f'),indices=np.arange(len(V),dtype='i').reshape(-1,3))
    return s
s=scene(V)
def cast(p,d,sc=s,dist=None):
    return sc.run(p.astype('f'),np.broadcast_to(d,p.shape).astype('f'),dists=dist)
def travel(p,d,idx):
    no=N[idx]
    return ((V[3*idx]-p)*no).sum(1)/np.minimum((no*d).sum(1),-1e-8)
def check():
    import shapely as sh
    assert [a['name'] for a in doc['nodes']]==['Mill_Frame','Wheel_Rotor']
    centre=A(doc['nodes'][1]['translation'])*1000
    assert np.allclose(centre,[0,15,0])
    local=vs[1]-centre
    assert np.linalg.norm((local.max(0)+local.min(0))/2)<1e-6
    r=np.linalg.norm(local[:,:2],axis=1)
    assert np.isclose(r.max(),14)
    angles=np.arctan2(local[r>13.99,1],local[r>13.99,0])
    assert len(set(np.round(angles*4/np.pi).astype(int)%8))==8
    # Exact continuous swept-cylinder test. Broad axial bands of the
    # rotor are overestimated. The distance to each triangle in XY gives
    # a conservative minimum at every rotation angle.
    p=(vs[0]-centre).reshape(-1,3,3)
    dist=np.array([sh.Polygon(t[:,:2]).convex_hull.distance(sh.Point(0,0)) for t in p])
    z=p[:,:,2];near=np.maximum(0,np.maximum(z.min(1),-z.max(1)))
    far=np.abs(z).max(1)
    free=dist[near<5.92].min()-r.max()
    side=near[dist<=14].min()-np.abs(local[r>3,2]).max()
    tube=tm.Trimesh(local,np.arange(len(local)).reshape(-1,3),process=False)
    tube.merge_vertices()
    pieces=tube.split(only_watertight=False)
    axle,=[part for part in pieces if part.extents[2]>20]
    shaft=dist.min()-np.linalg.norm(axle.vertices[:,:2],axis=1).max()
    assert np.allclose(axle.center_mass,0,atol=.00001)
    assert np.allclose(sum(part.volume*part.center_mass for part in pieces)/sum(part.volume for part in pieces),0,atol=.00001)
    for part in pieces:
        if part is axle:continue
        z0,z1=part.bounds[:,2]
        if max(abs(z0),abs(z1))>5.92:
            assert max(z0,-z1)>10.1 and np.linalg.norm(part.vertices[:,:2],axis=1).max()<2.41
    cap=np.abs(local[(np.abs(local[:,2])>10.1)&(r>1.6),2]).min()-far[dist<2.41].max()
    print('swept clearance mm, radial / axial / axle / retainer',free,side,shaft,cap)
    assert min(free,side,shaft,cap)>0
    assert np.max(r[np.abs(local[:,2])>10.1])<2.4
    assert r.max()<centre[1]
    for a in range(360):
        c,sn=np.cos(np.deg2rad(a)),np.sin(np.deg2rad(a))
        moved=local@A([[c,sn,0],[-sn,c,0],[0,0,1]])
        assert np.max(np.abs(moved.max(0)+moved.min(0)))<1.e-5
    for a in range(0,360,5):
        t=np.deg2rad(a)
        pos=A([[np.sin(t)*110,h,np.cos(t)*110] for h in [4,17,35,72,100]])
        d=unit(centre-pos)
        k=cast(pos,d)
        assert (k>=0).all() and ((N[k]*d).sum(1)<0).all()
    print('72 azimuths passed')
check()
def precise(eye,d):
    tri=V.reshape(-1,3,3)
    e=tri[:,1]-tri[:,0]; f=tri[:,2]-tri[:,0]
    p=eye-tri[:,0]; g=np.cross(p,e); h=np.cross(d,f)
    dot=lambda a,b:(a*b).sum(1)
    det=dot(h,e)
    det[np.abs(det)<1e-12]=np.nan
    u=dot(p,h)/det;v=dot(g,d)/det;t=dot(f,g)/det
    idx=np.flatnonzero((u>=0)&(v>=0)&(u+v<=1)&(t>0))
    if not len(idx):return -1
    j=idx[t[idx].argmin()]
    print('64-bit first hit',j,'edge barycentric distance',min(u[j],v[j],1-u[j]-v[j]),'dot',N[j]@d)
    assert N[j]@d<0
    return j
def render(name,az,alt,radius,target,fov,w,h,samples):
    x,y=np.deg2rad([az,alt])
    back=A([np.sin(x)*np.cos(y),np.sin(y),np.cos(x)*np.cos(y)])
    eye=A(target)+back*radius
    right=unit(np.cross([0,1,0],back)); up=np.cross(back,right)
    light=unit(-.59*right+np.array([0,1,0])+.38*unit([back[0],0,back[2]]))
    rng=np.random.default_rng(171)
    im=np.empty((h*w,3))
    for start in range(0,h*w,110000):
        idx=np.arange(start,min(h*w,start+110000))
        dx=(idx%w+.5-w*.5);dy=(h*.5-idx//w-.5)
        d=unit(-back+(dx[:,None]*right+dy[:,None]*up)*(2*np.tan(np.deg2rad(fov/2))/w))
        pos=np.broadcast_to(eye,d.shape)
        k=cast(pos,d); hit=k>=0
        bad=hit&((N[k]*d).sum(1)>1e-5)
        for j in np.flatnonzero(bad):
            k[j]=precise(eye,d[j])
            hit[j]=k[j]>=0
        if 'verify' in sys.argv:continue
        l=travel(pos,d,k)
        l[~hit]=-eye[1]/np.minimum(d[~hit,1],-1e-6)
        p=pos+l[:,None]*d
        normal=N[k].copy();normal[~hit]=[0,1,0]
        base=C[k].copy()
        bg=(.866-.055*(dy/h+.5)-.044*(dx/w)**2)[:,None]*[.978,.987,1.]
        base[~hit]=bg[~hit]
        p+=normal*.003
        region=hit|((np.abs(p[:,0])<52)&(np.abs(p[:,2])<45))
        pp=p[region];nn=normal[region];cnt=len(pp)
        ao=np.zeros(cnt);shadow=np.zeros(cnt)
        for j in range(samples):
            vec=unit(nn+unit(rng.standard_normal((cnt,3))))
            block=cast(pp,vec,dist=np.full(cnt,10,dtype='f'))
            q=block>=0
            ao[q]+=np.exp(-np.maximum(0,travel(pp[q],vec[q],block[q]))/3.5)
            down=(vec[:,1]<0)&(~q)
            ao[down]+=np.exp((pp[down,1]/vec[down,1])/3.5)
            v=unit(light+rng.normal(0,.24,(cnt,3)))
            shadow+=(cast(pp,v)>=0)
        a=np.ones(len(p));a[region]=1.-.87*ao/samples
        key=np.ones(len(p));key[region]=1.-shadow/samples
        ambient=(.53+.16*normal[:,1]+.08*np.maximum(0,normal@right))[:,None]*[.94,.988,1.06]
        strength=ambient+.62*(key*np.maximum(0,normal@light))[:,None]*[1.07,1,.89]
        strength[~hit]=(1.-.24*(1-key[~hit]))[:,None]
        rgb=base*strength*a[:,None]
        im[idx]=rgb
    if 'verify' in sys.argv:return
    srgb=np.where(im<.0031308,12.92*im,1.055*im.clip(0)**(1/2.4)-.055)
    img=Image.fromarray(np.uint8((srgb.reshape(h,w,3)*255+.5).clip(0,255)))
    if w>1550:img=img.resize((w//2,h//2),Image.Resampling.LANCZOS)
    if name is None:return img
    img.save(name+'.png')
    print('saved',name,flush=True)
if __name__=='__main__':
    quality='final' in sys.argv
    for name,az,alt,rad,target,fov in [('Mill_Top45',32,45,114,[0,16.5,0],28.5),('Mill_Eye20cm',10,0,212,[0,17.8,0],12.8),('Mill_Rear',-142,13,112,[0,16.5,0],27)]:
        f=3 if quality else 1
        render(name,az,alt,rad,target,fov,800*f,800*f,14 if quality else 5)

