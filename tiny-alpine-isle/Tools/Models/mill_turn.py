import mill_preview as m
import numpy as np
mask=m.ID==1
vert=mask.repeat(3)
pivot=np.array(m.doc['nodes'][1]['translation'])*1000
wheel=m.V[vert]-pivot
norm=m.N[mask].copy()
frames=[]
# Geometric and colour pattern repeats after one quarter turn.
for i in range(48):
    theta=i*np.pi/96
    c,s=np.cos(theta),np.sin(theta)
    r=np.array([[c,s,0],[-s,c,0],[0,0,1]])
    m.V[vert]=wheel@r+pivot
    m.N[mask]=norm@r
    m.cast.__defaults__=(m.scene(m.V),None)
    frames.append(m.render(None,23,14,129,[0,17,0],23,500,500,4))
frames[0].save('Mill_Rotation.gif',save_all=True,append_images=frames[1:],duration=50,loop=0,optimize=True)
print('done',len(frames))
