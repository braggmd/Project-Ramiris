# Frame draw code (JS bodies, `c` is the 2D context) for the Dais speech and the Festival escape.
CASS = "{col:'#3a3550',skin:'#5a4a5a',hair:PAL.silver,robe:true,L:1,eyes:'#c0303a'}"
DAIS = {
'a': r"""
sky(c,SKY.dusk,0,200);skyline(c,150,'#3b3450',11,{hmin:40,hmax:90,lit:.35});
for(let i=0;i<4;i++)balcony(c,70+i*140,105,90,{wall:50});
paving(c,175,mix(PAL.stone,'#c7735a',.15),{vx:330});
for(let i=0;i<5;i++)lamp(c,40+i*55,178,60,0,{});for(let i=0;i<5;i++)lamp(c,370+i*58,178,60,1);
const r=rng(4);for(let i=0;i<9;i++){const x=40+r()*560;fig(c,x,330+r()*20,420,{col:['#6a5060','#4a5a70','#7a6a50'][i%3],robe:false,L:-1})}
dim(c,'#2b2440',.18);
c.fillStyle='#120f22';c.fillRect(0,0,W,40);c.fillRect(0,0,30,H);c.fillRect(W-30,0,30,H);rect(c,30,38,W-60,3,rgba(PAL.lamp,.6));
hand(c,250,350,1.3,.2,shade(PAL.skin,'#2d2f4d',.6),{sleeve:'#2a2a3a'});hand(c,390,352,1.3,-.2,shade(PAL.skin,'#2d2f4d',.6),{sleeve:'#2a2a3a'});
vignette(c,.6)""",
'a_s2': r"""
sky(c,SKY.dusk);moon(c,520,70,34,{halo:.12});skyline(c,330,'#3b3450',12,{hmin:160,hmax:240,lit:.5});
for(let k=0;k<2;k++){balcony(c,30,140+k*110,580,{wall:70,col:'#4a4058'});for(let i=0;i<8;i++){rect(c,60+i*72,95+k*110,14,20,PAL.window);glow(c,67+i*72,105+k*110,26,PAL.window,.4)}
 for(let i=0;i<8;i++)fig(c,52+i*72,140+k*110,52,{col:PAL.cultGrey,hood:'#7c7e88',L:-1})}
vignette(c,.5)""",
'b': r"""
sky(c,SKY.dusk);moon(c,430,120,95,{halo:.3});
balcony(c,0,300,W,{wall:80,col:'#2a2438'});
fig(c,300,390,330,Object.assign(""" + CASS + r""",{arms:[-.55,.55]}));
glow(c,312,93,10,'#c0303a',.25);vignette(c,.55)""",
'c': r"""
sky(c,SKY.dusk);moon(c,480,90,80,{halo:.3});balcony(c,0,250,420,{wall:120,col:'#2a2438'});
fig(c,240,380,370,Object.assign(""" + CASS + r""",{arms:[-.5,.5]}));
paving(c,300,mix(PAL.stone,'#c7735a',.2),{vx:560});dais(c,540,330,140,40);
fig(c,520,300,58,{col:'#6c6e76',helm:'#5c5e66',robe:false,L:-1});fig(c,600,300,48,{col:PAL.cultGrey,hood:'#7c7e88',arms:[.3,-.3],lean:.25});
dim(c,'#1a1428',.12);vignette(c,.55)""",
'd': r"""
sky(c,SKY.dusk,0,140);skyline(c,120,'#3b3450',13,{hmin:30,hmax:70});
for(let k=0;k<3;k++){const y=150+k*55;rect(c,0,y,W,55,k%2?mix(PAL.stone,PAL.lamp,.25):shade(PAL.stone,PAL.amb,.55));
 for(let i=0;i<14;i++)fig(c,20+i*46+(k%2)*20,y+4,40+k*6,{col:k%2?PAL.cultGrey:shade(PAL.cultGrey),hood:k%2?'#9c9ea8':'#5c5e70',L:-1})}
c.fillStyle='#120f22';c.fillRect(0,0,W,30);c.fillRect(0,0,26,H);c.fillRect(W-26,0,26,H);rect(c,26,28,W-52,3,rgba(PAL.lamp,.6));
vignette(c,.55)""",
'e': r"""
sky(c,SKY.dusk);moon(c,400,95,105,{halo:.35});balcony(c,0,300,W,{wall:80,col:'#2a2438'});
fig(c,300,392,335,Object.assign(""" + CASS + r""",{arms:[.08,-.08]}));vignette(c,.55)""",
'f': r"""
sky(c,SKY.blue,0,150);skyline(c,130,'#2c2840',14,{hmin:30,hmax:70,lit:.15});
paving(c,240,mix(PAL.stone,'#4a4060',.35),{vx:320});
for(let k=0;k<2;k++)for(let i=0;i<13;i++)fig(c,26+i*48+k*22,150+k*48,38,{col:shade(PAL.cultGrey,PAL.amb,.2+k*.1),hood:'#6c6e7a',L:-1});
dais(c,330,290,170,50);fig(c,250,300,64,{col:PAL.guard,helm:'#3a5a8a',robe:false,sword:0});fig(c,410,300,64,{col:PAL.guard,helm:'#3a5a8a',robe:false});
fig(c,60,350,90,{col:'#7a5a50',robe:false,dir:-1,lean:-.12,hair:'#3a2a20'});fig(c,110,345,80,{col:'#5a6a7a',robe:true,dir:-1,lean:-.1,hair:'#2a2a30'});fig(c,580,352,88,{col:'#8a7a5a',robe:false,lean:.12,hair:'#5a4030'});
for(let i=0;i<5;i++)lamp(c,470+i*36,250,46,.45);dim(c,'#1a1830',.15);vignette(c,.55)""",
'g': r"""
rect(c,0,0,W,H,'#1a1830');paving(c,60,shade(PAL.cobble,'#2d2f4d',.45),{vx:320});
c.save();c.translate(320,230);c.scale(1,.45);grate(c,-230,-240,460,480,{glow:'#d8dcff',ga:.12});c.restore();
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.lamp,.5);c.fillRect(0,180,W,6);c.restore();
c.fillStyle=rgba('#e6e2f0',.22);c.beginPath();c.ellipse(340,250,70,22,0,0,7);c.fill();
embers(c,320,200,420,70,40,'#d8d0c0',9);vignette(c,.7)""",
'h': r"""
sky(c,SKY.blue);moon(c,410,110,110,{halo:.5});balcony(c,0,300,W,{wall:80,col:'#221d30'});
fig(c,300,392,335,Object.assign(""" + CASS + r""",{arms:[.1,-2.6]}));for(let i=0;i<4;i++)lamp(c,40+i*30,300,40,.25,{pool:false});vignette(c,.55)""",
'i': r"""
sky(c,SKY.blue,0,120);skyline(c,110,'#2c2840',15,{hmin:20,hmax:50,lit:.12});balcony(c,180,70,280,{wall:40,col:'#3a3050'});
rect(c,0,150,W,H-150,PAL.kingBlue);rect(c,0,150,W,8,shade(PAL.kingBlue));
poly(c,[150,360,270,170,370,170,500,360],rgba('#0c0a18',.55));
fig(c,320,360,520,Object.assign(""" + CASS + r""",{arms:[.08,-.08]}));dim(c,'#151228',.25);
c.fillStyle='#0d0b1a';c.fillRect(0,320,W,40);rect(c,0,320,W,2,rgba(PAL.lamp,.2));vignette(c,.6)""",
'i_s2': r"""
sky(c,SKY.blue,0,200);skyline(c,170,'#2c2840',16,{hmin:30,hmax:70,lit:.1});
stairs(c,0,360,640,200,6,shade(PAL.stone,PAL.amb,.35));
fig(c,290,330,230,{col:PAL.kingBlue,hair:'#4a3020',robe:true,arms:[.1,-1.4],L:-1});
c.save();c.translate(345,165);c.rotate(-.25);poly(c,[0,0,120,-14,124,26,0,14],PAL.brass);c.beginPath();c.ellipse(124,6,10,22,0,0,7);c.fillStyle=mix(PAL.brass,PAL.lamp,.5);c.fill();c.restore();
glow(c,450,150,60,PAL.lamp,.35);dim(c,'#1a2040',.12);vignette(c,.5)""",
}
CASCADE = {
1: r"""
rect(c,0,0,W,H,mix(PAL.stone,'#4a4060',.35));c.save();c.translate(320,200);c.scale(1,.55);
for(let r=260;r>40;r-=28){c.strokeStyle=rgba('#2d2f4d',.25);c.lineWidth=2;c.beginPath();c.arc(0,0,r,0,7);c.stroke()}c.restore();
const R=rng(5);for(let i=0;i<220;i++){const a=R()*7,d=60+R()*230;const x=320+Math.cos(a)*d,y=200+Math.sin(a)*d*.55;c.fillStyle=['#7a5a50','#5a6a7a','#8a7a5a','#6a5a7a'][i%4];c.beginPath();c.arc(x,y,3.2,0,7);c.fill()}
for(let i=0;i<16;i++){const a=i/16*7;lamp(c,320+Math.cos(a)*270,200+Math.sin(a)*150,26,1)}
dais(c,320,215,60,20);rect(c,318,186,4,8,PAL.kingBlue);vignette(c,.5)""",
2: r"""
sky(c,SKY.blue,0,170);skyline(c,150,'#2c2840',21,{hmin:30,hmax:80,lit:.2});paving(c,190,mix(PAL.cobble,'#4a4060',.3),{vx:330});
for(let i=0;i<4;i++){const x=110+i*120,y=210+i*28,w=110-i*10;grate(c,x,y,w,26,{glow:'#c8ccdc',ga:.45});beam(c,x+w/2,y,x+w/2,y-120,w,w*1.6,'#c8ccdc',.18);
 for(let k=0;k<2;k++)fig(c,x+20+k*45,y+18,70+i*10,{sil:PAL.goo,robe:false,arms:[.9,-.9],lean:(k-.5)*.2})}
for(let i=0;i<4;i++)lamp(c,30+i*170,200,60,1);vignette(c,.6)""",
3: r"""
sky(c,SKY.dusk);skyline(c,210,'#3b3450',22,{hmin:40,hmax:100});
paving(c,270,mix(PAL.stone,'#c7735a',.2));dais(c,320,320,360,90);
fig(c,330,250,190,Object.assign(""" + CASS + r""",{L:-1,col:'#4a4060',skin:'#a88a7e',arms:[.35,-.35]}));
for(let i=0;i<6;i++)lamp(c,30+i*110,272,70,1);vignette(c,.5)""",
4: r"""
sky(c,SKY.blue,0,250);skyline(c,200,'#2c2840',23,{hmin:30,hmax:90,lit:.15});paving(c,240,mix(PAL.cobble,'#4a4060',.25));
glow(c,0,150,260,'#f2eef8',.55);
fig(c,340,320,250,{col:PAL.guard,helm:'#3a5a8a',robe:false,lean:.55,arms:[.6,.9],L:-1});
c.save();c.translate(520,312);c.rotate(.6);part(c,()=>{c.roundRect(-14,-14,28,26,7)},'#3a5a8a',-1);c.restore();vignette(c,.6)""",
6: r"""
sky(c,SKY.blue,0,250);skyline(c,200,'#2c2840',24,{hmin:30,hmax:90,lit:.1});paving(c,240,mix(PAL.cobble,'#4a4060',.25));
fig(c,320,410,360,{col:PAL.guard,helm:'#3a5a8a',robe:false,arms:[.15,.8],L:0});dim(c,'#ffffff',.12);glow(c,320,120,200,'#f2eef8',.45);
c.save();c.translate(400,345);c.rotate(-.12);rect(c,0,0,180,6,'#c8ccd6');rect(c,-6,-6,8,18,PAL.brass);c.restore();vignette(c,.55)""",
7: r"""
rect(c,0,0,W,H,mix(PAL.stone,'#2d2f4d',.55));const R=rng(6);
for(let i=0;i<260;i++){const a=R()*7,d=70+R()*240;const x=320+Math.cos(a)*d,y=200+Math.sin(a)*d*.55;c.fillStyle=['#7a5a50','#5a6a7a','#8a7a5a','#6a5a7a'][i%4];c.beginPath();c.arc(x,y,3.2,0,7);c.fill();c.fillStyle='#e8d0b8';c.beginPath();c.arc(x+(320-x)*.012,y+(200-y)*.012,1.6,0,7);c.fill()}
dais(c,320,215,60,20);c.save();c.translate(320,196);c.scale(1,.5);c.strokeStyle=rgba('#dfe8ff',.9);c.lineWidth=6;c.beginPath();c.arc(0,0,26,0,Math.PI*1.65);c.stroke();c.restore();glow(c,320,196,60,'#dfe8ff',.5);
for(let i=0;i<16;i++){const a=i/16*7;lamp(c,320+Math.cos(a)*270,200+Math.sin(a)*150,26,.6)}vignette(c,.55)""",
}
STAIR = {
1: r"""
sky(c,SKY.blue,0,160);skyline(c,140,'#2c2840',31,{hmin:40,hmax:100,lit:.2});
stairs(c,0,360,640,120,9,shade(PAL.stone,PAL.amb,.3));for(let i=0;i<3;i++)lamp(c,420+i*80,170-i*20,60,1);
rect(c,330,150,310,5,PAL.iron);for(let i=330;i<640;i+=18)rect(c,i,150,3,30,PAL.iron);
fig(c,470,152,110,{sil:PAL.goo,robe:false,arms:[1.2,-1.5],lean:.4});glow(c,488,72,10,'#f2eef8',.4);
fig(c,250,300,170,{col:'#6a4058',hair:'#2a1c18',robe:true,arms:[-.6,-1.2],dir:1,L:-1});fig(c,170,320,105,{col:'#5a6a7a',hair:'#3a2a20',robe:false,dir:1,L:-1});vignette(c,.55)""",
2: r"""
rect(c,0,0,W,H,'#2a2440');glow(c,520,40,240,PAL.lamp,.35);
fig(c,330,660,620,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[.1,-1.0],L:1});
glow(c,520,330,40,'#f2eef8',.5);dim(c,'#2d2f4d',.18);vignette(c,.65)""",
3: r"""
sky(c,SKY.blue,0,160);stairs(c,0,360,640,110,9,shade(PAL.stone,PAL.amb,.3));for(let i=0;i<3;i++)lamp(c,120+i*90,300-i*45,60,1);
fig(c,380,300,230,{col:'#7a7c84',helm:'#6a6c74',robe:false,lean:.3,arms:[.7,-1.1],sword:62,L:-1});vignette(c,.55)""",
5: r"""
rect(c,0,0,W,H,'#262036');glow(c,330,0,300,PAL.lamp,.55);stairs(c,0,360,640,250,4,shade(PAL.stone,PAL.amb,.45));
fig(c,260,420,340,{col:'#7a7c84',helm:'#6a6c74',robe:false,arms:[1.2,1.0],lean:.35,L:-1});
fig(c,450,390,170,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[-1.1,.2],dir:-1,L:-1});glow(c,400,300,24,'#f2eef8',.35);vignette(c,.6)""",
6: r"""
sky(c,SKY.blue,0,160);stairs(c,0,120,640,360,9,shade(PAL.stone,PAL.amb,.3));lamp(c,560,250,70,1);
fig(c,330,330,200,{col:'#7a7c84',helm:'#6a6c74',robe:false,dir:-1,L:1,lean:-.1});fig(c,90,180,70,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:-1});vignette(c,.55)""",
7: r"""
rect(c,0,0,W,H,'#2a2236');glow(c,80,180,260,PAL.lamp,.4);
fig(c,330,800,720,{col:'#6a4058',skin:'#d0a088',hair:'#2a1c18',robe:true,L:1});glow(c,343,148,14,'#d8e4f0',.25);vignette(c,.6)""",
}
