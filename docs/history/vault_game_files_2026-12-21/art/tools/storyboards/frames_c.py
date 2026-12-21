# Endings, Wade's intro, Cassius roof and last words.
P = "{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:-1}"
def pl(x, y, h, extra=''):
    return f"fig(c,{x},{y},{h},Object.assign({P},{{{extra}}}));"
CASS = "{col:'#3a3550',skin:'#a88a7e',hair:PAL.silver,robe:true,L:-1,eyes:'#c0303a'}"
WADE = "{col:'#6a6c74',helm:'#4a4c54',robe:false,L:-1,cape:'#3a3640',sword:70}"
GOLDSKY = "sky(c,['#3a3550','#8a7a8a','#d8b890','#f0d8a8']);"
END = {
'asc1': GOLDSKY + r"""const R=rng(91);for(let i=0;i<70;i++){const x=R()*W,y=R()*300;glow(c,x,y,10,'#ffd890',.6);c.fillStyle='#fff0c8';c.fillRect(x-1,y-1,2,2)}skyline(c,330,'#5a5060',92,{hmin:20,hmax:60,win:false});streaks(c,120,93,'#ffffff',.25);vignette(c,.45)""",
'asc2': GOLDSKY + pl(250,340,220,"L:1") + r"""c.save();c.globalAlpha=.7;c.globalCompositeOperation='lighter';fig(c,390,340,215,{sil:'#ffe8b8'});c.restore();glow(c,390,200,140,'#ffe296',.35);glow(c,322,232,20,'#fff0c8',.7);vignette(c,.45)""",
'asc3': GOLDSKY + r"""c.save();c.globalAlpha=.85;mass(c,320,170,600,300,'#2a1840',23,{limbs:10});c.restore();const R=rng(94);for(let i=0;i<60;i++){c.fillStyle=rgba('#f0e0c8',.6);c.fillRect(100+R()*440,40+R()*260,8+R()*20,3+R()*8)}vignette(c,.45)""",
'asc4': r"""room(c,{sky:'#2a3050',green:.16});c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#ffe8c0',.12);c.fillRect(0,0,W,H);c.restore();moon(c,320,70,30,{halo:.4});""" + pl(320,320,90,"L:0") + "vignette(c,.5)",
'asc5': r"""sky(c,SKY.dawn);moon(c,500,80,36,{halo:.3});c.fillStyle='#4a7a4a';c.beginPath();c.ellipse(320,330,420,90,0,0,7);c.fill();c.fillStyle='#5c8c56';c.beginPath();c.ellipse(320,340,300,60,0,0,7);c.fill();skyline(c,300,'#3a4a48',95,{hmin:10,hmax:40,win:false});vignette(c,.4)""",
'dam1': r"""rect(c,0,0,W,H,'#15141c');const R=rng(96);for(let i=0;i<7;i++){const a=i/7*7;const x=320+Math.cos(a)*170,y=180+Math.sin(a)*95;c.fillStyle=i<4?'#262428':'#3c5a40';c.beginPath();c.ellipse(x,y,70,40,0,0,7);c.fill()}c.fillStyle='#2a2a2e';c.beginPath();c.ellipse(320,180,60,34,0,0,7);c.fill();vignette(c,.6)""",
'dam2': r"""sky(c,['#08080c','#121218','#1c1a22','#121014']);c.save();c.translate(320,170);for(let i=0;i<9;i++){c.save();c.rotate(i/9*6.28);c.translate(20+i*4,0);poly(c,[0,0,90,-20,110,30,10,40],i%2?'#24202c':'#2c2834');c.restore()}c.restore();vignette(c,.6)""",
'dam3': r"""sky(c,['#101018','#1c1c26','#2a2832','#22202a']);skyline(c,250,'#1a1822',97,{hmin:40,hmax:100,lit:.1});paving(c,250,'#3a3840');for(let i=0;i<6;i++)lamp(c,50+i*110,255,60,i%2?0:.5);""" + pl(320,330,170,"col:'#4a4a52'") + "vignette(c,.6)",
'dam4': r"""rect(c,0,0,W,H,'#060608');part(c,()=>{c.ellipse(320,230,150,170,0,0,7)},'#2a2628',-1);glow(c,320,330,30,PAL.lamp,.35);c.fillStyle=PAL.lamp;c.beginPath();c.arc(320,330,3,0,7);c.fill();vignette(c,.8)""",
'fk1': r"""room(c,{green:.12});sockets(c,[.9,.9,.9,.9,.9,.9,1],{r:22});glow(c,544,250,60,PAL.dawn,.4);vignette(c,.5)""",
'fk2': r"""sky(c,SKY.void);c.save();c.globalAlpha=.7;mass(c,320,170,560,280,'#2a1840',23,{limbs:10,droop:true});c.restore();eyes(c,320,120,7,52,8,.35);glow(c,320,330,40,PAL.dawn,.6);vignette(c,.6)""",
'fk3': r"""rect(c,0,0,W,H,'#14101e');glow(c,320,120,240,PAL.dawn,.25);fig(c,320,420,330,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:-1,sword:60,arms:[.1,-.3]});vignette(c,.6)""",
'fk4': r"""sky(c,SKY.night);const R=rng(98);for(let i=0;i<14;i++){const a=R()*6.28,d=40+R()*120;const x=320+Math.cos(a)*d,y=150+Math.sin(a)*d*.8+R()*60;c.save();c.translate(x,y);c.rotate(a);poly(c,[0,0,26,-6,30,12,4,16],'#e8e2d8');c.restore();glow(c,x,y,22,'#ffffff',.5);beam(c,x,y,x+(x-320)*.3,y+120,8,2,'#ffffff',.3)}skyline(c,340,'#1a1826',99,{hmin:20,hmax:50});vignette(c,.5)""",
'fk5': r"""room(c,{dark:'#1a1a1e',grey:'#5a5a60',gw:.36,green:.2});vignette(c,.5)""",
'fk6': r"""sky(c,SKY.dawn);c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#ffffff',.18);c.fillRect(0,150,W,90);c.restore();c.fillStyle='#7a8a5a';c.fillRect(0,240,W,120);for(let i=0;i<5;i++){c.fillStyle=rgba('#e8e4f0',.18);c.beginPath();c.ellipse(80+i*140,190,120,30,0,0,7);c.fill()}vignette(c,.4)""",
'fk7': r"""sky(c,SKY.dawn);part(c,()=>{c.ellipse(320,240,150,170,0,0,7)},PAL.skin,-1);rect(c,170,100,300,70,'#3a2a20');rect(c,240,215,46,10,'#2a1a18');rect(c,354,215,46,10,'#2a1a18');glow(c,600,40,260,'#f3d6a8',.35);vignette(c,.5)""",
'iron1': r"""rect(c,0,0,W,H,'#14161e');ironRing(c,320,240,240,{seam:.9});part(c,()=>{c.roundRect(300,120,40,50,6)},PAL.brass,-1);glow(c,320,170,30,PAL.pyre,.4);vignette(c,.6)""",
'iron2': r"""room(c,{bg:'#141820',green:.12,gcol:'#4a6a5a'});ironRing(c,320,320,150,{seam:.7});""" + pl(320,320,120,"L:1") + r"""dim(c,'#a8c0e0',.06);vignette(c,.55)""",
'iron3': r"""sky(c,['#04050a','#0a0c16','#141828','#1a2030']);stars(c,180,12,H);c.fillStyle='#000000';c.beginPath();c.arc(320,150,80,0,7);c.fill();vignette(c,.5)""",
'iron4': r"""rect(c,0,0,W,H,'#14161e');ironRing(c,320,300,180,{seam:.15});""" + pl(320,300,150,"L:1") + r"""dim(c,'#a8c0e0',.05);vignette(c,.6)""",
'par1': r"""room(c,{green:.12});c.save();c.globalCompositeOperation='lighter';c.strokeStyle=rgba('#f0e6d0',.8);c.lineWidth=6;c.beginPath();c.ellipse(320,320,140,30,0,0,7);c.stroke();c.restore();fig(c,320,322,90,{col:'#6a5a70',hair:'#2a1c18',robe:true,L:-1,arms:[.9,-.9],lean:.15});glow(c,320,316,30,PAL.aqua,.5);dim(c,'#2d2f4d',.15);vignette(c,.55)""",
'par2': r"""rect(c,0,0,W,H,'#1a1828');glow(c,320,260,200,'#f0e6d0',.3);fig(c,320,700,700,{col:'#6a5a70',hair:'#2a1c18',robe:true,L:-1});vignette(c,.6)""",
'par3': r"""room(c,{green:.12});c.save();c.globalCompositeOperation='lighter';c.strokeStyle=rgba('#f0e6d0',.8);c.lineWidth=6;c.beginPath();c.ellipse(240,320,120,26,0,0,7);c.stroke();c.restore();fig(c,240,322,80,{col:'#6a5a70',hair:'#2a1c18',robe:true,L:-1,arms:[.9,-.9],lean:.15});""" + pl(470,330,110,"dir:1") + "dim(c,'#2d2f4d',.2);vignette(c,.55)",
'par4': r"""sky(c,SKY.night);moon(c,320,150,110,{col:'#cfc8d8',halo:.3});c.strokeStyle='#ffffff';c.lineWidth=3;c.beginPath();c.moveTo(210,150);c.lineTo(430,150);c.stroke();glow(c,320,150,60,'#ffffff',.3);vignette(c,.5)""",
'red1': r"""rect(c,0,0,W,H,'#1c1e24');hand(c,250,300,2,.15,'#a89890',{sleeve:'#4a4e56'});hand(c,390,300,2,-.15,'#a89890',{sleeve:'#4a4e56'});rect(c,520,0,6,H,'#a0a4ac');vignette(c,.6)""",
'red2': r"""rect(c,0,0,W,H,'#1c1e24');part(c,()=>{c.ellipse(320,230,150,170,0,0,7)},'#a89890',-1);rect(c,170,90,300,70,'#2a2420');rect(c,240,205,46,8,'#1a1818');rect(c,354,205,46,8,'#1a1818');const C=[PAL.pyre,PAL.frost,PAL.volt,PAL.aqua,PAL.thrum,PAL.draw,PAL.dawn];C.forEach((col,i)=>{glow(c,120+i*65,330-i*40,30,col,.25)});vignette(c,.6)""",
'red3': r"""sky(c,['#1a1c22','#2a2c32','#3a3c42','#2a2c32']);moon(c,320,160,110,{col:'#9a9aa0',halo:.1});c.strokeStyle='#6a6a70';c.lineWidth=5;c.beginPath();c.moveTo(210,160);c.lineTo(430,160);c.stroke();vignette(c,.5)""",
'red4': r"""rect(c,0,0,W,H,'#20222a');rect(c,240,40,160,260,'#8a8e98');rect(c,0,300,W,60,'#2a2c34');fig(c,320,330,140,{col:'#4a4e56',hair:'#3a2a20',robe:false,L:0,dir:-1});vignette(c,.55)""",
'sai1': r"""rect(c,0,0,W,H,'#14182a');glow(c,320,180,220,PAL.aqua,.25);""" + pl(210,360,240,"L:1,arms:[.1,-1.1]") + r"""fig(c,400,360,230,{col:'#3a4a7a',hair:'#f0f0f4',robe:true,L:-1,arms:[.1,1.1],dir:-1});c.fillStyle='#d8dce4';c.fillRect(384,148,26,3);glow(c,305,250,24,PAL.lamp,.7);vignette(c,.55)""",
'sai2': r"""rect(c,0,0,W,H,'#0e0c18');const C=[PAL.aqua,PAL.aqua,PAL.aqua,PAL.aqua,'#ffe296','#ffe296','#ffe296'];for(let i=0;i<7;i++){const x=80+i*80,y=330-i*40;rect(c,x-36,y,72,H-y,'#241e30');if(i>=4)glow(c,x,y-4,24,C[i],.8)}fig(c,400,170,50,{col:'#3a4a7a',hair:'#f0f0f4',robe:true,L:-1,dir:1});glow(c,407,130,14,PAL.lamp,.7);vignette(c,.6)""",
'sai3': r"""rect(c,0,0,W,H,'#000000');""",
'sai4': r"""rect(c,0,0,W,H,'#1a1828');rect(c,0,200,W,160,'#2a2436');part(c,()=>{c.arc(320,250,40,Math.PI*.3,Math.PI*1.7);c.arc(300,250,30,Math.PI*1.6,Math.PI*.4,true)},'#d8dce4',-1);glow(c,320,250,60,PAL.lamp,.3);vignette(c,.6)""",
'sai5': r"""room(c,{green:.14,tear:true});c.save();c.globalAlpha=.4;moon(c,560,60,22,{halo:.1});c.restore();vignette(c,.5)""",
'unm1': r"""room(c,{green:.12});mass(c,320,150,260,140,'#1c1228',21,{limbs:8});vignette(c,.55)""",
'unm2': r"""room(c,{green:.12,gcol:'#4a4a2a',grey:'#2a2010',gw:.2});vignette(c,.55)""",
'unm3': r"""rect(c,0,0,W,H,'#2a2018');c.save();c.translate(320,180);c.scale(1,.55);for(let r=240;r>40;r-=30){c.strokeStyle=rgba('#140e0a',.5);c.lineWidth=3;c.beginPath();c.arc(0,0,r,0,7);c.stroke()}c.restore();for(let i=0;i<7;i++){const a=i/7*7;c.fillStyle=i<4?'#140e0a':'#5a4a2a';c.beginPath();c.ellipse(320+Math.cos(a)*200,180+Math.sin(a)*110,60,30,0,0,7);c.fill()}const R=rng(5);for(let i=0;i<30;i++){c.fillStyle=['#a04030','#d0a040','#4060a0'][i%3];c.fillRect(420+R()*120,120+R()*80,5,4)}vignette(c,.6)""",
'unm4': r"""rect(c,0,0,W,H,'#0c0a08');c.save();c.translate(320,180);c.rotate(-.25);poly(c,[-260,-140,40,-160,60,150,-240,160],'#2a2018');poly(c,[40,-160,300,-120,280,170,60,150],'#3a2a20');c.strokeStyle=rgba('#c8a070',.6);c.lineWidth=2;c.beginPath();c.moveTo(40,-160);c.lineTo(60,150);c.stroke();c.restore();vignette(c,.7)""",
'unm5': r"""rect(c,0,0,W,H,'#0a0806');""" + pl(320,330,170,"L:1,col:'#4a4030'") + r"""glow(c,320,180,120,'#c8a070',.15);vignette(c,.75)""",
'unm6': r"""sky(c,SKY.dawn);rect(c,0,0,W,H,rgba('#4a3e48',.6));part(c,()=>{c.roundRect(200,240,240,60,10)},'#8a6a58',-1);part(c,()=>{c.roundRect(210,226,220,24,10)},'#d8ccb4',-1);part(c,()=>{c.arc(260,230,16,0,7)},PAL.skin,-1);vignette(c,.6)""",
'wat1': r"""rect(c,0,0,W,H,'#1a1828');rect(c,0,220,W,140,'#c8c4cc');hand(c,250,290,2,.1,PAL.skin,{sleeve:'#5a6a7a'});hand(c,390,290,2,-.1,PAL.skin,{sleeve:'#5a6a7a'});const C=[PAL.volt,PAL.aqua,PAL.thrum,PAL.lamp];C.forEach((col,i)=>glow(c,320+(i-1.5)*50,230-i*30,40,col,.35));vignette(c,.6)""",
'wat2': r"""room(c,{bg:'#14121c',green:.12});c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e8ecf8',.1);c.fillRect(0,0,W,H);c.restore();rect(c,260,280,120,30,'#c8c4cc');""" + pl(320,310,110,"arms:[.9,-.9],lean:.15") + "glow(c,320,280,30,PAL.lamp,.4);vignette(c,.55)",
'wat3': r"""room(c,{green:.12,line:'#ffffff',lineT:.8});vignette(c,.5)""",
'wat4': r"""rect(c,0,0,W,H,'#14121c');planet(c,80,20,480,240,{green:.12});rect(c,0,300,W,60,'#1a1622');rect(c,260,280,120,30,'#c8c4cc');""" + pl(320,320,130,"arms:[-.5,.5]") + "vignette(c,.55)",
}
BATTLE = r"""sky(c,SKY.dusk);for(let i=0;i<3;i++){c.fillStyle=rgba('#c8a0a0',.15);c.beginPath();c.ellipse(120+i*220,120,90,20,0,0,7);c.fill()}rect(c,0,230,W,130,'#4a3e3a');poly(c,[0,250,120,240,200,252,330,236,470,246,640,238,640,260,0,262],'#5a4a40');"""
WADEF = {
1: BATTLE + r"""for(let i=0;i<8;i++){rect(c,40+i*80,180,3,70,PAL.iron);poly(c,[43+i*80,180,73+i*80,186,43+i*80,200],'#8a8e98')}for(let i=0;i<10;i++)fig(c,30+i*64,250,44,{col:PAL.cultGrey,helm:'#5c5e66',robe:false,L:-1});fig(c,320,300,90,Object.assign(""" + WADE + r""",{arms:[.1,-.3]}));""" + "rect(c,0,300,W,10,'#3a302c');vignette(c,.5)",
2: BATTLE + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.12,-2.85]}));glow(c,350,70,40,'#c8ccd6',.25);vignette(c,.55)""",
3: BATTLE + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.12,-2.5]}));glow(c,326,80,50,PAL.lamp,.2);vignette(c,.5)""",
4: BATTLE + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.7,-.7],lean:.08}));dim(c,'#2d2f4d',.18);vignette(c,.6)""",
5: BATTLE + r"""for(let i=0;i<9;i++){const x=60+i*64;fig(c,x,300,80,{col:PAL.cultGrey,helm:'#5c5e66',robe:false,L:-1});part(c,()=>{c.roundRect(x-6,236,30,44,6)},'#5c5e66',-1)}fig(c,320,330,160,Object.assign(""" + WADE + r""",{arms:[.1,-2.9],dir:-1}));vignette(c,.5)""",
6: BATTLE + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.5,-.4]}));c.save();c.globalCompositeOperation='lighter';c.strokeStyle=rgba('#8a7ab0',.6);c.lineWidth=4;c.beginPath();c.ellipse(330,250,140,220,0,0,7);c.stroke();c.restore();vignette(c,.55)""",
7: BATTLE + r"""fig(c,330,380,240,Object.assign(""" + WADE + r""",{arms:[.6,.3],lean:.25}));c.save();c.translate(410,370);c.rotate(-.1);rect(c,0,0,140,6,'#c8ccd6');c.restore();vignette(c,.55)""",
}
ROOF = r"""sky(c,SKY.dusk);skyline(c,260,'#3b3450',71,{hmin:30,hmax:90,lit:.4});poly(c,[0,300,640,280,640,360,0,360],'#6e3e30');for(let i=0;i<14;i++)poly(c,[i*48,296-i*1.4,i*48+46,294-i*1.4,i*48+46,300-i*1.4,i*48,302-i*1.4],'#5a3428');"""
LAST = r"""sky(c,SKY.void);rect(c,0,0,W,H,'#120e1a');for(let i=0;i<4;i++){part(c,()=>{c.rect(40+i*170,40,40,280)},'#2a2436',-1)}c.strokeStyle='#05030a';c.lineWidth=4;c.beginPath();c.moveTo(60,40);c.lineTo(70,140);c.lineTo(55,220);c.stroke();c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e8ecff',.5);c.fillRect(310,60,3,240);c.restore();rect(c,0,300,W,60,'#1a1622');"""
CROOF = {
'a': ROOF + r"""fig(c,430,295,200,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:-1}));""" + pl(150,330,150,"arms:[.2,-1.2]") + "vignette(c,.5)",
'b': ROOF + r"""moon(c,520,80,40,{halo:.2,crack:1});fig(c,360,470,440,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:-1}));vignette(c,.55)""",
'c': r"""sky(c,SKY.blue);moon(c,320,120,90,{halo:.3,crack:1});skyline(c,330,'#221e36',72,{hmin:30,hmax:90});fig(c,180,380,300,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:1,col:'#2a2640',skin:'#5a4a5a',L:1}));vignette(c,.55)""",
'c_s2': ROOF + r"""fig(c,330,470,440,Object.assign(""" + CASS + r""",{arms:[.6,-.6]}));dim(c,'#2d2f4d',.2);vignette(c,.6)""",
'e': ROOF + r"""moon(c,120,80,40,{halo:.2,crack:1});fig(c,420,470,440,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:-1}));glow(c,412,64,10,'#c0303a',.3);vignette(c,.55)""",
'f': ROOF + r"""part(c,()=>{c.roundRect(380,280,60,16,3)},'#9ab0c8',-1);glow(c,410,288,40,'#c8dcf0',.25);""" + pl(160,330,150,"") + "vignette(c,.5)",
}
CLAST = {
'a': LAST + r"""fig(c,330,330,200,Object.assign(""" + CASS + r""",{arms:[.5,-.3],lean:.12}));vignette(c,.55)""",
'a_s2': LAST + r"""fig(c,330,520,500,Object.assign(""" + CASS + r""",{arms:[.2,-.2]}));dim(c,'#120e1a',.2);vignette(c,.65)""",
'b': LAST + r"""fig(c,240,330,190,Object.assign(""" + CASS + r""",{arms:[.6,-.5],lean:.2}));""" + pl(470,330,170,"dir:-1,sword:50,arms:[.1,-.4]") + "vignette(c,.55)",
'b_s2': LAST + r"""fig(c,330,520,500,Object.assign(""" + CASS + r""",{arms:[.2,-.2],L:1}));vignette(c,.65)""",
'e': LAST + r"""c.save();c.globalAlpha=.5;fig(c,300,330,190,Object.assign(""" + CASS + r""",{arms:[.6,-.5]}));c.restore();const R=rng(77);for(let i=0;i<80;i++){c.fillStyle=rgba('#c8c4cc',.5);c.fillRect(250+R()*120,120+R()*210,3,3)}vignette(c,.55)""",
'e_s2': LAST + r"""c.save();c.globalCompositeOperation='lighter';for(let i=0;i<4;i++){const g=c.createLinearGradient(0,40,0,300);g.addColorStop(0,rgba('#c8c4cc',.05));g.addColorStop(1,rgba('#e8e2d2',.35));c.fillStyle=g;c.fillRect(40+i*170,40,40,280)}c.restore();vignette(c,.5)""",
}
