// Volt labyrinth (Stormheart) environment kit v1 (DRAFT). Open highland under a thunderhead that never moves.
// Needs dress.js (rng, G) and hoarfrost_kit.js (bands, voltArc, hfa, wardRing1). Toon bands, no outlines.
const VL={sky1:'#14162a',sky2:'#22243a',sky3:'#3a3a56',cloud:'#2e2c44',cloudL:'#4a4866',grass:'#5a6a4a',grassD:'#3e4a36',grassL:'#7a8a5e',rock:'#6e6a66',rockD:'#4a4744',rockL:'#8e8a84',
 cu:'#b8703a',cuL:'#e0a060',cuD:'#7a4426',verd:'#5aa08a',iron:'#4a4c54',ironL:'#6a6c76',brass:'#b8903a',glass:'#cfe4e0',water:'#2c4a66',waterL:'#4a6e8e',volt:'#C77DFF',voltL:'#F2E6FF',aqua:'#245CDC',pyre:'#E0442A',gold:'#e8b850'};
function stormSky(c,x,y,w,h,seed=1){bands(c,x,y,w,h,[VL.sky1,VL.sky2,VL.sky3]);const R=rng(seed);c.save();c.beginPath();c.rect(x,y,w,h);c.clip();
 for(let i=0;i<14;i++){c.fillStyle=i%2?VL.cloud:VL.cloudL;c.beginPath();c.ellipse(x+R()*w,y+R()*h*.35,120+R()*220,30+R()*40,0,0,7);c.fill()}c.restore()}
function highland(c,x,y,w,h,seed=2){bands(c,x,y,w,h,[VL.grassL,VL.grass,VL.grassD]);const R=rng(seed);c.strokeStyle=hfa(VL.grassD,.8);c.lineWidth=2;for(let i=0;i<w/8;i++){const gx=x+R()*w,gy=y+4+R()*h*.4;c.beginPath();c.moveTo(gx,gy);c.lineTo(gx+(R()-.5)*6,gy-6-R()*8);c.stroke()}}
function rockBlock(c,x,y,w,h,seed=3){const R=rng(seed);c.fillStyle=VL.rock;c.beginPath();c.moveTo(x,y+h);c.lineTo(x+w*.05,y+h*.2);c.lineTo(x+w*.4,y);c.lineTo(x+w*.8,y+h*.1);c.lineTo(x+w,y+h);c.fill();c.fillStyle=VL.rockL;c.beginPath();c.moveTo(x+w*.05,y+h*.2);c.lineTo(x+w*.4,y);c.lineTo(x+w*.45,y+h*.5);c.lineTo(x+w*.1,y+h*.6);c.fill();c.fillStyle=VL.rockD;c.fillRect(x+w*.02,y+h*.8,w*.96,h*.2);
 c.fillStyle=hfa(VL.verd,.5);for(let i=0;i<4;i++)c.fillRect(x+R()*w*.8,y+h*(.3+R()*.4),w*.1,3)}
// copper root-wire: lit 0 cold, 1 carrying, phase moves the pulse
function rootWire(c,pts,k,lit=0,seed=4,broken=-1){const R=rng(seed);for(let i=1;i<pts.length;i++){if(i===broken)continue;const[a,b]=pts[i-1],[d,e]=pts[i];
  c.strokeStyle=VL.cuD;c.lineWidth=k*.12;c.lineCap='round';c.beginPath();c.moveTo(a,b);c.quadraticCurveTo((a+d)/2,(b+e)/2+k*.08,d,e);c.stroke();c.strokeStyle=VL.cu;c.lineWidth=k*.06;c.stroke();c.strokeStyle=hfa(VL.verd,.7);c.lineWidth=k*.03;c.setLineDash([k*.1,k*.3]);c.stroke();c.setLineDash([]);
  if(lit){voltArc(c,[[a,b-2],[d,e-2]],seed+i,.7*lit)}}
 if(broken>0){const[a,b]=pts[broken-1],[d,e]=pts[broken];c.fillStyle=VL.cuL;[[a,b],[d,e]].forEach(([x,y])=>{c.beginPath();c.arc(x,y,k*.07,0,7);c.fill()})}}
