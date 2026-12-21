// Hoarfrost labyrinth environment kit v1 (DRAFT). 2D stand-ins for the 3D modular set.
// Toon bands, no outlines. Only warm light: the lantern and Pyre.
const HF={iceL:'#e4f2fc',iceM:'#a9cfee',iceD:'#5f8fc0',iceX:'#2e4d7a',snow:'#f2f6fa',snowS:'#c9d8e6',stoneL:'#cfcac2',stoneM:'#a8a39c',stoneD:'#76726e',
 rime:'#EAF4FF',frost:'#96C4FF',vein:'#7fd2ff',water:'#3c6e9a',waterL:'#6c9cc4',lamp:'#ffb45a',lampC:'#ffe0a0',pyre:'#E0442A',pyreL:'#FF7A2E',volt:'#C77DFF',voltL:'#F2E6FF',aqua:'#245CDC',brass:'#b8903a',night:'#121a2c'};
function hfa(h,a){h=h.replace('#','');const n=parseInt(h,16);return`rgba(${n>>16&255},${n>>8&255},${n&255},${a})`}
// banded vertical fill
function bands(c,x,y,w,h,cols){const n=cols.length;cols.forEach((col,i)=>{c.fillStyle=col;c.fillRect(x,y+h*i/n,w,h/n+1)})}
function iceBlock(c,x,y,w,h,seed=1,o={}){const R=rng(seed);c.save();c.beginPath();c.rect(x,y,w,h);c.clip();
 bands(c,x,y,w,h,o.cols||[HF.iceL,HF.iceM,HF.iceD]);
 // fracture planes: lighter facets
 for(let i=0;i<Math.max(3,w/40);i++){const fx=x+R()*w,fy=y+R()*h;c.fillStyle=hfa('#ffffff',.18+R()*.15);c.beginPath();c.moveTo(fx,fy);c.lineTo(fx+20+R()*50,fy+R()*30);c.lineTo(fx+R()*30,fy+40+R()*70);c.fill()}
 // trapped bubbles
 c.fillStyle='rgba(255,255,255,.55)';for(let i=0;i<w*h/2500;i++){c.beginPath();c.arc(x+R()*w,y+R()*h,1+R()*2.5,0,7);c.fill()}
 if(o.thin){c.fillStyle=hfa(HF.night,o.thin);c.fillRect(x,y,w,h)}
 c.restore()}
function stoneBlock(c,x,y,w,h,seed=2,k=50){const R=rng(seed);c.save();c.beginPath();c.rect(x,y,w,h);c.clip();c.fillStyle=HF.stoneM;c.fillRect(x,y,w,h);
 const bh=k*.6;for(let r=0;r*bh<h;r++){const off=(r%2)*k*.5;for(let q=-1;q*k<w+k;q++){const bx=x+q*k*1.1+off,by=y+r*bh;c.fillStyle=[HF.stoneL,HF.stoneM,'#bcb7b0'][Math.floor(R()*3)];c.fillRect(bx+2,by+2,k*1.1-4,bh*.55);c.fillStyle=HF.stoneD;c.fillRect(bx+2,by+bh*.55+2,k*1.1-4,bh*.45-4)}}
 c.restore()}
function snowCap(c,x,y,w,d=14,seed=3){const R=rng(seed);c.fillStyle=HF.snow;c.beginPath();c.moveTo(x,y+d*.3);for(let i=0;i<=12;i++){c.lineTo(x+w*i/12,y-d*(.4+R()*.6))}c.lineTo(x+w,y+d*.3);c.closePath();c.fill();c.fillStyle=HF.snowS;c.fillRect(x,y,w,d*.35)}
function frostRim(c,x,y,w,seed=4){const R=rng(seed);c.fillStyle=HF.rime;for(let i=0;i<w/6;i++){const fx=x+R()*w;c.beginPath();c.moveTo(fx-3,y);c.lineTo(fx,y+4+R()*14);c.lineTo(fx+3,y);c.fill()}}
function lantern(c,x,y,k,lit=1){c.save();c.fillStyle='#3a3640';c.fillRect(x-k*.08,y-k*.32,k*.16,k*.32);c.fillStyle=lit?HF.lampC:'#6a6458';c.fillRect(x-k*.06,y-k*.28,k*.12,k*.22);c.fillStyle=HF.brass;c.fillRect(x-k*.1,y-k*.36,k*.2,k*.05);c.beginPath();c.arc(x,y-k*.4,k*.05,Math.PI,0);c.strokeStyle=HF.brass;c.lineWidth=2;c.stroke();
 if(lit){c.globalCompositeOperation='lighter';G(c,x,y-k*.18,k*1.6,HF.lamp,.55*lit);G(c,x,y-k*.18,k*.4,HF.lampC,.8*lit)}c.restore()}
