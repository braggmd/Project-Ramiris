import json,math
from PIL import Image,ImageDraw,ImageFont,ImageEnhance
P='<WORK_DIR>/city/'
OUT='<PROJECT_FILES>/art/plan_options/'
import os;os.makedirs(OUT,exist_ok=True)
d=json.load(open(P+'city.json'));OX,OZ=d['OX'],d['OZ']
F=lambda s,b=False:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if b else ''),s)
def p(x,z):return (x-OX,z-OZ)
base=Image.open(P+'ground.jpg').convert('RGB');base=ImageEnhance.Color(base).enhance(.55);base=ImageEnhance.Brightness(base).enhance(1.12).convert('RGBA')
DC={'core':(196,92,60),'civic':(122,84,170),'ind':(140,96,60),'poor':(170,140,110),'rich':(214,170,60),'mid':(222,140,70),'docks':(60,120,190),'school':(120,160,200),'res':(200,170,140),'farm':(140,170,90),'royal':(150,150,190),'park':(90,150,80)}
NAMES={'core':'Founding core','civic':'Citadel + Council Hall','ind':'Industrial','poor':'Working class','rich':'Rich plateau','mid':'Middle class','docks':'Docks and trade','school':'School hill','res':'Housing','farm':'Farms','royal':'Old Castle Town','park':'City park'}
LM=[('Lumen Ring',2236,-46),('Main church',2248,-94),('Main station',2248,18),('Jail',2440,-286),('Main gate',2284,-462),('Back gate',2356,418),('Second station',2596,-46),('Old Castle',2368,802),('Spire',2356,658),('Observatory',1932,-256)]
def smooth(pts,n=6):
    pts=list(pts);out=[]
    for i in range(len(pts)):
        a,b,c,e=pts[i-1],pts[i],pts[(i+1)%len(pts)],pts[(i+2)%len(pts)]
        for t in [k/n for k in range(n)]:
            t2,t3=t*t,t*t*t
            out.append(tuple(.5*((2*b[j])+(-a[j]+c[j])*t+(2*a[j]-5*b[j]+4*c[j]-e[j])*t2+(-a[j]+3*b[j]-3*c[j]+e[j])*t3) for j in (0,1)))
    return out
def draw(name,title,sub,districts,walls,avenues,rail,civic,extra_lm,notes,fn):
    g=base.copy();ov=Image.new('RGBA',g.size,(0,0,0,0));dr=ImageDraw.Draw(ov)
    for k,pts,lab in districts:
        sp=[p(*q) for q in smooth(pts)];dr.polygon(sp,fill=DC[k]+(110,),outline=DC[k]+(230,))
    g=Image.alpha_composite(g,ov);ov=Image.new('RGBA',g.size,(0,0,0,0));dr=ImageDraw.Draw(ov)
    for pts,w,c in walls:
        sp=[p(*q) for q in smooth(pts)]+[p(*smooth(pts)[0])];dr.line(sp,fill=c+(255,),width=w,joint='curve')
    for pts,w in avenues:
        q=[p(*a) for a in pts];dr.line(q,fill=(250,240,215,255),width=w+4,joint='curve');dr.line(q,fill=(120,90,60,255),width=w,joint='curve')
    for pts in rail:
        q=[p(*a) for a in pts];dr.line(q,fill=(30,30,30,255),width=5,joint='curve');
        for i in range(len(q)-1):
            x0,y0=q[i];x1,y1=q[i+1];L=math.hypot(x1-x0,y1-y0);n=int(L/14)
            for k in range(n):dr.line([(x0+(x1-x0)*k/n,y0+(y1-y0)*k/n),(x0+(x1-x0)*(k+.5)/n,y0+(y1-y0)*(k+.5)/n)],fill=(255,255,255,255),width=2)
    g=Image.alpha_composite(g,ov);dr=ImageDraw.Draw(g)
    def halo(xy,t,f,fill=(20,20,20,255)):
        x,y=xy
        for dx in(-2,0,2):
            for dy in(-2,0,2):dr.text((x+dx,y+dy),t,font=f,fill=(255,255,255,235))
        dr.text(xy,t,font=f,fill=fill)
    # ring marker
    rx,ry=p(2236,-46);dr.ellipse([rx-30,ry-30,rx+30,ry+30],outline=(255,210,120,255),width=6);dr.ellipse([rx-8,ry-8,rx+8,ry+8],fill=(255,230,160,255))
    for (lab,x,z,kind) in civic:
        cx,cy=p(x,z)
        if kind=='cit':
            pts=[(cx+math.cos(a*math.pi/5-math.pi/2)*(26 if a%2==0 else 16),cy+math.sin(a*math.pi/5-math.pi/2)*(26 if a%2==0 else 16)) for a in range(10)];dr.polygon(pts,fill=(70,70,90,255),outline=(255,255,255,255))
        else: dr.rounded_rectangle([cx-24,cy-18,cx+24,cy+18],6,fill=(235,228,210,255),outline=(60,110,90,255),width=4);dr.ellipse([cx-9,cy-9,cx+9,cy+9],fill=(70,130,110,255))
        halo((cx+30,cy-10),lab,F(15,True),(70,30,100,255))
    for lab,x,z in LM+extra_lm:
        cx,cy=p(x,z);dr.ellipse([cx-5,cy-5,cx+5,cy+5],fill=(20,20,20,255),outline=(255,255,255,255),width=2);halo((cx+8,cy-8),lab,F(13,True))
    for k,pts,lab in districts:
        if not lab:continue
        cx=sum(a for a,b in pts)/len(pts);cz=sum(b for a,b in pts)/len(pts);x,y=p(cx,cz);halo((x-40,y),lab,F(14,True),tuple(int(c*.55) for c in DC[k])+(255,))
    W,H=g.size
    dr.rectangle([0,0,W,96],fill=(250,246,236,240));dr.text((18,10),title,font=F(26,True),fill=(30,25,20,255));dr.text((18,46),sub,font=F(14),fill=(60,55,50,255))
    y=H-30-22*len(notes)
    dr.rectangle([12,y-12,700,H-12],fill=(255,255,255,235),outline=(0,0,0,120))
    for i,t in enumerate(notes):dr.text((26,y+i*22),t,font=F(13),fill=(20,20,20,255))
    g.convert('RGB').save(OUT+fn);return g

