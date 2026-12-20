"""
十個十色 洞窟の天井タイルを作る(numpy だけ。Blender 不要)。
  python make_cave_ceiling.py <プロジェクトのフォルダ>
出力:
  Assets/Models/CaveCeiling_A.obj, CaveCeiling_B.obj  … 4m 四方、下向きの岩の天井(上の面 y=0 が天井の高さ)。
      でこぼこ(最大 0.25m)と小さなつらら石。A と B はつらら石の位置だけ違う。ふちに内向きの「すそ」
  Assets/Textures/Stage/CaveCeiling_Albedo.png, CaveCeiling_Normal.png … 512px。4m ごとにつながる岩の板とひび割れ
模様は周期的なノイズ(FFT)と周期的なボロノイで作るので、タイルを回さずに並べれば継ぎ目が出ない。
DungeonDresser(十個十色 > ステージをダンジョン風に飾る)が天井に使う。
"""
import os, sys
import numpy as np
from PIL import Image
ROOT = sys.argv[1] if len(sys.argv) > 1 else "."
MODELS = os.path.join(ROOT, "Assets", "Models"); TEX = os.path.join(ROOT, "Assets", "Textures", "Stage")
os.makedirs(MODELS, exist_ok=True); os.makedirs(TEX, exist_ok=True)
import numpy as np
from PIL import Image
rng=np.random.default_rng(7)
def fractal(n, beta, seed):
    r=np.random.default_rng(seed)
    f=np.fft.fftfreq(n)[:,None]; g=np.fft.fftfreq(n)[None,:]
    k=np.sqrt(f*f+g*g); k[0,0]=1
    amp=1/k**beta; amp[0,0]=0
    ph=np.exp(2j*np.pi*r.random((n,n)))
    x=np.real(np.fft.ifft2(amp*ph))
    x=(x-x.min())/(x.max()-x.min()); return x
N=512
r=np.random.default_rng(11)
pts=r.random((26,2))
ys,xs=np.mgrid[0:N,0:N]/N
F1=np.full((N,N),9.); F2=np.full((N,N),9.); idx=np.zeros((N,N),int)
warpx=(fractal(N,1.6,21)-0.5)*0.06; warpy=(fractal(N,1.6,22)-0.5)*0.06
X=xs+warpx; Y=ys+warpy
for i,(px,py) in enumerate(pts):
    dx=np.abs(X-px); dx=np.minimum(dx,1-dx); dy=np.abs(Y-py); dy=np.minimum(dy,1-dy)
    d=np.sqrt(dx*dx+dy*dy)
    m=d<F1; F2=np.where(m,F1,np.minimum(F2,d)); idx=np.where(m,i,idx); F1=np.where(m,d,F1)
edge=F2-F1
cracks=np.clip(1-edge/0.012,0,1)**1.5
H=fractal(N,1.8,1); D=fractal(N,1.2,2); C=fractal(N,1.0,3)
dome=np.clip(edge/0.08,0,1)**0.6          # slabs bulge down away from cracks
height=np.clip(0.45*dome+0.4*H+0.15*D,0,1)
cellTint=r.random(26)[idx]*0.08-0.04
base=np.array([0.31,0.28,0.25])
col=base+((C-0.5)*0.12+cellTint)[...,None]*np.array([1,0.92,0.82])
ao=0.5+0.5*height**0.7
col=col*ao[...,None]*(1-0.6*cracks)[...,None]
speck=(fractal(N,0.3,5)>0.84)*0.05
col=col+speck[...,None]*np.array([0.9,0.85,0.7])
damp=np.clip((fractal(N,2.2,6)-0.6)*3,0,1); col*=(1-0.22*damp)[...,None]
col=np.clip(col,0,1)
Image.fromarray((col*255).astype(np.uint8)).save(os.path.join(TEX,'CaveCeiling_Albedo.png'))
hn=height*5+D*3-cracks*2.5
dx=(np.roll(hn,-1,1)-np.roll(hn,1,1))*0.5; dy=(np.roll(hn,-1,0)-np.roll(hn,1,0))*0.5
nrm=np.stack([-dx,-dy,np.ones_like(dx)*0.6],-1); nrm/=np.linalg.norm(nrm,axis=-1,keepdims=True)
Image.fromarray(((nrm*0.5+0.5)*255).astype(np.uint8)).save(os.path.join(TEX,'CaveCeiling_Normal.png'))

H=height; N=H.shape[0]
T=4.0; G=64; DEPTH=0.25
def hs(u,v):  # bilinear periodic sample, u,v in [0,1]
    x=(u%1)*N-0.5; y=(v%1)*N-0.5
    x0=np.floor(x).astype(int); y0=np.floor(y).astype(int); fx=x-x0; fy=y-y0
    def g(a,b): return H[b%N,a%N]
    return (g(x0,y0)*(1-fx)*(1-fy)+g(x0+1,y0)*fx*(1-fy)+g(x0,y0+1)*(1-fx)*fy+g(x0+1,y0+1)*fx*fy)