function veinLine(c,x,y,len,k,state=0,seed=5){// state 0 dormant,1 ledge,2 fading
 const R=rng(seed);c.save();c.strokeStyle=state?HF.rime:hfa(HF.vein,.85);c.lineWidth=3;c.beginPath();c.moveTo(x,y);for(let i=1;i<=8;i++)c.lineTo(x+len*i/8,y+(R()-.5)*k*.25);c.stroke();
 for(let i=0;i<4;i++){const bx=x+R()*len;c.beginPath();c.moveTo(bx,y);c.lineTo(bx+(R()-.5)*k*.4,y-k*.3-R()*k*.4);c.stroke()}
 c.globalCompositeOperation='lighter';G(c,x+len/2,y,len*.6,HF.vein,state===2?.15:.35);c.restore();
 if(state){const a=state===2?.45:1;c.save();c.globalAlpha=a;iceBlock(c,x-k*.1,y-k*.12,len+k*.2,k*.3,seed+9);c.fillStyle=HF.snow;c.fillRect(x-k*.1,y-k*.12,len+k*.2,k*.06);
  for(let i=0;i<6;i++){c.fillStyle=HF.iceM;c.beginPath();c.moveTo(x+len*i/6,y+k*.18);c.lineTo(x+len*i/6+k*.08,y+k*.18+k*(.2+((i*7)%3)*.1));c.lineTo(x+len*i/6+k*.16,y+k*.18);c.fill()}c.restore()}}
// player ice bridge segment, life 1..0
function bridgeSeg(c,x,y,len,k,life=1,warm=0,seed=6){const R=rng(seed);c.save();c.globalAlpha=Math.max(.15,Math.min(1,.3+life));
 const th=k*.35*(.4+.6*life);iceBlock(c,x,y,len,th,seed,{cols:[HF.rime,HF.iceL,HF.iceM],thin:life<.4?.2:0});
 c.fillStyle=HF.snow;c.fillRect(x,y,len,k*.05);
 // underside shards
 for(let i=0;i<len/(k*.3);i++){const sx=x+i*k*.3+R()*k*.1,sl=k*(.15+R()*.35)*life;c.fillStyle=HF.iceM;c.beginPath();c.moveTo(sx,y+th);c.lineTo(sx+k*.07,y+th+sl);c.lineTo(sx+k*.14,y+th);c.fill()}
 if(life<.55){c.strokeStyle='rgba(30,50,90,.75)';c.lineWidth=2;for(let i=0;i<(life<.25?7:3);i++){let px=x+R()*len,py=y;c.beginPath();c.moveTo(px,py);for(let j=0;j<4;j++){px+=(R()-.5)*k*.3;py+=th/4;c.lineTo(px,py)}c.stroke()}}
 if(life<.25){c.fillStyle=hfa(HF.waterL,.8);for(let i=0;i<8;i++){const dx=x+R()*len;c.beginPath();c.ellipse(dx,y+th+k*.2+R()*k*.5,2.5,5,0,0,7);c.fill()}}
 if(warm){c.globalCompositeOperation='lighter';G(c,x+len/2,y+th+k*.8,len*.6,HF.pyreL,.25)}
 c.restore()}
