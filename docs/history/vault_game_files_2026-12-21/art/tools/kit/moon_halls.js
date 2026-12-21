// False moon: the opening halls kit v1 (DRAFT). Rooms 1-5 of Level design: the false moon v1 (sc_5_04, sc_5_02).
// Rule: nothing in the halls says "moon". The stone goes black -> pale -> white as the player nears the window room.
const MH={blk:'#14141e',blk2:'#1c1c2a',blk3:'#262636',seam:'#eef0ff',pale:'#bdb6a6',pale2:'#a29a8a',pale3:'#7e7768',wht:'#ece8de',wht2:'#d8d2c4',wht3:'#b8b0a0',iron:'#1a1a1e',iron2:'#2e2e34',rivet:'#5a5a62',sludge:'#151a12',sludgeL:'#2e3a22',sludgeG:'#5a6a3a',hard:'#fff6d8',hardE:'#ffe296',dawn:'#FFE296',draw:'#6B4FA8',vio:'#2a1a36'};
function mhR(s){return function(){s=(s*16807)%2147483647;return (s-1)/2147483646}}
function mhA(h,a){h=h.replace('#','');const n=parseInt(h,16);return`rgba(${n>>16&255},${n>>8&255},${n&255},${a})`}
function mhGlow(c,x,y,r,col,a){c.save();c.globalCompositeOperation='lighter';const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,mhA(col,a));g.addColorStop(1,mhA(col,0));c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);c.restore()}
// a one-point corridor (as first_halls.png): arches receding to a doorway. P = stone palette [face, side, dark]
function mhNave(c,W,H,P,o={}){const vx=W/2,vy=H*(o.hor||.42);c.fillStyle=P[2];c.fillRect(0,0,W,H);
 // floor
 const fl=c.createLinearGradient(0,vy,0,H);fl.addColorStop(0,P[1]);fl.addColorStop(1,P[0]);c.fillStyle=fl;c.beginPath();c.moveTo(0,H);c.lineTo(vx-30,vy);c.lineTo(vx+30,vy);c.lineTo(W,H);c.fill();
 if(o.rise){c.fillStyle=mhA('#000000',.12);c.beginPath();c.moveTo(0,H);c.lineTo(vx-30,vy);c.lineTo(vx-10,vy);c.lineTo(W*.2,H);c.fill()}
 // arches receding
 const n=o.n||9;for(let i=n;i>=1;i--){const t=Math.pow(i/n,1.6),ax=W*.5*t+30,ah=(H*.62)*t+40,ay=vy+(H-vy)*t;
  c.fillStyle=i%2?P[1]:P[2];c.fillRect(vx-ax-40*t,ay-ah-ax*.5,40*t+6,ah+ax*.5);c.fillRect(vx+ax-6,ay-ah-ax*.5,40*t+6,ah+ax*.5);
  c.strokeStyle=i%2?mhA(P[0],.95):mhA(P[0],.6);c.lineWidth=Math.max(3,30*t);c.beginPath();c.arc(vx,ay-ah,ax,Math.PI,0);c.stroke();
  if(o.seams!==false){c.save();c.globalCompositeOperation='lighter';c.strokeStyle=mhA(MH.seam,.85);c.lineWidth=Math.max(1,3*t);c.beginPath();c.moveTo(vx-ax-10*t,ay-ah*.95);c.lineTo(vx-ax-10*t,ay-ah*.15);c.moveTo(vx+ax+10*t,ay-ah*.95);c.lineTo(vx+ax+10*t,ay-ah*.15);c.stroke();c.restore()}}
 if(o.seams!==false){c.save();c.globalCompositeOperation='lighter';c.fillStyle=mhA(MH.seam,.9);c.beginPath();c.moveTo(vx-2,vy);c.lineTo(vx+2,vy);c.lineTo(vx+12,H);c.lineTo(vx-12,H);c.fill();c.restore()}
 if(o.door){c.fillStyle=o.door;c.fillRect(vx-28,vy-62,56,62);mhGlow(c,vx,vy-30,o.doorGlow||160,o.door,.5)}}
