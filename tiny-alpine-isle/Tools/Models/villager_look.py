from weather_view import tilt,render
import numpy as np
imgs=[]
for a in np.linspace(0,np.pi,24):
    tilt(22.5*(1-np.cos(a)))
    imgs.append(render(None,68,3,112,[-2.5,13,0],17,444,464,5))
imgs[0].save('Villager_LookUp.gif',save_all=True,append_images=imgs[1:]+imgs[-2:0:-1],duration=([520]+[55]*22)*2,loop=0)
print('look-up rendered')