function statue(c,x,y,k,state='idle',seed=7){// hooded weeper of frosted stone, 2.4 m
 c.save();const h=k*2.4;
 if(state==='moving'){c.fillStyle='rgba(200,210,220,.5)';for(let i=0;i<10;i++){c.beginPath();c.arc(x-k*.6+i*k*.13,y-4-(i%3)*4,4+(i%4),0,7);c.fill()}}
 c.fillStyle=HF.stoneD;c.fillRect(x-k*.5,y-k*.2,k,k*.2);// plinth
 c.fillStyle=HF.stoneM;c.beginPath();c.moveTo(x-k*.42,y-k*.2);c.quadraticCurveTo(x-k*.5,y-h*.55,x-k*.2,y-h*.82);c.quadraticCurveTo(x,y-h*.98,x+k*.2,y-h*.82);c.quadraticCurveTo(x+k*.5,y-h*.55,x+k*.42,y-k*.2);c.fill();
 c.fillStyle=HF.stoneL;c.beginPath();c.moveTo(x-k*.42,y-k*.2);c.quadraticCurveTo(x-k*.5,y-h*.55,x-k*.2,y-h*.82);c.quadraticCurveTo(x-k*.05,y-h*.9,x-k*.05,y-h*.7);c.lineTo(x-k*.1,y-k*.2);c.fill();
 // hood opening and hands over face
 c.fillStyle='#3a3a44';c.beginPath();c.ellipse(x,y-h*.76,k*.13,k*.17,0,0,7);c.fill();c.fillStyle=HF.stoneL;c.beginPath();c.ellipse(x,y-h*.73,k*.11,k*.08,0,0,7);c.fill();
 snowCap(c,x-k*.25,y-h*.86,k*.5,k*.12,seed);frostRim(c,x-k*.4,y-h*.45,k*.8,seed);
 if(state==='moving'){// head turned: eye glints
  c.fillStyle=HF.frost;c.fillRect(x-k*.07,y-h*.78,k*.04,k*.02);c.fillRect(x+k*.03,y-h*.78,k*.04,k*.02);c.strokeStyle='rgba(255,255,255,.5)';c.lineWidth=3;for(let i=0;i<3;i++){c.beginPath();c.moveTo(x-k*.7-i*k*.18,y-h*.6+i*12);c.lineTo(x-k*.55-i*k*.18,y-h*.6+i*12);c.stroke()}}
 if(state==='held'){c.globalAlpha=.7;iceBlock(c,x-k*.6,y-h*1.02,k*1.2,h*1.02,seed+3,{cols:[hfa(HF.rime,.5),hfa(HF.iceL,.45),hfa(HF.iceM,.4)]});c.globalAlpha=1;
  c.strokeStyle=HF.frost;c.lineWidth=6;c.beginPath();c.arc(x,y-h-k*.35,k*.22,-Math.PI/2,-Math.PI/2+Math.PI*2*.62);c.stroke();c.strokeStyle='rgba(150,196,255,.3)';c.beginPath();c.arc(x,y-h-k*.35,k*.22,0,7);c.stroke()}
 c.restore()}
function frozenDoor(c,x,y,k,melt=0,seed=8){// 3 m wide arch in stone, ice plug melts top-down under Pyre
 const w=k*3,h=k*3.6;stoneBlock(c,x-w/2-k*.6,y-h-k*.6,w+k*1.2,h+k*.6,seed,k*.8);c.fillStyle='#1c2438';c.beginPath();c.moveTo(x-w/2,y);c.lineTo(x-w/2,y-h+w/2);c.arc(x,y-h+w/2,w/2,Math.PI,0);c.lineTo(x+w/2,y);c.fill();
 if(melt<1){c.save();c.beginPath();c.moveTo(x-w/2,y);c.lineTo(x-w/2,y-h+w/2);c.arc(x,y-h+w/2,w/2,Math.PI,0);c.lineTo(x+w/2,y);c.clip();const top=y-h+(h)*melt;iceBlock(c,x-w/2,top,w,y-top,seed,{cols:[HF.iceL,HF.iceM,HF.iceD,HF.iceX]});
  if(melt>0){c.fillStyle=hfa(HF.waterL,.85);for(let i=0;i<9;i++){const dx=x-w/2+w*(i+.5)/9;c.beginPath();c.moveTo(dx-4,top);c.quadraticCurveTo(dx,top+k*(.2+(i%3)*.15),dx+4,top);c.fill()}c.globalCompositeOperation='lighter';G(c,x,top,w*.55,HF.pyreL,.5)}c.restore()}
 if(melt>=1){c.fillStyle=hfa(HF.water,.8);c.beginPath();c.ellipse(x,y,w*.6,k*.15,0,0,7);c.fill()}
 frostRim(c,x-w/2-k*.6,y-h-k*.6,w+k*1.2,seed)}
