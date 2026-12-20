"""
十個十色 ゴールの台座を作る(numpy だけ。Blender 不要)。
  python make_goal_dais.py <プロジェクトのフォルダ>
出力(Assets/Resources。GoalBeacon が実行時に読む):
  GoalDais_Stone.obj … 八角形3段の石の台座(原点 = 床の中心、高さ 0.31m。GoalBeacon で高さを 0.77 倍にする)
  GoalDais_Gold.obj  … 段のふちと上の面の金の輪
  GoalDaisStoneTex.png … 台座の石(うすい灰色に柔らかい筋)
"""
import os, sys
ROOT = sys.argv[1] if len(sys.argv) > 1 else "."
RES = os.path.join(ROOT, "Assets", "Resources"); os.makedirs(RES, exist_ok=True)
import numpy as np
from PIL import Image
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

def oct_pts(R, rot=np.pi/8):
    a=np.arange(8)*np.pi/4+rot
    return np.stack([np.cos(a)*R, np.sin(a)*R],1)
class M:
    def __init__(s): s.V=[];s.UV=[];s.N=[];s.F=[]
    def quad(s,ps,uvs,n):
        b=len(s.V)
        for p,t in zip(ps,uvs): s.V.append(p); s.UV.append(t); s.N.append(n)
        s.F.append((b,b+1,b+2)); s.F.append((b,b+2,b+3))
    def poly(s,ps,uvs,n):
        b=len(s.V)
        for p,t in zip(ps,uvs): s.V.append(p); s.UV.append(t); s.N.append(n)
        for i in range(1,len(ps)-1): s.F.append((b,b+i,b+i+1))
    def prism(s,R,y0,y1,top=True,bottom=False,bevel=0.0):
        P=oct_pts(R); Pt=oct_pts(R-bevel)
        yb=y1-bevel
        per=0
        for i in range(8):
            a=P[i];b=P[(i+1)%8]
            n=np.array([(a[0]+b[0])/2,0,(a[1]+b[1])/2]); n/=np.linalg.norm(n)
            L=np.linalg.norm(b-a)
            s.quad([(a[0],y0,a[1]),(a[0],yb,a[1]),(b[0],yb,b[1]),(b[0],y0,b[1])],[(per,y0),(per,yb),(per+L,yb),(per+L,y0)],tuple(n))
            if bevel>0:
                at=Pt[i];bt=Pt[(i+1)%8]
                nb=n*0.7+np.array([0,0.7,0]); nb/=np.linalg.norm(nb)
                s.quad([(a[0],yb,a[1]),(at[0],y1,at[1]),(bt[0],y1,bt[1]),(b[0],yb,b[1])],[(per,yb),(per,y1),(per+L,y1),(per+L,yb)],tuple(nb))
            per+=L
        if top:
            ps=[(p[0],y1,p[1]) for p in Pt][::-1]
            s.poly(ps,[(p[0]*0.5+0.5,p[2]*0.5+0.5) for p in ps],(0,1,0))
    def ring(s,R0,R1,y0,y1):
        # flat ring top + outer wall
        P0=oct_pts(R0);P1=oct_pts(R1)
        for i in range(8):
            a0=P0[i];b0=P0[(i+1)%8];a1=P1[i];b1=P1[(i+1)%8]
            s.quad([(a0[0],y1,a0[1]),(b0[0],y1,b0[1]),(b1[0],y1,b1[1]),(a1[0],y1,a1[1])],[(0,0),(1,0),(1,1),(0,1)],(0,1,0))
            n=np.array([(a1[0]+b1[0])/2,0,(a1[1]+b1[1])/2]); n/=np.linalg.norm(n)
            s.quad([(a1[0],y0,a1[1]),(a1[0],y1,a1[1]),(b1[0],y1,b1[1]),(b1[0],y0,b1[1])],[(0,0),(0,1),(1,1),(1,0)],tuple(n))
    def save(s,path,name):
        with open(path,'w') as f:
            f.write(f"# 十個十色 ゴールの台座 ({name})。原点 = 床の中心、上が +Y、単位 m\no {name}\n")
            for p in s.V: f.write("v %.4f %.4f %.4f\n"%tuple(p))
            for t in s.UV: f.write("vt %.4f %.4f\n"%tuple(t))
            for n in s.N: f.write("vn %.4f %.4f %.4f\n"%tuple(n))
            for a,b,c in np.array(s.F)+1: f.write(f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}\n")
        print(path,len(s.V),len(s.F))
stone=M()
stone.prism(1.05,0.0,0.11,bevel=0.02)
stone.prism(0.84,0.11,0.21,bevel=0.02)
stone.prism(0.64,0.21,0.31,bevel=0.025)
stone.save(os.path.join(RES,'GoalDais_Stone.obj'),'GoalDaisStone')
gold=M()
gold.ring(1.0,1.04,0.105,0.114)     # 下の段のふちの金の帯
gold.ring(0.56,0.6,0.312,0.318)     # 上の面の金の輪
gold.ring(0.36,0.38,0.312,0.316)    # 内側の細い輪
gold.save(os.path.join(RES,'GoalDais_Gold.obj'),'GoalDaisGold')
# stone texture: pale polished stone with soft veins (tileable)
N=256
base=fractal(N,1.6,31); veins=1-np.abs(fractal(N,1.3,32)*2-1)
v=np.clip((veins-0.9)/0.1,0,1)
c=np.array([0.62,0.6,0.57])*(0.85+0.25*base)[...,None]
c=c*(1-0.35*v)[...,None]+np.array([0.0,0.0,0.0])
Image.fromarray((np.clip(c,0,1)*255).astype(np.uint8)).save(os.path.join(RES,'GoalDaisStoneTex.png'))
