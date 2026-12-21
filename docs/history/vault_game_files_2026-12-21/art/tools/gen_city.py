import numpy as np, json, math, base64, random
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi
S='<WORK_DIR>/'
O=S+'city/'
OX,OZ=1924,-622; W,H=1200,1600
rng=np.random.default_rng(7); random.seed(7)
z=np.load(S+'world.npz'); hg=z['hgt'][2450:4050,900:2100].astype(np.float32)
miss=hg<-900
idx=ndi.distance_transform_edt(miss,return_distances=False,return_indices=True)
hg=hg[idx[0],idx[1]]
# the old government cross plate (y319) becomes a natural snowy peak now the government sits in the New Castle
_yy,_xx=np.mgrid[0:hg.shape[0],0:hg.shape[1]]
_d=np.hypot((_xx+1924-2600)/120,(_yy-622-90)/110)
_pk=np.clip(1-_d,0,1)**1.6
_blend=np.clip((1.15-_d)/0.4,0,1)
_base=ndi.gaussian_filter(np.where(hg>200,140,hg),20)
hg=np.where((hg>200)&(_d<1.8),_base,hg)
hg=hg*(1-_blend)+np.maximum(_base,140+150*_pk+8*ndi.gaussian_filter(np.random.default_rng(9).random(hg.shape),4))*_blend
hg=85+(hg-85)*0.5   # gentler relief overall
lab_,n_=ndi.label(miss); hole=lab_==1
yy0,xx0=np.mgrid[0:1600,0:1200]
fb=ndi.gaussian_filter(np.random.default_rng(5).random((1600,1200)),9)*2-1
fb2=ndi.gaussian_filter(np.random.default_rng(6).random((1600,1200)),3)*2-1
dist_in=ndi.distance_transform_edt(hole)
def spt(t):
    th=t*2*math.pi*1.4
    cx=1978+22*t**1.2; cz=-260+130*t**1.2
    rx=56-42*t; rz=170-140*t
    return (cx+rx*math.cos(th), cz-rz*math.sin(th))
SP=[spt(i/80) for i in range(81)]; SPE=[105*(i/80)**0.9 for i in range(81)]
RIDGE=[((1926,-340),80),((1926,-300),115),((1926,-258),145),((1926,-215),118),((1926,-175),85),((1930,-130),55)]
pts_=np.array([[p[0],p[1]] for p in SP]+[[r[0][0],r[0][1]] for r in RIDGE],float); es_=np.array(SPE+[r[1] for r in RIDGE],float)
from scipy.spatial import cKDTree
tree=cKDTree(pts_); hy,hx=np.where(hole)
dd,ii=tree.query(np.stack([hx+OX,hy+OZ],1),k=14,distance_upper_bound=95)
wgt=np.where(np.isfinite(dd),1.0/(np.where(np.isfinite(dd),dd,1)**2+25),0.0)
eN=np.where(np.isfinite(dd),es_[np.clip(ii,0,len(es_)-1)],0.0)
w0=1.0/(95**2+25)*0.6
eidw=(wgt*eN).sum(1)/(wgt.sum(1)+w0)
mo=np.zeros((1600,1200)); mo[hy,hx]=eidw
zz_=yy0+OZ; xx_=xx0+OX
edgeNS=np.clip(np.minimum(zz_+512,-1-zz_)/45,0,1); edgeNS=edgeNS*edgeNS*(3-2*edgeNS)
fadeE=np.clip((2047-xx_)/16,0,1); fadeE=fadeE*fadeE*(3-2*fadeE)
moun=0.6*(mo+3.5*fb+1.5*fb2)*(0.25+0.75*edgeNS)*fadeE
base=hg.copy()
hg=np.where(hole,hg+moun,hg)
Pl=0.0

