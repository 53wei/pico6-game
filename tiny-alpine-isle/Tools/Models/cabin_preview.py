import sys,struct,json
sys.path.insert(0,'.deps')
import numpy as np, trimesh as tm
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from pathlib import Path
from PIL import Image
A=np.asarray
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1.e-14)
data=Path('Alpine_Log_Cabin.glb').read_bytes()
assert struct.unpack_from('<4sII',data)==(b'glTF',2,len(data))
l=struct.unpack_from('<I',data,12)[0]
doc=json.loads(data[20:20+l])
def read(idx):
    v=doc['bufferViews'][idx]
    return np.frombuffer(data,dtype='<f4',count=v['byteLength']//4,offset=28+l+v['byteOffset']).reshape(-1,3).astype(float)
vs=[];cs=[];ns=[];labels=[]
for i,node in enumerate(doc['nodes']):
    if 'mesh' not in node:
        assert node['name']=='Chimney_Point'
        anchor=A(node['translation'])*1000
        continue
    mesh=doc['meshes'][node['mesh']]
    assert mesh['name']==node['name']
    attr=mesh['primitives'][0]['attributes']
    V=(read(attr['POSITION'])+A(node.get('translation',[0,0,0])))*1000
    C=read(attr['COLOR_0'])[::3] if i!=3 else np.tile(doc['materials'][1]['emissiveFactor'],(len(V)//3,1)); Norm=read(attr['NORMAL'])
    m=tm.Trimesh(V,np.arange(len(V)).reshape(-1,3),process=False)
    m.merge_vertices()
    pieces=m.split(only_watertight=False,repair=False)
    print('pieces',len(pieces),'bad',[(len(p.faces),p.bounds.round(2).tolist()) for p in pieces if not p.is_volume][:5])
    assert all(p.is_volume and p.is_winding_consistent and p.is_watertight for p in pieces)
    assert np.allclose(m.face_normals.repeat(3,axis=0),Norm,atol=.0001)
    print(node['name'],len(C),len(pieces),'closed',m.bounds.round(3).tolist())
    vs.append(V);cs.append(C);ns.append(Norm[::3]);labels.extend([i]*len(C))
V=np.vstack(vs);C=np.vstack(cs);N=np.vstack(ns); ID=A(labels)
assert np.allclose([V.min(0),V.max(0)],[[-29,0,-24],[29,52,24]],atol=1e-4)
assert 1200<=len(C)<=2500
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
    print('anchor',anchor)
    rim=vs[1][vs[1][:,1]>51.99]
    assert np.allclose((rim.min(0)+rim.max(0))/2,anchor)
    for axis in [0,1]:
        pos=np.array([[8.6+x,14.85+h,55] if not axis else [-55,14.85+h,x] for x in [-4,-2,2,4] for h in [-4,-2,2,4]])
        d=A([0,0,-1] if not axis else [1,0,0])
        k=cast(pos,d)
        assert (ID[k]==3).all()
        depth=travel(pos,d,k)-(55-[16.6,21.5][axis])
        print('window',axis,len(k),'clear',depth.mean())
        assert np.allclose(depth,2.5,atol=1.e-4)
    for sign in [-1,1]:
        pos=A([[sign*x,1,z] for x in [24,25,26,27,28] for z in [-21,-14,6,13,19]],float)
        k=cast(pos,A([0,1,0]))
        assert (k>=0).all() and (N[k,1]<-.5).all()
    print('eaves closed on both sides')
    for a in range(0,360,5):
        t=np.deg2rad(a)
        pos=A([[np.sin(t)*110,h,np.cos(t)*110] for h in [4,17,35,72,100]])
        d=unit([0,20,0]-pos)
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
def render(name,az,alt,radius,target,fov,w,h,samples,night=False):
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
            ao[q]+=np.exp(-np.maximum(0,travel(pp[q],vec[q],block[q]))/4.8)
            down=(vec[:,1]<0)&(~q)
            ao[down]+=np.exp((pp[down,1]/vec[down,1])/4.8)
            v=unit(light+rng.normal(0,.24,(cnt,3)))
            shadow+=(cast(pp,v)>=0)
        a=np.ones(len(p));a[region]=1.-.87*ao/samples
        key=np.ones(len(p));key[region]=1.-shadow/samples
        ambient=(.53+.16*normal[:,1]+.08*np.maximum(0,normal@right))[:,None]*[.94,.988,1.06]
        strength=ambient+.62*(key*np.maximum(0,normal@light))[:,None]*[1.07,1,.89]
        strength[~hit]=(1.-.24*(1-key[~hit]))[:,None]
        rgb=base*strength*a[:,None]
        glow=hit&(ID[k]==3)
        if night:
            rgb[hit]*=[.31,.43,.65]
            rgb[~hit]*=[.62,.68,.79]
            for centre in [[8.6,14.85,17.45],[-22.35,14.85,0]]:
                to=centre-p
                falloff=1/(1+(np.linalg.norm(to,axis=1)/6.)**3)
                amount=((unit(to)*normal).sum(1).clip(0)*falloff)[:,None]
                rgb+=amount*base*[2.75,1.42,.44]
        if night:rgb[glow]=C[k[glow]]*1.15
        else:rgb[glow]+=C[k[glow]]*.52
        im[idx]=rgb
    if 'verify' in sys.argv:return
    srgb=np.where(im<.0031308,12.92*im,1.055*im.clip(0)**(1/2.4)-.055)
    img=Image.fromarray(np.uint8((srgb.reshape(h,w,3)*255+.5).clip(0,255)))
    if w>1550:img=img.resize((w//2,h//2),Image.Resampling.LANCZOS)
    img.save(name+'.png')
    print('saved',name,flush=True)
if __name__=='__main__':
    quality='final' in sys.argv
    for name,az,alt,rad,target,fov in [('Cabin_Top45',-24,45,157,[0,24,0],35),('Cabin_Eye20cm',-8,0,224,[0,24,0],19.8),('Cabin_Rear',135,17,164,[0,23,0],31),('Cabin_Night',-45,3,380,[0,23,0],13.4)]:
        if len(sys.argv)>2 and name not in sys.argv:continue
        f=3 if quality else 1
        render(name,az,alt,rad,target,fov,820*f,720*f,14 if quality else 5,name=='Cabin_Night')