// the cold door: a wall of black stone whose seam glyphs warm while Dawnlight is held on it (t = 0..3 s), then open
function mhColdDoor(c,x,y,w,h,t,open=0){c.fillStyle=MH.blk2;c.fillRect(x,y,w,h);c.strokeStyle=mhA('#000000',.5);c.lineWidth=2;for(let i=1;i<6;i++){c.beginPath();c.moveTo(x,y+i*h/6);c.lineTo(x+w,y+i*h/6);c.stroke()}
 const cx=x+w/2,f=Math.min(1,t/3);// the hidden seam: a tall slit with three cross bars, one per second held
 if(t>0||open){c.save();c.globalCompositeOperation='lighter';c.strokeStyle=mhA(MH.dawn,.25+.6*f);c.lineWidth=3;c.beginPath();c.moveTo(cx,y+h*.1);c.lineTo(cx,y+h);c.stroke();for(let i=0;i<3;i++){const on=t>=i+1||open;c.strokeStyle=mhA(on?MH.seam:MH.dawn,on?.95:.25);c.lineWidth=on?4:2;c.beginPath();c.moveTo(cx-w*.18,y+h*(.3+i*.2));c.lineTo(cx+w*.18,y+h*(.3+i*.2));c.stroke()}c.restore()}
 if(open){const ow=w*.36*open;c.fillStyle=MH.blk;c.fillRect(cx-ow/2,y+h*.1,ow,h*.9);c.fillStyle=MH.pale;c.fillRect(cx-ow/2+8,y+h*.4,ow-16,h*.6);mhGlow(c,cx,y+h*.6,w*.4,'#d8d0c0',.35*open)}}
// the player's own Dawnlight as the only light
function mhDawnPool(c,x,y,r){c.save();c.globalCompositeOperation='lighter';const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,mhA(MH.dawn,.55));g.addColorStop(.5,mhA(MH.dawn,.18));g.addColorStop(1,mhA(MH.dawn,0));c.fillStyle=g;c.beginPath();c.ellipse(x,y,r,r*.6,0,0,7);c.fill();c.restore()}
// black iron catwalk bolted into the wall: state whole|sludged|cut
function mhCatwalk(c,x,y,w,state='whole'){c.fillStyle=MH.iron;c.fillRect(x,y,w,10);c.fillStyle=MH.iron2;c.fillRect(x,y,w,3);
 for(let i=0;i<=w;i+=60){c.fillStyle=MH.iron;c.beginPath();c.moveTo(x+i,y+10);c.lineTo(x+i-4,y+10);c.lineTo(x+i-34,y+50);c.lineTo(x+i-28,y+50);c.fill();c.fillStyle=MH.rivet;c.beginPath();c.arc(x+i-31,y+50,4,0,7);c.fill()}
 c.strokeStyle=MH.iron2;c.lineWidth=3;c.beginPath();c.moveTo(x,y-44);c.lineTo(x+w,y-44);c.stroke();for(let i=0;i<=w;i+=40){c.beginPath();c.moveTo(x+i,y);c.lineTo(x+i,y-44);c.stroke()}
 if(state==='sludged'){c.fillStyle=MH.sludge;c.beginPath();c.ellipse(x+w*.5,y+2,w*.3,7,0,0,7);c.fill();for(let i=0;i<4;i++){c.fillRect(x+w*.3+i*w*.12,y+8,4,14+i*6)}}
 if(state==='cut'){c.clearRect;c.fillStyle=MH.pale3;c.fillRect(x+w*.45,y-50,w*.12,70);c.fillStyle=MH.iron;c.save();c.translate(x+w*.57,y);c.rotate(.5);c.fillRect(0,0,w*.43,10);c.restore()}}
