from frames_c import CASS, WADE, P, pl
PLZ = r"""sky(c,SKY.dusk);moon(c,520,80,40,{halo:.3});skyline(c,200,'#3b3450',81,{hmin:40,hmax:100,lit:.25});paving(c,220,mix(PAL.stone,'#c7735a',.15),{vx:320});
for(let i=0;i<6;i++){rect(c,20+i*120,140,3,80,PAL.iron);poly(c,[23+i*120,140,53+i*120,146,23+i*120,170],'#8a8e98')}for(let i=0;i<5;i++)fig(c,20+i*30,240,40,{col:PAL.cultGrey,helm:'#5c5e66',robe:false,L:-1});for(let i=0;i<5;i++)fig(c,500+i*30,240,40,{col:PAL.cultGrey,helm:'#5c5e66',robe:false,L:-1});"""
WD = {
'pre': PLZ + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.12,-2.85]}));glow(c,350,70,40,'#c8ccd6',.25);vignette(c,.55)""",
'good': PLZ + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.12,-2.5]}));glow(c,326,80,50,PAL.lamp,.25);vignette(c,.5)""",
'evil': PLZ + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.7,-.7],lean:.08}));dim(c,'#2d2f4d',.2);vignette(c,.6)""",
'form': PLZ + r"""for(let i=0;i<9;i++){const x=60+i*64;fig(c,x,300,80,{col:PAL.cultGrey,helm:'#5c5e66',robe:false,L:-1});part(c,()=>{c.roundRect(x-6,236,30,44,6)},'#5c5e66',-1)}fig(c,320,330,160,Object.assign(""" + WADE + r""",{arms:[.1,-2.9],dir:-1}));vignette(c,.5)""",
'ward': PLZ + r"""fig(c,330,470,420,Object.assign(""" + WADE + r""",{arms:[.5,-.4]}));c.save();c.globalCompositeOperation='lighter';c.strokeStyle=rgba(PAL.frost,.6);c.lineWidth=4;c.beginPath();c.ellipse(330,250,140,220,0,0,7);c.stroke();c.restore();vignette(c,.55)""",
'def': PLZ + r"""c.save();c.translate(0,40);fig(c,330,330,200,Object.assign(""" + WADE + r""",{arms:[.9,-.9],sword:0}));c.restore();rect(c,200,372,260,6,'#c8ccd6');rect(c,196,368,10,14,PAL.brass);vignette(c,.55)""",
}
ROOF = r"""sky(c,SKY.dusk);skyline(c,260,'#3b3450',71,{hmin:30,hmax:90,lit:.4});poly(c,[0,300,640,280,640,360,0,360],'#6e3e30');for(let i=0;i<14;i++)poly(c,[i*48,296-i*1.4,i*48+46,294-i*1.4,i*48+46,300-i*1.4,i*48,302-i*1.4],'#5a3428');"""
def frost(x,y,r): return f"c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#c8dcf0',.35);c.beginPath();c.ellipse({x},{y},{r},{r*.2},0,0,7);c.fill();c.restore();"
NOTCH = r"""for(let k=0;k<5;k++){c.fillStyle=rgba('#e04040',.8);c.fillRect(X+k*9,Y-k*2,5,2);glow(c,X+k*9+2,Y-k*2,6,'#e04040',.3)}"""
def notch(x,y,n=5): return "{"+f"const X={x},Y={y};"+NOTCH.replace('k<5',f'k<{n}')+"}"
MOON = "moon(c,520,80,40,{halo:.2,crack:1});"
CR = {
'a': ROOF + MOON + r"""fig(c,430,295,200,Object.assign(""" + CASS + r""",{arms:[.1,-1.6],dir:-1}));""" + pl(150,330,150,"arms:[.2,-1.2],sword:30") + "vignette(c,.5)",
'b': ROOF + MOON + r"""fig(c,360,470,440,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:-1}));vignette(c,.55)""",
'b_s2': ROOF + MOON + r"""fig(c,360,470,440,Object.assign(""" + CASS + r""",{arms:[-.3,.3],dir:-1}));""" + frost(360,455,60) + r"""rect(c,20,300,150,40,rgba('#14121c',.8));c.fillStyle='#ede4d4';c.font='10px sans-serif';c.fillText('What happened?',30,316);c.fillText("I don't care what you were.",30,332);vignette(c,.55)""",
'c': r"""sky(c,SKY.blue);moon(c,320,120,90,{halo:.3,crack:1});skyline(c,330,'#221e36',72,{hmin:30,hmax:90});fig(c,320,380,240,Object.assign(""" + CASS + r""",{arms:[.1,-.1],col:'#2a2640',skin:'#5a4a5a',L:1}));vignette(c,.55)""",
'c_s2': r"""rect(c,0,0,W,H,'#1e1c30');hand(c,230,260,2.2,2.9,'#a88a7e',{sleeve:'#3a3550'});hand(c,410,260,2.2,-2.9,'#a88a7e',{sleeve:'#3a3550'});""" + notch(200,300) + notch(390,300) + "vignette(c,.65)",
'd': ROOF + MOON + r"""fig(c,360,470,440,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:-1,lean:.06}));""" + frost(360,455,80) + "vignette(c,.55)",
'e': ROOF + "moon(c,120,80,40,{halo:.2,crack:1});" + r"""fig(c,420,470,440,Object.assign(""" + CASS + r""",{arms:[.1,-.1],dir:-1}));""" + frost(420,455,110) + "glow(c,412,64,8,'#c0303a',.3);vignette(c,.55)",
'f': ROOF + MOON + r"""part(c,()=>{c.roundRect(380,280,60,16,3)},'#9ab0c8',-1);glow(c,410,288,40,'#c8dcf0',.25);""" + pl(160,330,150,"") + "vignette(c,.5)",
}
LAST = r"""sky(c,SKY.void);rect(c,0,0,W,H,'#120e1a');for(let i=0;i<4;i++){part(c,()=>{c.rect(40+i*170,40,40,280)},'#2a2436',-1)}c.strokeStyle='#05030a';c.lineWidth=4;c.beginPath();c.moveTo(60,40);c.lineTo(70,140);c.lineTo(55,220);c.stroke();c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba('#e8ecff',.5);c.fillRect(310,60,3,240);c.restore();rect(c,0,300,W,60,'#1a1622');"""
FACE = r"""part(c,()=>{c.ellipse(320,220,150,170,0,0,7)},'#a88a7e',-1);part(c,()=>{c.ellipse(320,110,160,80,0,Math.PI,0)},PAL.silver,-1);rect(c,250,200,40,8,'#2a1a20');rect(c,350,200,40,8,'#2a1a20');c.fillStyle=rgba('#c0303a',.7);c.fillRect(266,202,5,4);c.fillRect(366,202,5,4);"""
CL = {
'a': LAST + r"""c.save();c.translate(0,30);fig(c,200,300,200,Object.assign(""" + CASS + r""",{arms:[.6,-.3],lean:.12}));c.restore();""" + notch(150,250,4) + "vignette(c,.55)",
'a_s2': r"""rect(c,0,0,W,H,'#120e1a');glow(c,560,180,260,'#e8ecff',.25);""" + FACE + "dim(c,'#2a2040',.12);vignette(c,.65)",
'b': LAST + r"""fig(c,200,330,190,Object.assign(""" + CASS + r""",{arms:[.6,-.5],dir:-1}));""" + pl(470,330,170,"dir:-1,sword:50,arms:[.1,.3]") + "vignette(c,.55)",
'b_s2': r"""rect(c,0,0,W,H,'#120e1a');glow(c,320,200,240,'#e8ecff',.3);""" + FACE + r"""rect(c,20,300,150,40,rgba('#14121c',.8));c.fillStyle='#ede4d4';c.font='10px sans-serif';c.fillText("I'll remember.",30,316);c.fillText('Nobody will know.',30,332);vignette(c,.6)""",
'c': r"""rect(c,0,0,W,H,'#120e1a');glow(c,320,200,240,'#e8ecff',.3);""" + FACE + "vignette(c,.6)",
'd': r"""rect(c,0,0,W,H,'#120e1a');glow(c,320,200,240,'#e8ecff',.25);""" + FACE + "dim(c,'#120e1a',.15);vignette(c,.65)",
'e': LAST + r"""c.save();c.globalAlpha=.5;fig(c,300,330,190,Object.assign(""" + CASS + r""",{arms:[.6,-.5]}));c.restore();const R=rng(77);for(let i=0;i<80;i++){c.fillStyle=rgba('#d8c8b8',.55);c.fillRect(250+R()*120,120+R()*210,3,3)}glow(c,300,230,90,'#d8c0a8',.25);vignette(c,.55)""",
'e_s2': LAST + r"""c.save();c.globalCompositeOperation='lighter';for(let i=0;i<4;i++){const g=c.createLinearGradient(0,40,0,300);g.addColorStop(0,rgba('#c8c4cc',.05));g.addColorStop(1,rgba('#e8e2d2',.35));c.fillStyle=g;c.fillRect(40+i*170,40,40,280)}c.restore();vignette(c,.5)""",
}
