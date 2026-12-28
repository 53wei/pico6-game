import sys,struct,json
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from pathlib import Path
from PIL import Image
A=np.asarray
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1.e-14)
cloud='cloud' in sys.argv
name='Alpine_Weather_Cloud' if cloud else 'Alpine_Villager_Puppet'
data=Path(name+'.glb').read_bytes()
assert struct.unpack_from('<4sII',data)==(b'glTF',2,len(data))
l=struct.unpack_from('<I',data,12)[0]
doc=json.loads(data[20:20+l])
def read(idx):
    v=doc['bufferViews'][idx]
    return np.frombuffer(data,dtype='<f4',count=v['byteLength']//4,offset=28+l+v['byteOffset']).reshape(-1,3).astype(float)
origins=[];vs=[];cs=[];ns=[];labels=[]
for i,node in enumerate(doc['nodes']):
    offset=A(node['translation'])*1000
    for j,parent in enumerate(doc['nodes']):
        if i in parent.get('children',[]):offset+=origins[j]
    origins.append(offset)
    if 'mesh' not in node:continue
    mesh=doc['meshes'][node['mesh']]
    assert mesh['name']==node['name']
    attr=mesh['primitives'][0]['attributes']
    V=read(attr['POSITION'])*1000+offset
    C=read(attr['COLOR_0'])[::3]
    Norm=read(attr['NORMAL'])
    m=tm.Trimesh(V,np.arange(len(V)).reshape(-1,3),process=False)
    m.merge_vertices()
    pieces=m.split(only_watertight=False,repair=False)
    print('pieces',len(pieces),'bad',[(len(p.faces),p.bounds.round(2).tolist()) for p in pieces if not p.is_volume][:5])
    assert all(p.is_volume and p.is_winding_consistent and p.is_watertight for p in pieces)
    assert np.allclose(m.face_normals.repeat(3,axis=0),Norm,atol=.0001)
    print(node['name'],len(C),len(pieces),'closed',m.bounds.round(3).tolist())
    vs.append(V);cs.append(C);ns.append(Norm[::3]);labels.extend([i]*len(C))
V=np.vstack(vs);C=np.vstack(cs);N=np.vstack(ns); ID=A(labels)
print(name,len(C))
assert len(C)<(800 if cloud else 1200)
assert doc['scenes'][0]['nodes']==[0]
if cloud:
    assert np.allclose([vs[0].min(0),vs[0].max(0)],[[-34,-14,-23],[34,14,23]])
    assert doc['nodes'][0]['children']==list(range(1,7))
    for j in range(1,7):assert np.isclose(np.ptp(vs[j][:,1]),6) and vs[j][:,1].max()<-14
else:
    assert np.allclose([V[:,1].min(),V[:,1].max()],[0,26],atol=.0001)
    assert [n['name'] for n in doc['nodes']]==['Villager_Root','Body','Head','Arm_L','Arm_R','Umbrella_Prop']
    assert doc['nodes'][0]['children']==[1,2,3,4] and doc['nodes'][4]['children']==[5]
    foot=V[V[:,1]==0]
    print('sole centre',(foot.max(0)+foot.min(0))/2)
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
        floor=-42 if cloud else 0
        l[~hit]=-(eye[1]-floor)/np.minimum(d[~hit,1],-1e-6)
        p=pos+l[:,None]*d
        normal=N[k].copy();normal[~hit]=[0,1,0]
        base=C[k].copy()
        bg=((.66 if cloud else .866)-.055*(dy/h+.5)-.044*(dx/w)**2)[:,None]*[.978,.987,1.]
        base[~hit]=bg[~hit]
        p+=normal*.003
        region=hit|((np.abs(p[:,0])<202)&(np.abs(p[:,2])<52))
        pp=p[region];nn=normal[region];cnt=len(pp)
        ao=np.zeros(cnt);shadow=np.zeros(cnt)
        for j in range(samples):
            vec=unit(nn+unit(rng.standard_normal((cnt,3))))
            block=cast(pp,vec,dist=np.full(cnt,10,dtype='f'))
            q=block>=0
            ao[q]+=np.exp(-np.maximum(0,travel(pp[q],vec[q],block[q]))/3.5)
            down=(vec[:,1]<0)&(~q)
            ao[down]+=np.exp(((pp[down,1]-floor)/vec[down,1])/3.5)
            v=unit(light+rng.normal(0,.24,(cnt,3)))
            shadow+=(cast(pp,v)>=0)
        a=np.ones(len(p));a[region]=1.-.87*ao/samples
        key=np.ones(len(p));key[region]=1.-shadow/samples
        ambient=(.53+.16*normal[:,1]+.08*np.maximum(0,normal@right))[:,None]*[.94,.988,1.06]
        strength=ambient+.62*(key*np.maximum(0,normal@light))[:,None]*[1.07,1,.89]
        strength[~hit]=(1.-.24*(1-key[~hit]))[:,None]
        rgb=base*strength*a[:,None]
        if cloud:rgb[hit]*=.83
        im[idx]=rgb
    if 'verify' in sys.argv:return
    srgb=np.where(im<.0031308,12.92*im,1.055*im.clip(0)**(1/2.4)-.055)
    img=Image.fromarray(np.uint8((srgb.reshape(h,w,3)*255+.5).clip(0,255)))
    if w>1200:img=img.resize((w*3//4,h*3//4),Image.Resampling.LANCZOS)
    if name is None:return img
    img.save(name+'.png')
    print('saved',name,flush=True)

def tilt(deg):
    global V,N
    a=-np.radians(deg)
    rot=A([[1,0,0],[0,np.cos(a),np.sin(a)],[0,-np.sin(a),np.cos(a)]])
    V[ID.repeat(3)==2]=(vs[1]-origins[2])@rot+origins[2]
    N[ID==2]=ns[1]@rot
    cast.__defaults__=(scene(V),None)
if __name__=='__main__':
    final='final' in sys.argv
    if cloud:
        views=[('Cloud_Top45',-23,45,184,[0,-6,0],28),('Cloud_Eye20cm',0,0,223,[0,-9,0],22),('Cloud_Rear',165,6,188,[0,-9,0],27)]
    else:
        views=[('Villager_Top45',27,45,98,[-5,12,1],24),('Villager_Eye20cm',0,0,210,[-6,13,0],10),('Villager_Rear',147,13,109,[-5,13,0],20),('Villager_Side',90,0,98,[0,13,0],19),('Villager_Tilt45',90,0,98,[0,13,0],19),('Villager_Portrait',29,8,109,[-5.6,13,0],20)]
    for label,az,alt,rad,tar,fov in views:
        if not cloud:tilt(45 if label=='Villager_Tilt45' else 0)
        f=2 if final else 1
        render(label,az,alt,rad,tar,fov,680*f,(526 if cloud else 635)*f,12 if final else 5)