// black sludge seeping from a crack in the pale stone; pool state slick|clearing|clean
function mhSeep(c,x,y,h,seed=1){const r=mhR(seed);c.strokeStyle=MH.pale3;c.lineWidth=2;c.beginPath();let px=x,py=y;c.moveTo(px,py);for(let i=0;i<6;i++){px+=(r()-.5)*24;py+=h/6;c.lineTo(px,py)}c.stroke();c.fillStyle=MH.sludge;c.beginPath();c.moveTo(x-3,y+h*.2);c.quadraticCurveTo(x+6,y+h*.6,x+2,y+h);c.lineTo(x-6,y+h);c.quadraticCurveTo(x-8,y+h*.5,x-3,y+h*.2);c.fill()}
function mhPool(c,x,y,w,state='slick'){c.fillStyle=state==='clean'?mhA(MH.pale2,.6):MH.sludge;c.beginPath();c.ellipse(x,y,w/2,w*.12,0,0,7);c.fill();
 if(state==='slick'){c.fillStyle=mhA(MH.sludgeG,.5);c.beginPath();c.ellipse(x-w*.12,y-w*.03,w*.14,w*.03,0,0,7);c.fill()}
 if(state==='clearing'){c.fillStyle=mhA('#245CDC',.55);c.beginPath();c.ellipse(x+w*.1,y,w*.3,w*.08,0,0,7);c.fill();c.strokeStyle=mhA('#7fb0ff',.8);c.lineWidth=2;for(let i=0;i<3;i++){c.beginPath();c.ellipse(x+w*.1,y,w*(.12+i*.07),w*(.03+i*.02),0,0,7);c.stroke()}}
 if(state==='clean'){c.strokeStyle=mhA(MH.pale3,.6);c.lineWidth=1.5;c.beginPath();c.ellipse(x,y,w/2,w*.12,0,0,7);c.stroke()}}
// a hand mark in the white stone of the ramp, lit in a labyrinth colour
function mhHand(c,x,y,s,col,lit){c.save();c.translate(x,y);c.scale(s/60,s/60);c.fillStyle=lit?col:mhA(MH.wht3,.55);if(lit){c.shadowColor=col;c.shadowBlur=24}
 c.beginPath();c.ellipse(0,10,16,20,0,0,7);c.fill();[[-14,-12,-.4],[-6,-22,-.1],[3,-24,0],[11,-20,.15],[19,-4,.7]].forEach(f=>{c.save();c.translate(f[0],f[1]);c.rotate(f[2]);c.beginPath();c.ellipse(0,0,4.5,12,0,0,7);c.fill();c.restore()});c.restore()}
// a low pillar of hardened light (cover on the door landing): whole|dragged (seal pull)|spent
function mhLightPillar(c,x,y,h,state='whole'){const w=h*.45;mhGlow(c,x,y-h*.5,h*1.1,MH.hardE,state==='spent'?.08:.3);
 c.fillStyle=state==='spent'?mhA('#f0d890',.35):'#ffe8a8';c.beginPath();c.moveTo(x-w/2,y);c.lineTo(x-w*.4,y-h);c.lineTo(x+w*.4,y-h);c.lineTo(x+w/2,y);c.closePath();c.fill();c.strokeStyle=state==='spent'?mhA('#c89838',.4):'#d8a038';c.lineWidth=4;c.stroke();
 c.fillStyle=mhA('#ffffff',.6);c.fillRect(x-w*.32,y-h*.95,w*.12,h*.9);if(state==='dragged'){c.save();c.globalCompositeOperation='lighter';c.strokeStyle=mhA(MH.hardE,.7);c.lineWidth=3;for(let i=0;i<4;i++){c.beginPath();c.moveTo(x+w*.6,y-h*.2-i*h*.2);c.lineTo(x+w*.6+80+i*10,y-h*.2-i*h*.2);c.stroke()}c.restore()}}
// the kneel ring of marks by the sealed door
function mhKneelRing(c,x,y,r,n=6,taken=[]){c.strokeStyle=mhA(MH.wht2,.5);c.lineWidth=2;c.beginPath();c.ellipse(x,y,r,r*.32,0,0,7);c.stroke();for(let i=0;i<n;i++){const a=Math.PI+i/(n-1)*Math.PI,mx=x+Math.cos(a)*r,my=y+Math.sin(a)*r*.32;c.fillStyle=taken.includes(i)?MH.dawn:mhA(MH.wht2,.7);c.beginPath();c.ellipse(mx,my,14,5,0,0,7);c.fill()}}
// the retry stone at the top of the ramp (core_door)
function mhRetryStone(c,x,y,s){c.fillStyle=MH.wht2;c.beginPath();c.moveTo(x-s*.4,y);c.lineTo(x-s*.3,y-s);c.lineTo(x+s*.3,y-s);c.lineTo(x+s*.4,y);c.fill();c.fillStyle=MH.wht3;c.fillRect(x+s*.1,y-s,s*.2,s);c.save();c.globalCompositeOperation='lighter';c.strokeStyle=mhA(MH.dawn,.9);c.lineWidth=3;c.beginPath();c.arc(x,y-s*.55,s*.16,0,7);c.stroke();c.restore();mhGlow(c,x,y-s*.55,s*.6,MH.dawn,.25)}
