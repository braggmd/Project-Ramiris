// Companions in combat v1 (DRAFT): stances, marks and tandems with the player's weave arts. Needs fig2.js, dress.js, enemies.js, keepers_fight.js, hoarfrost_kit.js, bosses_fight.js (wade, bbSword, bbGlint).
const CMP={
 saiya:{n:'Saiya',w:'Twin stilettos (jab)',pw:null,role:'The knife',p:{garment:'coat',body:'A',height:.97,c1:'#3a3d4a',c2:'#2a2c36',c3:'#24262e',hood:'#33343c',hair:'long',hairC:'#ece8e0',skin:'#e0c0a4',scarf:'#3a3a7a',belt:'#2a2018',weapon:false},col:'#d8d8e8'},
 rhen:{n:'Rhen Windmane',w:'Clan sickle sword (slash)',pw:'#C77DFF',role:'The rider\'s blade',p:{garment:'coat',body:'B',height:1.02,build:.6,c1:'#7a5232',c2:'#9a6a3a',c3:'#4a3424',hair:'mane',hairC:'#9a7a4a',skin:'#a87a58',sash:'#a5533a',weapon:false},col:'#C77DFF'},
 kaelin:{n:'Kaelin Windreed',w:'Quarterstaff (blunt)',pw:'#3FE0B0',role:'The breaker',p:{garment:'robe',body:'A',height:.94,c1:'#8f8a6a',c2:'#b8ad84',c3:'#5a6a48',cape:'#b8ad84',hair:'bun',hairC:'#2e241c',skin:'#c49a7a',satchel:'#6b5236',weapon:false},col:'#3FE0B0'},
 lirael:{n:'Lirael Mossvein',w:'Boarding spear (pierce)',pw:'#245CDC',role:'The reach and the mend',p:{garment:'coat',body:'A',height:1.04,c1:'#4f6b3a',c2:'#3e5a3e',c3:'#2e4430',scarf:'#56723f',hair:'long',hairC:'#7a4a2a',skin:'#d9b391',weapon:false},col:'#245CDC'},
 wade:{n:'Wade Merrick',w:'Knight\'s sword (slash)',pw:null,role:'The wall (Good branch)',col:'#b8bcc8'}};
function comp(c,id,x,y,k,o={}){if(id==='wade'){wade(c,x,y,k,Object.assign({gauntlet:1},o));return}
 const C=CMP[id];drawPerson(c,x,y,k,Object.assign({},C.p,{pose:o.cast?'cast':'ready',power:C.pw||'#ffffff'},o.p||{}));if(o.cast)return;
 if(id==='saiya'){bbSword(c,x+k*.3,y-k*.95,k*.42,-.9,'#d8d8e8',k*.03);bbSword(c,x-k*.32,y-k*.98,k*.42,.7,'#d8d8e8',k*.03)}
 if(id==='rhen'){c.save();c.translate(x+k*.3,y-k*.98);c.rotate(-.7);c.fillStyle='#4a3a2a';c.fillRect(-k*.03,0,k*.06,k*.2);c.strokeStyle='#c8ccd6';c.lineWidth=k*.07;c.lineCap='round';c.beginPath();c.moveTo(0,0);c.quadraticCurveTo(k*.05,-k*.45,k*.32,-k*.7);c.stroke();c.restore()}
 if(id==='kaelin'){c.strokeStyle='#8a6a48';c.lineWidth=k*.06;c.lineCap='round';c.beginPath();c.moveTo(x-k*.6,y-k*.4);c.lineTo(x+k*.75,y-k*1.55);c.stroke();c.fillStyle='#3FE0B0';c.beginPath();c.arc(x+k*.75,y-k*1.55,k*.05,0,7);c.fill()}
 if(id==='lirael'){c.strokeStyle='#6a5038';c.lineWidth=k*.05;c.lineCap='round';c.beginPath();c.moveTo(x-k*.5,y-k*.75);c.lineTo(x+k*1.4,y-k*1.15);c.stroke();c.fillStyle='#c8ccd6';c.beginPath();c.moveTo(x+k*1.4,y-k*1.2);c.lineTo(x+k*1.68,y-k*1.2);c.lineTo(x+k*1.4,y-k*1.08);c.fill()}}
