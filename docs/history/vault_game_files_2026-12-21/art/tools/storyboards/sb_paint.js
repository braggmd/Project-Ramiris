// Ramiris storyboard painter: Workshop toon, flat bands, no outlines. 640x360 logical frame.
const W=640,H=360;
const PAL={pyre:'#ff7a2e',pyreRim:'#e0442a',frost:'#96c4ff',volt:'#c77dff',aqua:'#245cdc',thrum:'#3fe0b0',draw:'#6b4fa8',dawn:'#ffe296',shadowRim:'#6a3a8a',
 lamp:'#e8b060',window:'#d89040',stone:'#c7b99a',slate:'#4a4e63',iron:'#2b2d3a',brass:'#967848',timber:'#655a48',plaster:'#d8ccb4',cobble:'#6d6559',
 brick:'#8a4e3a',kingBlue:'#2f4f8f',guard:'#2a4a7a',cultGrey:'#8c8e98',goo:'#141016',calc:'#e9e5dc',silver:'#c9c6c0',amb:'#2d2f4d',moon:'#efe6cf',skin:'#c99a7e',skin2:'#b98466'};
const SKY={dusk:['#2d2f4d','#5a4466','#c7735a','#e0905a'],blue:['#151730','#2d2f4d','#4a4060','#6e5068'],night:['#0a0a16','#161830','#262440','#352c46'],
 void:['#06050b','#120c20','#1d1430','#100b18'],dawn:['#5a6a96','#a39ab0','#e6b99a','#f3d6a8'],cellar:['#141018','#1c1720','#241c22','#1a1418']};
function rng(seed){let a=seed>>>0;return()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296}}
function hx(h){h=h.replace('#','');return[parseInt(h.slice(0,2),16),parseInt(h.slice(2,4),16),parseInt(h.slice(4,6),16)]}
function mix(a,b,t){const A=hx(a),B=hx(b);return'#'+A.map((v,i)=>Math.round(v+(B[i]-v)*t).toString(16).padStart(2,'0')).join('')}
function rgba(h,a){const[r,g,b]=hx(h);return`rgba(${r},${g},${b},${a})`}
function shade(col,amb=PAL.amb,t=.48){return mix(col,amb,t)}
function sky(c,st,y0=0,y1=H){const g=c.createLinearGradient(0,y0,0,y1);st.forEach((s,i)=>g.addColorStop(i/(st.length-1),s));c.fillStyle=g;c.fillRect(0,0,W,H)}
function rect(c,x,y,w,h,col){c.fillStyle=col;c.fillRect(x,y,w,h)}
function poly(c,pts,col){c.beginPath();c.moveTo(pts[0],pts[1]);for(let i=2;i<pts.length;i+=2)c.lineTo(pts[i],pts[i+1]);c.closePath();c.fillStyle=col;c.fill()}
function glow(c,x,y,r,col,a=1){c.save();c.globalCompositeOperation='lighter';const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,rgba(col,a));g.addColorStop(1,rgba(col,0));c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);c.restore()}
function dim(c,col,a){c.fillStyle=rgba(col,a);c.fillRect(0,0,W,H)}
function stars(c,n,seed,ymax=H*.6){const r=rng(seed);for(let i=0;i<n;i++){c.fillStyle=rgba('#ffffff',.3+r()*.5);c.fillRect(r()*W,r()*ymax,1.2,1.2)}}
// Two moons (Oriid 12/03): the real moon is pale and larger; the false moon (the Celestial's prison) looks like a real moon but slightly yellow-gold and smaller.
function moon(c,x,y,r,o={}){
 if(!o.real&&!o.solo&&!o._in&&r<=60){const rr=r*1.7,rx=x>320?x-r*4.2:x+r*4.2,ry=y-r*.5;moon(c,rx,ry,rr,{real:1,halo:(o.halo??.22)*.8,_in:1,col:o.col&&o.col!=='#cfc8d8'&&o.col!=='#f6f2ea'?o.col:undefined})}
 if(!o.real)o=Object.assign({},o,{col:o.col?mix(o.col,'#e8d39c',.5):'#e8d39c'});if(o.real&&!o.col)o=Object.assign({},o,{col:PAL.moon});
 glow(c,x,y,r*2.2,o.real?'#efe6cf':'#f0dca0',o.halo??.22);
 c.save();c.beginPath();c.arc(x,y,r,0,7);c.fillStyle=o.col||PAL.moon;c.fill();c.clip();
 c.fillStyle=shade(o.col||PAL.moon,'#8a7fa0',.28);c.beginPath();c.arc(x+r*.55,y+r*.2,r*1.05,0,7);c.fill();
 const R=rng(7);for(let i=0;i<7;i++){c.fillStyle=rgba('#a89c90',.25);c.beginPath();c.arc(x+(R()-.5)*r*1.4,y+(R()-.5)*r*1.4,r*(.05+R()*.12),0,7);c.fill()}
 if(o.crack){const t=o.crack;c.beginPath();const R2=rng(3);let px=x-r,py=y-r*.15;c.moveTo(px,py);const steps=18;
  for(let i=1;i<=steps*t;i++){px=x-r+2*r*i/steps;py=y-r*.15+(R2()-.5)*r*.16+i*r*.018;c.lineTo(px,py)}
  if(o.open){c.lineWidth=o.open;c.strokeStyle='#1a1028';c.stroke();c.lineWidth=Math.max(1,o.open*.25);c.strokeStyle='#ffffff';c.stroke()}
  else{c.lineWidth=Math.max(1.5,r*.025);c.strokeStyle='#ffffff';c.stroke()}
  c.restore();if(t<1)glow(c,px,py,r*.25,'#ffffff',.8);return}
 c.restore()}
