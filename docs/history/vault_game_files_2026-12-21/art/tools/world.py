import numpy as np,math
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from scipy import ndimage as ndi
W=H=1600;rng=np.random.default_rng(11)
F=lambda s,b=False:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVu%s.ttf'%('Serif-Bold' if b else 'Sans'),s)
yy,xx=np.mgrid[0:H,0:W].astype(float)
def nz(sc,seed):
    r=np.random.default_rng(seed).random((H//sc+2,W//sc+2));return ndi.zoom(ndi.gaussian_filter(r,1),sc,order=3)[:H,:W]
n1=nz(40,1);n2=nz(12,2);n3=nz(120,3)
# lopsided blob of land inside the storm: centre near Lucendra (900,860), stretched north-west
cx,cy=880,860
ang=np.arctan2(yy-cy,xx-cx);dist=np.hypot(xx-cx,yy-cy)
R=560+130*np.cos(ang+2.0)+70*np.cos(2*ang+.7)+60*np.sin(3*ang)+140*(n3-.5)
inside=dist<R
sea=(xx>1140+90*np.sin(yy/180)+60*(n1-.5))&(yy>420)&(yy<1400)   # Azure Expanse on the east
mount=np.zeros((H,W))
def bump(x,y,r,h): 
    global mount;mount+=h*np.exp(-((xx-x)**2+(yy-y)**2)/(2*r*r))
for x,y,r,h in [(880,860,60,.9),(720,860,40,.5),(620,880,90,.7),(470,760,120,1.0),(800,250,150,1.3),(900,180,110,1.2),(1040,640,70,.7),(980,1120,60,.4),(560,1180,80,.5),(760,600,60,.4)]:bump(x,y,r,h)
hgt=mount+.35*n1+.15*n2
img=np.zeros((H,W,3))
land=np.array([150,168,112.]);forest=np.array([82,112,72.]);plain=np.array([196,186,128.]);snow=np.array([238,240,244.]);rock=np.array([132,124,116.]);sea_c=np.array([56,96,128.])
img[:]=land
img[(n2>.58)&(n1>.5)]=forest
# region tints
def tint(mask,col,a=.55):img[mask]=img[mask]*(1-a)+np.array(col)*a
def ell(x,y,rx,ry,rot=0,nsc=.25):
    c,s=math.cos(rot),math.sin(rot);u=((xx-x)*c+(yy-y)*s)/rx;v=(-(xx-x)*s+(yy-y)*c)/ry;return u*u+v*v<1+nsc*(n2-.5)*2
tint(ell(560,1220,330,200,.2),plain,.6)                   # Endless Reach (south-west plains)
tint(ell(560,1200,90,70),(170,160,120),.4)
tint(ell(700,460,230,150,-.3),forest,.6)                 # Whispering Groves (north)
tint(ell(400,470,190,170,.4),(52,86,58),.75)             # Verdant Veil (deep forest, north-west)
tint(ell(560,880,120,110),(118,150,92),.5)               # Verdant Crowns (hills just west)
img[hgt>1.0]=rock;img[hgt>1.18]=snow
tint(ell(380,800,90,110),(200,214,226),.6)               # Ice Dungeon range west
img[sea|~inside]=sea_c
# storm ring
edge=np.abs(dist-R)<38+18*n2
storm=(dist>=R-38)
im=np.clip(img,0,255).astype(np.uint8);im=Image.fromarray(im).filter(ImageFilter.GaussianBlur(1.2)).convert('RGBA')
ov=Image.new('RGBA',(W,H),(0,0,0,0));od=np.zeros((H,W,4),np.uint8)
sk=np.clip((dist-(R-70))/70,0,1)*inside
od[...,0]=90;od[...,1]=96;od[...,2]=112;od[...,3]=(sk*170).astype(np.uint8)
outer=dist>=R;od[outer,0]=60;od[outer,1]=64;od[outer,2]=78;od[outer,3]=225
im=Image.alpha_composite(im,Image.fromarray(od,'RGBA'))
# bands
dr=ImageDraw.Draw(im)
def bandline(rr,col,w,dash=12):
    pts=[]
    for i in range(361):
        a=math.radians(i);Rr=560+130*math.cos(a+2.0)+70*math.cos(2*a+.7)+60*math.sin(3*a)
        k=rr/560;pts.append((cx+math.cos(a)*Rr*k,cy+math.sin(a)*Rr*k))
    for i in range(0,len(pts)-1,2):dr.line([pts[i],pts[i+1]],fill=col,width=w)
bandline(170,(255,236,170,255),3);bandline(390,(214,210,200,255),3)
def halo(xy,t,f,fill=(25,22,20,255),anchor='mm'):
    x,y=xy
    for dx in(-2,-1,0,1,2):
        for dy in(-2,-1,0,1,2):dr.text((x+dx,y+dy),t,font=f,fill=(255,252,240,220),anchor=anchor)
    dr.text(xy,t,font=f,fill=fill,anchor=anchor)
# city
dr.ellipse([cx-34,cy-34,cx+34,cy+34],fill=(196,92,60,255),outline=(255,240,200,255),width=4)
dr.ellipse([cx-9,cy-9,cx+9,cy+9],fill=(255,226,150,255))
halo((cx,cy-52),'LUCENDRA',F(26,True),(120,40,20,255))
dr.rectangle([cx+20,cy+110,cx+38,cy+128],fill=(150,150,190,255),outline=(40,40,60,255),width=2);halo((cx+95,cy+120),'Old Castle',F(14))
# regions
for t,x,y,s in [('ENDLESS REACH',560,1290,22),('Windborne Clans',560,1318,13),('WHISPERING GROVES',720,450,20),('VERDANT VEIL',390,520,20),('VERDANT CROWNS',560,960,16),
                ('AZURE EXPANSE',1330,860,24),('Reefborn, Stormcallers',1330,890,13),('FROSTSHATTER PEAKS',830,270,20),('Rabbit Folk mountains (Warrenkin)',830,298,13),('ICE RANGE',360,690,16),
                ('THE EDGE STORM',1000,1540,20),('Beast Tribes roam the rotting edge',700,1230,13),('Ruins of the old war lie beyond',1230,1500,12)]:
    halo((x,y),t,F(s,True) if s>=16 else F(s))
# labyrinths
LAB=[(1,'Pyre','Temperance','under the Aetherium Observatory',640,840,(230,110,40)),
     (2,'Hoarfrost','Chastity','the Ice Dungeon',380,780,(120,180,230)),
     (3,'Volt','Diligence','Stormheart, under Thunder\'s Crown',470,1150,(230,200,60)),
     (4,'Aqua','Kindness','the Azure Shallows',1150,1080,(60,150,210)),
     (5,'Thrum','Charity','Ironroot Cathedral',360,430,(120,170,80)),
     (6,'Draw','Humility','below the deepest warren (hidden)',900,345,(150,110,190)),
     (7,'Dawnlight','Patience','the First King\'s tomb, NW temple',760,700,(250,230,150))]
for n,pw,v,pl,x,y,c in LAB:
    pts=[(x+math.cos(a*math.pi/3+math.pi/6)*17,y+math.sin(a*math.pi/3+math.pi/6)*17) for a in range(6)]
    dr.polygon(pts,fill=c+(255,),outline=(30,25,20,255));dr.text((x,y),str(n),font=F(16,True),fill=(20,18,16,255),anchor='mm')
    halo((x+22,y-8),f'{pw}',F(15,True),(30,25,20,255),'lm');halo((x+22,y+10),pl,F(11),(60,55,50,255),'lm')
# routes
dr.line([(cx,cy),(760,700)],fill=(120,90,60,200),width=3);dr.line([(cx,cy),(640,840)],fill=(120,90,60,200),width=3);dr.line([(640,840),(380,780)],fill=(120,90,60,200),width=3)
# anchor stones
for a in range(0,360,40):
    aa=math.radians(a);Rr=560+130*math.cos(aa+2.0)+70*math.cos(2*aa+.7)+60*math.sin(3*aa)
    x,y=cx+math.cos(aa)*(Rr-10),cy+math.sin(aa)*(Rr-10);dr.polygon([(x,y-10),(x-5,y+6),(x+5,y+6)],fill=(230,230,240,255),outline=(40,40,50,255))
# header and legend
dr.rectangle([0,0,W,70],fill=(250,246,236,240));dr.text((20,10),'World map draft v1: the lands around Lucendra',font=F(26,True),fill=(30,25,20,255))
dr.text((20,44),'Draft for Oriid to correct. Places from the story notes; positions are my guesses unless noted.',font=F(14),fill=(70,60,50,255))
y0=H-215;dr.rectangle([12,y0,560,H-12],fill=(255,255,255,235),outline=(0,0,0,120))
L=['Hexagons: the seven labyrinths, numbered in power order.','1 and 2 sit close to the city (story-guided, in the healing zone).','3 and 4 are the nearer map labyrinths; 5 is farther out.','6 is hidden in the Rabbit Folk mountains, the farthest place.','7 is under the First King\'s temple, sealed until Act 5.','Gold dashed ring: healing zone. Grey dashed ring: calcification starts.','White teeth: the barrier\'s anchor stones inside the edge storm.','Ocean to the east, as your water pins show.']
for i,t in enumerate(L):dr.text((24,y0+10+i*24),t,font=F(13),fill=(20,20,20,255))
im.convert('RGB').save('<PROJECT_FILES>/art/world/world_map_draft_v1.png');print('ok')