function pylon(c,x,y,k,h=20,lit=0,seed=5){// iron lattice tower, early 1900s, glass insulators, copper crown
 const w=h*.18*k,top=y-h*k;c.strokeStyle=VL.iron;c.lineWidth=Math.max(2,k*.18);c.beginPath();c.moveTo(x-w,y);c.lineTo(x-w*.18,top);c.moveTo(x+w,y);c.lineTo(x+w*.18,top);c.stroke();
 c.lineWidth=Math.max(1,k*.08);c.strokeStyle=VL.ironL;const n=Math.round(h/2.2);for(let i=0;i<n;i++){const t0=i/n,t1=(i+1)/n,w0=w*(1-t0*.82),w1=w*(1-t1*.82),y0=y-h*k*t0,y1=y-h*k*t1;c.beginPath();c.moveTo(x-w0,y0);c.lineTo(x+w1,y1);c.moveTo(x+w0,y0);c.lineTo(x-w1,y1);c.moveTo(x-w1,y1);c.lineTo(x+w1,y1);c.stroke()}
 // cross arm and insulators
 c.fillStyle=VL.iron;c.fillRect(x-w*.9,top+h*k*.08,w*1.8,k*.3);[-1,1].forEach(s=>{for(let j=0;j<3;j++){c.fillStyle=VL.glass;c.beginPath();c.ellipse(x+s*w*.8,top+h*k*.08+k*.35+j*k*.22,k*.22,k*.09,0,0,7);c.fill()}});
 c.fillStyle=lit?VL.cuL:VL.cuD;c.beginPath();c.arc(x,top-k*.4,k*.55,0,7);c.fill();c.fillStyle=lit?VL.voltL:VL.cu;c.beginPath();c.arc(x-k*.15,top-k*.55,k*.2,0,7);c.fill();
 if(lit){c.save();c.globalCompositeOperation='lighter';G(c,x,top-k*.4,k*4*lit,VL.volt,.55*lit);c.restore();if(lit>.6)for(let i=0;i<3;i++)voltArc(c,[[x,top-k*.4],[x+(i-1)*k*2,top+k*(1+i)]],seed+i,.6)}}
function switchStone(c,x,y,k,state='open',num=0){// a knife switch on a waist-high stone. state: open|closed|live|held|order
 c.fillStyle=VL.rock;c.beginPath();c.moveTo(x-k*.5,y);c.lineTo(x-k*.4,y-k*1);c.lineTo(x+k*.4,y-k*1.05);c.lineTo(x+k*.5,y);c.fill();c.fillStyle=VL.rockL;c.fillRect(x-k*.4,y-k*1.05,k*.25,k*1.05);
 c.fillStyle=VL.iron;c.fillRect(x-k*.35,y-k*1.15,k*.7,k*.12);c.fillStyle=VL.glass;c.fillRect(x-k*.3,y-k*1.25,k*.12,k*.1);c.fillRect(x+k*.18,y-k*1.25,k*.12,k*.1);
 c.save();c.translate(x-k*.24,y-k*1.22);const ang=state==='open'?-1.1:0;c.rotate(ang);c.fillStyle=state==='open'?VL.cuD:VL.cuL;c.fillRect(0,-k*.04,k*.5,k*.08);c.fillStyle='#2a2228';c.fillRect(k*.42,-k*.18,k*.07,k*.2);c.restore();
 if(state==='live'||state==='held'){c.save();c.globalCompositeOperation='lighter';G(c,x,y-k*1.2,k*1.1,VL.volt,.6);c.restore();voltArc(c,[[x-k*.2,y-k*1.22],[x+k*.25,y-k*1.22]],num+7,.8)}
 if(state==='held'){c.strokeStyle=VL.volt;c.lineWidth=3;c.setLineDash([6,5]);c.beginPath();c.arc(x,y-k*.5,k*.8,0,7);c.stroke();c.setLineDash([])}
 if(state==='order'){c.save();c.globalCompositeOperation='lighter';G(c,x,y-k*1.2,k*.9,VL.gold,.6);c.restore()}
 if(num){c.fillStyle=state==='order'?VL.gold:'rgba(240,236,228,.85)';c.font=`700 ${Math.round(k*.35)}px "Source Sans 3",sans-serif`;c.textAlign='center';c.fillText(num,x,y-k*.4)}}
