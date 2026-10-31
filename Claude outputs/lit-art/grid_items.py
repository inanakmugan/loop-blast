import numpy as np
from scipy import ndimage
import lit_reference as R
from lit_reference import grid, rr_sdf, bevel, smoothstep, light

def wall(s):
    x,y=grid(s,s); d=rr_sdf(x,y,s/2,s/2,s/2-s*0.02,s/2-s*0.02,s*0.2)
    hgt=bevel(d,s*0.14,s*0.12)
    rim=s*0.17; di=rr_sdf(x,y,s/2,s/2,s/2-rim,s/2-rim,s*0.08)
    hgt=hgt-bevel(di,s*0.04,s*0.04)
    for sgn in (1,-1):
        dd=np.abs((x-s/2)-sgn*(y-s/2))/np.sqrt(2)
        bar=smoothstep(s*0.085,s*0.06,dd)*(di<0)
        hgt=hgt+bar*s*0.06
    for cx in (rim*0.55,s-rim*0.55):
        for cy in (rim*0.55,s-rim*0.55):
            r=np.hypot(x-cx,y-cy); hgt+=np.sqrt(np.clip(1-(r/(s*0.055))**2,0,1))*s*0.04
    return light(hgt,np.clip(0.5-d,0,1),spec_k=0.25)

def ice(w,h,s):
    x,y=grid(w,h); d=rr_sdf(x,y,w/2,h/2,w/2-s*0.02,h/2-s*0.02,s*0.2)
    hgt=bevel(d,s*0.22,s*0.12)
    rng=np.random.default_rng(3)
    frost=ndimage.gaussian_filter(rng.random((h,w)),s*0.08)
    frost=(frost-frost.mean())/frost.std()
    hgt=hgt+frost*s*0.004*(d<-s*0.15)
    shade,spec,a=light(hgt,np.clip(0.5-d,0,1),spec_k=0.5,shine=50)
    return shade,spec,a
