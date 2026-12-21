// Keepers' fight looks: each Keeper in its arena with its adapting ward rings and its twist. Needs fig2.js, dress.js (rng, G), enemies.js (cinderWarden, brazier, furnaceHall, perilMark).
const PORD=[['Pyre','#FF7A2E'],['Hoarfrost','#96C4FF'],['Volt','#C77DFF'],['Aqua','#245CDC'],['Thrum','#3FE0B0'],['Draw','#6B4FA8'],['Dawnlight','#FFE296']];
function wardRings(c,x,y,r,n,rot=0){c.save();c.globalCompositeOperation='lighter';for(let k=0;k<3;k++){const rr=r*(1+k*.14),seg=Math.max(1,n);for(let i=0;i<seg;i++){const a0=rot*(k%2?-1:1)+i/seg*Math.PI*2,a1=a0+Math.PI*2/seg-.06;c.strokeStyle=crgba(PORD[i][1],.55-k*.12);c.lineWidth=6-k;c.beginPath();c.ellipse(x,y,rr,rr*.32,0,a0,a1);c.stroke()}}c.restore()}
function grad(c,W,H,stops){const g=c.createLinearGradient(0,0,0,H);stops.forEach((s,i)=>g.addColorStop(i/(stops.length-1),s));c.fillStyle=g;c.fillRect(0,0,W,H)}
const PL={pose:'ready',body:'B',garment:'coat',c1:'#655a48',c2:'#d8ccb4',hair:'short',hairC:'#2e2018',skin:'#c98f69',scarf:'#9a5b43'};
function player(c,x,y,k,o={}){drawPerson(c,x,y,k,Object.assign({},PL,o))}
// ---- Rime Bride: an ice bride with a double one beat late
function rimeBride(c,x,y,s,alpha=1){c.save();c.globalAlpha=alpha;c.translate(x,y);c.scale(s,s);
 c.fillStyle='#dcecf8';c.beginPath();c.moveTo(-.9,0);c.quadraticCurveTo(-.5,-1.4,-.25,-2.4);c.lineTo(.25,-2.4);c.quadraticCurveTo(.5,-1.4,.9,0);c.fill();
 c.fillStyle='#b8d4ea';c.beginPath();c.moveTo(.1,0);c.quadraticCurveTo(.4,-1.4,.25,-2.4);c.lineTo(.05,-2.4);c.quadraticCurveTo(.15,-1.2,-.1,0);c.fill();
 c.fillStyle='#eaf4ff';c.beginPath();c.ellipse(0,-2.65,.2,.26,0,0,7);c.fill();
 c.fillStyle='rgba(234,244,255,.55)';c.beginPath();c.moveTo(-.3,-2.85);c.quadraticCurveTo(-1.2,-1.5,-1.4,0);c.lineTo(-.6,0);c.quadraticCurveTo(-.5,-1.6,0,-2.9);c.fill();
 for(let i=0;i<7;i++){c.fillStyle='#ffffff';const a=-Math.PI/2+(i-3)*.28;c.beginPath();c.moveTo(Math.cos(a)*.18,-2.85+Math.sin(a)*.18);c.lineTo(Math.cos(a)*.42,-2.85+Math.sin(a)*.42);c.lineTo(Math.cos(a+.1)*.2,-2.85+Math.sin(a+.1)*.2);c.fill()}
 c.strokeStyle='#eaf4ff';c.lineWidth=.12;c.lineCap='round';c.beginPath();c.moveTo(-.25,-2.1);c.lineTo(-.75,-1.4);c.lineTo(-1.05,-1.9);c.stroke();c.beginPath();c.moveTo(.25,-2.1);c.lineTo(.8,-2.5);c.stroke();
 c.fillStyle='#cfe3ff';c.beginPath();c.moveTo(.8,-2.5);c.lineTo(1.0,-3.4);c.lineTo(.9,-2.45);c.fill();c.restore()}