function strikeSpot(c,x,y,k,phase=0,seed=6){// 0 idle, 1 glow half a beat early, 2 strike, 3 scorched
 c.fillStyle=VL.rockD;c.beginPath();c.ellipse(x,y,k*1.1,k*.28,0,0,7);c.fill();c.strokeStyle=hfa(VL.voltL,.5);c.lineWidth=2;for(let i=0;i<6;i++){const a=i/6*Math.PI*2;c.beginPath();c.moveTo(x+Math.cos(a)*k*.3,y+Math.sin(a)*k*.08);c.lineTo(x+Math.cos(a)*k*.95,y+Math.sin(a)*k*.24);c.stroke()}
 if(phase===1){c.save();c.globalCompositeOperation='lighter';c.fillStyle=hfa(VL.volt,.45);c.beginPath();c.ellipse(x,y,k*1.1,k*.28,0,0,7);c.fill();G(c,x,y,k*1.6,VL.volt,.4);c.restore();c.strokeStyle=hfa(VL.voltL,.6);c.lineWidth=2;c.setLineDash([8,8]);c.beginPath();c.moveTo(x,y);c.lineTo(x,y-k*6);c.stroke();c.setLineDash([])}
 if(phase===2){const R=rng(seed);const pts=[[x+(R()-.5)*k,y-k*9]];for(let i=1;i<6;i++)pts.push([x+(R()-.5)*k*1.2,y-k*9+k*9*i/5]);pts.push([x,y]);voltArc(c,pts,seed,1);c.save();c.globalCompositeOperation='lighter';G(c,x,y,k*2.4,VL.voltL,.8);c.restore()}
 if(phase===3){c.fillStyle='#1a1418';c.beginPath();c.ellipse(x,y,k*.7,k*.18,0,0,7);c.fill();c.fillStyle='rgba(200,190,200,.4)';for(let i=0;i<4;i++){c.beginPath();c.ellipse(x+(i-1.5)*k*.3,y-k*(.4+i*.3),k*.25,k*.12,0,0,7);c.fill()}}}
function copperArch(c,x,y,k,open=0){const w=k*3.4,h=k*4.6;c.strokeStyle=VL.cuD;c.lineWidth=k*.5;c.beginPath();c.moveTo(x-w/2,y);c.lineTo(x-w/2,y-h+w/2);c.arc(x,y-h+w/2,w/2,Math.PI,0);c.lineTo(x+w/2,y);c.stroke();c.strokeStyle=VL.cu;c.lineWidth=k*.25;c.stroke();
 for(let i=0;i<5;i++){c.fillStyle=VL.glass;c.beginPath();c.ellipse(x-w/2,y-h*.15-i*h*.14,k*.3,k*.1,0,0,7);c.fill();c.beginPath();c.ellipse(x+w/2,y-h*.15-i*h*.14,k*.3,k*.1,0,0,7);c.fill()}
 if(!open){c.strokeStyle=VL.iron;c.lineWidth=k*.12;for(let i=1;i<6;i++){c.beginPath();c.moveTo(x-w/2+w*i/6,y);c.lineTo(x-w/2+w*i/6,y-h+w/2-(i===3?w*.5:Math.sqrt(Math.max(0,(w/2)**2-(w*i/6-w/2)**2))*.98)+(i===3?0:0));c.stroke()}}
 else{c.save();c.globalCompositeOperation='lighter';G(c,x,y-h*.4,w*.7,VL.volt,.35);c.restore()}}
