// Shadow path and Veiled Flame looks v1 (DRAFT).
// Shadow: true black, no toon bands, thin violet rim (Shadow look v1). Veiled Flame: grey knights, a flame behind a veil, Flechette knives.
const SF={blk:'#050307',rim:'#8a5ad0',rimL:'#c8a8ff',vio:'#2a1a36',grey:'#6a6a70',grey2:'#4a4a52',grey3:'#2e2e34',greyL:'#9a9aa2',veil:'#8a8a92',flame:'#e8a050',flameL:'#ffd27a',steel:'#c8ccd6',dawn:'#FFE296',echo:'#fff4d8',hoar:'#96C4FF',smoke:'#7a7a80'};
function sfA(h,a){h=h.replace('#','');const n=parseInt(h,16);return`rgba(${n>>16&255},${n>>8&255},${n&255},${a})`}
function sfR(s){return function(){s=(s*16807)%2147483647;return (s-1)/2147483646}}
function sfGlow(c,x,y,r,col,a,mode='lighter'){c.save();c.globalCompositeOperation=mode;const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,sfA(col,a));g.addColorStop(1,sfA(col,0));c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);c.restore()}
// darkness that eats light (source-over black radial)
function sfDark(c,x,y,r,a){const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,`rgba(5,3,7,${a})`);g.addColorStop(1,'rgba(5,3,7,0)');c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2)}
// the light-mark become a hole: black disc with a violet rim
function sfVoid(c,x,y,r){sfGlow(c,x,y,r*2.2,SF.rim,.35);c.fillStyle=SF.blk;c.beginPath();c.arc(x,y,r,0,7);c.fill();c.strokeStyle=SF.rimL;c.lineWidth=Math.max(1.5,r*.14);c.beginPath();c.arc(x,y,r,0,7);c.stroke()}
// dark wisps hanging at the hands
function sfWisps(c,x,y,k,seed=3){const r=sfR(seed);for(let i=0;i<7;i++){const wx=x+(r()-.5)*k*.25,wy=y+r()*k*.1,len=k*(.15+r()*.25);c.strokeStyle=i%3?sfA('#0a0610',.85):sfA(SF.rim,.7);c.lineWidth=k*.025;c.beginPath();c.moveTo(wx,wy);c.bezierCurveTo(wx+(r()-.5)*k*.2,wy+len*.4,wx+(r()-.5)*k*.2,wy+len*.7,wx+(r()-.5)*k*.1,wy+len);c.stroke()}}
// a shadow on the ground pointing the wrong way: toward the lamp
function sfShadow(c,x,y,len,dir,col='rgba(5,3,7,.75)'){c.save();c.translate(x,y);c.scale(dir,1);c.fillStyle=col;c.beginPath();c.moveTo(-14,0);c.lineTo(len,-len*.06);c.quadraticCurveTo(len+30,-len*.02,len,len*.08);c.lineTo(14,6);c.closePath();c.fill();c.restore()}
// a street lamp
function sfLamp(c,x,y,h,lit=1){c.fillStyle='#1e1a22';c.fillRect(x-4,y-h,8,h);c.fillRect(x-20,y-h,40,7);if(lit){sfGlow(c,x,y-h+20,h*.7,'#ffd27a',.55);c.fillStyle='#ffd27a';c.fillRect(x-8,y-h+8,16,20)}else{c.fillStyle='#2a2630';c.fillRect(x-8,y-h+8,16,20)}}
// the Echo of the First King: a figure of light holding the Dawnlight out in his open palm
function sfEcho(c,x,y,k,light=1){const cv=document.createElement('canvas');cv.width=k*3;cv.height=k*2.4;const q=cv.getContext('2d');drawPerson(q,k*1.5,k*2.3,k,{pose:'idle',body:'A',garment:'robe',c1:'#e8dcc0',c2:'#fff4d8',hair:'short',hairC:'#f4ead4',skin:'#f8ecd8',age:'middle'});
 q.globalCompositeOperation='source-atop';q.fillStyle='rgba(255,244,216,.55)';q.fillRect(0,0,cv.width,cv.height);c.save();c.globalAlpha=.72;c.drawImage(cv,x-k*1.5,y-k*2.3);c.restore();sfGlow(c,x,y-k*.9,k*1.2,SF.echo,.25);
 // the open hand, held out, with the light on the palm
 const hx=x+k*.45,hy=y-k*1.02;c.fillStyle=sfA(SF.echo,.85);c.save();c.translate(x+k*.12,y-k*1.3);c.rotate(.7);c.fillRect(0,-k*.045,k*.43,k*.09);c.restore();c.beginPath();c.ellipse(hx,hy,k*.09,k*.04,0,0,7);c.fill();
 if(light>0){sfGlow(c,hx,hy-k*.1,k*.6*light,SF.dawn,.9*light);c.fillStyle=sfA('#ffffff',.9*light);c.beginPath();c.arc(hx,hy-k*.1,k*.06,0,7);c.fill()}else{sfVoid(c,hx,hy-k*.1,k*.06)}}