// ---- Linesman: long copper limbs, six switches
function linesman(c,x,y,s){c.save();c.translate(x,y);c.scale(s,s);const CU='#b87333',CU2='#8a5228',IR='#3a3640';
 const L=(x1,y1,x2,y2,w)=>{c.strokeStyle=CU;c.lineCap='round';c.lineWidth=w;c.beginPath();c.moveTo(x1,y1);c.lineTo(x2,y2);c.stroke();c.strokeStyle=CU2;c.lineWidth=w*.35;c.beginPath();c.moveTo(x1+w*.2,y1);c.lineTo(x2+w*.2,y2);c.stroke()};
 L(-.3,-2.2,-1,-1.1,.16);L(-1,-1.1,-.9,0,.14);L(.3,-2.2,1.1,-1.2,.16);L(1.1,-1.2,1.0,0,.14);
 c.fillStyle=IR;c.beginPath();c.roundRect(-.45,-3.4,.9,1.3,.12);c.fill();c.fillStyle=CU;for(let i=0;i<4;i++)c.fillRect(-.45,-3.2+i*.3,.9,.05);
 L(-.4,-3.2,-1.8,-3.9,.12);L(-1.8,-3.9,-2.6,-3.2,.1);L(.4,-3.2,1.9,-4.2,.12);L(1.9,-4.2,2.7,-3.6,.1);
 c.save();c.globalCompositeOperation='lighter';G(c,-2.6,-3.2,.5,'#C77DFF',.9);G(c,2.7,-3.6,.5,'#C77DFF',.9);c.restore();
 c.fillStyle='#d9c48a';c.beginPath();c.ellipse(0,-3.65,.22,.28,0,0,7);c.fill();c.fillStyle='#1a1418';c.fillRect(-.14,-3.7,.28,.06);c.save();c.globalCompositeOperation='lighter';G(c,0,-3.67,.25,'#F2E6FF',.7);c.restore();c.restore()}
function switchPost(c,x,y,s,on){c.save();c.translate(x,y);c.scale(s,s);c.fillStyle='#3a3640';c.fillRect(-.12,-1.2,.24,1.2);c.fillStyle='#b8903a';c.fillRect(-.2,-1.35,.4,.18);c.strokeStyle='#c8ccd6';c.lineWidth=.06;c.beginPath();c.moveTo(0,-1.3);c.lineTo(on?.25:-.25,-1.65);c.stroke();if(on){c.globalCompositeOperation='lighter';G(c,0,-1.3,.5,'#C77DFF',.8)}c.restore()}
// ---- Drowned Mercy: a huge pale lagoon creature with black sludge veins
function drownedMercy(c,x,y,s){c.save();c.translate(x,y);c.scale(s,s);
 c.fillStyle='#d8e4e0';c.beginPath();c.moveTo(-3.2,0);c.bezierCurveTo(-3,-2.2,-1.4,-3.6,0,-3.4);c.bezierCurveTo(1.6,-3.6,3,-2.2,3.2,0);c.fill();
 c.fillStyle='#b8cac6';c.beginPath();c.moveTo(.4,0);c.bezierCurveTo(1.2,-2,1.6,-3.2,0,-3.4);c.bezierCurveTo(2,-3.4,3,-2.2,3.2,0);c.fill();
 c.strokeStyle='#1a1418';c.lineWidth=.07;[[-1.6,0,-1.2,-1.6,-.4,-2.8],[1.2,0,.8,-1.2,.4,-2.6],[-2.6,0,-2.4,-1,-1.8,-1.8],[2.4,0,2.2,-1,1.8,-1.6]].forEach(v=>{c.beginPath();c.moveTo(v[0],v[1]);c.quadraticCurveTo(v[2],v[3],v[4],v[5]);c.stroke()});
 c.fillStyle='#1a2a30';[[-.6,-2.4],[.6,-2.4]].forEach(([ex,ey])=>{c.beginPath();c.ellipse(ex,ey,.22,.12,0,0,7);c.fill()});c.save();c.globalCompositeOperation='lighter';G(c,-.6,-2.4,.3,'#7fb0ff',.6);G(c,.6,-2.4,.3,'#7fb0ff',.6);c.restore();
 c.fillStyle='#c8d8d4';for(let i=0;i<5;i++){c.beginPath();c.ellipse(-2+i,0,.35,.12,0,0,7);c.fill()}c.restore()}
