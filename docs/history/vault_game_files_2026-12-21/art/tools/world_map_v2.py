import numpy as np,math,sys
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from scipy import ndimage as ndi
W,H=1800,1600
F=lambda s,b=False,i=False:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif%s.ttf'%('-Bold' if b else ''),s)
yy,xx=np.mgrid[0:H,0:W].astype(float)
def nz(sc,seed):
    r=np.random.default_rng(seed).random((H//sc+2,W//sc+2));return ndi.zoom(ndi.gaussian_filter(r,1),sc,order=3)[:H,:W]
n1=nz(40,1);n2=nz(12,2);n3=nz(120,3);n4=nz(6,4)
CX,CY=860,760   # Lucendra
def render(coast,out,tag,sub):
    rng=np.random.default_rng(5)
    ang=np.arctan2(yy-CY,xx-CX);dist=np.hypot(xx-CX,yy-CY)
    # storm boundary: an irregular rim, pushed out to the SE where the Rabbit Folk gap is
    R=700+60*np.cos(2*ang+.4)+50*np.sin(3*ang+1)+120*(n3-.5)
    R=R+40*np.exp(-((ang-0.62)/0.25)**2)
    inside=dist<R
    hgt=np.zeros((H,W))
    def bump(x,y,rx,ry,h,rot=0):
        nonlocal hgt;c,s=math.cos(rot),math.sin(rot);u=((xx-x)*c+(yy-y)*s)/rx;v=(-(xx-x)*s+(yy-y)*c)/ry;hgt=np.maximum(hgt,h*np.exp(-(u*u+v*v)/2))
    # West range (Mountain Range 1), N-S spine west of the city; Ice Range = its snowy north end
    for y in range(380,1080,60):bump(560+30*math.sin(y/90),y,55,70,1.05+.25*math.sin(y/70))
    bump(600,420,90,70,.6)
    # East: hills rising into Frostshatter Peaks, then the Rabbit Folk range far SE
    for i in range(9):bump(1200+i*45,560+i*40,60,60,.35+.09*i)
    for i in range(8):bump(1500+i*38,1060+i*28,50,55,1.15)
    # north ridge holding Lake 1
    bump(760,330,60,90,.7);bump(980,330,60,90,.7)
    base=hgt.copy();hgt=hgt+.30*(n1-.5)+.12*(n2-.5)
    img=np.zeros((H,W,3));land=np.array([158,170,110.]);forest=np.array([74,104,64.]);dforest=np.array([44,74,50.]);plain=np.array([206,192,130.]);snow=np.array([240,242,246.]);rock=np.array([136,126,114.]);sea_c=np.array([60,98,130.]);lake=np.array([88,138,168.]);farm=np.array([196,178,104.]);sand=np.array([214,186,128.])
    img[:]=land
    def ell(x,y,rx,ry,rot=0,nsc=.3):
        c,s=math.cos(rot),math.sin(rot);u=((xx-x)*c+(yy-y)*s)/rx;v=(-(xx-x)*s+(yy-y)*c)/ry;return u*u+v*v<1+nsc*(n2-.5)*2
    def tint(m,col,a=.6):img[m]=img[m]*(1-a)+np.array(col)*a
    tint(ell(1180,380,300,210,.3),plain,.75)             # Endless Reach NE plains
    tint(ell(720,300,240,150,0)&(n2>.42),forest,.7)      # Whispering Groves N woods
    tint(ell(1060,820,170,110,.5)&(n2>.45),forest,.55)   # east woodland, near city (flat)
    tint(ell(1280,980,250,150,.6)&(n2>.35),dforest,.75)     # east woodland heading SE to the Rabbit Folk
    tint(ell(330,820,170,330,0)&(n2>.4),forest,.6)        # Verdant Crowns foothill woods west of the range
    tint(ell(470,300,150,110,-.4)&(n2>.45),dforest,.6)   # NW woods by the temple
    sc=min(coast,1400)
    tint(ell(1120,min(sc+60,1250),230,120,.15),dforest,.75)         # Elder Canopy SE coast
    tint(ell(870,(CY+coast)/2+20,110,max(30,(coast-CY)/2-40),0,.15),farm,.5)  # Green Belt farms along the river
    tint(hgt>.55,(150,150,120),.35);img[hgt>.85]=rock;img[hgt>1.12]=snow
    # sea along the south
    seam=(yy>coast+200*((xx-CX)/350)**2+40*np.sin(xx/150)+30*(n1-.5))
    img[seam]=sea_c
    # Lake 1 (north feeder) and small lakes
    L1=ell(870,420,70,150,.05,.12);img[L1]=lake
    for x,y,r in [(1220,300,22),(1330,470,16),(470,560,18),(1010,1000,14)]:img[ell(x,y,r,r*.8,0,.2)]=lake
    # river: city south to the sea, meandering; feeder from the dam down into the city
    pts=[];y=CY
    while y<coast+30:pts.append((CX+12*math.sin(y/37)+28*math.sin(y/140),y));y+=4
    feed=[(870+6*math.sin(y/30),y) for y in range(570,CY,4)]
    im=Image.fromarray(np.clip(img,0,255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.1)).convert('RGBA')
    dr=ImageDraw.Draw(im)
    dr.line(pts,fill=tuple(lake.astype(int))+(255,),width=9,joint='curve');dr.line(feed,fill=tuple(lake.astype(int))+(255,),width=6)
    rg=np.random.default_rng(9)
    for y in range(40,H-40,26):
        for x in range(40,W-40,30):
            xj=x+rg.integers(-8,8);yj=y+rg.integers(-6,6);h=base[yj,xj]
            if h>.5 and inside[yj,xj] and not seam[yj,xj]:
                sz=10+16*min(1,(h-.5)/.7);sn=h>1.0
                dr.polygon([(xj-sz,yj+sz*.6),(xj,yj-sz),(xj+sz,yj+sz*.6)],fill=(240,242,246,255) if sn else (150,138,120,255),outline=(70,58,46,255))
                dr.line([(xj,yj-sz),(xj+sz*.35,yj+sz*.6)],fill=(110,100,92,255) if sn else (110,96,80,255),width=2)
    # storm outside the rim
    od=np.zeros((H,W,4),np.uint8);sk=np.clip((dist-(R-60))/60,0,1)
    od[...,0]=58;od[...,1]=60;od[...,2]=74;od[...,3]=(np.clip(sk,0,1)*235).astype(np.uint8)
    # streaks in the storm
    st=(sk>0)&(np.sin((ang*40+dist/18)+n2*6)>.85);od[st,0]=120;od[st,1]=128;od[st,2]=150
    im=Image.alpha_composite(im,Image.fromarray(od,'RGBA'));dr=ImageDraw.Draw(im)
    # edge gaps: calm passages through the storm to unmarked land
    def gap(a,label,main=False):
        a=math.radians(a);Rr=700+60*math.cos(2*a+.4)+50*math.sin(3*a+1)
        x0,y0=CX+math.cos(a)*(Rr-50),CY+math.sin(a)*(Rr-50);x1,y1=CX+math.cos(a)*(Rr+130),CY+math.sin(a)*(Rr+130)
        dr.line([(x0,y0),(x1,y1)],fill=(214,200,160,230) if main else (190,190,200,180),width=34 if main else 22)
        for k in range(0,10):
            t=k/9;dr.ellipse([x0+(x1-x0)*t-3,y0+(y1-y0)*t-3,x0+(x1-x0)*t+3,y0+(y1-y0)*t+3],fill=(60,50,40,255))
        return x1,y1
    gx,gy=gap(36,'Rabbit Folk',True)
    others=[gap(-142,'a'),gap(-62,'b'),gap(150,'c')]
    # the Rabbit Folk range beyond the gap (drawn faint: off the marked map)
    for i in range(6):
        x=gx-40+i*26;y=gy-30+i*18;dr.polygon([(x-30,y+28),(x,y-34),(x+30,y+28)],fill=(150,146,150,200),outline=(70,64,70,220))
    # map sheet frame: the in-game map shows only inside this; the SE corner is unmarked
    sheet=Image.new('RGBA',(W,H),(0,0,0,0));sd=ImageDraw.Draw(sheet)
    fr=[90,60,W-90,H-90]
    mask=Image.new('L',(W,H),0);md=ImageDraw.Draw(mask);md.rectangle(fr,fill=255)
    md.polygon([(W-90,H-560),(W-90,H-90),(W-520,H-90)],fill=0)   # torn corner: unmarked
    fog=Image.new('RGBA',(W,H),(232,226,212,170));im=Image.composite(im,Image.alpha_composite(im,fog),mask);dr=ImageDraw.Draw(im)
    dr.line([(fr[0],fr[1]),(fr[2],fr[1]),(fr[2],H-560),(W-520,H-90),(fr[0],fr[3]),(fr[0],fr[1])],fill=(70,52,36,255),width=4)
    for k in range(0,40):
        t=k/40;x=fr[2]+(W-520-fr[2])*t;y=H-560+(470)*t;dr.line([(x,y),(x+6,y+14)],fill=(70,52,36,255),width=2)
    def halo(xy,t,f,fill=(28,22,18,255),anchor='mm',hc=(250,244,226,235)):
        x,y=xy
        for dx in(-2,0,2):
            for dy in(-2,0,2):dr.text((x+dx,y+dy),t,font=f,fill=hc,anchor=anchor)
        dr.text(xy,t,font=f,fill=fill,anchor=anchor)
    # city
    dr.ellipse([CX-46,CY-46,CX+46,CY+46],fill=(238,226,196,255),outline=(90,66,40,255),width=4)
    dr.ellipse([CX-18,CY-18,CX+18,CY+18],outline=(150,110,60,255),width=3)
    halo((CX,CY+66),'LUCENDRA',F(30,True));halo((CX,CY+94),'City of Light',F(18,i=True))
    tx,ty=500,290;dr.polygon([(tx-14,ty+12),(tx,ty-16),(tx+14,ty+12)],fill=(230,214,170,255),outline=(60,44,30,255))
    # dam
    dr.rectangle([846,566,894,580],fill=(70,66,62,255));halo((930,574),'Dam',F(16,i=True),anchor='lm')
    # Old Castle between the west range and the city, with its island and ring tower
    ox,oy=700,740;dr.ellipse([ox-26,oy-20,ox+26,oy+20],fill=tuple(lake.astype(int))+(255,));dr.rectangle([ox-10,oy-10,ox+10,oy+10],fill=(96,84,76,255),outline=(40,30,24,255),width=2);dr.ellipse([ox+12,oy-34,ox+22,oy-24],outline=(220,200,140,255),width=3)
    halo((ox-8,oy+36),'Old Castle',F(19,True));halo((ox-8,oy+58),'+ ring tower',F(15,i=True))
    L=[((560,610),'ICE RANGE',22,True),((560,635),'the west mountains',15,False),((330,820),'VERDANT CROWNS',20,True),((330,845),'foothills and woods',15,False),
       ((470,250),'NW temple: the tomb',16,True),((870,240),'WHISPERING GROVES',20,True),((870,410),'Twin Mirrors',18,True),((870,432),'the great lake',14,False),((1220,370),'ENDLESS REACH',24,True),((1220,398),'plains · farms · raiders',15,False),
       ((1090,830),'flat land near the city',15,False),((1320,700),'hills rising east',15,False),((1290,1000),'VERDANT VEIL',20,True),((1290,1024),'woods toward the far range',14,False),
       ((1120,min(sc+60,1250)),'Elder Canopy',18,True),((800,min(coast+90,1440)),'AZURE EXPANSE',26,True),((800,min(coast+118,1468)),'the ocean',16,False)]
    if coast-CY>250:L+=[((870,(CY+coast)/2+10),'Green Belt',17,True),((870,(CY+coast)/2+32),'river farms',14,False)]
    for xy,t,s,b in L:halo(xy,t,F(s,b) if b else F(s,i=True))
    # raider camps and communities on the Reach
    for x,y in [(1100,300),(1290,430),(1180,500),(1360,330)]:dr.rectangle([x-6,y-6,x+6,y+6],fill=(196,170,110,255),outline=(60,44,30,255),width=2)
    for x,y in [(1240,260),(1150,450)]:dr.line([(x-8,y-8),(x+8,y+8)],fill=(170,40,30,255),width=4);dr.line([(x-8,y+8),(x+8,y-8)],fill=(170,40,30,255),width=4)
    # edge labels
    halo((gx+10,gy+70),'FROSTSHATTER PEAKS',F(18,True),hc=(240,236,226,240));halo((gx+10,gy+94),'Rabbit Folk, past the map edge',F(14,i=True),hc=(240,236,226,240))
    for (x,y),t in zip(others,['gap? (option)','gap? (option)','gap? (option)']):halo((x,y),t,F(14,i=True),hc=(230,230,236,230))
    halo((1580,120),'EDGE STORM',F(18,True),fill=(240,236,226,255),hc=(40,40,50,200));halo((1580,142),'a real wall, lethal',F(14,i=True),fill=(240,236,226,255),hc=(40,40,50,200))
    # compass
    x,y=170,170;dr.polygon([(x,y-46),(x-12,y),(x+12,y)],fill=(60,44,30,255));dr.polygon([(x,y+46),(x-12,y),(x+12,y)],fill=(200,186,150,255),outline=(60,44,30,255));halo((x,y-64),'N',F(22,True))
    halo((W/2,30),'Tera Nova: world map draft v2 '+tag,F(30,True),hc=(250,244,226,255));halo((W/2,H-50),sub,F(18,i=True),hc=(250,244,226,255))
    # key
    kx,ky=110,H-260
    dr.rectangle([kx-10,ky-14,kx+330,ky+150],fill=(246,240,224,235),outline=(70,52,36,255),width=2)
    items=[((196,170,110),'community / farm'),((170,40,30),'raider camp (X)'),((214,200,160),'edge gap: Rabbit Folk'),((190,190,200),'edge gap option (2 to 4 total)'),((232,226,212),'off the drawn map (unmarked)')]
    for i,(c,t) in enumerate(items):dr.rectangle([kx,ky+i*28,kx+20,ky+i*28+18],fill=c+(255,),outline=(60,44,30,255));dr.text((kx+30,ky+i*28-1),t,font=F(15),fill=(30,24,20,255))
    im.convert('RGB').save(out,quality=90)
render(int(sys.argv[1]),sys.argv[2],sys.argv[3],sys.argv[4])
