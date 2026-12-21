// Player move key poses (side view, facing right) for animation reference. 2-bone IK on arms and legs, toon bands, no outlines.
// Needs fig2.js (cmix, crgba, AMB), dress.js (rng, G), combat.js (WEAPONS, weaponDraw, FAM).
const PC={coat:'#655a48',coat2:'#4e4538',trou:'#2b2d3a',skin:'#c98f69',hair:'#2e2018',scarf:'#9a5b43',boot:'#3a2c22'};
function ik(ax,ay,bx,by,l1,l2,bend){let dx=bx-ax,dy=by-ay,d=Math.hypot(dx,dy);const mx=l1+l2-1e-4;if(d>mx){bx=ax+dx/d*mx;by=ay+dy/d*mx;dx=bx-ax;dy=by-ay;d=mx}
 const a=Math.atan2(dy,dx),cA=Math.acos(Math.max(-1,Math.min(1,(l1*l1+d*d-l2*l2)/(2*l1*d))));const t=a+bend*cA;return[[ax+Math.cos(t)*l1,ay+Math.sin(t)*l1],[bx,by]]}
function seg(c,a,b,w,col){c.strokeStyle=col;c.lineCap='round';c.lineWidth=w;c.beginPath();c.moveTo(a[0],a[1]);c.lineTo(b[0],b[1]);c.stroke()}
// pose: rx root x, cr crouch (m), lean (deg, + forward), ff/fb front/back foot [x,y], h front hand [x,y], b back hand [x,y], w weapon deg (0 forward, -90 up), wid weapon id, glow power colour on back hand
function pPose(c,X,Y,s,P,o={}){c.save();c.translate(X+(P.rx||0)*s,Y);c.scale(s,s);c.globalAlpha=o.alpha??1;
 const hipY=-.95+(P.cr||0),L=(P.lean||0)*Math.PI/180,tor=.56,shX=Math.sin(L)*tor,shY=hipY-Math.cos(L)*tor;
 const ff=P.ff||[.18,0],fb=P.fb||[-.2,0],h=P.h||[.3,-1.1],b=P.b||[-.1,-1.05];const dark=x=>cmix(x,AMB,.35);
 const leg=(f,col)=>{const [k,ft]=ik(0,hipY,f[0],f[1]-.06,.47,.47,1);seg(c,[0,hipY],k,.15,col);seg(c,k,ft,.12,col);c.fillStyle=col===PC.trou?PC.boot:dark(PC.boot);c.beginPath();c.roundRect(ft[0]-.06,ft[1]-.02,.2,.08,.03);c.fill()};
 const arm=(hd,col,skin)=>{const [e,w]=ik(shX,shY+.04,hd[0],hd[1],.3,.29,1);seg(c,[shX,shY+.04],e,.1,col);seg(c,e,w,.085,col);c.fillStyle=skin;c.beginPath();c.arc(w[0],w[1],.045,0,7);c.fill()};
 const wpn=()=>{if(!P.wid)return;const W=WEAPONS.find(x=>x.id===P.wid);c.save();c.translate(h[0],h[1]);c.rotate((P.w||0)*Math.PI/180);W.d(c);c.restore()};
 // back side
 arm(b,dark(PC.coat),dark(PC.skin));leg(fb,dark(PC.trou));
 if(P.glow){const ga=o.alpha??1;c.save();c.globalAlpha=1;G(c,b[0],b[1],.28,P.glow,.95*ga);G(c,b[0],b[1],.1,'#ffffff',.6*ga);c.restore()}
 if(P.two)wpn();
 // torso (coat with tail)
 c.save();c.translate(0,hipY);c.rotate(L);c.fillStyle=PC.coat;c.beginPath();c.roundRect(-.14,-tor,.3,tor+.05,.08);c.fill();c.fillStyle=PC.coat2;c.beginPath();c.moveTo(-.15,0);c.lineTo(.16,0);c.lineTo(.13,.3);c.lineTo(-.2,.32);c.fill();
 c.fillStyle=dark(PC.coat);c.fillRect(.05,-tor,.11,tor+.05);c.fillStyle=PC.scarf;c.fillRect(-.12,-tor-.02,.27,.07);c.fillStyle='#4a3628';c.fillRect(-.14,-.06,.3,.05);c.restore();
 // head
 c.save();c.translate(shX+Math.sin(L)*.14,shY-.16);c.rotate(L*.5+(P.head||0)*Math.PI/180);c.fillStyle=PC.skin;c.beginPath();c.ellipse(.01,0,.1,.12,0,0,7);c.fill();c.fillStyle=dark(PC.skin);c.beginPath();c.ellipse(-.03,0,.06,.11,0,0,7);c.fill();
 c.fillStyle=PC.hair;c.beginPath();c.ellipse(-.02,-.06,.11,.08,-.2,Math.PI*.9,Math.PI*2.15);c.fill();c.fillStyle='#1c1612';c.fillRect(.07,-.02,.02,.02);c.restore();
 leg(ff,PC.trou);if(!P.two)wpn();arm(h,PC.coat,PC.skin);
 c.restore()}