function skyline(c,y,col,seed,o={}){const r=rng(seed);let x=-10;const lit=o.lit??.25;
 while(x<W+10){const w=26+r()*54,h=(o.hmin??24)+r()*((o.hmax??80)-(o.hmin??24));poly(c,[x,y,x,y-h,x+w/2,y-h-(r()<.5?w*.35:0),x+w,y-h,x+w,y],col);
  if(o.win!==false)for(let k=0;k<3;k++)if(r()<lit){const wx=x+6+r()*(w-14),wy=y-h+8+r()*(h-16);rect(c,wx,wy,4,6,PAL.window);glow(c,wx+2,wy+3,9,PAL.window,.35)}
  x+=w+r()*4}}
function paving(c,y,col,o={}){rect(c,0,y,W,H-y,col);const vx=o.vx??W/2;c.strokeStyle=rgba(shade(col),.5);c.lineWidth=1;
 for(let i=-12;i<=12;i++){c.beginPath();c.moveTo(vx+i*6,y);c.lineTo(vx+i*90,H);c.stroke()}
 for(let k=1;k<9;k++){const yy=y+(H-y)*Math.pow(k/9,1.8);c.beginPath();c.moveTo(0,yy);c.lineTo(W,yy);c.stroke()}}
function lamp(c,x,y,h,lit=1,o={}){rect(c,x-1.5*h/60,y-h,3*h/60,h,PAL.iron);const hs=h*.14;poly(c,[x-hs*.6,y-h,x+hs*.6,y-h,x+hs*.4,y-h-hs,x-hs*.4,y-h-hs],PAL.iron);
 const lc=lit>0?mix('#3a3040',PAL.lamp,lit):'#3a3040';rect(c,x-hs*.4,y-h-hs*.85,hs*.8,hs*.7,lc);if(lit>0){glow(c,x,y-h-hs*.5,h*.9*lit,PAL.lamp,.55*lit);if(o.pool!==false){c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.lamp,.12*lit);c.beginPath();c.ellipse(x,y,h*.7,h*.12,0,0,7);c.fill();c.restore()}}}
