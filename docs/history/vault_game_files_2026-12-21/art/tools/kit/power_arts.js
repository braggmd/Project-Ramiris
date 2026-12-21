// Power arts painter: weave arts (power pressed mid-string turns the next swing into an element art) and the four returning casts.
// Needs fig2.js (drawPerson, cmix, crgba), dress.js (rng, G) and combat.js (swing, hitFx, FAM). Toon bands, no outlines, no gore.
const PWC={Pyre:['#E0442A','#FF7A2E'],Hoarfrost:['#EAF4FF','#96C4FF'],Volt:['#C77DFF','#F2E6FF'],Aqua:['#245CDC','#7fb0ff'],Thrum:['#3FE0B0','#b8ffe8'],Draw:['#2A1A4A','#6B4FA8'],Dawnlight:['#FFE296','#fff6d8']};
const HERO={pose:'ready',body:'B',garment:'coat',c1:'#655a48',c2:'#d8ccb4',hair:'short',hairC:'#2e2018',skin:'#c98f69',scarf:'#9a5b43'};
const FOE={pose:'idle',body:'B',garment:'robe',c1:'#3a3550',c2:'#2a2640',hair:'shaved',hairC:'#1c1612',skin:'#b97d58',hood:'#2a2640'};
function hero(c,x,y,k,pw,o={}){drawPerson(c,x,y,k,Object.assign({},HERO,o));if(pw){const H=1.79*k;G(c,x-H*.2,y-H*.44,H*.16,PWC[pw][0],.9);G(c,x-H*.2,y-H*.44,H*.07,PWC[pw][1],.9)}}
function foe(c,x,y,k,o={}){drawPerson(c,x,y,k,Object.assign({},FOE,o))}
function lab(c,t,x,y,al='left',f='600 22px "Source Sans 3",sans-serif',col='rgba(255,250,240,.9)'){c.font=f;c.fillStyle=col;c.textAlign=al;c.fillText(t,x,y)}
function panel(c,x,y,w,h,t){c.fillStyle='rgba(255,255,255,.04)';c.fillRect(x,y,w,h);c.strokeStyle='rgba(255,255,255,.12)';c.lineWidth=2;c.strokeRect(x+1,y+1,w-2,h-2);lab(c,t,x+18,y+34,'left','700 24px "Bricolage Grotesque",sans-serif')}
function sky(c,W,H,a='#1a1c2c',b='#2a2a40',d='#3a3448'){const g=c.createLinearGradient(0,0,0,H);g.addColorStop(0,a);g.addColorStop(.75,b);g.addColorStop(1,d);c.fillStyle=g;c.fillRect(0,0,W,H)}
function floor(c,x,y,w,col='#3a3640'){c.fillStyle=col;c.fillRect(x,y,w,6);c.fillStyle='rgba(0,0,0,.18)';c.fillRect(x,y+6,w,40)}
function postureBar(c,x,y,w,f,crack){c.fillStyle='rgba(0,0,0,.5)';c.fillRect(x-w/2,y,w,10);c.fillStyle='#e8c06a';c.fillRect(x-w/2,y,w*f,10);if(crack){c.fillStyle='#ffffff';c.fillRect(x-w/2+w*f-3,y-6,6,22)}}
// jagged bolt
function bolt(c,x1,y1,x2,y2,col,w,seed){const r=rng(seed);c.strokeStyle=col;c.lineWidth=w;c.beginPath();c.moveTo(x1,y1);const n=9;for(let i=1;i<n;i++){const u=i/n;c.lineTo(x1+(x2-x1)*u+(r()-.5)*30,y1+(y2-y1)*u+(r()-.5)*40)}c.lineTo(x2,y2);c.stroke()}
// the element art drawn in side view, centred on the swing origin (x,y), radius r, facing right
function artFx(c,pw,x,y,r){const [a,b]=PWC[pw];const R=rng(pw.length*131+7);c.save();c.translate(x,y);
 if(pw==='Pyre'){c.globalCompositeOperation='lighter';for(let i=0;i<14;i++){c.strokeStyle=crgba(i%2?a:b,.07+i*.035);c.lineWidth=r*(.05+i*.012);c.beginPath();c.arc(0,0,r,-1.75,1.6);c.stroke()}
  for(let i=0;i<22;i++){const t=-1.75+3.35*i/21,px=Math.cos(t)*r,py=Math.sin(t)*r;c.fillStyle=crgba(i%3?b:'#ffd27a',.75);c.beginPath();c.moveTo(px-12,py);c.quadraticCurveTo(px+Math.cos(t)*40,py+Math.sin(t)*40-30,px+12,py);c.fill()}}
 else if(pw==='Hoarfrost'){c.globalCompositeOperation='lighter';G(c,0,r*.55,r*.9,b,.55);c.globalCompositeOperation='source-over';
  for(let i=0;i<16;i++){const t=Math.PI+i/15*Math.PI,l=r*(.55+R()*.5);c.fillStyle=i%2?a:b;c.beginPath();c.moveTo(Math.cos(t)*r*.15,r*.55);c.lineTo(Math.cos(t)*l-8,r*.55+Math.sin(t)*l*.55);c.lineTo(Math.cos(t)*l+8,r*.55+Math.sin(t)*l*.55);c.fill()}
  c.strokeStyle=crgba(a,.8);c.lineWidth=5;c.beginPath();c.ellipse(0,r*.55,r*1.05,r*.22,0,0,7);c.stroke()}
 else if(pw==='Volt'){c.globalCompositeOperation='lighter';for(let k=0;k<3;k++)bolt(c,-r*.2,(k-1)*14,r*1.9,(k-1)*10,crgba(k===1?b:a,.85-k*.15),k===1?7:4,k*17+3);G(c,r*1.9,0,r*.45,a,.8);
  c.fillStyle=crgba(a,.25);c.fillRect(-r*.3,-r*.12,r*2.2,r*.24)}
 else if(pw==='Aqua'){c.globalCompositeOperation='source-over';c.fillStyle=crgba(a,.75);c.beginPath();c.moveTo(-r*.1,r*.6);c.quadraticCurveTo(r*.5,-r*.9,r*1.25,-r*.2);c.quadraticCurveTo(r*.8,-r*.35,r*.6,r*.6);c.closePath();c.fill();
  c.fillStyle=crgba(b,.7);c.beginPath();c.moveTo(r*.2,r*.2);c.quadraticCurveTo(r*.6,-r*.6,r*1.2,-r*.2);c.quadraticCurveTo(r*.75,-r*.25,r*.55,r*.3);c.fill();
  for(let i=0;i<14;i++){c.fillStyle=crgba(b,.8);c.beginPath();c.arc(r*(.6+R()*.8),-r*(.1+R()*.7),4+R()*6,0,7);c.fill()}}
 else if(pw==='Thrum'){c.globalCompositeOperation='lighter';for(let i=0;i<5;i++){c.strokeStyle=crgba(i%2?b:a,.75-i*.12);c.lineWidth=7-i;c.beginPath();c.arc(r*1.05,0,r*(.15+i*.17),-1.2,1.2);c.stroke();c.beginPath();c.arc(r*1.05,0,r*(.15+i*.17),Math.PI-1.2,Math.PI+1.2);c.stroke()}G(c,r*1.05,0,r*.35,a,.8)}
 else if(pw==='Draw'){c.globalCompositeOperation='source-over';c.strokeStyle=b;c.lineWidth=6;c.setLineDash([16,10]);c.beginPath();c.moveTo(r*.6,0);c.quadraticCurveTo(r*1.3,-r*.35,r*2.1,0);c.stroke();c.setLineDash([]);
  c.fillStyle=a;c.beginPath();c.arc(r*2.1,0,r*.2,0,7);c.fill();c.strokeStyle=b;c.lineWidth=5;for(let i=0;i<3;i++){c.beginPath();c.arc(r*2.1,0,r*(.26+i*.1),i,i+4.2);c.stroke()}
  c.fillStyle=crgba(b,.8);for(let i=0;i<3;i++){const ax=r*(1.75-i*.35);c.beginPath();c.moveTo(ax,-14);c.lineTo(ax-26,0);c.lineTo(ax,14);c.fill()}}
 else if(pw==='Dawnlight'){c.globalCompositeOperation='lighter';const g=c.createRadialGradient(0,0,0,0,0,r*1.6);g.addColorStop(0,crgba(b,.8));g.addColorStop(.6,crgba(a,.35));g.addColorStop(1,crgba(a,0));c.fillStyle=g;c.beginPath();c.moveTo(0,0);c.arc(0,0,r*1.6,-.7,.7);c.closePath();c.fill();
  for(let i=0;i<9;i++){const t=-.65+1.3*i/8;c.strokeStyle=crgba(b,.5);c.lineWidth=3;c.beginPath();c.moveTo(Math.cos(t)*r*.3,Math.sin(t)*r*.3);c.lineTo(Math.cos(t)*r*1.6,Math.sin(t)*r*1.6);c.stroke()}}
 c.restore()}
