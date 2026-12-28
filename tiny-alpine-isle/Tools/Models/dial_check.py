import preview as p
import numpy as np
pivot=np.array([0,26,103.5])
d=p.ID==1
mask=np.repeat(d,3)
def flip():
    p.V[mask]=(p.V[mask]-pivot)*[-1,1,-1]+pivot
    p.N[d]*=[-1,1,-1]
    p.cast.__defaults__=(p.scene(p.V),None)
for k in ['Day','Night']:
    p.render(k,12,14,84,pivot,28,840,720,12)
    flip()
out=p.Image.new('RGB',(1680,720))
for i,k in enumerate(['Day','Night']):out.paste(p.Image.open(k+'.png'),(840*i,0))
out.resize((1120,480),p.Image.Resampling.LANCZOS).save('Dial.png')