// weapon tip in world for arcs
function tipOf(P,s,X,Y){const W=WEAPONS.find(x=>x.id===P.wid);const a=(P.w||0)*Math.PI/180,l=W?W.len*.85:.5;const h=P.h;return[X+((P.rx||0)+h[0]+Math.cos(a)*l)*s,Y+(h[1]+Math.sin(a)*l)*s]}
function lab2(c,t,x,y,al='left',f='600 20px "Source Sans 3",sans-serif',col='rgba(255,250,240,.9)'){c.font=f;c.fillStyle=col;c.textAlign=al;c.fillText(t,x,y)}
// a move card: keys = [[label, frame, pose, tag]], timing = [[name, frames, col]]
function moveStrip(c,W,H,keys,timing,o={}){const g=c.createLinearGradient(0,0,0,H);g.addColorStop(0,'#24263a');g.addColorStop(1,'#3a3448');c.fillStyle=g;c.fillRect(0,0,W,H);
 const n=keys.length,cw=(W-40)/n,gy=H-150,s=Math.min(165,cw*.55);c.fillStyle='#4a4458';c.fillRect(0,gy,W,4);
 keys.forEach(([t,f,P,tag],i)=>{const x=20+cw*(i+.42);c.fillStyle='rgba(255,255,255,.035)';if(i%2)c.fillRect(20+cw*i,0,cw,gy);
  if(tag==='hit'&&o.trail){const fam=FAM[o.trail];const prev=keys[i-1]?.[2];if(prev&&prev.wid){const a=tipOf(prev,s,x,gy),b=tipOf(P,s,x,gy);c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba(fam.col,.55);c.lineWidth=14;c.beginPath();c.moveTo(a[0],a[1]);c.quadraticCurveTo((a[0]+b[0])/2,Math.min(a[1],b[1])-30*(o.arcUp??1),b[0],b[1]);c.stroke();c.restore()}}
  if(keys[i-1]&&o.ghost!==false)pPose(c,x,gy,s,keys[i-1][2],{alpha:.16});
  pPose(c,x,gy,s,P);
  if(tag==='hit'){const tp=tipOf(P,s,x,gy);G(c,tp[0],tp[1],38,'#fff2d8',.7)}
  if(tag==='block'){const tp=tipOf(P,s,x,gy);hitFx(c,tp[0]-20,tp[1]+50,60,'metal')}
  if(tag==='flash'){G(c,x+s*.45,gy-s*1.2,90,'#ffffff',.8)}
  lab2(c,t,x,gy+34,'center','700 21px "Source Sans 3",sans-serif');lab2(c,'f'+f,x,gy+58,'center','18px "JetBrains Mono",monospace','rgba(232,160,90,.95)')});
 // timing bar
 const tot=timing.reduce((a,t)=>a+t[1],0),bx=40,bw=W-80,by=H-58;let cx=bx;timing.forEach(([nm,fr,col])=>{const w=bw*fr/tot;c.fillStyle=col;c.fillRect(cx,by,w-2,26);lab2(c,nm+' '+fr+'f',cx+8,by+19,'left','600 16px "Source Sans 3",sans-serif',col==='#e8e0d0'?'#231f1a':'rgba(255,250,240,.95)');cx+=w});
 lab2(c,tot+' frames at 60 fps ('+(tot/60).toFixed(2)+' s)',W-40,by-10,'right','16px "JetBrains Mono",monospace','rgba(255,250,240,.7)')}