function part(c,path,col,L){c.beginPath();path();c.fillStyle=col;c.fill();if(L!==0){c.save();c.clip();c.fillStyle=shade(col);c.fillRect(L<0?0:-400,-400,400,800);c.restore()}}
function arm(c,sx,sy,ang,len,w,col,L,hand){c.save();c.translate(sx,sy);c.rotate(ang);part(c,()=>{c.roundRect(-w/2,0,w,len,w/2)},col,0);if(hand){c.beginPath();c.arc(0,len,w*.55,0,7);c.fillStyle=hand;c.fill()}c.restore()}
// figure: feet at (x,y), height h px. o: col, skin, hair, robe, hood, helm, arms:[l,r] angles (0=down, +=forward/out), dir, L (light side -1 left), sword, sil, cape
function fig(c,x,y,h,o={}){const s=h/100,d=o.dir||1,L=o.sil?0:(o.L??-1)*d,col=o.sil||o.col||PAL.cultGrey,sk=o.sil||o.skin||PAL.skin;
 c.save();c.translate(x,y);c.scale(s*d,s);if(o.lean)c.rotate(o.lean);const a=o.arms||[.12,-.12];
 if(o.cape)part(c,()=>{c.moveTo(-15,-80);c.lineTo(15,-80);c.lineTo(22,-14);c.lineTo(-22,-12)},o.sil||o.cape,L);
 arm(c,-13,-78,a[0],32,7,o.sil||shade(col,PAL.amb,.15),0,sk);
 if(o.robe!==false)part(c,()=>{c.moveTo(-13,-56);c.lineTo(13,-56);c.lineTo(17,0);c.lineTo(-17,0)},col,L);
 else{part(c,()=>{c.roundRect(-11,-52,9,52,3)},o.sil||o.legs||shade(col,PAL.amb,.25),L);part(c,()=>{c.roundRect(2,-52,9,52,3)},o.sil||o.legs||shade(col,PAL.amb,.25),L)}
 part(c,()=>{c.roundRect(-13,-82,26,34,6)},col,L);
 if(o.sword){c.save();c.translate(13,-78);c.rotate(a[1]);c.fillStyle=o.sil||'#c8ccd6';c.fillRect(-1.5,30,3,o.sword);c.fillStyle=o.sil||PAL.brass;c.fillRect(-5,28,10,3);c.restore()}
 if(o.helm)part(c,()=>{c.roundRect(-9,-100,18,20,5)},o.sil||o.helm,L);
 else{part(c,()=>{c.arc(0,-90,8.5,0,7)},sk,L);if(o.hair)part(c,()=>{c.arc(0,-92,9,Math.PI*1.02,Math.PI*1.98);c.lineTo(9,-88);c.lineTo(-9,-88)},o.sil||o.hair,L)}
 if(o.hood)part(c,()=>{c.moveTo(-11,-82);c.quadraticCurveTo(-12,-104,0,-104);c.quadraticCurveTo(12,-104,11,-82);c.lineTo(6,-86);c.quadraticCurveTo(0,-98,-6,-86)},o.sil||o.hood,L);
 arm(c,13,-78,a[1],32,7,o.sil||col,0,sk);
 if(o.eyes){c.fillStyle=rgba(o.eyes,.7);c.fillRect(2,-91.5,1.3,1);c.fillRect(5.6,-91.5,1.3,1)}
 c.restore()}
function crowd(c,y,n,seed,h,o={}){const r=rng(seed);const cols=o.cols||['#7a5a50','#5a6a7a','#8a7a5a','#6a5a7a','#5a7a6a','#9a8a7a'];for(let i=0;i<n;i++){const x=(o.x0??0)+r()*((o.x1??W)-(o.x0??0));const yy=y+r()*(o.dy??10);fig(c,x,yy,h*(.85+r()*.25),{col:o.sil?null:cols[i%cols.length],sil:o.sil,robe:r()<.5,hair:o.sil?null:['#3a2a20','#5a4030','#2a2a30','#8a6a40'][i%4],dir:r()<.5?1:-1,L:-1})}}
function balcony(c,x,y,w,o={}){rect(c,x,y,w,o.wall??60,o.col||shade(PAL.stone,PAL.amb,.55));rect(c,x-4,y-3,w+8,5,PAL.iron);for(let i=0;i<=w;i+=10)rect(c,x+i,y-20,2,18,PAL.iron);rect(c,x-4,y-22,w+8,3,PAL.iron)}
function dais(c,x,y,w,h,o={}){poly(c,[x-w/2,y,x+w/2,y,x+w/2-8,y-h,x-w/2+8,y-h],o.stone||shade(PAL.stone,PAL.amb,.3));poly(c,[x-w/2+8,y-h,x+w/2-8,y-h,x+w/2-12,y-h+h*.55,x-w/2+12,y-h+h*.55],PAL.kingBlue);for(let k=1;k<4;k++)rect(c,x-w/2-k*6,y-h*k/4+h*.0,6,h*k/4,shade(PAL.stone,PAL.amb,.4+k*.05))}
function grate(c,x,y,w,h,o={}){rect(c,x,y,w,h,'#0c0b12');if(o.glow)glow(c,x+w/2,y+h/2,w*.8,o.glow,o.ga??.5);c.fillStyle=PAL.iron;for(let i=0;i<=w;i+=w/8)c.fillRect(x+i-1.5,y,3,h);c.fillRect(x,y,w,3);c.fillRect(x,y+h-3,w,3)}
function flames(c,x,y,w,h,col,seed,o={}){const r=rng(seed);c.save();c.globalCompositeOperation='lighter';for(let i=0;i<(o.n||14);i++){const fx=x+(r()-.5)*w,fh=h*(.4+r()*.7),fw=w*(.08+r()*.12);
 c.fillStyle=rgba(col,.2+r()*.18);c.beginPath();c.moveTo(fx-fw,y);c.quadraticCurveTo(fx-fw*.6,y-fh*.5,fx+(r()-.5)*fw,y-fh);c.quadraticCurveTo(fx+fw*.6,y-fh*.5,fx+fw,y);c.fill()}
 c.fillStyle=rgba('#ffe0b0',.18);c.beginPath();c.ellipse(x,y-h*.12,w*.18,h*.18,0,0,7);c.fill();c.restore()}