# ---- shared pieces
DOCKS=('docks',[(2540,-380),(2660,-380),(2700,-250),(2640,-170),(2540,-200)],'Docks and trade')
SCHOOL=('school',[(1940,-330),(2045,-330),(2050,-60),(1960,-40),(1930,-200)],'School hill')
FARM=('farm',[(2720,-360),(2880,-360),(2880,-230),(2720,-230)],'Farms')
ROYAL=('royal',[(2610,690),(2710,690),(2720,820),(2610,820)],'Old Castle Town')
OUTER_RAIL_S=[(2248,18),(2330,120),(2356,418),(2400,560),(2620,700)]

# ===== Option A: Radial hub
A_d=[('core',[(2170,-120),(2310,-120),(2320,30),(2170,40)],'Founding core'),
 ('civic',[(2360,-230),(2520,-230),(2540,-110),(2380,-90)],''),
 ('ind',[(2090,-360),(2250,-400),(2330,-260),(2200,-170),(2080,-220)],'Industrial'),
 DOCKS,SCHOOL,FARM,ROYAL,
 ('poor',[(1980,0),(2120,-40),(2150,120),(2000,140)],'Working class'),
 ('rich',[(2060,140),(2200,120),(2220,260),(2080,270)],'Rich plateau'),
 ('mid',[(2260,90),(2450,60),(2500,260),(2300,300)],'Middle class'),
 ('res',[(2330,-60),(2560,-20),(2660,140),(2520,200),(2350,60)],'Housing (east)'),
 ('park',[(2210,80),(2290,80),(2290,140),(2210,140)],'')]
A_w=[([(2180,-140),(2320,-140),(2340,40),(2170,60)],5,(200,120,30)),
 ([(2060,-300),(2300,-380),(2560,-300),(2660,-60),(2620,200),(2420,330),(2160,300),(2040,120)],5,(110,110,125)),
 ([(2049,-520),(2400,-520),(2760,-380),(2800,0),(2700,300),(2420,440),(2120,400),(2049,200)],8,(30,30,40))]
c=(2236,-46);A_a=[([c,(2284,-462)],8),([c,(2416,-174)],8),([c,(2596,-46)],8),([c,(2584,82)],6),([c,(2356,418)],8),([c,(2104,200)],6),([c,(2000,60)],6),([c,(2046,-262)],6)]
A_r=[[(2049,-40),(2248,18),(2596,-46),(2780,-120)],OUTER_RAIL_S]
draw('A','Option A: Radial hub','The Lumen Ring becomes the true hub. Eight avenues run from it straight to every gate and landmark, two ring roads follow the old walls.',
 A_d,A_w,A_a,A_r,[('Citadel',2416,-174,'cit'),('Council Hall',2480,-150,'hall')],[],
 ['Fixes: Ring at the centre of every route; avenues give a clear street order.','Citadel and Council Hall share one civic quarter at your Citadel pin,','by the jail lake. The Council Hall comes down off the mountain.','Walls become three clean rings with gates where avenues meet them.','Trade-off: most planned look; less "grown over 900 years".'],'option_A_radial_hub.png')

# ===== Option B: Terrain city
B_d=[('core',[(2160,-150),(2330,-130),(2340,40),(2240,70),(2150,0)],'Founding core'),
 ('civic',[(2420,-120),(2530,-110),(2540,10),(2430,20)],''),
 ('ind',[(2080,-380),(2260,-420),(2330,-300),(2230,-200),(2090,-240)],'Industrial (lake shore)'),
 DOCKS,SCHOOL,FARM,ROYAL,
 ('poor',[(1980,-10),(2140,0),(2130,140),(1990,150)],'Working class (low ground)'),
 ('rich',[(2050,150),(2190,140),(2210,260),(2060,270)],'Rich plateau'),
 ('mid',[(2250,100),(2420,90),(2440,280),(2280,300)],'Middle class'),
 ('res',[(2340,-260),(2420,-240),(2400,-130),(2340,-140)],''),
 ('park',[(2210,80),(2290,80),(2290,140),(2210,140)],'')]