// ---- marks on a foe
function mkOpened(c,x,y,k,a=1){c.save();c.strokeStyle=hfa('#ffffff',.9*a);c.lineWidth=3;for(let i=0;i<3;i++){c.beginPath();c.moveTo(x-k*.25+i*k*.12,y-k*1.4);c.lineTo(x-k*.1+i*k*.12,y-k*1.0);c.stroke()}c.restore();mkBar(c,x,y-k*2.3,k,.6,'#ffe8b0','opened up: +25%')}
function mkCharged(c,x,y,k,a=1){c.save();c.globalCompositeOperation='lighter';G(c,x,y-k*.9,k*.9,'#C77DFF',.55*a);c.restore();voltArc(c,[[x-k*.3,y-k*1.6],[x,y-k*1.1],[x+k*.25,y-k*.5]],Math.round(x),a);voltArc(c,[[x+k*.3,y-k*1.5],[x+k*.1,y-k*.9]],Math.round(x)+1,a*.8)}
function mkRattled(c,x,y,k,a=1){c.save();c.globalCompositeOperation='lighter';c.strokeStyle=hfa('#3FE0B0',.85*a);c.lineWidth=3;for(let i=1;i<4;i++){c.beginPath();c.ellipse(x,y-k*1.1,k*.3*i,k*.12*i,0,0,7);c.stroke()}c.restore();mkBar(c,x,y-k*2.3,k,.3,'#3FE0B0','guard down 4 s')}
function mkWet(c,x,y,k,a=1){c.fillStyle=hfa('#4a8ac0',.85*a);for(let i=0;i<6;i++){const dx=(i%3-1)*k*.22,dy=k*(.6+Math.floor(i/3)*.6);c.beginPath();c.moveTo(x+dx,y-dy-k*.12);c.quadraticCurveTo(x+dx+k*.05,y-dy,x+dx,y-dy+k*.02);c.quadraticCurveTo(x+dx-k*.05,y-dy,x+dx,y-dy-k*.12);c.fill()}c.fillStyle=hfa('#245CDC',.3*a);c.beginPath();c.ellipse(x,y,k*.5,k*.08,0,0,7);c.fill()}
function mkHeld(c,x,y,k){c.save();c.strokeStyle='#b8bcc8';c.lineWidth=4;c.setLineDash([6,6]);c.beginPath();c.ellipse(x,y-k*.9,k*.5,k*1.0,0,0,7);c.stroke();c.setLineDash([]);c.restore();mkBar(c,x,y-k*2.3,k,1,'#b8bcc8','held 3 s')}
function mkBar(c,x,y,k,v,col,t){const w=k*1.1;c.fillStyle='rgba(0,0,0,.6)';c.fillRect(x-w/2-2,y-2,w+4,12);c.fillStyle='#3a3440';c.fillRect(x-w/2,y,w,8);c.fillStyle=col;c.fillRect(x-w/2,y,w*v,8);c.font='600 13px "Source Sans 3",sans-serif';c.fillStyle='#fff';c.textAlign='center';c.fillText(t,x,y-6)}
// ---- weave art effects (player side)
function artFx(c,art,x,y,k,dir=1){c.save();c.globalCompositeOperation='lighter';
 if(art==='flame'){c.strokeStyle=hfa('#FF7A2E',.9);c.lineWidth=k*.14;c.beginPath();c.arc(x,y-k*.9,k*1.3,dir>0?-1.6:1.5,dir>0?1.5:4.7);c.stroke();G(c,x+dir*k*.8,y-k*.9,k*1.1,'#E0442A',.5)}
 if(art==='frost'){for(let i=0;i<10;i++){const a=i/10*6.28;c.strokeStyle=hfa('#EAF4FF',.9);c.lineWidth=4;c.beginPath();c.moveTo(x,y-k*.2);c.lineTo(x+Math.cos(a)*k*1.4,y-k*.2+Math.sin(a)*k*.4);c.stroke()}G(c,x,y-k*.2,k*1.5,'#96C4FF',.6)}
 if(art==='lunge'){c.restore();voltArc(c,[[x,y-k*.9],[x+dir*k*1.2,y-k*1.0],[x+dir*k*2.4,y-k*.9]],Math.round(x)+5,1);c.save();c.globalCompositeOperation='lighter';G(c,x+dir*k*1.2,y-k*.9,k*.9,'#C77DFF',.5)}
 if(art==='undertow'){c.strokeStyle=hfa('#4a8ac0',.9);c.lineWidth=k*.12;c.beginPath();c.moveTo(x,y-k*.4);c.quadraticCurveTo(x+dir*k*1.2,y-k*1.4,x+dir*k*2.4,y-k*.4);c.stroke();G(c,x+dir*k*1.6,y-k*.6,k,'#245CDC',.5)}
 if(art==='ring'){for(let i=1;i<4;i++){c.strokeStyle=hfa('#3FE0B0',.9-i*.2);c.lineWidth=5;c.beginPath();c.arc(x+dir*k*.6,y-k*.9,k*.3*i,dir>0?-1:2.1,dir>0?1:4.2);c.stroke()}}
 c.restore()}