function embers(c,x,y,w,h,n,col,seed){const r=rng(seed);for(let i=0;i<n;i++){const ex=x+(r()-.5)*w,ey=y-r()*h;c.fillStyle=rgba(col,.5+r()*.5);c.fillRect(ex,ey,2,2);glow(c,ex,ey,5,col,.3)}}
function beam(c,x0,y0,x1,y1,w0,w1,col,a){c.save();c.globalCompositeOperation='lighter';const g=c.createLinearGradient(x0,y0,x1,y1);g.addColorStop(0,rgba(col,a));g.addColorStop(1,rgba(col,0));c.fillStyle=g;c.beginPath();c.moveTo(x0-w0/2,y0);c.lineTo(x0+w0/2,y0);c.lineTo(x1+w1/2,y1);c.lineTo(x1-w1/2,y1);c.fill();c.restore()}
function hand(c,x,y,s,ang,col,o={}){c.save();c.translate(x,y);c.rotate(ang);c.scale(s,s);const L=o.L??-1;
 part(c,()=>{c.roundRect(-14,0,28,60,10)},o.sleeve||'#d8ccb4',L);part(c,()=>{c.ellipse(0,-14,17,20,0,0,7)},col,L);
 [[-12,-28,-.25],[-4,-36,-.06],[4,-36,.06],[12,-30,.25]].forEach(([fx,fy,fa])=>{c.save();c.translate(fx,fy+14);c.rotate(fa);part(c,()=>{c.roundRect(-3.6,-24,7.2,26,3.6)},col,L);c.restore()});
 c.save();c.translate(-16,-6);c.rotate(-.9);part(c,()=>{c.roundRect(-4,-20,8,22,4)},col,L);c.restore();c.restore()}
function chain(c,x1,y1,x2,y2,col,s=6){const n=Math.hypot(x2-x1,y2-y1)/s;c.strokeStyle=col;c.lineWidth=s*.35;for(let i=0;i<n;i++){const t=i/n;c.beginPath();c.ellipse(x1+(x2-x1)*t,y1+(y2-y1)*t,s*.6,s*.35,Math.atan2(y2-y1,x2-x1)+(i%2?0:1.2),0,7);c.stroke()}}
function eyes(c,x,y,n,sp,r,a=1){for(let i=0;i<n;i++){const ex=x+(i-(n-1)/2)*sp,ey=y+Math.abs(i-(n-1)/2)*r*.6;glow(c,ex,ey,r*3,'#e8e4f4',.35*a);c.fillStyle=rgba('#f2eef8',a);c.beginPath();c.ellipse(ex,ey,r,r*.55,0,0,7);c.fill()}}
function mass(c,x,y,w,h,col,seed,o={}){const r=rng(seed);c.fillStyle=col;c.beginPath();c.ellipse(x,y,w/2,h/2,0,0,7);c.fill();
 for(let i=0;i<(o.limbs||7);i++){const a=Math.PI*(.15+r()*.7)+(o.droop?0:-Math.PI*.15),len=w*(.35+r()*.45),bx=x+Math.cos(a)*w*.35*(r()<.5?-1:1),by=y+h*.15;
  const ex=bx+Math.cos(a)*len*(bx<x?-1:1),ey=by+(o.droop?len*.9:Math.sin(a)*len*.5);c.lineWidth=w*.05*(1-r()*.4);c.strokeStyle=col;c.lineCap='round';c.beginPath();c.moveTo(bx,by);c.quadraticCurveTo((bx+ex)/2+(r()-.5)*w*.3,(by+ey)/2+(o.droop?h*.4:-h*.2),ex,ey);c.stroke()}
 if(o.band){c.save();c.beginPath();c.ellipse(x,y,w/2,h/2,0,0,7);c.clip();c.fillStyle=o.band;c.fillRect(x-w/2,y-h/2,w*.32,h);c.restore()}}
