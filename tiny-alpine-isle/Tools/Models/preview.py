import sys,struct,json
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from pathlib import Path
from PIL import Image
A=np.asarray
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1.e-14)
data=Path('Alpine_Island_Base.glb').read_bytes()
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
    assert all(p.is_volume and p.is_winding_consistent and p.is_watertight for p in pieces)
    assert np.allclose(m.face_normals.repeat(3,axis=0),Norm,atol=.0001)
    print(node['name'],len(C),len(pieces),'closed',m.bounds.round(3).tolist())
    vs.append(V);cs.append(C);ns.append(Norm[::3]);labels.extend([i]*len(C))
V=np.vstack(vs);C=np.vstack(cs);N=np.vstack(ns); ID=A(labels)
assert np.allclose([V.min(0),V.max(0)],[[-140,0,-110],[140,85,110]],atol=1e-4)
assert 1800<=len(C)<=3200
print('tris',len(C),'floor',np.unique(vs[0][:,1]).round(5))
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
    other=scene(np.vstack(vs[2:4]))
    pivot=A([0,26,103.5])
    verts=vs[1]-pivot
    assert np.min(verts[:,1])>=-14.0001
    r=np.hypot(verts[:,0],verts[:,2]).max()
    p=V.reshape(-1,3,3)[(ID==2)|(ID==3)]
    from shapely import Polygon,Point
    dist=min(Polygon(t[:,[0,2]]).distance(Point(0,103.5)) for t in p)
    print('dial clearance lower bound mm',dist-r)
    assert dist>r
    for a in np.arange(0,360,10):
        h=np.arange(2,90,1)
        t=np.deg2rad(a)
        pos=np.column_stack([np.sin(t)*250*np.ones(len(h)),h,np.cos(t)*250*np.ones(len(h))])
        d=unit([0,45,0]-pos)
        j=cast(pos,d)
        assert ((N[j]*d).sum(1)[j>=0]<0).all()
    print('36 azimuths passed')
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
        p+=normal*.012
        region=hit|((np.abs(p[:,0])<220)&(np.abs(p[:,2])<200))
        pp=p[region];nn=normal[region];cnt=len(pp)
        ao=np.zeros(cnt);shadow=np.zeros(cnt)
        for j in range(samples):
            vec=unit(nn+unit(rng.standard_normal((cnt,3))))
            block=cast(pp,vec,dist=np.full(cnt,46,dtype='f'))
            q=block>=0
            ao[q]+=np.exp(-np.maximum(0,travel(pp[q],vec[q],block[q]))/19)
            down=(vec[:,1]<0)&(~q)
            ao[down]+=np.exp((pp[down,1]/vec[down,1])/19)
            v=unit(light+rng.normal(0,.24,(cnt,3)))
            shadow+=(cast(pp,v)>=0)
        a=np.ones(len(p));a[region]=1.-.87*ao/samples
        key=np.ones(len(p));key[region]=1.-shadow/samples
        ambient=(.53+.16*normal[:,1]+.08*np.maximum(0,normal@right))[:,None]*[.94,.988,1.06]
        strength=ambient+.62*(key*np.maximum(0,normal@light))[:,None]*[1.07,1,.89]
        strength[~hit]=(1.-.24*(1-key[~hit]))[:,None]
        rgb=base*strength*a[:,None]
        wet=(ID[k]==4)&hit
        rgb[wet]+=(.035+.17*(1+(normal[wet]*d[wet]).sum(1))**4)[:,None]*[.65,.85,1]
        im[idx]=rgb
    if 'verify' in sys.argv:return
    srgb=np.where(im<.0031308,12.92*im,1.055*im.clip(0)**(1/2.4)-.055)
    img=Image.fromarray(np.uint8((srgb.reshape(h,w,3)*255+.5).clip(0,255)))
    if w>1550:img=img.resize((w//2,h//2),Image.Resampling.LANCZOS)
    img.save(name+'.png')
    print('saved',name,flush=True)
if __name__=='__main__':
    quality='final' in sys.argv
    for name,az,alt,rad,target,fov,h in [('Top45',-24,45,540,[0,35,0],34,792),('Eye20cm',0,0,310,[0,40,0],56,504),('Rear',148,22,490,[0,35,0],37,660)]:
        f=3 if quality else 1
        render(name,az,alt,rad,target,fov,960*f,h*f,18 if quality else 6)