function stunBurst(c,x,y,r){c.save();c.globalCompositeOperation='lighter';G(c,x,y,r,'#C77DFF',.6);G(c,x,y,r*.6,'#4a8ac0',.5);c.restore();for(let i=0;i<6;i++){const a=i/6*6.28;voltArc(c,[[x,y],[x+Math.cos(a)*r*.6,y+Math.sin(a)*r*.25],[x+Math.cos(a)*r,y+Math.sin(a)*r*.35]],i+40,.9)}}
function frozenSolid(c,x,y,k){c.fillStyle=hfa('#bcdcf4',.75);c.beginPath();c.moveTo(x-k*.55,y);c.lineTo(x-k*.6,y-k*1.7);c.lineTo(x-k*.2,y-k*2.1);c.lineTo(x+k*.4,y-k*1.9);c.lineTo(x+k*.6,y);c.fill();c.fillStyle=hfa('#ffffff',.5);c.fillRect(x-k*.5,y-k*1.6,k*.12,k*1.4)}
function arena(c,x,y,w,h,seed=1){bands(c,x,y,w,h*.72,['#2a2a3a','#3a3a4a','#4a4a54']);const R=rng(seed);for(let i=0;i<6;i++){c.fillStyle=i%2?'#34343e':'#3e3e48';const bh=h*(.2+R()*.3);c.fillRect(x+i*w/6,y+h*.72-bh,w/6+1,bh)}bands(c,x,y+h*.72,w,h*.28,['#7a746a','#625c54','#4a4640'])}
function gestureIcon(c,x,y,s,kind){c.save();c.fillStyle='rgba(20,20,28,.85)';c.beginPath();c.arc(x,y,s,0,7);c.fill();c.strokeStyle='#b8bcc8';c.lineWidth=2;c.stroke();c.fillStyle='#e8e8f0';c.strokeStyle='#e8e8f0';c.lineWidth=s*.12;c.lineCap='round';
 if(kind==='point'){c.beginPath();c.moveTo(x-s*.5,y+s*.3);c.lineTo(x+s*.5,y-s*.3);c.stroke();c.beginPath();c.moveTo(x+s*.5,y-s*.3);c.lineTo(x+s*.2,y-s*.35);c.moveTo(x+s*.5,y-s*.3);c.lineTo(x+s*.4,y);c.stroke()}
 if(kind==='fist'){c.fillRect(x-s*.3,y-s*.4,s*.6,s*.5);c.fillRect(x-s*.15,y+s*.1,s*.3,s*.4)}
 if(kind==='nod'){c.beginPath();c.arc(x,y-s*.1,s*.28,0,7);c.fill();c.beginPath();c.moveTo(x-s*.5,y+s*.5);c.lineTo(x-s*.5,y+s*.15);c.stroke()}
 if(kind==='plant'){c.beginPath();c.moveTo(x,y-s*.6);c.lineTo(x,y+s*.6);c.moveTo(x-s*.3,y-s*.3);c.lineTo(x+s*.3,y-s*.3);c.stroke()}
 if(kind==='two'){c.beginPath();c.moveTo(x-s*.12,y+s*.4);c.lineTo(x-s*.12,y-s*.45);c.moveTo(x+s*.12,y+s*.4);c.lineTo(x+s*.12,y-s*.45);c.stroke()}
 if(kind==='shield'){c.beginPath();c.moveTo(x-s*.4,y-s*.4);c.lineTo(x+s*.4,y-s*.4);c.lineTo(x+s*.4,y);c.quadraticCurveTo(x,y+s*.6,x-s*.4,y);c.closePath();c.fill()}
 if(kind==='hand'){c.beginPath();c.arc(x,y,s*.3,0,7);c.fill();for(let i=0;i<4;i++)c.fillRect(x-s*.3+i*s*.17,y-s*.6,s*.1,s*.35)}
 if(kind==='back'){c.beginPath();c.arc(x,y,s*.45,.6,5.7);c.stroke();c.beginPath();c.moveTo(x+s*.38,y-s*.25);c.lineTo(x+s*.5,y-s*.55);c.lineTo(x+s*.15,y-s*.45);c.stroke()}
 c.restore()}