function vignette(c,a=.55){const g=c.createRadialGradient(W/2,H/2,H*.35,W/2,H/2,W*.65);g.addColorStop(0,'rgba(10,8,20,0)');g.addColorStop(1,`rgba(10,8,20,${a})`);c.fillStyle=g;c.fillRect(0,0,W,H)}
function bars(c,h=22){rect(c,0,0,W,h,'#07060c');rect(c,0,H-h,W,h,'#07060c')}
function streaks(c,n,seed,col,a=.35){const r=rng(seed);c.strokeStyle=rgba(col,a);c.lineWidth=1;for(let i=0;i<n;i++){const x=r()*W,y=r()*H;c.beginPath();c.moveTo(x,y);c.lineTo(x-2,y+10);c.stroke()}}
function stairs(c,x0,y0,x1,y1,n,col,o={}){for(let i=0;i<n;i++){const t=i/n,t2=(i+1)/n;const xa=x0+(x1-x0)*t,ya=y0+(y1-y0)*t,xb=x0+(x1-x0)*t2,yb=y0+(y1-y0)*t2;poly(c,[xa,ya,xb,ya,xb,yb,xa,yb].concat([]),i%2?col:shade(col,PAL.amb,.15));poly(c,[xa,ya,xa,H,xb,H,xb,yb],shade(col,PAL.amb,.45))}}
// last room of the moon prison: big window onto the dead planet
function planet(c,x,y,w,h,o={}){c.save();c.beginPath();c.roundRect(x,y,w,h,Math.min(w,h)*.5);c.clip();rect(c,x,y,w,h,o.sky||'#05040a');stars(c,40,5,H);
 const cx=x+w/2,cy=y+h*1.15,R=w*.75;c.fillStyle=o.dark||'#0d0b10';c.beginPath();c.arc(cx,cy,R,0,7);c.fill();
 if(o.grey){c.fillStyle=o.grey;c.beginPath();c.ellipse(cx,y+h*.62,(o.gw||.4)*w,(o.gw||.4)*h*.35,0,0,7);c.fill()}
 if(o.green!==0){c.fillStyle=o.gcol||'#2f6a3a';c.beginPath();c.ellipse(cx,y+h*.62,(o.green||.12)*w,(o.green||.12)*h*.35,0,0,7);c.fill()}
 if(o.line){c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(o.line,.9);c.fillRect(x,y+h*.3,w*(o.lineT??1),2);c.restore()}
 if(o.tear){c.strokeStyle='#e8ecff';c.lineWidth=2;c.beginPath();c.moveTo(x+w*.1,y+h*.2);c.lineTo(x+w*.4,y+h*.32);c.lineTo(x+w*.55,y+h*.26);c.lineTo(x+w*.9,y+h*.4);c.stroke()}
 c.restore();c.strokeStyle='#1e1a26';c.lineWidth=8;c.beginPath();c.roundRect(x,y,w,h,Math.min(w,h)*.5);c.stroke()}
function room(c,o={}){rect(c,0,0,W,H,o.bg||'#0c0a12');planet(c,80,20,480,240,o);rect(c,0,300,W,60,o.floor||'#1a1622')}
function sockets(c,lit,o={}){const C=[PAL.pyre,PAL.frost,PAL.volt,PAL.aqua,PAL.thrum,PAL.draw,PAL.dawn];for(let i=0;i<7;i++){const x=100+i*74,y=330-i*14;rect(c,x-30,y,60,H-y,'#241e30');if(lit[i])glow(c,x,y-6,o.r||16,C[i],lit[i])}}
function ironRing(c,x,y,r,o={}){c.strokeStyle=PAL.iron;c.lineWidth=r*.22;c.beginPath();c.ellipse(x,y,r,r*.35,0,0,7);c.stroke();if(o.seam){c.strokeStyle=rgba(PAL.pyre,o.seam);c.lineWidth=2;c.beginPath();c.ellipse(x,y,r,r*.35,0,0,7);c.stroke();glow(c,x,y,r*1.2,PAL.pyre,o.seam*.25)}}