// what the art leaves on a struck foe (x,y = foe feet, H = foe height px)
function foeMark(c,pw,x,y,H){const [a,b]=PWC[pw];const R=rng(pw.length*53+1);
 if(pw==='Pyre'){for(let i=0;i<5;i++){const fx=x+(R()-.5)*H*.25,fy=y-H*(.2+R()*.6);c.save();c.globalCompositeOperation='lighter';c.fillStyle=crgba(i%2?a:b,.8);c.beginPath();c.moveTo(fx-9,fy);c.quadraticCurveTo(fx,fy-34,fx+9,fy);c.fill();c.restore()}}
 if(pw==='Hoarfrost'){[[-.09,0,1],[.09,0,1],[-.13,-.78,.7],[.13,-.78,.7],[0,-.45,.5]].forEach(([dx,dy,s],j)=>{for(let i=0;i<5;i++){const t=-Math.PI/2+(i-2)*.45,l=H*.09*s*(.7+R()*.5),bx=x+dx*H,by=y+dy*H;c.fillStyle=i%2?a:b;c.beginPath();c.moveTo(bx-5,by);c.lineTo(bx+Math.cos(t)*l,by+Math.sin(t)*l);c.lineTo(bx+5,by);c.fill()}})}
 if(pw==='Volt'){c.save();c.globalCompositeOperation='lighter';for(let i=0;i<4;i++)bolt(c,x-H*.12+i*H*.08,y-H*.95,x-H*.1+i*H*.07,y-H*.55,crgba(a,.8),2.5,i*9+2);G(c,x,y-H*.7,H*.2,a,.5);c.restore()}
 if(pw==='Aqua'){c.fillStyle=crgba(a,.5);c.beginPath();c.ellipse(x,y,H*.22,H*.035,0,0,7);c.fill();c.strokeStyle=crgba(b,.55);c.lineWidth=3;c.beginPath();c.moveTo(x-H*.15,y-H*.55);c.quadraticCurveTo(x-H*.17,y-H*.2,x-H*.12,y-H*.05);c.moveTo(x+H*.15,y-H*.55);c.quadraticCurveTo(x+H*.17,y-H*.2,x+H*.12,y-H*.05);c.stroke();for(let i=0;i<7;i++){c.fillStyle=crgba(b,.8);c.beginPath();c.ellipse(x+(R()-.5)*H*.3,y-H*R()*.9,3,6,0,0,7);c.fill()}}
 if(pw==='Thrum'){c.strokeStyle=crgba(a,.8);c.lineWidth=3;for(let i=0;i<3;i++){c.beginPath();c.moveTo(x+H*.2+i*10,y-H*.8);c.lineTo(x+H*.2+i*10,y-H*.4);c.stroke();c.beginPath();c.moveTo(x-H*.2-i*10,y-H*.8);c.lineTo(x-H*.2-i*10,y-H*.4);c.stroke()}}
 if(pw==='Draw'){c.strokeStyle=b;c.lineWidth=4;for(let i=0;i<3;i++){c.beginPath();c.ellipse(x,y-H*(.25+i*.22),H*.2,H*.05,0,0,7);c.stroke()}}
 if(pw==='Dawnlight'){c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba(a,.9);c.lineWidth=4;c.beginPath();c.ellipse(x,y-H*.5,H*.2,H*.52,0,0,7);c.stroke();G(c,x,y-H*.88,H*.15,'#ffffff',.8);c.restore()}}
