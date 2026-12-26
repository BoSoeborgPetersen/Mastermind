# Makes the felt of the table and the walnut of the board.
# /// script
# requires-python = "==3.13.*"
# dependencies = ["numpy", "scipy", "pillow"]
# ///
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter as g
from PIL import Image
r=np.random.default_rng(7)
def n(a): a=a-a.mean(); return a/a.std()
def smooth(h,w,sy,sx): return n(g(r.standard_normal((h,w)),(sy,sx),mode='wrap'))
IMAGES=Path(__file__).parent.parent/"src/Mastermind/Image"
def save(name,rgb): Image.fromarray((np.clip(rgb,0,1)*255+r.random(rgb.shape[:2]+(1,))-.5).clip(0,255).astype('uint8')).save(IMAGES/name,quality=88,optimize=True)
# Felt: short fibres in all directions, with soft unevenness.
h,w=1440,2560
f=np.zeros((h,w))
for a in range(0,180,20):
    k=np.zeros((25,25)); 
    for t in np.linspace(-9,9,73): k[int(round(12+t*np.sin(np.radians(a)))),int(round(12+t*np.cos(np.radians(a))))]=1
    k=g(k,.6); K=np.fft.rfft2(np.pad(k/k.sum(),((0,h-25),(0,w-25))))
    f+=np.fft.irfft2(np.fft.rfft2(r.standard_normal((h,w))**3)*K,s=(h,w))
v=1+.085*n(f)+.05*n(r.standard_normal((h,w)))+.035*smooth(h,w,40,40)+.03*smooth(h,w,160,160)
save('Felt.jpg',np.array([22,84,64])/255*v[...,None])
# Walnut: growth rings along the board, fine fibres and dark pores.
h,w=1500,1000
y,x=np.mgrid[0:h,0:w].astype(float)
warp=70*smooth(h,w,300,70)+14*smooth(h,w,90,18)
d=np.abs(x-520+warp)+ .00009*(y-820)**2
ring=(d/46)%1; ring=np.where(ring<.82,ring/.82,(1-ring)/.18)
fib=smooth(h,w,45,.8); fine=smooth(h,w,14,.5); pore=np.clip(smooth(h,w,9,.7)-1.7,0,None)
t=.36+.26*(g(ring,(0,1.2))-.5)+.06*smooth(h,w,260,90)+.055*fib+.035*fine
t=np.clip(t,0,1)[...,None]
c=np.array([44,24,14])*(1-t)+np.array([150,98,60])*t
save('Walnut.jpg',c/255*(1-.28*np.clip(pore,0,1.6))[...,None])
