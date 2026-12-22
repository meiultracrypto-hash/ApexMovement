"""Bake orthographic height surfaces, key travel and a rotating tread for the native trainer.
Run with numpy, scipy and Pillow. The executable needs only the atlas."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter as blur
from PIL import Image
R=4
atlas=Image.new('RGBA',(1152,1840))
def canvas(w,h):
    y,x=np.mgrid[0:h*R,0:w*R].astype(np.float32)/R
    return x-w/2,y
def cut(x):return np.clip(x,0,1)
def box(x,y,a,b,r):
    u=np.abs(x)-a+r;v=np.abs(y)-b+r
    return np.hypot(np.maximum(u,0),np.maximum(v,0))+np.minimum(np.maximum(u,v),0)-r
def rgb(c):
    return np.array(c,dtype=np.float32)
def mix(a,b,t):return a+(b-a)*cut(t)[...,None]
def shade(z,base,gloss=1):
    v,u=np.gradient(blur(z,.44*R),1/R)
    nz=(1+u*u+v*v)**-.5
    nx=-u*nz;ny=-v*nz
    diffuse=cut(-.45*nx-.57*ny+.68*nz)
    spec=cut(-.26*nx-.36*ny+.896*nz)**24
    rim=cut(.83*nx-.33*ny+.45*nz)**18
    return base*(.35+.78*diffuse[...,None])+gloss*(spec[...,None]*rgb([60,65,72])+rim[...,None]*rgb([40,58,88]))
def tile(x,y,c,a):
    im=Image.fromarray(np.clip(np.dstack((c,255*a)),0,255).astype('uint8'))
    atlas.paste(im.resize((im.width//2,im.height//2),Image.Resampling.LANCZOS),(x,y))
# Sculpted keycap, tapered sidewalls, dished top, 16 mm square on a 19 mm pitch.
x,y=canvas(96,96)
for i in range(12):
    t=i/11
    h=30-19*t
    z=np.zeros_like(x)
    for level in np.linspace(0,h,65):
        rel=level/h
        u=box(x,y-52+level*.41,41-7*rel-2*t,39-7*rel-2*t,7.2)
        z=np.where(u<0,level,z)
    rim=box(x,y-52+h*.41,34-2*t,32-2*t,7.2)
    z=z.astype('float32')-cut(-rim/4)*2.3*(1-cut((x/34)**2))
    body=rgb([113,134,157])*(1-t)+rgb([23,156,132])*t
    top=rgb([218,227,239])*(1-t)+rgb([88,255,200])*t
    c=shade(z,mix(body,top,.5-rim*.58),1.18)
    c+=cut(-rim/4)[...,None]*(x*-0.15-y*.24+13)[...,None]
    c+=np.random.default_rng(32).normal(0,1.6,z.shape)[...,None]
    a=(z>0).astype('float32')
    foot=box(x,y-53,42,40,8)
    well=mix(rgb([7,13,21]),rgb([34,200,170]),t*cut(1-np.abs(foot+2)/6))
    c=mix(well,c,a)
    tile(i%6*192,i//6*192,c,cut(.5-foot*3))
# Split shell with flared shoulders, a recessed wheel well and a midline DPI switch.
x,y=canvas(240,208)
u=np.abs(x)
w=94+6*np.exp(-((y-58)/65)**2)-5*cut(y/190)
outer=box(x,y-175,w,158,42)+5*np.exp(-((u-41)/27)**2)*cut((60-y)/35)
opening=box(x,y-79,23,58,13)
spine=2.8+20*cut((y-103)/36)
buttons=np.maximum.reduce([outer+3.4,spine-u, -opening, y-133-.14*(u-15)])
z=36+18*np.sin((y-27)*.008)-16*(x/w)**4-6*np.exp(-((u-51)/21)**2)*cut((140-y)/120)
z-=.65*cut((outer+14)/14)**2*20
z+=3.4*cut(-buttons/2)
z-=6*cut((21-u)/2)*cut((145-y)/5)
switch=box(x,y-164,10,15,7)
z+=4*cut(-switch/2)
base=mix(rgb([39,52,70]),rgb([197,209,224]),cut(-outer-2))
base=mix(base,rgb([23,31,44]),cut(buttons+1)*cut((141+.14*(u-15)-y)/6))
base=mix(base,rgb([18,26,38]),cut(1-opening))
base=mix(base,rgb([47,62,82]),cut(1-switch))
c=shade(z,base,1.22)+np.random.default_rng(4).normal(0,2,z.shape)[...,None]
c=mix(c,rgb([41,246,205]),cut(.5-box(x,y-164,2,7,2)))
c=mix(c,rgb([18,28,39]),cut(.5-box(x,y-193,8,1.8,1.8)))
tile(0,384,c,cut(.5-outer))
# Cylindrical rubber wheel. The tread spacing contracts at the ends of the visible arc.
x,y=canvas(44,104)
y-=52
u=np.abs(x)
r=45
theta=np.arcsin(np.clip(y/r,-.999,.999))
profile=box(x,y,15,43,11)
# Draw one bounded travel, then traverse these same frames backwards.
# Four tread pitches, 12 subframes per pitch. One fiducial stays visible throughout.
for i in range(49):
    rotation=(i/12-2)*(2*np.pi/24)
    ang=theta-rotation
    ribs=(.5+.5*np.cos(ang*24))**1.65
    g=cut((11-u)*2)
    z=r*np.cos(theta)+1.3*ribs*g-4*(x/15)**4
    base=mix(rgb([23,30,40]),rgb([64,76,91]),ribs*g)
    base=mix(base,rgb([95,160,185]),cut(1-abs(u-12.7)))
    c=shade(z,base,1.38)*(.4+.6*np.cos(theta))[...,None]
    marker=cut((.094-np.abs(ang))*64)*g
    c=mix(c,rgb([62,248,203]),marker)
    tile(480+i%7*88,384+(i//7)*208,c,cut(.5-profile))
atlas.save(Path(__file__).resolve().parents[1]/'NohBoard/Movement/Guide.png',optimize=True)