def build(seed, path):
    r=np.random.default_rng(seed)
    V=[];UV=[];F=[]
    us=np.linspace(0,1,G+1)
    U,W=np.meshgrid(us,us)   # W = v (z)
    Y=-DEPTH*hs(U,W)
    for j in range(G+1):
        for i in range(G+1):
            V.append(((U[j,i]-0.5)*T, Y[j,i], (W[j,i]-0.5)*T)); UV.append((U[j,i],W[j,i]))
    def vid(i,j): return j*(G+1)+i
    for j in range(G):
        for i in range(G):
            a,b,c,d=vid(i,j),vid(i+1,j),vid(i+1,j+1),vid(i,j+1)
            # facing down (-y): order so normal points -y
            F.append((a,b,c)); F.append((a,c,d))
    # 周りのすそ: ふちの岩の面から天井の高さ(y=0)まで、内側向きの壁(壁ぎわで岩と壁の上のすき間をふさぐ。
    # 隣のタイルとの境目では、隣の岩の面より上にあるので見えない)
    def skirt(pts):
        for k in range(len(pts)-1):
            (u0,v0),(u1,v1)=pts[k],pts[k+1]
            y0=float(-DEPTH*hs(np.array(u0),np.array(v0))); y1=float(-DEPTH*hs(np.array(u1),np.array(v1)))
            b=len(V)
            for (uu,vv,yy) in [(u0,v0,y0),(u0,v0,0.02),(u1,v1,0.02),(u1,v1,y1)]:
                V.append(((uu-0.5)*T,yy,(vv-0.5)*T)); UV.append((uu+ (0.02 if yy>0 else 0), vv))
            F.append((b,b+1,b+2)); F.append((b,b+2,b+3))
    E=np.linspace(0,1,G+1)
    skirt([(u,0.0) for u in E])           # 4辺。向きは下で確かめて、内側を向くようにそろえる
    skirt([(1.0,v) for v in E])
    skirt([(u,1.0) for u in E[::-1]])
    skirt([(0.0,v) for v in E[::-1]])
    # stalactites
    n=r.integers(4,7)
    for k in range(n):
        u,v=r.uniform(0.15,0.85,2)
        y0=-DEPTH*hs(np.array(u),np.array(v))+0.02
        rad=r.uniform(0.06,0.12); L=r.uniform(0.12,0.3)
        segs=8; rings=4
        bend=r.normal(0,0.03,2)
        base=len(V)
        for ri in range(rings+1):
            t=ri/rings
            rr=rad*(1-t)**1.3*(1+0.15*np.sin(t*9+k))
            cx=(u-0.5)*T+bend[0]*t*t; cz=(v-0.5)*T+bend[1]*t*t
            for s in range(segs):
                a=2*np.pi*s/segs+ r.normal(0,0.08)
                V.append((cx+np.cos(a)*rr*(1+r.normal(0,0.08)), y0-L*t, cz+np.sin(a)*rr*(1+r.normal(0,0.08))))
                UV.append((u+0.02*np.cos(a), v+0.08*t))
        tip=len(V); V.append(((u-0.5)*T+bend[0], y0-L*1.08, (v-0.5)*T+bend[1])); UV.append((u,v+0.1))
        for ri in range(rings):
            for s in range(segs):
                a=base+ri*segs+s; b=base+ri*segs+(s+1)%segs; c=b+segs; d=a+segs
                F.append((a,c,b)); F.append((a,d,c))
        for s in range(segs):
            a=base+rings*segs+s; b=base+rings*segs+(s+1)%segs
            F.append((a,tip,b))
    V=np.array(V); F=np.array(F)
    # すそ(ふちの縦の面)は、タイルの中心を向くように面の向きをそろえる
    fc=V[F].mean(1); g=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
    vertical=np.abs(g[:,1])<1e-6*np.linalg.norm(g,axis=1)+1e-12
    edge=(np.abs(fc[:,0])>T/2-1e-3)|(np.abs(fc[:,2])>T/2-1e-3)
    sk=vertical&edge
    out=(g[:,0]*fc[:,0]+g[:,2]*fc[:,2])>0
    flip=sk&out
    F[flip]=F[flip][:,[0,2,1]]
    # normals
    Nn=np.zeros_like(V)
    fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
    for k in range(3): np.add.at(Nn,F[:,k],fn)
    Nn/=np.linalg.norm(Nn,axis=1,keepdims=True)+1e-9
    with open(path,'w') as f:
        f.write("# 十個十色 洞窟の天井タイル(4m 四方、下向き。上の面 y=0 が天井の高さ)\no CaveCeiling\n")
        for p in V: f.write(f"v {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}\n")
        for t in UV: f.write(f"vt {t[0]:.4f} {t[1]:.4f}\n")
        for p in Nn: f.write(f"vn {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}\n")
        for a,b,c in F+1: f.write(f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}\n")
    print(path, len(V), len(F), "min y", V[:,1].min(), "avg normal y", Nn[:(G+1)**2,1].mean())
build(3,os.path.join(MODELS,'CaveCeiling_A.obj')); build(4,os.path.join(MODELS,'CaveCeiling_B.obj'))
