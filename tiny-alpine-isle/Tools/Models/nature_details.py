import nature_preview as p
from PIL import Image
import numpy as np
canvas=Image.new('RGB',(1800,560))
for i,az,alt,rad,point,width in [(2,21,-4,87,[0,7.5,0],54),(3,-24,24,78,[0,6.7,0],28.5),(4,-21,12,60,[7.25,17.75,0],22)]:
    p.select(i)
    fov=np.rad2deg(2*np.arctan(width/(2*rad)))
    img=p.render(None,az,alt,rad,point,fov,1200,1120,10)
    canvas.paste(img.resize((600,560),Image.Resampling.LANCZOS),((i-2)*600,0))
canvas.save('Nature_Details.png')