// Veiled Flame emblem: a flame behind a horizontal veil
function sfEmblem(c,x,y,s,col=SF.flame,veil=SF.veil){c.save();c.translate(x,y);c.fillStyle=col;c.beginPath();c.moveTo(0,-s);c.quadraticCurveTo(s*.62,-s*.2,s*.42,s*.45);c.quadraticCurveTo(0,s*.8,-s*.42,s*.45);c.quadraticCurveTo(-s*.62,-s*.2,0,-s);c.fill();
 c.fillStyle=veil;c.beginPath();c.moveTo(-s*.75,-s*.08);c.quadraticCurveTo(0,s*.12,s*.75,-s*.08);c.lineTo(s*.75,s*.22);c.quadraticCurveTo(0,s*.42,-s*.75,s*.22);c.closePath();c.fill();
 c.strokeStyle=sfA('#000000',.25);c.lineWidth=Math.max(1,s*.04);for(let i=-2;i<=2;i++){c.beginPath();c.moveTo(i*s*.25,s*.02+Math.abs(i)*-s*.02);c.lineTo(i*s*.25,s*.3-Math.abs(i)*s*.02);c.stroke()}c.restore()}
// a Flechette: a slim throwing knife; marked = its pommel ring glows (the blink target)
function sfKnife(c,x,y,s,ang=0,marked=0){c.save();c.translate(x,y);c.rotate(ang);c.fillStyle=SF.steel;c.beginPath();c.moveTo(0,-s*.06);c.lineTo(s*.7,0);c.lineTo(0,s*.06);c.fill();c.fillStyle=SF.grey3;c.fillRect(-s*.28,-s*.035,s*.28,s*.07);c.strokeStyle=marked?SF.hoar:SF.greyL;c.lineWidth=Math.max(1.5,s*.03);c.beginPath();c.arc(-s*.34,0,s*.07,0,7);c.stroke();c.restore();if(marked)sfGlow(c,x-Math.cos(ang)*s*.34,y-Math.sin(ang)*s*.34,s*.4,SF.hoar,.6)}
// a Veiled Flame knight: grey coat and hood, a grey veil over the lower face, the emblem at the breast, knives at the chest
const SFK={knight:{c1:'#4a4a52',c2:'#6a6a70',hairC:'#2e2018',skin:'#c08a68'},ysra:{c1:'#3e4650',c2:'#8a9aac',hairC:'#d8d4cc',skin:'#e0b494',body:'B',age:'middle',lining:'#96C4FF'},orren:{c1:'#3a3834',c2:'#5a5650',hairC:'#2a2420',skin:'#b07a58',age:'middle'},wren:{c1:'#5a5048',c2:'#7a6e60',hairC:'#6a5a4a',skin:'#d8a880',age:'elder',garment:'robe'},hesk:{c1:'#3a3a3e',c2:'#5a5048',hairC:'#1e1a18',skin:'#9a6a4a',build:1.2},nell:{c1:'#6a4a3a',c2:'#c8b890',hairC:'#8a4a2a',skin:'#e8b890',body:'B',age:'teen',plain:true}};
function sfKnight(c,x,y,k,id='knight',o={}){const K=SFK[id];drawPerson(c,x,y,k,Object.assign({pose:o.pose||'idle',body:K.body||'A',garment:K.garment||'coat',c1:K.c1,c2:K.c2,hair:'short',hairC:K.hairC,skin:K.skin,age:K.age||'adult',build:K.build,lining:K.lining},o.fig||{}));
 if(K.plain)return;const H=(K.age==='teen'?1.58:K.age==='elder'?1.72:1.79)*k*(K.body==='B'?.95:1);
 // veil over the lower face
 c.fillStyle=sfA(SF.veil,.95);c.beginPath();c.moveTo(x-k*.085,y-H*.905);c.lineTo(x+k*.085,y-H*.905);c.lineTo(x+k*.07,y-H*.83);c.quadraticCurveTo(x,y-H*.8,x-k*.07,y-H*.83);c.closePath();c.fill();
 // emblem at the breast and a knife bandolier
 sfEmblem(c,x-k*.06,y-H*.66,k*.05);c.strokeStyle=SF.grey3;c.lineWidth=k*.025;c.beginPath();c.moveTo(x-k*.14,y-H*.76);c.lineTo(x+k*.14,y-H*.52);c.stroke();for(let i=0;i<3;i++){c.fillStyle=SF.steel;c.fillRect(x-k*.06+i*k*.06,y-H*.7+i*k*.04,k*.018,k*.07)}
 if(id==='orren'){sfGlow(c,x+k*.2,y-H*.48,k*.12,SF.rim,.8);c.fillStyle=SF.rimL;c.beginPath();c.arc(x+k*.2,y-H*.48,k*.02,0,7);c.fill()}
 if(id==='ysra'){sfGlow(c,x-k*.25,y-H*.5,k*.22,SF.hoar,.45)}
 if(id==='wren'){c.fillStyle='#e8dcc4';c.fillRect(x+k*.12,y-H*.58,k*.12,k*.15)}}
// a blink: the knight comes apart as grey smoke and sparks, and gathers at the marked knife
function sfBlink(c,x,y,k,phase,seed=5){const r=sfR(seed);const n=40;for(let i=0;i<n;i++){const px=x+(r()-.5)*k*.6*(1+phase),py=y-r()*k*1.8,sz=k*(.02+r()*.04)*(1-phase*.5);c.fillStyle=i%4?sfA(SF.smoke,.6*(1-phase*.4)):sfA(SF.hoar,.9);c.beginPath();c.arc(px,py,sz,0,7);c.fill()}}