B_w=[([(2150,-160),(2340,-150),(2360,50),(2230,90),(2140,20)],5,(200,120,30)),
 ([(2070,-260),(2250,-330),(2350,-210),(2550,-130),(2560,40),(2450,280),(2250,320),(2040,180),(2050,0)],5,(110,110,125)),
 ([(2049,-520),(2300,-500),(2520,-420),(2700,-200),(2560,-60),(2520,120),(2660,280),(2420,450),(2150,390),(2049,220)],8,(30,30,40))]
B_a=[([(2284,-462),(2300,-330),(2260,-180),(2236,-46)],7),([(2236,-46),(2330,-60),(2420,-40),(2480,-46)],8),([(2480,-46),(2540,30),(2584,82)],5),
 ([(2236,-46),(2260,100),(2330,250),(2356,418)],7),([(2236,-46),(2150,60),(2110,200)],5),([(2236,-46),(2150,-120),(2046,-262)],5),([(2420,-40),(2500,-140),(2596,-46)],5),([(2300,-330),(2440,-286)],4)]
B_r=[[(2049,-60),(2160,-10),(2248,18),(2420,0),(2596,-46),(2760,-160)],OUTER_RAIL_S]
draw('B','Option B: Grown from the land','Walls and avenues follow lakes, ridges and valleys, the way a 900-year city really grows. Districts sit where the ground suits them.',
 B_d,B_w,B_a,B_r,[('Citadel',2460,-70,'cit'),('Council Hall',2510,0,'hall')],[],
 ['Fixes: walls trace the lake shores and the mountain foot instead of circles.','Citadel and Council Hall sit together at your living-area pin, on the high','ground at the mountain foot, looking down over the Lumen Ring.','Industry hugs the lake, the poor live on the low wet ground, the rich on the plateau.','Trade-off: least tidy map; routes wind, so wayfinding needs landmarks.'],'option_B_grown_from_land.png')

# ===== Option C: Twin hearts on an axis
C_d=[('core',[(2160,-130),(2320,-130),(2330,40),(2160,40)],'Founding core'),
 ('civic',[(2420,-140),(2620,-140),(2640,20),(2430,20)],''),
 ('ind',[(2090,-380),(2260,-420),(2340,-260),(2200,-180),(2090,-230)],'Industrial'),
 DOCKS,SCHOOL,FARM,ROYAL,
 ('poor',[(1980,0),(2140,-20),(2140,130),(1990,140)],'Working class'),
 ('rich',[(2050,150),(2190,140),(2210,260),(2060,270)],'Rich plateau'),
 ('mid',[(2250,90),(2460,80),(2480,280),(2280,300)],'Middle class'),
 ('res',[(2340,-280),(2520,-260),(2520,-160),(2350,-150)],'Guard quarter'),
 ('park',[(2210,80),(2290,80),(2290,140),(2210,140)],'')]
C_w=[([(2150,-150),(2330,-150),(2350,60),(2150,60)],5,(200,120,30)),
 ([(2060,-300),(2310,-380),(2560,-310),(2680,-120),(2660,110),(2430,320),(2160,300),(2040,120)],5,(110,110,125)),
 ([(2049,-520),(2400,-520),(2760,-380),(2800,0),(2700,300),(2420,440),(2120,400),(2049,200)],8,(30,30,40))]
C_a=[([(2236,-46),(2530,-46)],12),([(2284,-462),(2280,-250),(2236,-46)],7),([(2236,-46),(2300,200),(2356,418)],7),([(2530,-46),(2584,82)],5),([(2530,-46),(2480,-230),(2440,-286)],5),
 ([(2236,-46),(2110,200)],5),([(2236,-46),(2046,-262)],5),([(2530,-46),(2596,-46),(2700,-60)],6)]
C_r=[[(2049,-60),(2248,18),(2380,60),(2596,-46),(2760,-160)],OUTER_RAIL_S]
draw('C','Option C: Twin hearts','Two centres joined by one grand processional avenue: the Lumen Ring for the people in the west, the Citadel and Council Hall for the city\'s rule in the east.',
 C_d,C_w,C_a,C_r,[('Citadel',2480,-90,'cit'),('Council Hall',2580,-10,'hall')],[('Processional (grand avenue)',2340,-60)],
 ['Fixes: one strong spine across the city; every district hangs off it.','Citadel and Council Hall face each other across a civic square at the east end,','between your living-area pin and the mountain. A guard quarter links them to the jail.','Walls as clean rings, gates on the main roads.','Trade-off: the Ring shares the spotlight with the civic heart.'],'option_C_twin_hearts.png')
print('ok')