const TC={ant:'#5a5f8a',act:'#c0602a',rec:'#4a5a4a',can:'#8a7a3a',iframe:'#2a7a8a',par:'#e8e0d0'};
// ---- key pose library (metres; hand positions relative to root)
const K={
 ready:{wid:'street_cleaver',h:[.28,-1.0],w:-55,b:[.02,-1.02],ff:[.22,0],fb:[-.24,0],lean:4,cr:.03},
 // Slash: Street Cleaver
 rc_a:{wid:'street_cleaver',h:[-.12,-.7],w:120,b:[.15,-1.05],ff:[.24,0],fb:[-.3,0],lean:-6,cr:.08},
 rc_h:{wid:'street_cleaver',h:[.42,-1.42],w:-70,b:[-.12,-1.0],ff:[.32,0],fb:[-.26,0],lean:6,cr:.02,head:-8},
 rc_f:{wid:'street_cleaver',h:[.2,-1.6],w:-120,b:[-.15,-1.05],ff:[.3,0],fb:[-.26,0],lean:2},
 rt_h:{wid:'street_cleaver',h:[.5,-.85],w:40,b:[-.18,-1.0],ff:[.36,0],fb:[-.26,0],lean:14,cr:.1},
 rt_f:{wid:'street_cleaver',h:[.1,-.65],w:150,b:[-.15,-1.05],ff:[.34,0],fb:[-.28,0],lean:10,cr:.1},
 cl_a:{wid:'street_cleaver',h:[-.35,-1.25],w:-160,b:[.25,-1.1],ff:[.28,0],fb:[-.36,0],lean:-12,cr:.12,head:6},
 cl_h:{wid:'street_cleaver',h:[.6,-1.05],w:0,b:[.4,-1.15],ff:[.55,0],fb:[-.3,0],lean:16,cr:.14,rx:.15},
 cl_f:{wid:'street_cleaver',h:[.15,-1.1],w:165,b:[.55,-1.2],ff:[.55,0],fb:[-.25,0],lean:12,cr:.12,rx:.2},
 // Pierce: Guard Flechette
 fl_r:{wid:'flechette',h:[.12,-.95],w:-5,b:[-.05,-1.0],ff:[.24,0],fb:[-.26,0],lean:2,cr:.05},
 th_h:{wid:'flechette',h:[.58,-1.1],w:0,b:[-.3,-.95],ff:[.36,0],fb:[-.28,0],lean:12,cr:.08},
 tw_c:{wid:'flechette',h:[.05,-1.05],w:-3,b:[-.2,-.98],ff:[.34,0],fb:[-.26,0],lean:4,cr:.08},
 tw_h:{wid:'flechette',h:[.6,-1.18],w:-3,b:[-.32,-.95],ff:[.4,0],fb:[-.26,0],lean:14,cr:.08},
 dl_a:{wid:'flechette',h:[-.2,-.95],w:-2,b:[.25,-1.1],ff:[.3,0],fb:[-.45,0],lean:-8,cr:.22},
 dl_h:{wid:'flechette',h:[.7,-.82],w:3,b:[-.5,-.95],ff:[.62,0],fb:[-.5,0],lean:24,cr:.26,rx:.6},
 dl_f:{wid:'flechette',h:[.55,-.9],w:2,b:[-.3,-1.0],ff:[.58,0],fb:[-.3,0],lean:14,cr:.18,rx:.75},
 // Jab: Shadow Needle
 nd_r:{wid:'shadow_needle',h:[.2,-1.1],w:-10,b:[.05,-1.15],ff:[.2,0],fb:[-.24,0],lean:6,cr:.1},
 jb_h:{wid:'shadow_needle',h:[.5,-1.2],w:-4,b:[.08,-1.18],ff:[.26,0],fb:[-.24,0],lean:12,cr:.1},
 jb_h2:{wid:'shadow_needle',h:[.52,-1.08],w:2,b:[.06,-1.2],ff:[.28,0],fb:[-.22,0],lean:13,cr:.12},
 jb_h3:{wid:'shadow_needle',h:[.48,-1.28],w:-8,b:[.1,-1.15],ff:[.26,0],fb:[-.24,0],lean:10,cr:.1},
 gs_a:{wid:'shadow_needle',h:[-.05,-.85],w:-25,b:[.3,-1.15],ff:[.3,0],fb:[-.3,0],lean:6,cr:.2},
 gs_h:{wid:'shadow_needle',h:[.55,-.95],w:-25,b:[.35,-1.12],ff:[.5,0],fb:[-.26,0],lean:22,cr:.22,rx:.25},
 // Blunt: Iron Maul (both hands)
 ml_r:{wid:'iron_maul',two:1,h:[.22,-.95],w:-40,b:[.08,-.88],ff:[.24,0],fb:[-.28,0],lean:4,cr:.06},
 bs_h:{wid:'iron_maul',two:1,h:[.5,-1.05],w:-8,b:[.32,-1.0],ff:[.4,0],fb:[-.3,0],lean:14,cr:.1},
 bh_a:{wid:'iron_maul',two:1,h:[.45,-1.15],w:-100,b:[.3,-1.05],ff:[.36,0],fb:[-.3,0],lean:10,cr:.1},
 bh_h:{wid:'iron_maul',two:1,h:[-.1,-1.0],w:170,b:[.05,-1.0],ff:[.32,0],fb:[-.3,0],lean:-4,cr:.1},
 oh_a:{wid:'iron_maul',two:1,h:[-.1,-1.75],w:-150,b:[-.02,-1.6],ff:[.3,0],fb:[-.32,0],lean:-14,cr:.04,head:-6},
 oh_h:{wid:'iron_maul',two:1,h:[.55,-.55],w:75,b:[.4,-.6],ff:[.45,0],fb:[-.35,0],lean:34,cr:.3},
 // defence and utility (Street Cleaver)
 gd:{wid:'street_cleaver',h:[.3,-1.05],w:-80,b:[.32,-1.32],ff:[.24,0],fb:[-.32,0],lean:-2,cr:.14},
 pr_a:{wid:'street_cleaver',h:[.36,-1.2],w:-60,b:[.0,-1.05],ff:[.26,0],fb:[-.3,0],lean:2,cr:.1},
 pr_h:{wid:'street_cleaver',h:[.42,-1.32],w:-110,b:[-.05,-1.0],ff:[.24,0],fb:[-.32,0],lean:-6,cr:.12},
 pr_r:{wid:'street_cleaver',h:[.48,-1.05],w:-20,b:[-.08,-1.02],ff:[.3,0],fb:[-.28,0],lean:12,cr:.1},
 dg_a:{wid:'street_cleaver',h:[.2,-.8],w:-30,b:[-.05,-.85],ff:[.2,0],fb:[-.22,0],lean:10,cr:.3},
 dg_m:{wid:'street_cleaver',h:[-.2,-.65],w:-20,b:[-.45,-.75],ff:[.1,-.25],fb:[-.4,-.1],lean:-22,cr:.25,rx:-.6},
 dg_l:{wid:'street_cleaver',h:[.1,-.8],w:-40,b:[-.2,-.9],ff:[.24,0],fb:[-.3,0],lean:6,cr:.22,rx:-1.0},
 fn_a:{wid:'street_cleaver',h:[-.05,-1.75],w:-140,b:[.05,-1.7],ff:[.3,0],fb:[-.3,0],lean:-6,cr:.05},
 fn_h:{wid:'street_cleaver',h:[.55,-.5],w:60,b:[.35,-.75],ff:[.5,0],fb:[-.32,0],lean:36,cr:.35},
 pw_a:{wid:'street_cleaver',h:[.45,-1.1],w:-30,b:[-.25,-1.05],ff:[.3,0],fb:[-.3,0],lean:8,cr:.08},
 pw_p:{wid:'street_cleaver',h:[.2,-1.3],w:-100,b:[.55,-1.15],ff:[.34,0],fb:[-.28,0],lean:12,cr:.1}};