hs=ndi.uniform_filter(hg,3)
top=np.array(Image.open(S+'crop_top.png').convert('RGB')).astype(int)
r,g,b=top[...,0],top[...,1],top[...,2]
water=(b>185)&(r<95)&(g<130)
water=ndi.binary_closing(water,iterations=2)
water=ndi.binary_opening(water,iterations=1)|(ndi.binary_closing(water,iterations=4))
snow=(r>215)&(g>215)&(b>215)
cross=(np.abs(r-170)<40)&(b>200)&(g>200)&(r<200)  # pale-blue ice cross
snow|=cross
_rg=_d<1.2
snow=np.where(_rg,(hg>128)|((hg>118)&(ndi.gaussian_filter(np.random.default_rng(4).random(hg.shape),3)>.5)),snow)
gm=np.zeros((H,W),bool); gm[-22-OZ:168-OZ,2444-OX:2704-OX]=True
rock=(np.abs(r-g)<14)&(np.abs(g-b)<14)&(r>70)&(r<170)&~snow
sand=(r>200)&(g>190)&(b<190)&(b>120)&(r-b>25)
# ---- noise helper
def noise(sc,seed):
    rg=np.random.default_rng(seed); n=rg.random((H//sc+3,W//sc+3))
    n=ndi.zoom(n,sc,order=3)[:H,:W]; return n
n1=noise(24,1); n2=noise(6,2); n3=noise(80,3)
# ---- ground texture
G=np.zeros((H,W,3),float)
grass=np.array([112,140,84.]); grass2=np.array([92,122,70.])
G[:]=grass[None,None]*(0.86+0.28*n1[...,None])*(0.94+0.12*n2[...,None])
G=np.where((n3>0.6)[...,None],G*0.9+np.array([4,6,0]),G)
G[rock]=np.array([118,116,112.])*(0.8+0.4*n2[rock][:,None])
G[sand]=np.array([205,190,150.])
G[snow]=np.array([236,240,244.]); G[snow&gm]=np.array([214,218,222.])
wcol=np.array([52,98,112.])*(0.9+0.2*n2[...,None])
G[water]=wcol[water]
gy,gx=np.gradient(ndi.gaussian_filter(hg,1.5)); slope=np.hypot(gx,gy)
rk=hole&(slope>0.9)&~water
G[rk]=np.array([124,118,110.])*(0.85+0.3*n2[rk][:,None])
sn=hole&(hg>(base+120))&(slope<1.4)
G[sn]=np.array([226,230,234.])
# ---- zones
URB=[(2060,-350,2330,-160),(2110,-160,2560,150),(2440,-120,2540,10),(2600,-190,2760,-40),(2250,240,2385,320),(2390,130,2560,270),(2195,-420,2375,-330),(2030,-290,2105,-200),(1944,-14,2100,125),(2560,-340,2655,-240),(2430,390,2540,480),(2560,720,2720,830),(2200,-110,2300,10),(2300,130,2380,260)]
um=np.zeros((H,W),float)
for (a0,b0,a1,b1) in URB: um[max(b0-OZ,0):b1-OZ,max(a0-OX,0):a1-OX]=1
um=ndi.gaussian_filter(um,7); um=np.clip(um*1.4,0,1)
wl=ndi.binary_dilation(water,iterations=4)
sm=ndi.gaussian_filter(hg,16)
f=um*(~wl)
hg=hg*(1-f)+sm*f
hs=ndi.uniform_filter(hg,3)
mask_ll=lambda cx,cz,rx,rz:(((np.arange(W)[None,:]+OX-cx)/rx)**2+((np.arange(H)[:,None]+OZ-cz)/rz)**2)<=1
def rect_mask(x0,z0,x1,z1):
    m=np.zeros((H,W),bool); m[max(z0-OZ,0):min(z1-OZ,H),max(x0-OX,0):min(x1-OX,W)]=True; return m
occ=np.zeros((H,W),bool)    # blocked for buildings
occ|=water; occ|=snow
steep=np.abs(ndi.maximum_filter(hg,5)-ndi.minimum_filter(hg,5))>4
roadmask=np.zeros((H,W),bool)
img=Image.fromarray(G.clip(0,255).astype(np.uint8)); dr=ImageDraw.Draw(img)
P=lambda x,z:(x-OX,z-OZ)
def smooth(pts,steps=10):
    out=[]
    for i in range(len(pts)-1):
        p0=pts[max(i-1,0)];p1=pts[i];p2=pts[i+1];p3=pts[min(i+2,len(pts)-1)]
        for t in range(steps):
            u=t/steps
            out.append(tuple(0.5*((2*p1[k])+(-p0[k]+p2[k])*u+(2*p0[k]-5*p1[k]+4*p2[k]-p3[k])*u*u+(-p0[k]+3*p1[k]-3*p2[k]+p3[k])*u**3) for k in (0,1)))
    out.append(pts[-1]); return out
PAVE=(190,176,148); YARD=(120,142,88); COBBLE=(150,138,118); DARK=(96,92,92); MUD=(126,104,76)
# landmarks (x,z,kind,name,radius)
LM=[
 ('ring',2236,-46,'Lumen Ring',40),('church',2248,-94,'Main church',22),('station',2248,18,'Main station',24),
 ('station2',2596,-46,'Second station',20),('citadel',2465,-125,'Citadel',40),('council',2592,-118,'New Castle (Council Hall)',58),('civic',2525,-80,'Civic square',16),('jail',2440,-286,'Jail',22),
 ('gate',2284,-462,'Main gate (G5)',22),('backgate',2356,418,'Back inner gate (G1)',22),
 ('spire',2356,658,'Old Castle spire / prison gate',20),('castle',2368,802,'Old Castle',70),
('teleport',2536,610,"King's Guard teleport",14),
 ('bridge',2368,2,'Train tunnel bridge',16),('school',2000,-135,'School academy (hill top)',40),('school_gate',2046,-262,'School entrance (industrial side)',16),('observatory',1932,-256,'Observatory (mountain edge)',18),('library',*[round(v) for v in spt(.5)],'Hill library',17),('sports',*[round(v) for v in spt(.1)],'Sports field',30),('glass',*[round(v) for v in spt(.29)],'Botanical glasshouse',20)]
FLAT=['observatory','library','sports','glass','school_gate','ring','church','station','station2','citadel','council','civic','castle','spire','gate','school','lab','backgate','teleport','plaza_fin','rich_gate']
yy_,xx_=np.mgrid[0:H,0:W]
for k,x,zz,n,rad in LM:
    if k not in FLAT: continue
    d_=np.hypot(xx_+OX-x,yy_+OZ-zz)
    inner=d_<rad*0.8
    vals=hg[inner&~water]
    if len(vals)==0: continue
    lvl=float(np.median(vals))
    if k in ('castle','spire','teleport','jail','citadel'): 
        pass
    f_=np.clip((rad*1.35-d_)/(rad*0.55),0,1)
    if k in ('castle','spire','citadel'):
        wmod=water&(d_<rad*1.0); water[wmod]=False
        f_=np.where(water,0,f_) if k not in ('castle','spire','citadel') else f_
    else:
        f_=np.where(water,0,f_)
    hg=hg*(1-f_)+lvl*f_
hs=ndi.uniform_filter(hg,3)
# ===== Old Castle: own plateau, moat, valley on the west, bridges (Oriid 2026-12-02) =====
CCX,CCZ=2368,802
d1=np.hypot(xx_-CCX,yy_+OZ-CCZ) if False else np.hypot(xx_+OX-CCX,yy_+OZ-CCZ)
Pc=float(np.median(hg[d1<40])); Vc=Pc-34
print('castle plateau',Pc,'valley',Vc)
e_=np.sqrt(((xx_+OX-CCX+45)/175)**2+((yy_+OZ-CCZ)/150)**2)
vw=np.clip((1.0-e_)/0.22,0,1); vw=vw*vw*(3-2*vw)
vw*=np.clip((2545-(xx_+OX))/35,0,1)
hg=hg*(1-vw)+(Vc+3*fb)*vw
d2=np.hypot(xx_+OX-2250,yy_+OZ-815)
d3=np.hypot(xx_+OX-2356,yy_+OZ-658)
pm=np.clip((58-d1)/1.5,0,1); hg=hg*(1-pm)+Pc*pm
pm2=np.clip((34-d2)/1.5,0,1); hg=hg*(1-pm2)+(Pc+4)*pm2
pm3=np.clip((16-d3)/1.5,0,1); hg=hg*(1-pm3)+(Pc-4)*pm3
moat=(d1>=58)&(d1<70)
hg[moat]=Vc-1; water[moat]=True
occ|=(vw>0.25)|moat
CASTLE_P=Pc; CASTLE_V=Vc
hs=ndi.uniform_filter(hg,3)
for k,x,zz,n,rad in LM:
    occ|=mask_ll(x,zz,rad,rad)
# yellow-and-black brick wall along the hill edge
occ[(-505-OZ):(-10-OZ),(2044-OX):(2054-OX)]=True
# park
park=mask_ll(2260,82,75,60); occ|=park
orch=rect_mask(2100,520,2200,610); occ|=orch
farm=rect_mask(2690,-410,2900,-230)
# ---- roads
ROADS=[
 ('main',[(2284,-462),(2290,-390),(2300,-330),(2276,-250),(2256,-180),(2240,-110),(2236,-70)],8),
 ('processional',[(2262,-46),(2525,-46)],14),
 ('civic',[(2525,-46),(2525,-80)],10),('east',[(2525,-46),(2596,-46)],7),
 ('guard',[(2465,-160),(2462,-220),(2440,-286)],6),('rail_bridge',[(2368,2),(2370,-40)],5),
 ('south',[(2248,18),(2250,100),(2300,150),(2320,226),(2330,330),(2356,418),(2362,540),(2356,658),(2368,760)],8),
 ('rich',[(2240,60),(2200,140),(2176,194)],6),
 ('middle',[(2320,200),(2400,196),(2464,194),(2445,110),(2480,30),(2540,-10),(2596,-46)],6),
 ('west',[(2200,-46),(2100,0),(1996,50)],6),
 ('nw',[(2224,-110),(2224,-200),(2224,-254)],6),
 ('school',[(2190,-80),(2120,-150),(2056,-254)],5),
 ('lab',[(2190,-60),(2100,-90),(2040,-110)],5),
 ('docks',[(2596,-46),(2650,-120),(2660,-220),(2620,-318)],6),
 ('farm',[(2650,-220),(2700,-300),(2788,-318)],5),
 ('market',[(2200,-385),(2284,-380),(2370,-385)],6),
 ('res3',[(2596,-46),(2680,-110)],5),
 ('hamlet',[(2362,540),(2420,480),(2476,434)],5),
 ('oldtown',[(2368,760),(2470,640),(2536,610),(2632,770)],5),
 ('lakeroad',[(2300,-330),(2370,-300),(2440,-286)],5),
 ('schoolroad',[(2120,-265),(2062,-262)],5),('spiral',[spt(i/40) for i in range(41)],6),
]
for n,pts,w in ROADS:
    sp=smooth([P(*p) for p in pts]); dr.line(sp,fill=PAVE,width=w,joint='curve')
    m=Image.new('L',(W,H),0); ImageDraw.Draw(m).line(sp,fill=255,width=w+2,joint='curve'); roadmask|=np.array(m)>0
occ|=roadmask
# ---- buildings
PAL={ # wall colours (canon-derived)
 'brick':[(168,98,78),(150,86,70),(176,112,86),(140,92,76)],
 'timber':[(150,128,96),(132,112,84),(160,136,104),(118,100,74)],
 'plaster':[(205,190,160),(196,182,150),(214,200,172)],
 'sinter':[(199,185,154),(208,196,168),(190,176,146)],
 'basalt':[(70,72,86),(62,64,78),(80,82,96)],
 'slate':[(98,102,120),(88,92,110)],
 'old':[(134,118,92),(120,106,84),(146,128,98),(110,98,80)],
 'wood':[(122,100,72),(108,88,64),(134,110,80)],
 'mkt':[(184,92,70),(196,150,70),(86,128,120),(150,70,90),(210,180,110)],
}
ROOF={'slate':[(74,78,96),(64,68,84),(84,88,104)],'tile':[(150,70,58),(134,64,54),(160,84,64)],
      'thatch':[(150,122,70),(132,108,62)],'copper':[(95,140,128),(86,128,118)],'flat':[(96,92,90),(110,106,100)],'brass':[(150,120,72)]}
colorlist=[];cidx={}
def ci(c):
    if c not in cidx: cidx[c]=len(colorlist); colorlist.append(c)
    return cidx[c]
PADS=[]
B=[]   # x,z,y,w,d,h,rot(deg*?),wall,roofType,roofH,roofcol
def samp(x,zz,w,d,rot,pad,stp):
    c,s_=math.cos(rot),math.sin(rot)
    us=np.arange(-w/2-pad,w/2+pad+1e-6,stp); vs=np.arange(-d/2-pad,d/2+pad+1e-6,stp)
    U,V=np.meshgrid(us,vs); X=np.round(x+U*c-V*s_-OX).astype(int); Z=np.round(zz+U*s_+V*c-OZ).astype(int)
    return X,Z
def fits(x,zz,w,d,rot,pad=1):
    X,Z=samp(x,zz,w,d,rot,pad,1.0)
    if X.min()<1 or Z.min()<1 or X.max()>=W-1 or Z.max()>=H-1: return None
    if occ[Z,X].any(): return None
    hh=hg[Z,X]
    if hh.max()-hh.min()>(SLOPE_TOL if 'SLOPE_TOL' in globals() else 8.0): return None
    return float(np.median(hh))
def place(x,zz,w,d,rot,hgt_,wallpal,rooftype,roofpal,roofh=None,pad=1):
    y0=fits(x,zz,w,d,rot,pad)
    if y0 is None: return False
    X,Z=samp(x,zz,w,d,rot,0.0,1.0); occ[Z,X]=True
    PADS.append((X,Z,y0))
    wc=random.choice(PAL[wallpal]) ; rc=random.choice(ROOF[roofpal])
    rh=roofh if roofh is not None else (0 if rooftype==1 else max(2,min(w,d)*random.uniform(.35,.6)))
    B.append([x,zz,float(y0),w,d,hgt_,rot,ci(wc),rooftype,rh,ci(rc)])
    return True
def zone_grid(x0,z0,x1,z1,bw,bd,st,lotw,lotd,floors,wall,roofs,theta=0.0,yard=YARD,pave=PAVE,gap=1.5,floorh=2.2,fill=0.92,mask=None,jit=0.0):
    zm=rect_mask(x0,z0,x1,z1)
    if mask is not None: zm&=mask
    # ground
    layer=Image.new('L',(W,H),0); ImageDraw.Draw(layer).rectangle([x0-OX,z0-OZ,x1-OX,z1-OZ],fill=255)
    lm=(np.array(layer)>0)&zm&~water&~snow
    pv=np.array(img); pv[lm&~occ]=pave; 
    img.paste(Image.fromarray(pv)); 
    c,s=math.cos(theta),math.sin(theta); cx,cz=(x0+x1)/2,(z0+z1)/2
    ex=max(x1-x0,z1-z0)
    nb=int(ex/min(bw,bd))+2
    for i in range(-nb,nb):
        for j in range(-nb,nb):
            u0=i*bw; v0=j*bd
            ucx=u0+bw/2; vcx=v0+bd/2
            bx=cx+ucx*c-vcx*s; bz=cz+ucx*s+vcx*c
            if not(x0<=bx<=x1 and z0<=bz<=z1): continue
            if not zm[min(max(int(bz-OZ),0),H-1),min(max(int(bx-OX),0),W-1)]: continue
            # block interior paint
            ib=[(-bw/2+st/2,-bd/2+st/2),(bw/2-st/2,-bd/2+st/2),(bw/2-st/2,bd/2-st/2),(-bw/2+st/2,bd/2-st/2)]
            poly=[P(bx+u*c-v*s,bz+u*s+v*c) for u,v in ib]
            ImageDraw.Draw(img).polygon(poly,fill=yard) if yard else None
            # lots in two rows along u
            ru=bw-st
            for row in (-1,1):
                u=-ru/2
                while u<ru/2-lotw[0]:
                    w=random.uniform(*lotw); 
                    if u+w>ru/2: break
                    d=random.uniform(*lotd)
                    if random.random()<fill:
                        ucn=u+w/2
                        vc=row*((bd-st)/2-d/2)
                        px=bx+ucn*c-vc*s; pz=bz+ucn*s+vc*c
                        px+=random.uniform(-jit,jit); pz+=random.uniform(-jit,jit)
                        fl=random.randint(*floors); hh=fl*floorh*1.0+ random.uniform(0,.8)
                        rt=random.choices([0,1],weights=roofs[0])[0]
                        rot=theta+(math.pi/2 if random.random()<.0 else 0)
                        place(px,pz,w-gap,d-gap/2,rot+(0 if row<0 else 0),hh,wall,rt,roofs[1],pad=0.0)
                    u+=w
def organic(x0,z0,x1,z1,n,wsz,dsz,floors,wall,roofpal,mask=None,pave=MUD,floorh=1.15,flat=0.0,yard=None,tries=60):
    zm=rect_mask(x0,z0,x1,z1)
    if mask is not None: zm&=mask
    cnt=0; att=0
    while cnt<n and att<n*tries:
        att+=1
        x=random.uniform(x0,x1); zz=random.uniform(z0,z1)
        if not zm[min(max(int(zz-OZ),0),H-1),min(max(int(x-OX),0),W-1)]: continue
        w=random.uniform(*wsz); d=random.uniform(*dsz); rot=random.uniform(0,math.pi)
        fl=random.randint(*floors)
        if place(x,zz,w,d,rot,fl*floorh+random.uniform(0,.6),wall,1 if random.random()<flat else 0,roofpal,pad=1.5): cnt+=1
    return cnt

# fill every traced wool-outline district with housing in a style by colour
cols_={'red':(160,39,34),'lime':(112,185,25),'purple':(121,42,172),'light blue':(58,175,217),'blue':(53,57,157),'orange':(240,118,19),'yellow':(248,198,39),'magenta':(189,68,179),'cyan':(21,137,145),'brown':(114,71,40)}
regs_=[]
for name,c in cols_.items():
    m=(np.abs(top-np.array(c)).sum(2)<12)
    mm=ndi.binary_fill_holes(ndi.binary_closing(m,structure=np.ones((3,3)),iterations=14))
    lab2,n2_=ndi.label(mm)
    for i in range(1,n2_+1):
        r_=lab2==i
        if r_.sum()>=4000: regs_.append((name,r_))
REGIONS=[(n,r) for n,r in regs_ if n not in('light blue','brown')]
# ================= organic street networks =================
hgs=ndi.gaussian_filter(hg,9); gy_,gx_=np.gradient(hgs); gmag=np.hypot(gx_,gy_)
NEAR=Image.new('L',(W,H),0); npx=NEAR.load(); ndr=ImageDraw.Draw(NEAR)
STREETS=[]   # (pts,width,colour)
URBM=np.zeros((H,W),bool)
LAMP_EXTRA=[]
def pnoise(sc,seed):
    return ndi.zoom(np.random.default_rng(seed).random((H//sc+3,W//sc+3)),sc,order=3)[:H,:W]
NZ_H=np.clip(pnoise(40,21),0,1)   # height clusters
for k_,x_,z_,n_,rad_ in LM: pass
for n_,pts_,w_ in ROADS:
    sp_=[P(*p) for p in smooth(pts_,8)]; ndr.line(sp_,fill=255,width=20,joint='curve')
def make_theta(seed,noise_amp):
    ct=np.arctan2(gx_,-gy_)   # contour direction (perp to gradient)
    w=np.clip(gmag*10,0,1)
    nz=(pnoise(60,seed)-.5)*2*math.pi*noise_amp
    nz2=(pnoise(18,seed+1)-.5)*0.9*noise_amp
    # blend as vectors to avoid angle wrap
    vx=w*np.cos(ct*2)+(1-w)*np.cos(nz*2); vy=w*np.sin(ct*2)+(1-w)*np.sin(nz*2)
    return np.arctan2(vy,vx)/2+nz2
def trace(x,z,mask,theta,sign,maxlen,step=3.0,perp=False):
    pts=[(x,z)];hx=hz=None;L=0
    while L<maxlen:
        ix=int(round(x-OX)); iz=int(round(z-OZ))
        if ix<2 or iz<2 or ix>=W-2 or iz>=H-2: break
        if not mask[iz,ix] or occ[iz,ix] or gmag[iz,ix]>0.85: break
        if len(pts)>4 and npx[ix,iz]>0: break
        t=theta[iz,ix]+(math.pi/2 if perp else 0)
        dx,dz=math.cos(t),math.sin(t)
        if hx is None: dx,dz=dx*sign,dz*sign
        elif dx*hx+dz*hz<0: dx,dz=-dx,-dz
        if hx is None: hx,hz=dx,dz
        else:
            hx,hz=.65*hx+.35*dx,.65*hz+.35*dz; l=math.hypot(hx,hz) or 1; hx/=l; hz/=l
        x+=hx*step; z+=hz*step; L+=step; pts.append((x,z))
    return pts
def zone_streets(mask,sep,wall,roofs,floors,floorh,lotw,lotd,fill=.9,noise=.6,sw=4,col=None,setback=(1.5,5),seed=1,rows=2,big=.12,tall=None,perpgap=1.7,street_col=None,maxlen=420,ipad=0.8,imult=11):
    global occ
    zm=mask&~water&~snow
    ys,xs=np.where(zm)
    if len(ys)==0: return 0
    URBM[zm]=True
    x0,x1,z0,z1=xs.min()+OX,xs.max()+OX,ys.min()+OZ,ys.max()+OZ
    th=make_theta(seed,noise)
    rg=random.Random(seed*7)
    dtest=0.46*sep
    newst=[]
    for perp,spc in ((False,sep),(True,sep*perpgap)):
        seeds=[(x+rg.uniform(-spc/2,spc/2),zz+rg.uniform(-spc/2,spc/2)) for x in np.arange(x0,x1,spc) for zz in np.arange(z0,z1,spc)]
        rg.shuffle(seeds)
        for (sxp,szp) in seeds:
            ix,iz=int(sxp-OX),int(szp-OZ)
            if not(0<=ix<W and 0<=iz<H) or not zm[iz,ix] or occ[iz,ix] or npx[ix,iz]>0: continue
            a=trace(sxp,szp,zm,th,1,maxlen,perp=perp); b=trace(sxp,szp,zm,th,-1,maxlen,perp=perp)
            pts=b[::-1][:-1]+a
            if len(pts)<9: continue
            ndr.line([P(*p) for p in pts],fill=255,width=int(2*dtest)); 
            newst.append(pts)
    oi=Image.new('L',(W,H),0); od=ImageDraw.Draw(oi)
    for pts in newst:
        od.line([P(*p) for p in pts],fill=255,width=sw+1,joint='curve')
        STREETS.append((pts,sw,street_col or PAVE))
        # lamps
        acc=0
        for a_,b_ in zip(pts,pts[1:]):
            acc+=math.hypot(b_[0]-a_[0],b_[1]-a_[1])
            if acc>14:
                acc=0; LAMP_EXTRA.append([round(a_[0],1),round(a_[1],1)])
    occ|=(np.array(oi)>0)
    cnt=0
    # buildings along streets
    for pts in newst:
        # resample at 1 block
        res=[pts[0]]; acc=0
        for a_,b_ in zip(pts,pts[1:]):
            L=math.hypot(b_[0]-a_[0],b_[1]-a_[1]); n=max(1,int(L))
            for i in range(1,n+1): res.append((a_[0]+(b_[0]-a_[0])*i/n,a_[1]+(b_[1]-a_[1])*i/n))
        for side in (-1,1):
            s_=rg.uniform(0,6)
            while s_<len(res)-8:
                w=rg.uniform(*lotw)*(1.6 if rg.random()<big else 1); d=rg.uniform(*lotd)
                i0=int(s_); i1=min(len(res)-1,int(s_+w)); s_+=w+rg.uniform(0.5,3)
                a_=res[i0]; b_=res[i1]; tx,tz=b_[0]-a_[0],b_[1]-a_[1]; tl=math.hypot(tx,tz) or 1; tx/=tl; tz/=tl
                cx_,cz_=(a_[0]+b_[0])/2,(a_[1]+b_[1])/2
                ix,iz=int(cx_-OX),int(cz_-OZ)
                if not(0<=ix<W and 0<=iz<H) or not zm[iz,ix]: continue
                if rg.random()>fill: continue
                nzv=NZ_H[iz,ix]
                hf=(nzv**1.5) if tall is None else tall(nzv)
                fl=int(floors[0]+(floors[1]-floors[0]+0.99)*min(1,hf*1.35)); fl=max(floors[0],min(floors[1],fl))
                sb=rg.uniform(*setback)
                for r in range(rows):
                    ok=False
                    for sh in (1.0,.8,.62):
                        dd=d*sh; ww=w*sh
                        off=sw/2+1.2+sb*sh+dd/2+r*(d+rg.uniform(2,5))
                        px_=cx_+(-tz)*side*off; pz_=cz_+tx*side*off
                        rot=math.atan2(tz,tx)+rg.uniform(-.08,.08)
                        hh=fl*floorh+rg.uniform(0,.5)
                        rt=rg.choices([0,1],weights=roofs[0])[0]
                        if place(px_,pz_,ww-rg.uniform(.5,2),dd,rot,hh,wall,rt,roofs[1],pad=0.0):
                            cnt+=1; ok=True; break
                    if rg.random()<.45 or not ok: break
    # infill pass: fill the pockets between streets, aligned with the street flow
    area=int(zm.sum()); mw=(lotw[0]+lotw[1])/2; md=(lotd[0]+lotd[1])/2
    attempts=int(area/(mw*md)*imult)
    yz,xz=np.where(zm)
    for _ in range(attempts):
        k=rg.randrange(len(yz)); iz,ix=int(yz[k]),int(xz[k])
        if occ[iz,ix]: continue
        w=rg.uniform(*lotw)*(1.5 if rg.random()<big else 1); d=rg.uniform(*lotd)
        rot=th[iz,ix]+rg.uniform(-.25,.25)
        hf=NZ_H[iz,ix]**1.5
        fl=int(floors[0]+(floors[1]-floors[0]+0.99)*min(1,hf*1.35)); fl=max(floors[0],min(floors[1],fl))
        rt=rg.choices([0,1],weights=roofs[0])[0]
        for sh in (1.0,.75):
            if place(ix+OX,iz+OZ,(w-1.2)*sh,d*sh,rot,fl*floorh+rg.uniform(0,.5),wall,rt,roofs[1],pad=ipad): cnt+=1; break
    return cnt

# ================= walls of four ages (Rome-like growth in rings) =================
WALLDEF={
 'ancient':[(2548,712),(2640,698),(2728,735),(2732,828),(2640,852),(2552,826)],
 'old':[(2150,-160),(2240,-170),(2340,-150),(2365,-60),(2360,50),(2300,85),(2230,90),(2160,60),(2135,-50)],
 'mid':[(2070,-260),(2160,-300),(2250,-330),(2330,-290),(2400,-235),(2500,-215),(2630,-190),(2665,-60),(2600,-20),(2500,10),(2440,90),(2420,200),(2450,280),(2340,330),(2250,320),(2120,260),(2060,180),(2050,60),(2050,-120)],
 'outer':[(2049,-520),(2160,-500),(2284,-462),(2400,-490),(2520,-420),(2620,-330),(2720,-260),(2800,-180),(2860,-60),(2870,60),(2830,180),(2740,280),(2600,370),(2420,450),(2356,418),(2250,410),(2150,390),(2060,300),(2049,220),(2049,-10),(2049,-260)],
}
WALLS={}; INW={}
for k,pts in WALLDEF.items():
    sm_=smooth(pts+[pts[0]],10)
    WALLS[k]=sm_
    mi=Image.new('L',(W,H),0); ImageDraw.Draw(mi).polygon([P(*p) for p in sm_],fill=255); INW[k]=np.array(mi)>0
    wi=Image.new('L',(W,H),0); ImageDraw.Draw(wi).line([P(*p) for p in sm_],fill=255,width=9)
    occ|=np.array(wi)>0
AGE={'A':INW['old'],'B':INW['mid']&~INW['old'],'C':INW['outer']&~INW['mid'],'D':~INW['outer']&~INW['ancient']}
# gates where avenues cross walls
def seg_x(p1,p2,p3,p4):
    d=(p2[0]-p1[0])*(p4[1]-p3[1])-(p2[1]-p1[1])*(p4[0]-p3[0])
    if abs(d)<1e-9: return None
    t=((p3[0]-p1[0])*(p4[1]-p3[1])-(p3[1]-p1[1])*(p4[0]-p3[0]))/d
    u=((p3[0]-p1[0])*(p2[1]-p1[1])-(p3[1]-p1[1])*(p2[0]-p1[0]))/d
    if 0<=t<=1 and 0<=u<=1: return (p1[0]+t*(p2[0]-p1[0]),p1[1]+t*(p2[1]-p1[1]),math.atan2(p2[1]-p1[1],p2[0]-p1[0]))
    return None
GATES=[]
for k,wp in WALLS.items():
    for n_,rp,w_ in ROADS:
        rs=smooth(rp,8)
        for a1,a2 in zip(wp,wp[1:]):
            for b1,b2 in zip(rs,rs[1:]):
                x_=seg_x(a1,a2,b1,b2)
                if x_ and all(math.hypot(x_[0]-g[0],x_[1]-g[1])>30 for g in GATES):
                    GATES.append([round(x_[0],1),round(x_[1],1),round(x_[2],3),k])
print('gates',len(GATES))


random.seed(3)
Rr=lambda x0,z0,x1,z1:rect_mask(x0,z0,x1,z1)
# special districts first (they keep their own character)
zone_streets(Rr(2060,-350,2330,-160)&~INW['old'],38,'basalt',([.5,.5],'slate'),(2,4),2.4,(16,28),(14,20),fill=.85,noise=.5,seed=3,setback=(2,7),street_col=DARK,sw=6)
zone_streets(Rr(2100,130,2300,265),44,'sinter',([.9,.1],'slate'),(3,5),1.3,(13,20),(12,17),fill=.85,noise=.7,seed=7,setback=(3,9),sw=6)
zone_streets(Rr(2250,240,2385,320),28,'sinter',([.1,.9],'flat'),(7,14),1.2,(14,20),(12,16),fill=.95,noise=.45,seed=8,setback=(1.5,4),street_col=PAVE,sw=6)
zone_streets(Rr(2195,-440,2375,-330),20,'mkt',([.2,.8],'flat'),(1,2),1.5,(5,8),(5,7),fill=.85,seed=10,street_col=COBBLE,noise=.9)
zone_streets(Rr(1944,-14,2045,125),14,'wood',([.85,.15],'thatch'),(2,3),1.1,(5,9),(5,8),fill=.92,noise=1.0,seed=12,street_col=MUD,sw=3,setback=(.8,3))
zone_streets(Rr(2560,-340,2655,-240),32,'timber',([.5,.5],'slate'),(1,2),2.2,(14,22),(10,14),fill=.8,seed=13,street_col=COBBLE)
zone_streets(INW['ancient'],15,'timber',([.85,.15],'tile'),(2,4),1.15,(7,11),(7,10),fill=.95,noise=.7,seed=15,street_col=COBBLE,sw=4,setback=(.8,2))
# school district buildings along the spiral road
rgS=random.Random(77); SLOPE_TOL=16.0
sp_=smooth([spt(i/40) for i in range(41)],10)
res=[sp_[0]]
for a_,b_ in zip(sp_,sp_[1:]):
    L=math.hypot(b_[0]-a_[0],b_[1]-a_[1]); n=max(1,int(L))
    for i in range(1,n+1): res.append((a_[0]+(b_[0]-a_[0])*i/n,a_[1]+(b_[1]-a_[1])*i/n))
URBM[hole]=True
for side in (-1,1):
    s_=4.0
    while s_<len(res)-10:
        w=rgS.uniform(10,20); d=rgS.uniform(8,13)
        i0=int(s_); i1=min(len(res)-1,int(s_+w)); s_+=w+rgS.uniform(3,9)
        a_=res[i0]; b_=res[i1]; tx,tz=b_[0]-a_[0],b_[1]-a_[1]; tl=math.hypot(tx,tz) or 1; tx/=tl; tz/=tl
        cx_,cz_=(a_[0]+b_[0])/2,(a_[1]+b_[1])/2
        for r in range(2):
            for sh in (1,.75,.55):
                off=3+2+rgS.uniform(1,5)+d*sh/2+r*(d+4)
                px_=cx_+(-tz)*side*off; pz_=cz_+tx*side*off
                wall=rgS.choice(['sinter','brick','plaster','sinter'])
                if place(px_,pz_,w*sh,d*sh,math.atan2(tz,tx),rgS.randint(2,4)*1.3,wall,0 if rgS.random()<.8 else 1,rgS.choice(['slate','slate','copper'])):
                    break
SLOPE_TOL=8.0
organic(2690,-410,2900,-230,12,(14,24),(10,14),(1,2),'wood','tile',pave=(150,128,90),floorh=1.8)
# the four ages, oldest densest and most winding, newest most planned and open
LAND=Rr(1950,-600,2960,720)&~hole&(gmag<0.65)
NEARRD=ndi.distance_transform_edt(~roadmask)<60
OUTSK=AGE['D']&LAND&Rr(2120,400,2800,700)&NEARRD   # outskirts only spill south along the basin roads; mountains wall the rest
zone_streets(AGE['A'],19,'old',([.8,.2],'tile'),(3,7),1.15,(6,10),(6,9),fill=.98,noise=1.0,seed=41,street_col=COBBLE,sw=3,setback=(.3,1.2),perpgap=2.2,ipad=.35,imult=16)
zone_streets(AGE['A'],9999,'brick',([.8,.2],'tile'),(3,6),1.15,(5,8),(5,7),fill=.98,noise=1.0,seed=42,street_col=COBBLE,sw=3,ipad=.35,imult=20)
zone_streets(AGE['B']&LAND,18,'plaster',([.8,.2],'tile'),(3,6),1.15,(7,11),(7,10),fill=.95,noise=.75,seed=43,sw=4,setback=(.8,2.5))
zone_streets(AGE['B']&LAND,9999,'brick',([.75,.25],'tile'),(3,5),1.15,(7,11),(7,10),fill=.95,noise=.75,seed=44,sw=4,setback=(.8,2.5))
zone_streets(AGE['C']&LAND,22,'sinter',([.7,.3],'slate'),(3,5),1.15,(8,12),(8,11),fill=.92,noise=.5,seed=45,sw=5,setback=(1.5,3.5))
zone_streets(AGE['C']&LAND,9999,'brick',([.7,.3],'tile'),(2,4),1.15,(8,12),(8,11),fill=.92,noise=.5,seed=46,sw=5,setback=(1.5,3.5))
CORE_RING=np.hypot(xx_+OX-2236,yy_+OZ+46)
DENSE=((CORE_RING>44)&(CORE_RING<150))|(Rr(2262,-80,2440,-12))
zone_streets(DENSE&LAND,9999,'old',([.75,.25],'tile'),(3,6),1.15,(5,8),(5,7),fill=.99,noise=1.0,seed=61,street_col=COBBLE,sw=3,ipad=.3,imult=26)
zone_streets(DENSE&LAND,9999,'brick',([.7,.3],'slate'),(3,5),1.15,(4,7),(4,6),fill=.99,noise=1.0,seed=62,street_col=COBBLE,sw=3,ipad=.25,imult=26)
zone_streets(OUTSK,28,'timber',([.9,.1],'tile'),(2,3),1.15,(9,13),(8,11),fill=.75,noise=.3,seed=47,sw=6,setback=(3,6))
zone_streets(OUTSK,9999,'plaster',([.9,.1],'tile'),(2,3),1.15,(9,13),(8,11),fill=.7,noise=.3,seed=48,sw=6,setback=(3,6))

# farmland stripes
pv=np.array(img); zs=np.arange(H)[:,None]; xs=np.arange(W)[None,:]
fm=farm&~water&~snow&~occ
stripe=((xs//6+zs//200)%2==0)
pv[fm&stripe]=(150,128,80); pv[fm&~stripe]=(116,136,70)
img=Image.fromarray(pv)
# orchard ground
pv=np.array(img); pv[orch]=(100,134,76); img=Image.fromarray(pv)
# park ground
pv=np.array(img); pv[park&~water]=(92,140,78); img=Image.fromarray(pv)
dr=ImageDraw.Draw(img)
# urban ground tint then organic streets
ua=ndi.gaussian_filter(URBM.astype(float),4)*0.7
pvv=np.array(img).astype(float); tint=np.array([150.,138.,112.])
pvv=pvv*(1-ua[...,None])+tint*ua[...,None]
for k_,col_ in (('A',(122,110,92)),('B',(140,128,106)),('C',(152,142,118))):
    am=ndi.gaussian_filter((AGE[k_]&URBM).astype(float),3)*0.55
    pvv=pvv*(1-am[...,None])+np.array(col_,float)*am[...,None]
img=Image.fromarray(pvv.clip(0,255).astype(np.uint8)); dr=ImageDraw.Draw(img)
for pts,w_,c_ in STREETS:
    dr.line([P(*p) for p in pts],fill=c_,width=int(w_),joint='curve')
# plaza discs
def disc(x,zz,rad,col):
    dr.ellipse([x-OX-rad,zz-OZ-rad,x-OX+rad,zz-OZ+rad],fill=col)
disc(2236,-46,40,(186,172,142)); disc(2236,-46,30,(204,192,164)); disc(2248,-94,22,(190,176,148));
disc(2248,18,24,(170,160,140)); disc(2416,-174,46,(120,118,120)); disc(2368,802,70,(52,98,112)); disc(2368,802,58,(118,112,104)); disc(2368,802,55,(110,128,86)); disc(2250,815,34,(118,112,104)); disc(2250,815,31,(104,126,84)); disc(2308,274,22,(190,176,148)); disc(2284,-462,22,(180,168,140))
# rails ground ties drawn in JS
img=img.filter(ImageFilter.GaussianBlur(0.6))
img.save(O+'ground.jpg',quality=84)
# ---- trees
trees=[]
# keep trees off roads and built; park dense
def scatter(mask,p,h0,h1):
    ys,xs_=np.where(mask)
    sel=rng.random(len(ys))<p
    for yy,xx in zip(ys[sel],xs_[sel]):
        trees.append([int(xx+OX),int(yy+OZ),round(float(rng.uniform(h0,h1)),1)])
land=~water&~snow&~rock&~sand
urban=np.zeros((H,W),bool)
bm=Image.new('L',(W,H),0); bd=ImageDraw.Draw(bm)
for bb in B:
    bd.ellipse([bb[0]-OX-bb[3],bb[1]-OZ-bb[4],bb[0]-OX+bb[3],bb[1]-OZ+bb[4]],fill=255)
urban=np.array(bm)>0
free=land&~urban&~roadmask&~farm&~orch&~(hole&(np.hypot(xx0+OX-2000,yy0+OZ+250)<200))
scatter(free&park,0.03,7,11)
scatter(free&orch&((np.arange(W)[None,:]%8==0)&(np.arange(H)[:,None]%8==0)),1.0,4,5)
for m in LM: pass
for_ma=ndi.gaussian_filter(rng.random((H,W)),12); fthr=np.quantile(for_ma,.70)
forest=free&~park&(for_ma>fthr)
scatter(forest,0.055,8,14)
scatter(free&~park&~forest,0.0012,6,10)

# keep trees out of landmark areas
keep=[]
for t in trees:
    ok=True
    for k,x,zz,n,rad in LM:
        if (t[0]-x)**2+(t[1]-zz)**2<(rad*0.9)**2: ok=False;break
    if ok: keep.append(t)
trees=keep
# lamps along roads
lamps=[l for l in LAMP_EXTRA]
for n,pts,w in ROADS:
    sp=smooth(pts,12); acc=0
    for a,bb in zip(sp,sp[1:]):
        L=math.hypot(bb[0]-a[0],bb[1]-a[1]); acc+=L
        if acc>8:
            acc=0; dx,dz=bb[0]-a[0],bb[1]-a[1]; l=math.hypot(dx,dz) or 1
            nx,nz=-dz/l,dx/l
            for sgn in (-1,1):
                lamps.append([round(a[0]+nx*(w/2+1)*sgn,1),round(a[1]+nz*(w/2+1)*sgn,1)])
# terrace terrain under buildings
hgp=hg.copy()
for X,Z,y0 in PADS:
    for dx in (-1,0,1):
        for dz in (-1,0,1):
            hgp[np.clip(Z+dz,0,H-1),np.clip(X+dx,0,W-1)]=y0
hs=ndi.uniform_filter(ndi.uniform_filter(hgp,3),3)
for bb in B:
    pass
# height grid (step 3)
step=3
hg3=hs[::step,::step]; hq=np.round(hg3).astype(np.int32)+200; print('hmin',hq.min()-200,'hmax',hq.max()-200)
GH,GW=hq.shape
hb=base64.b64encode(hq.astype('<u2').tobytes()).decode()
RAILS={'green':[(1960,-570),(1960,-250),(1962,-60),(2060,0),(2248,18),(2368,2),(2596,-30),(2800,0),(2900,-30),(2970,80),(2980,300)],
 'red':[(2230,-395),(2760,-395),(2805,-350),(2805,-120),(2760,-75),(2230,-75),(2195,-120),(2195,-350),(2230,-395)],
 'blue':[(2356,418),(2470,520),(2620,590),(2780,560),(2900,470),(2960,330)]}
# ground height for water: sample for water mask -> export water mask at step 3
wm=water[::step,::step].astype(np.uint8)
wb=base64.b64encode(np.packbits(wm.ravel()).tobytes()).decode()
out={'OX':OX,'OZ':OZ,'W':W,'H':H,'step':step,'GW':GW,'GH':GH,'hgt':hb,'water':wb,
 'colors':['#%02x%02x%02x'%c for c in colorlist],
 'b':[[round(v,1) if isinstance(v,float) else v for v in bb] for bb in B],
 'trees':trees,'castle':{'P':CASTLE_P,'V':CASTLE_V},'walls':{k:[[round(p[0],1),round(p[1],1)] for p in v[::1]] for k,v in WALLS.items()},'gates':GATES,'lamps':lamps,'lm':LM,'rails':RAILS,'roads':[(n,p,w) for n,p,w in ROADS]}
json.dump(out,open(O+'city.json','w'),separators=(',',':'))
print('buildings',len(B),'trees',len(trees),'lamps',len(lamps),'grid',GW,GH)
import os;print(os.path.getsize(O+'city.json'),os.path.getsize(O+'ground.jpg'))