function icicles(c,x,y,w,k,state='whole',seed=9){const R=rng(seed);c.save();const n=Math.round(w/(k*.22));
 for(let i=0;i<n;i++){const ix=x+i*w/n,l=k*(.6+R()*1.4);if(state==='shattered'&&R()<.8)continue;const L=state==='cracked'&&i%3===1?l*.5:l;c.fillStyle=i%2?HF.iceL:HF.iceM;c.beginPath();c.moveTo(ix,y);c.lineTo(ix+w/n/2,y+L);c.lineTo(ix+w/n,y);c.fill();
  if(state==='cracked'&&i%3===1){c.fillStyle=HF.iceM;c.save();c.translate(ix,y+l*.9);c.rotate(.6);c.beginPath();c.moveTo(0,0);c.lineTo(w/n/2,l*.4);c.lineTo(w/n,0);c.fill();c.restore()}}
 if(state==='shattered'){for(let i=0;i<22;i++){c.fillStyle=i%2?HF.iceL:HF.iceM;const sx=x+R()*w,sy=y+k*1.9+R()*k*.25;c.beginPath();c.moveTo(sx,sy);c.lineTo(sx+6+R()*10,sy-4-R()*8);c.lineTo(sx+12+R()*10,sy);c.fill()}}
 c.fillStyle=HF.iceD;c.fillRect(x,y-6,w,6);c.restore()}
function voltArc(c,pts,seed=10,a=1){const R=rng(seed);c.save();c.globalCompositeOperation='lighter';[[HF.volt,9,.35],[HF.volt,4,.8],[HF.voltL,2,1]].forEach(([col,lw,al])=>{c.strokeStyle=hfa(col,al*a);c.lineWidth=lw;c.beginPath();c.moveTo(pts[0][0],pts[0][1]);for(let i=1;i<pts.length;i++){const [x0,y0]=pts[i-1],[x1,y1]=pts[i];for(let j=1;j<=5;j++){c.lineTo(x0+(x1-x0)*j/5+(j<5?(R()-.5)*14:0),y0+(y1-y0)*j/5+(j<5?(R()-.5)*14:0))}}c.stroke()});c.restore()}
function slowSnow(c,W,H,seed=11,n=160){const R=rng(seed);c.fillStyle='rgba(255,255,255,.7)';for(let i=0;i<n;i++){c.beginPath();c.arc(R()*W,R()*H,1+R()*2.2,0,7);c.fill()}}
function chasmBack(c,W,H){bands(c,0,0,W,H,['#0e1424','#16213a','#1e3050','#2a4468']);c.fillStyle='rgba(150,196,255,.08)';for(let i=0;i<9;i++){c.beginPath();c.moveTo(i*W/8-60,0);c.lineTo(i*W/8+40,H);c.lineTo(i*W/8+120,H);c.lineTo(i*W/8,0);c.fill()}}
function wardRing1(c,x,y,r,col,rot=0){c.save();c.globalCompositeOperation='lighter';for(let k=0;k<3;k++){c.strokeStyle=hfa(col,.6-k*.15);c.lineWidth=6-k;c.setLineDash([60-k*10,14]);c.lineDashOffset=rot*100*(k%2?-1:1);c.beginPath();c.ellipse(x,y,r*(1+k*.14),r*(1+k*.14)*.32,0,0,7);c.stroke()}c.setLineDash([]);c.restore()}
function mirrorFloor(c,x,y,w,h){c.save();c.beginPath();c.rect(x,y,w,h);c.clip();bands(c,x,y,w,h,['#9ab8d4','#c4dcee','#dcecf8']);c.strokeStyle='rgba(255,255,255,.5)';c.lineWidth=2;for(let i=0;i<14;i++){c.beginPath();c.moveTo(x+i*w/12-80,y+h);c.lineTo(x+i*w/12+120,y);c.stroke()}c.restore()}