const KEYS=(o,glow)=>Object.assign({},o,glow?{glow}:{});
const MOVES=[
 {id:'slash',fam:'Slash',n:'Street Cleaver string (Slash)',w:'street_cleaver',rows:[
  {n:'Rising cut',keys:[['ready',0,K.ready],['low wind',4,K.rc_a],['contact',9,K.rc_h,'hit'],['follow',14,K.rc_f]],t:[['anticipation',6,TC.ant],['active',5,TC.act],['recovery',10,TC.rec],['cancel to next',12,TC.can]],note:'Blade starts low behind the front knee and rises across the body. Hips lead by 2 frames; the head follows the blade.'},
  {n:'Return cut (120 deg arc)',keys:[['from high',0,K.rc_f],['contact',6,K.rt_h,'hit'],['follow',12,K.rt_f]],t:[['anticipation',4,TC.ant],['active',5,TC.act],['recovery',10,TC.rec],['cancel to next',12,TC.can]],note:'No reset: the follow-through of the Rising cut is this move\'s windup. Weight drops into the front knee on contact.'},
  {n:'Cleave (finisher: 170 deg, x1.6, shove)',keys:[['coil',0,K.rc_f],['wind back',8,K.cl_a],['contact',15,K.cl_h,'hit'],['shove',20,K.cl_f]],t:[['anticipation',12,TC.ant],['active',6,TC.act],['shove',4,TC.act],['recovery',18,TC.rec]],note:'Big readable coil: shoulders turn away, blade behind the head. A half step in on contact (0.15 m root move); the off hand shoves on the follow. Camera shake on contact.'}]},
 {id:'pierce',fam:'Pierce',n:'Guard Flechette string (Pierce)',w:'flechette',rows:[
  {n:'Thrust',keys:[['ready',0,K.fl_r],['contact',6,K.th_h,'hit']],t:[['anticipation',4,TC.ant],['active',4,TC.act],['recovery',9,TC.rec],['cancel to next',12,TC.can]],note:'Straight line from the hip, blade level. The back arm swings back to balance.'},
  {n:'Twin thrust (long reach)',keys:[['retract',0,K.tw_c],['first',4,K.th_h,'hit'],['retract',8,K.tw_c],['second',12,K.tw_h,'hit']],t:[['active',4,TC.act],['retract',4,TC.ant],['active',4,TC.act],['recovery',10,TC.rec],['cancel to next',12,TC.can]],note:'Two quick thrusts, the second a hand higher and longer. Feet stay planted; only the front foot slides.'},
  {n:'Driving lunge (finisher: x1.7, 2.2 m)',keys:[['load',0,K.dl_a],['launch',6,K.dl_h,'hit'],['plant',16,K.dl_f]],t:[['anticipation',10,TC.ant],['lunge (travel 2.2 m)',10,TC.act],['recovery',16,TC.rec]],note:'Deep load on the back leg, then the whole body travels 2.2 m (drawn shorter here). Blade stays level the whole way; that line is the tell for co-op partners.'}]},
 {id:'jab',fam:'Jab',n:'Shadow Needle string (Jab)',w:'shadow_needle',rows:[
  {n:'Jab, jab, jab (x0.7 time)',keys:[['ready',0,K.nd_r],['jab 1',3,K.jb_h,'hit'],['jab 2',8,K.jb_h2,'hit'],['jab 3',13,K.jb_h3,'hit']],t:[['active',3,TC.act],['reset',5,TC.ant],['active',3,TC.act],['reset',5,TC.ant],['active',3,TC.act],['cancel to next',10,TC.can]],note:'Small and close. Each jab lands at a different height (chest, belly, throat line) so the three read as three. The off hand stays up by the chin.'},
  {n:'Gut stab (finisher, x2 from behind)',keys:[['dip',0,K.gs_a],['stab',7,K.gs_h,'hit']],t:[['anticipation',6,TC.ant],['active',4,TC.act],['hold',6,TC.act],['recovery',14,TC.rec]],note:'Step in under the guard, blade angled up, off hand braces the foe\'s shoulder. A short hold on contact sells it; no blood, a pale flash only.'}]},
 {id:'blunt',fam:'Blunt',n:'Iron Maul string (Blunt, both hands)',w:'iron_maul',rows:[
  {n:'Bash',keys:[['ready',0,K.ml_r],['bash',8,K.bs_h,'hit']],t:[['anticipation',7,TC.ant],['active',5,TC.act],['recovery',12,TC.rec],['cancel to next',14,TC.can]],note:'The head is driven forward like a ram, both hands on the haft.'},
  {n:'Backhand',keys:[['high wind',0,K.bh_a],['backhand',9,K.bh_h,'hit']],t:[['anticipation',8,TC.ant],['active',6,TC.act],['recovery',12,TC.rec],['cancel to next',14,TC.can]],note:'The maul head swings back across behind the player. Hips turn fully; weight on the back foot.'},
  {n:'Overhead (finisher: x1.9, 40 posture)',keys:[['raise',0,K.ml_r],['top',14,K.oh_a],['slam',22,K.oh_h,'hit']],t:[['anticipation',18,TC.ant],['active',6,TC.act],['recovery',24,TC.rec]],note:'The slowest tell in the player\'s kit: the maul climbs over the head and hangs for 4 frames. Slam into the ground; dust ring and shake.'}]},
 {id:'defence',fam:'Slash',n:'Dodge, parry, block, finisher, power press',w:'street_cleaver',rows:[
  {n:'Dodge (back-step)',keys:[['load',0,K.dg_a],['airborne',5,K.dg_m],['land',14,K.dg_l]],t:[['startup',3,TC.ant],['invulnerable',10,TC.iframe],['recovery',8,TC.rec]],note:'Short hop away, body low, blade kept close. Directional in game; this is the back version. Dust puff at take-off and landing.',ghost:false},
  {n:'Parry (timed)',keys:[['guard',0,K.gd],['parry',3,K.pr_h,'flash'],['riposte ready',10,K.pr_r]],t:[['parry window',8,TC.par],['recover',10,TC.rec],['counter open',14,TC.can]],note:'From guard, the blade snaps up and out to meet the hit. A perfect parry is the only white star flash in combat (KT_fx_hit_parry). Fills 40 percent of the foe\'s posture.'},
  {n:'Block (guard, held)',keys:[['raise',0,K.pr_a],['guard',5,K.gd],['braced hit',8,KEYS(K.gd),'block']],t:[['raise',5,TC.ant],['held',20,TC.act],['drop',6,TC.rec]],note:'Blade near vertical in front, the off hand on the flat, knees bent. Offense/Defense guard stays canon; the guard pose is the Defense stance.'},
  {n:'Finisher (crushing blow on a broken foe)',keys:[['raise',0,K.fn_a],['crush',8,K.fn_h,'hit']],t:[['anticipation',8,TC.ant],['active',4,TC.act],['hold',10,TC.act],['recovery',16,TC.rec]],note:'Two-hand overhead even with one-hand weapons. A short hold on contact while the foe drops; light-line flash, no gore. Camera pushes in 10 percent.'},
  {n:'Power-hand press (weave, mid-string)',keys:[['in the string',0,K.pw_a],['press',3,KEYS(K.pw_p,'#FF7A2E')],['art swing',8,K.rc_h,'hit']],t:[['press',3,TC.act],['tint',5,TC.ant],['art (replaces next step)',10,TC.act],['recovery',10,TC.rec]],note:'The off hand punches forward and flares in the power colour (Pyre shown) for 2 frames while the weapon arm rises into the next step. The art then plays on that step (see Power Arts Kit).'}]}];
