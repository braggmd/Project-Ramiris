# Frame draw code for the Pyre Embodiment, the Seal Break, the seventh-life gate and the Celestial reveal.
CASS = "{col:'#3a3550',skin:'#5a4a5a',hair:PAL.silver,robe:true,L:1,eyes:'#c0303a'}"
CELLAR = r"""rect(c,0,0,W,H,'#1d1820');for(let i=0;i<5;i++){rect(c,0,240+i*26,W,2,rgba(PAL.pyre,.25+i*.05))}
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e0905a',.10);c.beginPath();c.ellipse(320,300,190,40,0,0,7);c.fill();c.restore();"""
PLAYER = "{col:'#5a4a3a',hair:'#3a2a20',robe:false,L:-1}"
EMB = {
'a': CELLAR + r"""
for(let i=0;i<3;i++){rect(c,90+i*230,210,24,40,PAL.iron);flames(c,102+i*230,212,40,50,PAL.pyre,40+i,{n:8})}
fig(c,330,250,150,{col:'#3a3038',robe:false,arms:[-2.6,-2.9],L:1,helm:'#2b2d3a'});glow(c,330,108,16,PAL.lamp,.8);
hand(c,250,330,1.7,.5,PAL.skin,{sleeve:'#5a4a3a'});hand(c,410,335,1.7,-.4,PAL.skin,{sleeve:'#5a4a3a'});
flames(c,250,300,80,90,PAL.pyre,5);flames(c,410,305,80,90,PAL.pyre,6);vignette(c,.6)""",
'a_s2': CELLAR + r"""
fig(c,320,640,560,Object.assign(""" + PLAYER + r""",{arms:[.25,-.25]}));
flames(c,250,360,120,260,PAL.pyre,11,{n:20});flames(c,390,360,120,260,PAL.pyre,12,{n:20});embers(c,320,300,420,300,60,PAL.pyre,13);vignette(c,.6)""",
'a_s3': r"""
rect(c,0,0,W,H,'#1d1820');c.save();c.globalCompositeOperation='lighter';c.strokeStyle=rgba('#e0905a',.25);c.lineWidth=14;c.beginPath();c.ellipse(320,60,260,50,0,0,7);c.stroke();c.restore();
part(c,()=>{c.ellipse(330,260,230,250,0,0,7)},PAL.skin,1);rect(c,150,160,360,22,'#3a2a20');
rect(c,215,205,70,16,'#2a1a18');rect(c,375,205,70,16,'#2a1a18');glow(c,250,213,18,PAL.pyre,.9);glow(c,410,213,18,PAL.pyre,.9);
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.pyre,.35);c.beginPath();c.ellipse(140,260,60,120,0,0,7);c.fill();c.restore();
rect(c,90,0,460,130,'#3a2a20');embers(c,320,360,600,360,40,PAL.pyre,21);vignette(c,.7)""",
'b': CELLAR + r"""
for(let i=0;i<4;i++){const x=60+i*175;rect(c,x,220,20,34,PAL.iron);flames(c,x+10,222,30,30,PAL.pyre,30+i,{n:6});poly(c,[x,254,x+20,254,x+140+i*10,300,x+120,300],rgba('#0a0810',.5))}
fig(c,330,250,170,{col:'#3a3038',robe:false,arms:[-2.2,-2.6],L:1,helm:'#2b2d3a'});glow(c,330,90,16,PAL.lamp,.5);
fig(c,200,262,60,{sil:PAL.goo,robe:false,arms:[.8,-.8]});fig(c,470,262,60,{sil:PAL.goo,robe:false,arms:[.8,-.8]});
embers(c,330,200,260,140,50,'#ffd0a0',17);
fig(c,330,420,240,Object.assign(""" + PLAYER + r""",{arms:[.2,-1.3],L:1}));flames(c,330,330,120,220,PAL.pyre,18,{n:22});dim(c,'#1a1430',.15);vignette(c,.65)""",
'b_s2': r"""
rect(c,0,0,W,H,'#181420');part(c,()=>{c.roundRect(170,40,300,300,40)},PAL.iron,-1);
c.fillStyle=mix('#3a3040',PAL.lamp,.35);c.beginPath();c.roundRect(215,85,210,210,30);c.fill();for(let i=0;i<4;i++)rect(c,215,85+i*70,210,5,PAL.iron);
glow(c,320,190,90,PAL.lamp,.25);flames(c,280,220,30,46,PAL.pyre,41,{n:6});flames(c,360,214,30,46,PAL.pyre,42,{n:6});vignette(c,.6)""",
'c': CELLAR + r"""
for(let i=0;i<5;i++)rect(c,0,240+i*26,W,2,rgba(PAL.pyre,.45));
fig(c,330,236,140,{col:'#3a3038',robe:false,arms:[-1.0,-.4],L:1,helm:'#2b2d3a'});glow(c,330,110,14,PAL.lamp,.6);
fig(c,300,360,170,Object.assign(""" + PLAYER + r""",{arms:[.3,-1.0],L:1}));flames(c,300,300,110,190,PAL.pyre,51,{n:20});embers(c,300,240,200,160,30,PAL.pyre,52);vignette(c,.6)""",
'c_p2': CELLAR + r"""
fig(c,330,236,140,{col:'#3a3038',robe:false,arms:[-1.0,-.4],L:1,helm:'#2b2d3a'});glow(c,330,110,14,PAL.lamp,.6);
fig(c,300,360,170,Object.assign(""" + PLAYER + r""",{arms:[.3,-1.0],L:1}));flames(c,300,300,110,190,PAL.pyre,51,{n:20});
rect(c,190,318,260,26,rgba('#14121c',.85));rect(c,200,327,240,8,'#3a2a28');rect(c,200,327,200,8,PAL.pyre);
c.fillStyle='#ede4d4';c.font='600 10px JetBrains Mono, monospace';c.fillText('EMBODIMENT',200,323);vignette(c,.5)""",
'af_a': r"""
rect(c,0,0,W,H,'#211c24');c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e0905a',.14);c.beginPath();c.ellipse(320,320,300,70,0,0,7);c.fill();c.restore();
hand(c,240,300,2.2,.15,PAL.skin,{sleeve:'#5a4a3a'});hand(c,400,300,2.2,-.15,PAL.skin,{sleeve:'#5a4a3a'});
embers(c,320,220,320,200,40,PAL.pyre,61);for(let i=0;i<3;i++){c.fillStyle=rgba('#c8c0c8',.12);c.beginPath();c.ellipse(260+i*60,140-i*20,30,60,0,0,7);c.fill()}vignette(c,.6)""",
'af_b': r"""
rect(c,0,0,W,H,'#1d1820');for(let i=0;i<5;i++)rect(c,0,240+i*26,W,2,rgba(PAL.lamp,.15));
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e0905a',.2);c.beginPath();c.ellipse(320,300,150,34,0,0,7);c.fill();c.restore();beam(c,320,0,320,300,80,300,'#e0905a',.14);
for(let i=0;i<4;i++){const x=60+i*175;rect(c,x,220,20,34,PAL.iron);if(i<2)flames(c,x+10,222,26,26,PAL.lamp,70+i,{n:5})}
fig(c,320,300,140,Object.assign(""" + PLAYER + r""",{arms:[.12,-.12]}));vignette(c,.6)""",
'af_b2': r"""
rect(c,0,0,W,H,'#1d1820');for(let i=0;i<5;i++)rect(c,0,240+i*26,W,2,rgba(PAL.lamp,.15));
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e0905a',.2);c.beginPath();c.ellipse(330,300,150,34,0,0,7);c.fill();c.restore();beam(c,330,0,330,300,80,300,'#e0905a',.14);
for(let i=0;i<4;i++){const x=60+i*175;rect(c,x,220,20,34,PAL.iron);flames(c,x+10,222,26,26,PAL.lamp,80+i,{n:5})}
fig(c,320,300,140,Object.assign(""" + PLAYER + r""",{arms:[.12,-.12]}));vignette(c,.6)""",
}
PLAZA = r"""sky(c,SKY.blue);stars(c,60,3,150);"""
SEAL = {
1: PLAZA + r"""moon(c,320,110,70,{halo:.4});skyline(c,230,'#2c2840',41,{hmin:40,hmax:110,lit:.35});paving(c,260,mix(PAL.stone,'#4a4060',.3));
const r=rng(42);for(let i=0;i<7;i++){const x=120+r()*400;fig(c,x,300+r()*30,60,{col:['#7a5a50','#5a6a7a','#8a7a5a'][i%3],robe:r()<.5,hair:'#3a2a20',arms:[.1,-1.2],L:-1});glow(c,x+8,262+r()*20,10,PAL.lamp,.5)}
fig(c,600,340,110,{col:'#4a4a5a',hair:'#3a2a20',robe:false,L:1});for(let i=0;i<5;i++)lamp(c,40+i*130,262,50,1);vignette(c,.55)""",
2: r"""sky(c,SKY.night);moon(c,320,180,190,{halo:.5,crack:.62});poly(c,[0,360,0,330,200,318,260,330,420,324,640,334,640,360],'#151324');vignette(c,.55)""",
3: r"""rect(c,0,0,W,H,mix(PAL.stone,'#1e1c34',.7));const R=rng(43);
for(let i=0;i<14;i++){const ax=50+(i%7)*90,ay=60+Math.floor(i/7)*220;rect(c,ax,ay,70,60,'#2c2840')}
for(let i=0;i<200;i++){const a=R()*7,d=40+R()*130;const x=320+Math.cos(a)*d,y=180+Math.sin(a)*d*.6;c.fillStyle=['#5a4a50','#4a5a6a','#6a5a4a'][i%3];c.beginPath();c.arc(x,y,3,0,7);c.fill();c.fillStyle='#d8c8b8';c.beginPath();c.arc(x+2,y-2,1.4,0,7);c.fill()}
for(let i=0;i<24;i++){const a=i/24*7;lamp(c,320+Math.cos(a)*230,180+Math.sin(a)*140,24,R()<.25?0:.45)}vignette(c,.6)""",
4: r"""rect(c,0,0,W,H,'#1a1830');glow(c,80,0,320,'#e8ecff',.35);
part(c,()=>{c.ellipse(320,220,170,200,0,0,7)},mix(PAL.skin,'#d8dcf0',.25),-1);rect(c,150,40,340,90,'#3a2a20');rect(c,140,60,40,160,'#3a2a20');
rect(c,230,190,60,12,'#2a1a18');rect(c,360,190,60,12,'#2a1a18');c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.lamp,.3);c.beginPath();c.ellipse(492,240,26,110,0,0,7);c.fill();c.restore();vignette(c,.65)""",
'a': PLAZA + r"""moon(c,320,100,74,{halo:.4,crack:1});skyline(c,230,'#221e36',44,{hmin:40,hmax:110,lit:.2});paving(c,250,mix(PAL.stone,'#9a9ab8',.35));
dais(c,320,270,170,40);fig(c,320,232,70,Object.assign(""" + CASS + r""",{arms:[.1,-.1]}));
poly(c,[300,360,340,360,328,272,312,272],rgba('#0e0c1c',.5));fig(c,320,420,140,{col:'#4a4a5a',hair:'#3a2a20',robe:false,L:0,sil:'#141222'});vignette(c,.55)""",
'b': PLAZA + r"""moon(c,520,90,60,{halo:.35,crack:1});stairs(c,640,170,0,330,10,shade(PAL.stone,PAL.amb,.4));
for(let i=0;i<6;i++)lamp(c,560-i*96,185+i*25,46,i%2?.15:.8);dais(c,120,330,170,40);fig(c,130,292,60,Object.assign(""" + CASS + r""",{arms:[.1,-.1]}));
c.strokeStyle=rgba(PAL.brass,.8);c.lineWidth=3;c.beginPath();c.arc(560,60,10,Math.PI,0);c.lineTo(570,74);c.lineTo(550,74);c.closePath();c.stroke();vignette(c,.55)""",
'c': r"""sky(c,SKY.night);moon(c,320,190,170,{halo:.6,crack:1,open:16});mass(c,330,180,140,40,rgba('#0a0612',.6),5,{limbs:3});
skyline(c,360,'#151324',45,{hmin:30,hmax:70,lit:.05});c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e6ecff',.12);c.fillRect(0,300,W,60);c.restore();vignette(c,.6)""",
'd': PLAZA + r"""moon(c,320,100,74,{halo:.3,crack:1});skyline(c,230,'#221e36',44,{hmin:40,hmax:110,lit:.3});paving(c,250,mix(PAL.stone,'#c7735a',.15));
dais(c,320,270,170,40);for(let i=0;i<6;i++)lamp(c,40+i*112,262,50,i==3?0:1);vignette(c,.55)""",
}
GATE7 = {
'w1': r"""sky(c,SKY.dawn);rect(c,0,0,W,H,'#4a3e48');rect(c,380,40,180,190,'#a8b0d0');poly(c,[380,40,560,40,560,230,380,230],'#d8c0a8');sky;
rect(c,380,40,180,190,mix('#e6b99a','#a39ab0',.4));rect(c,466,40,8,190,PAL.timber);rect(c,380,130,180,8,PAL.timber);
beam(c,470,130,330,330,160,320,'#f3d6a8',.25);rect(c,0,260,W,100,'#3a3038');
part(c,()=>{c.roundRect(60,220,360,90,10)},'#8a6a58',-1);part(c,()=>{c.roundRect(70,200,340,40,14)},'#d8ccb4',-1);part(c,()=>{c.ellipse(140,210,46,26,0,0,7)},'#e8e2d2',-1);
part(c,()=>{c.arc(160,200,22,0,7)},PAL.skin,-1);part(c,()=>{c.arc(160,194,23,Math.PI*1.05,Math.PI*1.95)},'#3a2a20',-1);vignette(c,.55)""",
'w2': r"""rect(c,0,0,W,H,'#4a3e48');rect(c,240,30,260,240,mix('#e6b99a','#a39ab0',.4));rect(c,364,30,10,240,PAL.timber);rect(c,240,150,260,10,PAL.timber);
beam(c,370,150,300,360,200,300,'#f3d6a8',.2);part(c,()=>{c.roundRect(200,220,200,16,4)},PAL.timber,-1);rect(c,210,236,14,124,shade(PAL.timber));rect(c,376,236,14,124,shade(PAL.timber));
part(c,()=>{c.roundRect(210,120,14,100,4)},PAL.timber,-1);
c.save();c.translate(300,214);c.rotate(-1.25);part(c,()=>{c.roundRect(0,-6,170,12,4)},'#b8bcc8',-1);rect(c,-26,-3,26,6,'#5a3a28');rect(c,-2,-16,8,32,PAL.brass);c.restore();vignette(c,.55)""",
'd1': r"""rect(c,0,0,W,H,'#120f22');rect(c,70,70,500,230,'#c7735a');sky(c,SKY.dusk,0,300);c.save();c.fillStyle='#120f22';c.fillRect(0,0,70,H);c.fillRect(570,0,70,H);c.fillRect(0,0,W,70);c.fillRect(0,300,W,60);c.restore();
skyline(c,200,'#3b3450',51,{hmin:30,hmax:60});c.save();c.beginPath();c.rect(70,70,500,230);c.clip();paving(c,200,mix(PAL.stone,'#c7735a',.15));for(let i=0;i<6;i++)lamp(c,100+i*90,205,50,1);c.restore();
rect(c,70,68,500,3,rgba(PAL.lamp,.6));c.save();c.translate(560,300);c.rotate(-.9);rect(c,0,-4,120,8,'#b8bcc8');c.restore();vignette(c,.6)""",
'd2': r"""sky(c,SKY.dusk);moon(c,520,80,40,{halo:.2});balcony(c,0,170,W,{wall:40,col:'#3a3050'});for(let i=0;i<9;i++)fig(c,30+i*70,170,46,{col:PAL.cultGrey,hood:'#7c7e88',L:-1,dir:i<4?-1:1});
rect(c,0,210,W,150,PAL.kingBlue);rect(c,0,210,W,6,shade(PAL.kingBlue));glow(c,320,240,200,PAL.lamp,.3);
fig(c,320,340,110,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[.1,-.5],sword:40,L:-1});vignette(c,.55)""",
'd3': r"""rect(c,0,0,W,H,PAL.kingBlue);rect(c,0,0,W,H,rgba('#1a1830',.3));glow(c,260,240,220,PAL.lamp,.3);
fig(c,250,330,120,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[.1,-.5],sword:40,L:-1});
part(c,()=>{c.ellipse(520,330,190,150,0,0,7)},'#2c2840',0);part(c,()=>{c.ellipse(500,150,62,74,0,0,7)},'#2c2840',0);part(c,()=>{c.ellipse(500,118,64,50,0,Math.PI,0)},PAL.silver,1);
c.save();c.translate(380,250);c.rotate(-.5);part(c,()=>{c.roundRect(-16,-120,32,130,14)},'#2c2840',0);c.restore();part(c,()=>{c.ellipse(330,140,20,24,0,0,7)},'#6a5a6a',0);vignette(c,.6)""",
'g1': r"""sky(c,['#07060c','#140e24','#2d2f4d','#5a4466']);stars(c,80,7,200);c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.dawn,.8);c.fillRect(0,150,W,3);c.restore();
c.fillStyle='#0a0814';c.fillRect(300,148,40,8);glow(c,320,152,30,'#fff6dc',.25);rect(c,0,270,W,90,'#2a2436');
const C=[PAL.pyre,PAL.frost,PAL.volt,PAL.aqua,PAL.thrum,PAL.draw,PAL.dawn];C.forEach((col,i)=>{const a=-Math.PI*.9+i*Math.PI*.8/6;const x=320+Math.cos(a)*90,y=230+Math.sin(a)*50;glow(c,x,y,22,col,.8);c.fillStyle=col;c.beginPath();c.arc(x,y,4,0,7);c.fill()});
fig(c,320,300,72,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[.1,-.4],sword:28,L:-1});vignette(c,.6)""",
'g2': r"""sky(c,['#07060c','#140e24','#2d2f4d','#5a4466']);stars(c,80,8,300);c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.dawn,.85);c.fillRect(318,0,4,320);c.restore();c.fillStyle='#0a0814';c.fillRect(316,120,8,30);
rect(c,0,320,W,40,'#2a2436');fig(c,300,322,22,{col:'#5a6a7a',hair:'#3a2a20',robe:false,sword:10,L:-1});vignette(c,.6)""",
'g3': r"""sky(c,['#07060c','#140e24','#2d2f4d','#5a4466']);stars(c,60,9,300);rect(c,0,300,W,60,'#2a2436');
c.save();c.globalAlpha=.55;c.globalCompositeOperation='lighter';fig(c,400,330,900,{sil:'#ffe296',robe:true});c.restore();glow(c,400,240,180,'#ffe296',.2);
fig(c,330,330,90,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[.1,-.4],sword:34,L:1,dir:1});vignette(c,.6)""",
'g4': r"""sky(c,['#07060c','#100a1c','#1d1430','#2a1a40']);stars(c,120,10,360);
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.dawn,.9);c.fillRect(0,170,230,4);c.fillRect(410,170,230,4);c.restore();glow(c,230,172,30,'#fff6dc',.6);glow(c,410,172,30,'#fff6dc',.6);
moon(c,320,110,50,{col:'#cfc8d8',halo:.2});rect(c,0,290,W,70,'#2a2436');rect(c,236,290,168,70,'#3a3046');fig(c,320,330,60,{col:'#5a6a7a',hair:'#3a2a20',robe:false,sword:22,dir:1,L:1});vignette(c,.6)""",
}
HOLLOW = r"""sky(c,SKY.void);c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#d8dcf0',.06);c.beginPath();c.ellipse(320,180,420,260,0,0,7);c.fill();c.restore();"""
CEL = {
1: HOLLOW + r"""mass(c,560,200,260,180,'#1e1430',4,{limbs:9,droop:true});for(let i=0;i<4;i++)chain(c,560,200,640*(i%2),i<2?0:360,'#3a3048',8);
poly(c,[0,300,180,282,260,300,260,360,0,360],'#2a2436');fig(c,130,286,16,{col:'#5a6a7a',robe:false,L:-1});glow(c,133,272,10,PAL.lamp,.6);vignette(c,.6)""",
2: r"""sky(c,SKY.void);mass(c,330,200,780,420,'#231636',12,{limbs:4,droop:true,band:'#2e1e46'});for(let i=0;i<3;i++)chain(c,100+i*200,0,140+i*200,360,'#4a4058',14);
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e8ecff',.05);c.fillRect(0,0,W,H);c.restore();vignette(c,.7)""",
3: HOLLOW + r"""poly(c,[0,250,640,230,640,360,0,360],'#221c2e');fig(c,320,320,170,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:1,lean:.08});glow(c,360,220,80,PAL.lamp,.3);
mass(c,330,40,700,160,rgba('#1e1430',.8),14,{limbs:3});vignette(c,.65)""",
4: r"""sky(c,SKY.void);c.fillStyle='#0c0a12';c.fillRect(0,0,W,H);c.save();c.beginPath();c.roundRect(80,20,480,240,120);c.clip();rect(c,80,20,480,240,'#05040a');
c.fillStyle='#0d0b10';c.beginPath();c.arc(320,340,240,0,7);c.fill();c.fillStyle='#2f6a3a';c.beginPath();c.ellipse(320,140,46,16,0,0,7);c.fill();c.restore();
mass(c,320,140,200,120,'#231636',21,{limbs:8});c.save();c.globalCompositeOperation='lighter';for(let i=0;i<3;i++){c.fillStyle=rgba('#e8ecff',.16);c.fillRect(0,180+i*44,W,18)}c.fillStyle=rgba('#05040a',.9);c.fillRect(0,214,W,3);c.restore();
const C=[PAL.pyre,PAL.frost,PAL.volt,PAL.aqua,PAL.thrum,PAL.draw,PAL.dawn];for(let i=0;i<7;i++){const x=100+i*74,y=330-i*14;rect(c,x-30,y,60,360-y,'#241e30');glow(c,x,y-6,14,C[i],i<5?.8:.15)}
fig(c,322,250,26,{col:'#5a6a7a',robe:false,L:-1});vignette(c,.55)""",
5: r"""sky(c,SKY.void);c.fillStyle='#0c0a12';c.fillRect(0,0,W,H);c.save();c.beginPath();c.roundRect(80,20,480,240,120);c.clip();rect(c,80,20,480,240,'#05040a');c.fillStyle='#0d0b10';c.beginPath();c.arc(320,340,240,0,7);c.fill();c.fillStyle='#2f6a3a';c.beginPath();c.ellipse(320,140,46,16,0,0,7);c.fill();c.restore();
mass(c,320,170,200,110,'#1c1228',21,{limbs:8,droop:true});
const C=[PAL.pyre,PAL.frost,PAL.volt,PAL.aqua,PAL.thrum,PAL.draw,PAL.dawn];for(let i=0;i<7;i++){const x=100+i*74,y=330-i*14;rect(c,x-30,y,60,360-y,'#241e30');glow(c,x,y-6,16,C[i],.85)}
fig(c,544,236,28,{col:'#5a6a7a',robe:false,L:-1});vignette(c,.55)""",
6: r"""sky(c,SKY.void);mass(c,320,190,520,280,'#1c1228',22,{limbs:8,droop:true});
c.save();c.globalCompositeOperation='lighter';for(let k=0;k<6;k++){c.strokeStyle=rgba('#8a5ac8',.35-k*.05);c.lineWidth=3;c.beginPath();c.ellipse(320,60+k*20,60+k*60,14+k*10,0,0,7);c.stroke()}c.restore();
beam(c,320,0,320,190,40,260,'#6a3a8a',.35);vignette(c,.6)""",
7: r"""sky(c,SKY.void);mass(c,320,170,620,320,'#2a1840',23,{limbs:10,band:'#36204e'});eyes(c,320,120,7,58,10,1);
part(c,()=>{c.ellipse(320,200,40,52,0,0,7)},mix('#2a1840','#c8bcd8',.25),0);fig(c,320,350,30,{col:'#5a6a7a',robe:false,L:0});vignette(c,.6)""",
8: r"""rect(c,0,0,W,H,'#0c0a12');c.save();c.beginPath();c.moveTo(250,0);c.lineTo(300,80);c.lineTo(270,170);c.lineTo(330,260);c.lineTo(300,360);c.lineTo(640,360);c.lineTo(640,0);c.closePath();c.clip();
sky(c,['#7a8296','#9aa4b8','#a8b0c0','#8a92a4']);skyline(c,300,'#5a6070',61,{hmin:30,hmax:90,win:false});streaks(c,300,62,'#e8ecf4',.5);c.restore();
c.strokeStyle='#ede8f4';c.lineWidth=3;c.beginPath();c.moveTo(250,0);c.lineTo(300,80);c.lineTo(270,170);c.lineTo(330,260);c.lineTo(300,360);c.stroke();
mass(c,140,150,300,220,'#2a1840',24,{limbs:6,band:'#36204e'});eyes(c,140,110,5,40,7,1);fig(c,470,330,70,{col:'#5a6a7a',robe:false,L:-1});vignette(c,.55)""",
}
GATE7['w3'] = GATE7['w2'] + r""";hand(c,262,190,1.1,-1.25,PAL.skin,{sleeve:'#7a8aa0'});"""
GATE7['hide'] = r"""rect(c,0,0,W,H,'#120f22');rect(c,0,0,W,4,rgba(PAL.lamp,.6));glow(c,320,0,260,PAL.lamp,.18);part(c,()=>{c.ellipse(320,210,120,130,0,0,7)},shade(PAL.skin,'#2d2f4d',.45),1);rect(c,200,100,240,50,'#2a1c18');rect(c,262,200,36,8,'#1a1018');rect(c,342,200,36,8,'#1a1018');c.save();c.translate(120,360);c.rotate(-.35);rect(c,0,-4,200,8,'#9aa0b0');c.restore();vignette(c,.7)"""
GATE7['dw3'] = r"""sky(c,SKY.dusk);moon(c,520,70,34,{halo:.2});skyline(c,170,'#3b3450',52,{hmin:30,hmax:70});paving(c,190,mix(PAL.stone,'#c7735a',.15),{vx:320});
for(let i=0;i<4;i++){const x=80+i*140,y=215+(i%2)*12;grate(c,x,y,70,14,{glow:'#c8ccdc',ga:.4})}dais(c,320,330,300,90);fig(c,320,248,110,Object.assign(""" + CASS + r""",{arms:[.1,-2.6]}));fig(c,140,350,40,{col:'#5a6a7a',hair:'#3a2a20',robe:false,sword:16,L:-1});vignette(c,.55)"""
CEL['face'] = r"""sky(c,SKY.void);mass(c,320,200,900,520,'#2a1840',23,{limbs:2,band:'#36204e'});eyes(c,320,80,7,80,13,1);part(c,()=>{c.ellipse(320,240,110,140,0,0,7)},mix('#2a1840','#c8bcd8',.3),0);rect(c,270,220,36,8,'#1a1028');rect(c,334,220,36,8,'#1a1028');rect(c,290,300,60,6,'#1a1028');vignette(c,.65)"""
CEL['stopped'] = r"""sky(c,['#7a8296','#9aa4b8','#a8b0c0','#8a92a4']);skyline(c,250,'#5a6070',63,{hmin:30,hmax:90,win:false});streaks(c,400,64,'#e8ecf4',.55);rect(c,0,250,W,110,'#6a7080');
const cs=[['#6a5a70','#2a1c18'],['#3a4a7a','#f0f0f4'],['#5a6a4a','#3a2a20']];cs.forEach(([col,hair],i)=>fig(c,150+i*130,320,120,{col,hair,robe:i==1,arms:[.4-i*.2,-.8+i*.3],lean:.08,L:-1}));
hand(c,560,330,1.6,-.3,PAL.skin,{sleeve:'#5a6a7a'});glow(c,560,300,40,'#ffffff',.15);vignette(c,.5)"""
