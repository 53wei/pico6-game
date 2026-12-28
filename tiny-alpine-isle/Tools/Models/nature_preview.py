import sys,struct,json
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from pathlib import Path
from PIL import Image
A=np.asarray
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1.e-14)
data=Path('Alpine_Nature_Props.glb').read_bytes()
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
    offset=A(node['translation'])*1000
    if i>4:offset+=A(doc['nodes'][i-2]['translation'])*1000
    V=read(attr['POSITION'])*1000+offset
    C=read(attr['COLOR_0'])[::3] if i<5 else np.tile(doc['materials'][i-4]['pbrMetallicRoughness']['baseColorFactor'][:3],(len(V)//3,1))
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
assert len(C)<2500
assert [n['name'] for n in doc['nodes']]==['Pine_Tall','Pine_Short','Stream_Bridge','Campfire_Set','Lantern_Post','Fire_Glow','Lamp_Glow']
assert doc['scenes'][0]['nodes']==list(range(5))
for i in range(5):
    root=doc['nodes'][i]
    assert root.get('children',[])==([i+2] if i>=3 else [])
    assert root['translation']==[.08*(i-2),0,0]
    local=vs[i]-A(root['translation'])*1000
    foot=local[local[:,1]==0]
    assert len(foot)>0 and local[:,1].min()==0
    assert np.allclose(foot.min(0)+foot.max(0),0,atol=.001),(i,foot.min(0),foot.max(0))
    if i in [0,1,4]:assert np.isclose(local[:,1].max(),[58,36,0,0,28][i])
    if i==2:assert np.allclose(np.ptp(local,axis=0)[[0,2]],[42,22])
    if i==3:assert np.isclose(np.linalg.norm(local[:,[0,2]],axis=1).max(),12)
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
        region=hit|((np.abs(p[:,0])<202)&(np.abs(p[:,2])<52))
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
        for label in [5,6]:
            ids=hit&(ID[k]==label)
            if ids.any():
                emission=A(doc['materials'][label-4]['emissiveFactor'])
                rgb[ids]=base[ids]*strength[ids]*.50+emission
        im[idx]=rgb
    if 'verify' in sys.argv:return
    srgb=np.where(im<.0031308,12.92*im,1.055*im.clip(0)**(1/2.4)-.055)
    img=Image.fromarray(np.uint8((srgb.reshape(h,w,3)*255+.5).clip(0,255)))
    if w>1550:img=img.resize((w//2,h//2),Image.Resampling.LANCZOS)
    if name is None:return img
    img.save(name+'.png')
    print('saved',name,flush=True)
def select(i):
    global V,N,C,ID
    indices=[i] if i<3 else [i,i+2]
    if i==-1:indices=list(range(7))
    offset=A(doc['nodes'][i]['translation'])*1000 if i>=0 else np.zeros(3)
    V=np.vstack([vs[j] for j in indices])-offset
    N=np.vstack([ns[j] for j in indices])
    C=np.vstack([cs[j] for j in indices])
    ID=np.concatenate([np.full(len(cs[j]),j) for j in indices])
    cast.__defaults__=(scene(V),None)
if __name__=='__main__':
    final='final' in sys.argv
    f=3 if final else 1
    for label,az,alt in [('Nature_Top45',-25,45),('Nature_Eye20cm',0,0),('Nature_Rear',144,17)]:
        gallery=Image.new('RGB',(5*360*f,440*f))
        for i in range(5):
            select(i)
            x=[0,0,0,0,4][i]; y=[28,17.5,6.9,6.6,13.6][i]
            width=[60,39,57,32,29][i]
            rad=200+V[:,2].max() if alt==0 else width*3.4
            fov=np.rad2deg(2*np.arctan(width/(2*rad)))
            tile=render(None,az,alt,rad,[x,y,0],fov,360*f,440*f,12 if final else 5)
            gallery.paste(tile,(i*360*f,0))
        if final:gallery=gallery.resize((2700,660),Image.Resampling.LANCZOS)
        gallery.save(label+'.png')
        print('saved',label,flush=True)
    select(-1)
    render('Nature_Layout',0,0,1430,[0,28,0],15.4,1280*(3 if final else 1),306*(3 if final else 1),10 if final else 5)