// top-down read: player at (x,y) facing +x, scale px per metre
function topRead(c,pw,x,y,m,clip){const [a,b]=PWC[pw];c.save();if(clip){c.beginPath();c.rect(...clip);c.clip()}c.translate(x,y);c.strokeStyle='rgba(255,255,255,.15)';c.lineWidth=1;for(let i=1;i<=4;i++){c.beginPath();c.arc(0,0,i*m,0,7);c.stroke()}
 const fill=(f)=>{c.fillStyle=crgba(a==='#2A1A4A'?b:a,.35);c.strokeStyle=crgba(a==='#2A1A4A'?b:a,.9);c.lineWidth=3;c.beginPath();f();c.fill();c.stroke()};
 let foes=[],dim='';
 if(pw==='Pyre'){const h=190/2*Math.PI/180;fill(()=>{c.moveTo(0,0);c.arc(0,0,2.2*m,-h,h);c.closePath()});foes=[[1.6,-.8,1],[1.8,.6,1],[-.4,-1.6,1],[-1.8,.4,0]];dim='190 deg, 2.2 m'}
 if(pw==='Hoarfrost'){fill(()=>c.arc(0,0,2.5*m,0,7));foes=[[1.8,.4,1],[-1.2,1.4,1],[.2,-2.1,1],[3.2,-.6,0]];dim='all round, 2.5 m'}
 if(pw==='Volt'){fill(()=>{c.rect(0,-.45*m,3.5*m,.9*m)});foes=[[3.3,0,1],[1.6,1.6,0]];dim='lunge 3.5 m'}
 if(pw==='Aqua'){fill(()=>{c.moveTo(0,0);c.arc(0,0,2.4*m,-.9,.9);c.closePath()});foes=[[1.8,.3,1],[1.5,-1,1],[-1,1.5,0]];dim='~100 deg, 2.4 m'}
 if(pw==='Thrum'){fill(()=>{c.moveTo(0,0);c.arc(0,0,1.8*m,-.4,.4);c.closePath()});foes=[[1.5,.1,1],[2.6,1.2,0]];dim='single target, 1.8 m'}
 if(pw==='Draw'){fill(()=>{c.rect(0,-.3*m,4*m,.6*m)});foes=[[3.7,0,1]];dim='2.2x reach (~4 m)';c.strokeStyle=b;c.lineWidth=3;c.beginPath();c.moveTo(3.4*m,0);c.lineTo(1.2*m,0);c.stroke();c.fillStyle=b;c.beginPath();c.moveTo(1.2*m,-10);c.lineTo(.8*m,0);c.lineTo(1.2*m,10);c.fill()}
 if(pw==='Dawnlight'){fill(()=>{c.moveTo(0,0);c.arc(0,0,3*m,-.7,.7);c.closePath()});foes=[[2.4,.5,1],[1.8,-1,1],[3.6,1.6,0]];dim='80 deg cone, 3 m'}
 foes.forEach(([fx,fz,hit])=>{c.fillStyle=hit?(a==='#2A1A4A'?b:a):'#6a6070';c.beginPath();c.arc(fx*m,fz*m,9,0,7);c.fill();if(hit){c.strokeStyle='#fff';c.lineWidth=2;c.stroke()}});
 c.fillStyle='#e8a05a';c.beginPath();c.arc(0,0,12,0,7);c.fill();c.fillStyle='#231f1a';c.beginPath();c.moveTo(14,0);c.lineTo(4,-6);c.lineTo(4,6);c.fill();
 c.restore();lab(c,dim,x,y+4.3*m,'center','18px "JetBrains Mono",monospace','rgba(255,250,240,.75)')}