function basin(c,x,y,s,clean){c.save();c.translate(x,y);c.scale(s,s);c.fillStyle='#9a8e80';c.beginPath();c.ellipse(0,0,.9,.3,0,0,7);c.fill();c.fillStyle=clean?'#3a8ab0':'#1a1418';c.beginPath();c.ellipse(0,-.04,.75,.22,0,0,7);c.fill();if(!clean){c.fillStyle='rgba(106,58,138,.5)';c.beginPath();c.ellipse(.2,-.06,.2,.06,0,0,7);c.fill()}else{c.globalCompositeOperation='lighter';G(c,0,-.05,.6,'#7fb0ff',.4)}c.restore()}
// ---- Bellwright: an iron tree with three bells and green sound rings
function bellwright(c,x,y,s,beat){c.save();c.translate(x,y);c.scale(s,s);const IR='#3a3640',IR2='#55505a';
 c.fillStyle=IR;c.beginPath();c.moveTo(-.5,0);c.lineTo(-.25,-3);c.lineTo(.25,-3);c.lineTo(.5,0);c.fill();c.fillStyle=IR2;c.fillRect(-.1,-3,.2,3);
 c.strokeStyle=IR;c.lineCap='round';[[0,-3,-2,-4.4,.22],[0,-3,2.1,-4.6,.22],[0,-3,0,-5.2,.2],[-2,-4.4,-2.8,-4.1,.12],[2.1,-4.6,2.9,-4.4,.12]].forEach(b=>{c.lineWidth=b[4];c.beginPath();c.moveTo(b[0],b[1]);c.lineTo(b[2],b[3]);c.stroke()});
 [[-2,-4.4],[2.1,-4.6],[0,-5.2]].forEach(([bx,by],i)=>{c.fillStyle='#b8903a';c.beginPath();c.moveTo(bx-.35,by+.9);c.quadraticCurveTo(bx-.3,by+.1,bx,by+.05);c.quadraticCurveTo(bx+.3,by+.1,bx+.35,by+.9);c.fill();c.fillStyle='#8a6a2a';c.fillRect(bx+.05,by+.1,.3,.8);
  if(i===beat){c.save();c.globalCompositeOperation='lighter';for(let k=1;k<4;k++){c.strokeStyle=crgba('#3FE0B0',.7-k*.15);c.lineWidth=.06;c.beginPath();c.arc(bx,by+.5,.4+k*.35,0,7);c.stroke()}c.restore()}});
 for(let i=0;i<6;i++){c.strokeStyle=IR;c.lineWidth=.14;c.beginPath();c.moveTo(-.3+i*.12,0);c.quadraticCurveTo(-1.2+i*.5,.05,-1.5+i*.6,.15);c.stroke()}c.restore()}
// ---- Last Listener: an old Rabbit Folk Listener with candles, no ward
function lastListener(c,x,y,s){c.save();c.translate(x,y);c.scale(s,s);
 c.fillStyle='#6a5a4a';c.beginPath();c.ellipse(0,-.35,.5,.4,0,0,7);c.fill();c.fillStyle='#8a7a68';c.beginPath();c.ellipse(-.05,-.9,.32,.42,0,0,7);c.fill();
 c.fillStyle='#d8c8b0';c.beginPath();c.ellipse(.05,-1.38,.17,.16,0,0,7);c.fill();c.fillStyle='#c0ae94';c.beginPath();c.ellipse(.16,-1.33,.08,.06,0,0,7);c.fill();
 c.fillStyle='#d8c8b0';c.save();c.translate(-.02,-1.5);c.rotate(-.5);c.beginPath();c.ellipse(-.05,-.3,.06,.32,0,0,7);c.fill();c.restore();c.save();c.translate(.06,-1.5);c.rotate(.9);c.beginPath();c.ellipse(.02,-.28,.06,.3,0,0,7);c.fill();c.restore();
 c.fillStyle='#4a3e34';c.beginPath();c.moveTo(-.4,-.8);c.lineTo(.3,-.8);c.lineTo(.5,-.1);c.lineTo(-.6,-.1);c.fill();c.restore()}
function candle(c,x,y,s){c.fillStyle='#e8dcc0';c.fillRect(x-s*.04,y-s*.25,s*.08,s*.25);c.save();c.globalCompositeOperation='lighter';G(c,x,y-s*.3,s*.18,'#ffc46b',.9);c.restore()}
// ---- King's Shadow: Cassius's height, unlit black with a violet haze shell
function kingsShadow(c,x,y,s){c.save();c.translate(x,y);c.scale(s,s);c.save();c.globalCompositeOperation='lighter';G(c,0,-1,1.6,'#6A3A8A',.55);c.restore();
 c.fillStyle='#0c0a10';c.beginPath();c.moveTo(-.25,0);c.lineTo(-.2,-.95);c.lineTo(-.32,-1.6);c.lineTo(-.2,-1.85);c.lineTo(.2,-1.85);c.lineTo(.32,-1.6);c.lineTo(.22,-.95);c.lineTo(.28,0);c.fill();
 c.beginPath();c.ellipse(0,-2.0,.12,.15,0,0,7);c.fill();c.fillStyle='#0c0a10';c.beginPath();c.moveTo(-.28,-1.75);c.lineTo(-.9,-2.3);c.lineTo(-.84,-2.38);c.lineTo(-.2,-1.6);c.fill();
 c.strokeStyle='#18141e';c.lineWidth=.05;c.beginPath();c.moveTo(-.87,-2.34);c.lineTo(-.2,-3.4);c.stroke();c.save();c.globalCompositeOperation='lighter';c.strokeStyle='rgba(106,58,138,.8)';c.lineWidth=.02;c.beginPath();c.moveTo(-.85,-2.3);c.lineTo(-.18,-3.42);c.stroke();c.restore();
 c.strokeStyle='rgba(106,58,138,.7)';c.lineWidth=.025;c.beginPath();c.moveTo(-.28,0);c.lineTo(-.24,-.95);c.lineTo(-.36,-1.6);c.lineTo(-.22,-1.88);c.stroke();c.restore()}