function pool(c,x,y,rx,ry,state='water'){// water | shocked | frozen
 c.fillStyle=state==='frozen'?'#d8ecf8':VL.water;c.beginPath();c.ellipse(x,y,rx,ry,0,0,7);c.fill();c.fillStyle=state==='frozen'?'#f2f8fc':VL.waterL;c.beginPath();c.ellipse(x-rx*.15,y-ry*.2,rx*.6,ry*.4,0,0,7);c.fill();
 if(state==='shocked'){c.save();c.globalCompositeOperation='lighter';c.fillStyle=hfa(VL.volt,.35);c.beginPath();c.ellipse(x,y,rx,ry,0,0,7);c.fill();c.restore();for(let i=0;i<6;i++){const a=i/6*6.28;voltArc(c,[[x,y],[x+Math.cos(a)*rx*.9,y+Math.sin(a)*ry*.9]],30+i,.8)}}
 if(state==='frozen'){c.strokeStyle='#96C4FF';c.lineWidth=2;for(let i=0;i<5;i++){c.beginPath();c.moveTo(x-rx*.7+i*rx*.35,y-ry*.5);c.lineTo(x-rx*.6+i*rx*.3,y+ry*.5);c.stroke()}}}
function insulatorStack(c,x,y,k,state='whole'){c.fillStyle=VL.iron;c.fillRect(x-k*.08,y-k*1.6,k*.16,k*1.6);
 if(state!=='shattered')for(let i=0;i<4;i++){if(state==='cracked'&&i===1){c.fillStyle='#9ab0ac';c.beginPath();c.moveTo(x-k*.3,y-k*(1.2-i*.25));c.lineTo(x+k*.05,y-k*(1.3-i*.25));c.lineTo(x-k*.1,y-k*(1.1-i*.25));c.fill();continue}c.fillStyle=VL.glass;c.beginPath();c.ellipse(x,y-k*(1.4-i*.28),k*.32,k*.11,0,0,7);c.fill();c.fillStyle='#a8c8c2';c.fillRect(x-k*.3,y-k*(1.4-i*.28),k*.6,k*.05)}
 else{for(let i=0;i<10;i++){c.fillStyle=i%2?VL.glass:'#a8c8c2';c.beginPath();c.moveTo(x-k*.6+i*k*.12,y);c.lineTo(x-k*.55+i*k*.12,y-k*.1);c.lineTo(x-k*.5+i*k*.12,y);c.fill()}}
 c.strokeStyle=VL.cu;c.lineWidth=k*.05;c.beginPath();c.moveTo(x,y-k*1.5);c.lineTo(x+k*.8,y-k*(state==='shattered'?.1:1.45));c.stroke();if(state==='shattered')voltArc(c,[[x+k*.8,y-k*.1],[x+k*1.1,y-k*.05]],44,.8)}
function chargeJar(c,x,y,k,state='whole'){// a big Leyden jar of the Inheritance: glass, foil band, brass knob
 if(state==='shattered'){for(let i=0;i<9;i++){c.fillStyle=i%2?VL.glass:VL.brass;c.beginPath();c.moveTo(x-k*.5+i*k*.12,y);c.lineTo(x-k*.45+i*k*.12,y-k*.12);c.lineTo(x-k*.38+i*k*.12,y);c.fill()}c.save();c.globalCompositeOperation='lighter';G(c,x,y-k*.4,k*1.6,VL.volt,.6);c.restore();for(let i=0;i<5;i++)voltArc(c,[[x,y-k*.2],[x+(i-2)*k*.5,y-k*(.8+(i%2)*.4)]],50+i,.8);return}
 c.fillStyle=hfa(VL.glass,.75);c.fillRect(x-k*.35,y-k*1,k*.7,k*1);c.fillStyle='#9a9ca4';c.fillRect(x-k*.35,y-k*.55,k*.7,k*.55);c.fillStyle=VL.brass;c.fillRect(x-k*.04,y-k*1.4,k*.08,k*.4);c.beginPath();c.arc(x,y-k*1.45,k*.1,0,7);c.fill();
 c.save();c.globalCompositeOperation='lighter';G(c,x,y-k*.7,k*.6,VL.volt,state==='cracked'?.6:.3);c.restore();
 if(state==='cracked'){c.strokeStyle='#2a2830';c.lineWidth=2;c.beginPath();c.moveTo(x-k*.1,y-k*.95);c.lineTo(x+k*.05,y-k*.7);c.lineTo(x-k*.05,y-k*.55);c.stroke();voltArc(c,[[x,y-k*1.45],[x+k*.4,y-k*1.1]],52,.7)}}