// one weave strip: step 1 normal swing, press, the art, top-down read
function weaveStrip(c,W,H,pw,fam){sky(c,W,H);const pw4=W/4,gy=H-70,k=(H*.52)/1.79;const [a,b]=PWC[pw];
 [['1  String step',0],['2  Power pressed (14 energy)',1],['3  The art',2],['Read from above',3]].forEach(([t,i])=>panel(c,i*pw4+8,8,pw4-16,H-16,t));
 for(let i=0;i<3;i++)floor(c,i*pw4+20,gy,pw4-40);
 // 1
 let x=pw4*.42;swing(c,x+k*.15,gy-k*1.2,k*.7,fam);hero(c,x,gy,k);foe(c,x+k*1.05,gy,k*.95);postureBar(c,x+k*1.05,gy-k*1.95,90,.35);
 lab(c,fam+' string, '+(fam==='Slash'?'rising cut':'first swing'),i0(0),H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 // 2
 x=pw4*1.42;hero(c,x,gy,k,pw);c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba(a==='#2A1A4A'?b:a,.7);c.lineWidth=6;c.beginPath();c.arc(x+k*.2,gy-k*1.2,k*.55,-2.2,-1.2);c.stroke();c.restore();foe(c,x+k*1.05,gy,k*.95);postureBar(c,x+k*1.05,gy-k*1.95,90,.35);
 lab(c,'off hand flares, blade takes the tint',i0(1),H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 // 3
 x=pw4*2.3;const fx=pw==='Volt'||pw==='Draw'?x+k*1.75:x+k*1.05;artFx(c,pw,x+k*.2,gy-k*1.05,k*.75);hero(c,x+(pw==='Volt'?k*.6:0),gy,k);foe(c,fx,gy,k*.95);foeMark(c,pw,fx,gy,k*1.7);
 postureBar(c,fx,gy-k*1.95,90,pw==='Thrum'?.85:pw==='Hoarfrost'?.62:.5,pw==='Thrum'||pw==='Hoarfrost');
 if(pw==='Aqua'||pw==='Dawnlight'){for(let i=0;i<6;i++){const R=rng(i*7+3);G(c,x-k*.25+R()*k*.5,gy-k*(.4+R()*1.2),14,pw==='Aqua'?'#bff2e0':'#fff6d8',.8)}}
 lab(c,ARTS[pw].art,i0(2),H-28,'left','700 20px "Source Sans 3",sans-serif','rgba(255,250,240,.9)');
 topRead(c,pw,pw4*3+pw4*.36,H*.5,Math.min(56,pw4*.1),[pw4*3+10,50,pw4-20,H-60]);
 function i0(i){return i*pw4+28}}
const ARTS={
 Pyre:{art:'Flame arc',does:'190 deg burning sweep; every foe in the arc catches fire.',look:'A wide crescent of flame tongues that trails the blade, red core #E0442A, orange edge #FF7A2E. Struck foes carry small body flames (the Burning status).',time:'trail 220 ms, flames on foes for the Burning time'},
 Hoarfrost:{art:'Shatter slam',does:'Frost burst all round you; chills; chilled foes take a posture crack.',look:'The blade hits the ground, a ring of ice shards bursts out flat, white #EAF4FF with blue #96C4FF. Chilled foes rime from the boots up; a posture crack shows as a white tick on the posture bar.',time:'burst 300 ms, shards melt in 1.2 s'},
 Volt:{art:'Lightning lunge',does:'3.5 m lunge; leaves the foe charged and stunned.',look:'The player becomes a violet streak for the lunge, three forked bolts along it, #C77DFF with #F2E6FF core. The foe crackles with small arcs (charged) and stands rigid (stunned).',time:'streak 160 ms, crackle for the charge time'},
 Aqua:{art:'Undertow',does:'Soaks every foe it touches and mends you a little (no extra damage).',look:'A curling wave follows the blade and drops on the foes, deep blue #245CDC with a pale crest. Soaked foes drip. Pale mend motes rise off the player.',time:'wave 350 ms, drips for the Soaked time'},
 Thrum:{art:'Ringing blow',does:'38 posture (the breaker); rattles the foe.',look:'No trail glow: the hit rings. Teal #3FE0B0 sound rings open both ways from the impact; the foe shakes in place. The posture bar jumps most of the way.',time:'rings 400 ms, rattle 0.6 s'},
 Draw:{art:'Reeling hook',does:'2.2x reach; drags the foe in and holds it in Draw\'s grip (sets up Slam).',look:'A dark tether #2A1A4A with violet #6B4FA8 edge leaps from the blade tip, hooks the foe and reels it in. Gripped foes wear violet bands.',time:'tether 250 ms out, 300 ms pull, grip for the hold time'},
 Dawnlight:{art:'Dawn cut',does:'Dazzles and reveals foes in the arc; mends you a little.',look:'A fan of warm dawn light #FFE296 opens from the swing. Dazzled foes flinch with a bright face-glow; revealed foes keep a gold outline (visible through cover). Mend motes rise off the player.',time:'fan 250 ms, outline for the reveal time'}};
// the four returning casts (crouched second casts and one passive)
function castLoad(c,W,H){sky(c,W,H,'#14162a','#20223a','#2a2a44');const p=W/3,gy=H-70,k=H*.5/1.79,[a,b]=PWC.Volt;
 panel(c,8,8,p-16,H-16,'Crouch + Volt: Load');panel(c,p+8,8,p-16,H-16,'Stacks on the target (1, then 3 heavy)');panel(c,2*p+8,8,p-16,H-16,'Shock or Discharge spends them');for(let i=0;i<3;i++)floor(c,i*p+20,gy,p-40);
 let x=p*.35;hero(c,x,gy,k*.82,null,{pose:'cast',power:a});c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba(a,.55);c.lineWidth=3;c.setLineDash([6,10]);c.beginPath();c.moveTo(x+k*.3,gy-k*1.1);c.quadraticCurveTo(x+k*.8,gy-k*1.5,x+k*1.3,gy-k*1.1);c.stroke();c.setLineDash([]);c.restore();foe(c,x+k*1.35,gy,k*.95);
 lab(c,'quiet: no flash, no sound cue for the foe',28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 x=p*1.5;foe(c,x,gy,k*1.1);[1,2,3].forEach(i=>{c.strokeStyle=crgba(a,.9);c.lineWidth=4;c.beginPath();c.ellipse(x,gy-k*(.7+i*.22),k*.24,k*.05,0,0,7);c.stroke();G(c,x+k*.24,gy-k*(.7+i*.22),12,a,.7)});lab(c,'one thin violet band per stack, around the body',p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 x=p*2.45;foe(c,x,gy,k*1.1);c.save();c.globalCompositeOperation='lighter';for(let i=0;i<6;i++)bolt(c,x,gy-k*1.1,x+Math.cos(i)*k*.9,gy-k*1.1+Math.sin(i)*k*.7,crgba(i%2?a:b,.85),4,i*11+5);G(c,x,gy-k*1.1,k*.7,a,.8);c.restore();lab(c,'bands snap and discharge in one burst',2*p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)')}
function castShroud(c,W,H){sky(c,W,H,'#2a2448','#5a4a5e','#8a6a60');const p=W/3,gy=H-70,k=H*.5/1.79,[a,b]=PWC.Dawnlight;
 panel(c,8,8,p-16,H-16,'Crouch + Dawnlight: Shroud');panel(c,p+8,8,p-16,H-16,'Hidden inside');panel(c,2*p+8,8,p-16,H-16,'Size by charge (4 m x0.75 to x1.25)');for(let i=0;i<3;i++)floor(c,i*p+20,gy,p-40);
 const dome=(x,r,al=1)=>{c.fillStyle=`rgba(8,8,14,${.88*al})`;c.beginPath();c.ellipse(x,gy,r,r*.8,0,Math.PI,0);c.fill();const R=rng(r|0);c.save();c.globalCompositeOperation='lighter';for(let i=0;i<18;i++){const t=Math.PI+R()*Math.PI;G(c,x+Math.cos(t)*r,gy+Math.sin(t)*r*.8,10,a,.6*al)}c.restore()};
 let x=p*.3;hero(c,x,gy,k*.82,null,{pose:'cast',power:a});dome(x+k*1.2,k*.75);lab(c,'a dark dome at the aim point, warm motes on the rim',28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 x=p*1.5;dome(x,k*1.1);c.globalAlpha=.18;hero(c,x,gy,k);c.globalAlpha=1;foe(c,x+k*1.5,gy,k*.95);c.fillStyle='rgba(255,250,240,.85)';c.font='700 34px "Source Sans 3"';c.textAlign='center';c.fillText('?',x+k*1.5,gy-k*2);lab(c,'inside you are a faint shape; foes lose you',p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 [.75,1,1.25].forEach((s,i)=>{dome(2*p+p*(.22+i*.29),k*.55*s);lab(c,'x'+s,2*p+p*(.22+i*.29),gy-k*.55*s*.8-18,'center','18px "JetBrains Mono",monospace','rgba(255,250,240,.75)')});lab(c,'6 s, then the dome thins from the top',2*p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)')}
function castWeld(c,W,H){sky(c,W,H);const p=W/3,gy=H-70,k=H*.5/1.79,[a,b]=PWC.Thrum;
 panel(c,8,8,p-16,H-16,'Crouch + Thrum: Weld prop');panel(c,p+8,8,p-16,H-16,'A loose prop locks (10 s)');panel(c,2*p+8,8,p-16,H-16,'A living foe is pinned (1.2 to 2.8 s)');for(let i=0;i<3;i++)floor(c,i*p+20,gy,p-40);
 const staple=(x,y,r)=>{c.save();c.globalCompositeOperation='lighter';for(let i=0;i<3;i++){c.strokeStyle=crgba(i%2?b:a,.8-i*.2);c.lineWidth=4;c.beginPath();c.ellipse(x,y,r*(1+i*.25),r*.3*(1+i*.25),0,0,7);c.stroke()}c.restore()};
 let x=p*.3;hero(c,x,gy,k*.82,null,{pose:'cast',power:a});prop(c,x+k*1.3,gy,k*.9,'crate');staple(x+k*1.3,gy-k*.3,k*.35);lab(c,'a cast at a crate, barrel, cart or plank',28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 x=p*1.5;c.save();c.translate(x,gy-k*.9);c.rotate(-.35);prop(c,0,k*.45,k*.9,'barrel');c.restore();staple(x,gy-k*.75,k*.4);c.strokeStyle=crgba(a,.6);c.setLineDash([8,8]);c.lineWidth=3;c.beginPath();c.moveTo(x,gy-k*.5);c.lineTo(x,gy);c.stroke();c.setLineDash([]);
 lab(c,'held where it was, even mid-fall: a step, a wall, a shield',p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 x=p*2.5;foe(c,x,gy,k*1.05);staple(x,gy-6,k*.4);staple(x,gy-k*.25,k*.32);lab(c,'rings at the feet; bigger foes break free sooner',2*p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)')}
function castFlare(c,W,H){sky(c,W,H,'#2a2448','#6a4a58','#c88a62');const p=W/3,gy=H-70,k=H*.5/1.79,[a,b]=PWC.Dawnlight;
 panel(c,8,8,p-16,H-16,'Full-charge Mend');panel(c,p+8,8,p-16,H-16,'Careless flare: your view (1.5 s)');panel(c,2*p+8,8,p-16,H-16,'Back to normal');for(let i of [0,2])floor(c,i*p+20,gy,p-40);
 let x=p*.45;G(c,x,gy-k*1.05,k*.9,a,.9);hero(c,x,gy,k,null,{pose:'cast',power:a});lab(c,'the mend lands, and the light is too much',28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 // first-person view frame: street, then the glare and vignette
 const vx=p+28,vy=56,vw=p-56,vh=H-140;c.save();c.beginPath();c.rect(vx,vy,vw,vh);c.clip();sky(c,W,H,'#2a2448','#6a4a58','#c88a62');c.fillStyle='#3a3640';c.fillRect(vx,vy+vh*.72,vw,vh);for(let i=0;i<5;i++){c.fillStyle='#2a2838';c.fillRect(vx+i*vw/5+10,vy+vh*.3,vw/5-24,vh*.42)}foe(c,vx+vw*.6,vy+vh*.86,vh*.45/1.79);
 c.globalCompositeOperation='lighter';G(c,vx+vw*.5,vy+vh*.5,vw*.7,a,.6);G(c,vx+vw*.5,vy+vh*.5,vw*.3,'#ffffff',.55);c.globalCompositeOperation='source-over';
 const vg=c.createRadialGradient(vx+vw/2,vy+vh/2,vh*.25,vx+vw/2,vy+vh/2,vw*.75);vg.addColorStop(0,'rgba(0,0,0,0)');vg.addColorStop(1,'rgba(10,8,14,.85)');c.fillStyle=vg;c.fillRect(vx,vy,vw,vh);c.restore();
 c.strokeStyle='rgba(255,255,255,.3)';c.strokeRect(vx,vy,vw,vh);lab(c,'white-gold glare, dark edges; enemies blur to shapes',p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)');
 x=p*2.45;hero(c,x,gy,k);foe(c,x+k*1.1,gy,k*.95);lab(c,'a half-charge Mend never flares',2*p+28,H-28,'left','18px "Source Sans 3",sans-serif','rgba(255,250,240,.7)')}
