// Enemy tells painter: tier 1-2 families in side view (facing left, toward the player), poses idle / windup / perilous / broken / finisher,
// and the Cinder Warden (lamp-headed iron construct) with its furnace hall. Needs fig2.js (cmix, crgba, AMB), dress.js (rng, G). Toon bands, no outlines, no gore.
const PERIL='#b0182c'; // perilous (cannot block) marker: deep crimson + white glint; not a power hex
const TELL='#ffe8b0';  // windup glint on the weapon edge
const PULL='#6a3a8a';  // a Handler's pull on a thrall
// simple limb: from (x,y) at angle a (0 = straight down, + = forward), length l, width w
function limb(c,x,y,a,l,w,col){const ex=x+Math.sin(a)*l,ey=y+Math.cos(a)*l;c.strokeStyle=col;c.lineCap='round';c.lineWidth=w;c.beginPath();c.moveTo(x,y);c.lineTo(ex,ey);c.stroke();return[ex,ey]}
function tband(c,f,col){c.fillStyle=col;c.beginPath();f();c.fill();c.save();c.clip();c.fillStyle=cmix(col,AMB,.3);c.fillRect(-.05,-5,5,10);c.restore()}
const FAMS={
 cultist:{n:'Cultist',tier:1,h:1.75,bulk:.24,head:'hood',wpn:'blade',col:'#4a3a52',col2:'#2a2232',skin:'#b97d58',atk:'Hooked cut',per:'Lunging stab (thrust: dodge it)',note:'People in Cult robes. The cleanest tells in the game: weapon goes back, weight goes back, then forward. Teach the player here.'},
 handler:{n:'Handler',tier:1,h:1.8,bulk:.25,head:'hood',wpn:'staff',col:'#3e3448',col2:'#6a3a8a',skin:'#a86d4b',atk:'Staff sweep',per:'Yank (pulls every thrall near it into one lunge)',note:'Drives the thralls. Its tells show twice: on itself, and as a tightening violet pull on every thrall it holds. Kill it and its thralls drop slack.'},
 thrall:{n:'Thrall',tier:1,h:1.7,bulk:.22,head:'skull',wpn:'claw',col:'#3a3036',col2:'#1a1418',puppet:1,atk:'Slack swipe',per:'Pulled lunge (a Handler drives it)',note:'Mindless puppet. No tell of its own: the head lags, the arms hang. Its windup is the Handler\'s pull: the body jerks upright on an invisible string, then swings.'},
 hunter:{n:'Pack Hunter',tier:1,h:1.25,head:'hyena',col:'#9a7f56',col2:'#7a6244',puppet:1,atk:'Raking swipe',per:'Pounce (leap from 6 m)',note:'Hyena-jackal (Oriid 11/17), strung by the Shepherd. Hunched low on long arms, spotted dun hide, runs in threes. The tell is the laugh: the jaw drops open before every attack, widest before the pounce. Poise 4: any hit flinches it.'},
 warden:{n:'Warden',tier:1,h:2.1,head:'wolf',wpn:'halberd',col:'#7d8086',col2:'#5b5e63',puppet:1,atk:'Crook hook',per:'Halberd drop (overhead crush)',note:'Wolf (Oriid 11/17), the commander, strung by Cassius through the Right Hand. Stands nearly upright in grammar-plate armour, crook-halberd in one hand and the Hulk\'s chain in the other. Braced (halberd planted, plated shoulder forward) it takes 30 percent less posture. Tell: the halberd climbs high; the drop cannot be parried. Kill it and its Hulk is loose.'},
 hulk:{n:'Hulk',tier:1,h:2.6,head:'ox',wpn:'fists',col:'#6b5a4a',col2:'#4e4236',puppet:1,big:1,atk:'Double hammer',per:'Grab (cannot block: dodge sideways)',note:'Ox-boar (Oriid 11/17), strung by the Almoner. Hump, horns and tusks, head carried low like a bull, a chain collar back to its Warden; rampages when the Warden dies. Never flinches, 1.5x posture. Slow, huge tells: both fists climb over the head for two full beats. The grab shows the open hand and the crimson glint.'},
 skirler:{n:'Skirler',tier:1,h:1.6,head:'crow',wpn:'wing',col:'#2e2c30',col2:'#3e3a44',puppet:1,atk:'Wing rake',per:'Skirl (a shriek cone: stuns, cannot be blocked)',note:'Crow head, bat wing-arms, talon feet (DRAFT line, strung by the Chandler). Black on black; you find them by a lamp going out. Before the skirl the wings flare wide and the beak gapes; sound lines ring out on release.'},
 binder:{n:'Binder',tier:1,h:1.9,head:'ape',wpn:'coil',col:'#4b4740',col2:'#5f6b4a',puppet:1,atk:'Coil lash',per:'Bind (a thrown coil that roots you)',note:'Ape body and brow, flat snake eyes, arms that run on into constrictor coils (DRAFT line, strung by the Mender). Always carries someone bound on its back: protect them first. Tell: the coil arm rears up overhead; the bind throws a coil along the ground, jump or dodge it. Aqua loosens the sludge in its joints.'},
 adept:{n:'Cult Adept',tier:2,h:1.78,bulk:.24,head:'hood',wpn:'cast',col:'#2e2a3e',col2:'#c7b07a',skin:'#c98f69',ward:'#245CDC',atk:'Ward-backed casts',per:'Ward pulse (pushes everyone back)',note:'Tier 2: one fixed ward, shown as a faceted shell and floor ring in its colour (Aqua here). Only its two answer powers break the shell; blades just spark.'},
 wolf:{n:'Wolf (wildlife)',tier:1,h:.9,quad:1,head:'beast',col:'#7a6a58',col2:'#4a3e34',atk:'Snap',per:'Hamstring (circles behind you)',note:'Wildlife, not Cult. Same quadruped rig as the Pack Hunter, warm fur instead of dead flesh; tells are ears flat, lips back.'}};
const POSE={idle:{lean:.05,arm:.2,fore:.3,legs:.12,crouch:0},windup:{lean:-.25,arm:-2.3,fore:-.6,legs:.35,crouch:.08},perilous:{lean:-.32,arm:-2.6,fore:-.4,legs:.45,crouch:.12},broken:{lean:.55,arm:.5,fore:.2,legs:.25,crouch:.18},finisher:{lean:.9,arm:.9,fore:.4,legs:.4,crouch:.35}};
function enemy(c,x,y,px,fid,pose){const F=FAMS[fid],P=POSE[pose];c.save();c.translate(x,y);c.scale(-px,px);// face left
 if(typeof HYB!=='undefined'&&HYB[fid]){HYB[fid](c,P,pose);c.restore();return}
 const H=F.h,body=F.col,dark=cmix(body,AMB,.35);
 if(F.quad){quad(c,F,pose);c.restore();return}
 let lean=P.lean,arm=P.arm,fore=P.fore;if(F.puppet&&pose==='idle'){lean=.38;arm=.05;fore=.05}
 if(F.wpn==='slab'&&pose==='idle'){arm=.9;fore=-.9}
 if(F.wpn==='fists'&&(pose==='windup'||pose==='perilous')){arm=pose==='perilous'?-1.2:-2.9;fore=pose==='perilous'?-.3:-.8}
 const hipY=-H*(.5-P.crouch*.5),legL=H*.5,tor=H*.34,w=H*F.bulk;
 // back leg, back arm (darker)
 limb(c,0,hipY,-P.legs,legL*(1+P.crouch*.4),w*.36,dark);
 c.save();c.translate(0,hipY);c.rotate(lean);
 const sh=[0,-tor];limb(c,sh[0]-w*.1,sh[1],arm*.6+.2,H*(F.long?.42:.3),w*.28,dark);
 // torso
 tband(c,()=>{c.ellipse(0,-tor*.5,w*.55,tor*.62,0,0,7)},F.head==='hood'?body:body);
 if(F.head==='hood'){c.fillStyle=body;c.beginPath();c.moveTo(-w*.6,-tor*.2);c.lineTo(w*.6,-tor*.2);c.lineTo(w*.7,H*.25);c.lineTo(-w*.7,H*.25);c.fill();c.fillStyle=F.col2;c.fillRect(-w*.6,-tor*.05,w*1.2,w*.12)}
 // head
 c.save();c.translate(0,-tor*1.05);if(F.puppet&&pose==='idle')c.rotate(.6);if(pose==='broken')c.rotate(.5);
 if(F.head==='skull'){c.fillStyle='#e8e0d0';c.beginPath();c.ellipse(w*.12,-H*.06,H*.07,H*.06,0,0,7);c.fill();c.beginPath();c.moveTo(w*.12+H*.04,-H*.05);c.lineTo(w*.12+H*.12,-H*.02);c.lineTo(w*.12+H*.04,-H*.0);c.fill();
  c.strokeStyle='#d8cfbd';c.lineWidth=H*.018;c.beginPath();c.moveTo(0,-H*.1);c.quadraticCurveTo(-H*.06,-H*.2,-H*.1,-H*.13);c.stroke();c.fillStyle='#1a1418';c.beginPath();c.arc(w*.16,-H*.065,H*.014,0,7);c.fill();
  if(fid==='skirler'&&(pose==='windup'||pose==='perilous')){c.fillStyle='#1a1418';c.beginPath();c.ellipse(w*.2,-H*.0,H*.03,H*.05,0,0,7);c.fill()}}
 else{c.fillStyle=F.skin||'#b97d58';c.beginPath();c.arc(w*.1,-H*.06,H*.055,0,7);c.fill();c.fillStyle=body;c.beginPath();c.arc(0,-H*.075,H*.075,Math.PI*.55,Math.PI*2.25);c.lineTo(w*.1,-H*.02);c.fill()}
 c.restore();
 // front arm + weapon
 const [ex,ey]=limb(c,sh[0]+w*.1,sh[1],arm,H*(F.long?.42:.3),w*.3,body);const [hx,hy]=limb(c,ex,ey,arm+fore,H*(F.long?.4:.28),w*.26,body);
 c.save();c.translate(hx,hy);c.rotate(-(arm+fore));weapon(c,F,H,pose);c.restore();
 if(F.ward){c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba(F.ward,.8);c.lineWidth=.02;c.beginPath();for(let i=0;i<=6;i++){const a=i/6*Math.PI*2;const r=H*.55;i?c.lineTo(Math.cos(a)*r*.75,-tor*.6+Math.sin(a)*r):c.moveTo(Math.cos(a)*r*.75,-tor*.6+Math.sin(a)*r)}c.stroke();c.fillStyle=crgba(F.ward,.12);c.fill();c.restore()}
 c.restore();
 // front leg
 limb(c,0,hipY,P.legs*.8,legL*(1+P.crouch*.4),w*.38,body);
 c.restore()}
function weapon(c,F,H,pose){const glint=pose==='windup'||pose==='perilous';const gcol=pose==='perilous'?PERIL:TELL;
 if(F.wpn==='blade'){c.fillStyle='#b8bcc6';c.beginPath();c.moveTo(-.02,0);c.lineTo(.02,0);c.quadraticCurveTo(.08,H*.25,-.04,H*.42);c.lineTo(-.02,H*.2);c.fill();if(glint)G(c,0,H*.38,H*.12,gcol,.9)}
 if(F.wpn==='staff'){c.strokeStyle='#5a4432';c.lineWidth=.04;c.beginPath();c.moveTo(0,-H*.35);c.lineTo(0,H*.55);c.stroke();c.strokeStyle=PULL;c.lineWidth=.02;c.beginPath();c.arc(0,-H*.4,H*.05,0,5);c.stroke();if(glint)G(c,0,-H*.4,H*.14,gcol,.9)}
 if(F.wpn==='claw'){c.strokeStyle='#e0d6c0';c.lineWidth=.015;for(let i=-1;i<=1;i++){c.beginPath();c.moveTo(i*.03,0);c.lineTo(i*.05,H*.08);c.stroke()}if(glint)G(c,0,H*.06,H*.1,gcol,.9)}
 if(F.wpn==='slab'){c.fillStyle='#5a5450';c.fillRect(-H*.05,-H*.3,H*.1,H*.6);c.fillStyle='#d8cfbd';for(let i=0;i<4;i++)c.fillRect(-H*.05,-H*.27+i*H*.15,H*.1,H*.03);if(glint)G(c,0,-H*.3,H*.15,gcol,.9)}
 if(F.wpn==='fists'){c.fillStyle='#3a3036';c.beginPath();c.arc(0,H*.03,H*.07,0,7);c.fill();if(pose==='perilous'){c.strokeStyle='#3a3036';c.lineWidth=.05;for(let i=-1;i<=1;i++){c.beginPath();c.moveTo(0,H*.05);c.lineTo(i*H*.05,H*.13);c.stroke()}}if(glint)G(c,0,H*.03,H*.13,gcol,.9)}
 if(F.wpn==='chain'){c.strokeStyle='#1a1418';c.lineWidth=.035;c.beginPath();c.moveTo(0,0);if(glint){c.arc(0,-H*.2,H*.22,1.6,1.6+Math.PI*1.8)}else{c.quadraticCurveTo(H*.1,H*.3,-H*.1,H*.5)}c.stroke();if(glint)G(c,0,-H*.2,H*.12,gcol,.8)}
 if(F.wpn==='cast'){if(pose!=='broken'&&pose!=='finisher')G(c,0,0,H*.12,F.ward,.9);if(glint)G(c,0,0,H*.16,gcol,.7)}}
function quad(c,F,pose){const H=F.h,L=H*1.5,body=F.col,dark=cmix(body,AMB,.35);const cr=pose==='windup'||pose==='perilous'?.25:pose==='broken'?.4:pose==='finisher'?.7:0;
 const by=-H*(.6-cr*.4);const tilt=pose==='windup'?-.15:pose==='perilous'?-.25:pose==='broken'?.15:0;
 c.save();c.translate(0,by);c.rotate(tilt);
 limb(c,-L*.38,0,pose==='windup'||pose==='perilous'?.9:-.15,H*.55,H*.1,dark);limb(c,L*.3,0,-.2,H*.55*(1-cr*.5),H*.09,dark);
 tband(c,()=>c.ellipse(0,0,L*.45,H*.2,0,0,7),body);
 if(F.head==='beast'){c.fillStyle=body;c.beginPath();c.moveTo(L*.4,-H*.1);c.lineTo(L*.72,-H*.02);c.lineTo(L*.66,H*.08);c.lineTo(L*.38,H*.12);c.fill();c.beginPath();c.moveTo(L*.45,-H*.12);c.lineTo(L*.5,-H*.3);c.lineTo(L*.55,-H*.1);c.fill();
  if(pose==='windup'||pose==='perilous'){c.fillStyle='#f0e8d8';c.fillRect(L*.6,H*.02,L*.08,H*.03)}}
 else{c.fillStyle='#e8e0d0';c.beginPath();c.ellipse(L*.55,-H*.04,H*.16,H*.11,.1,0,7);c.fill();c.beginPath();c.moveTo(L*.62,-H*.02);c.lineTo(L*.8,H*.05);c.lineTo(L*.6,H*.08);c.fill();c.fillStyle='#1a1418';c.beginPath();c.arc(L*.6,-H*.06,H*.03,0,7);c.fill()}
 limb(c,-L*.36,0,pose==='windup'||pose==='perilous'?1.1:-.1,H*.6*(1-cr*.3),H*.11,body);limb(c,L*.32,0,.15+(pose==='perilous'?-.6:0),H*.6*(1-cr*.5),H*.1,body);
 if(pose==='windup'||pose==='perilous')G(c,L*.7,H*.04,H*.25,pose==='perilous'?PERIL:TELL,.9);
 c.restore()}
// overlays drawn in screen space (not mirrored)
function perilMarkOld(c,x,y,s){c.save();c.globalCompositeOperation='lighter';G(c,x,y,s*1.4,PERIL,.9);c.restore();c.fillStyle='#fff';c.beginPath();c.moveTo(x,y-s*.7);c.lineTo(x+s*.35,y);c.lineTo(x,y+s*.7);c.lineTo(x-s*.35,y);c.fill();c.fillStyle=PERIL;c.beginPath();c.moveTo(x,y-s*.38);c.lineTo(x+s*.18,y);c.lineTo(x,y+s*.38);c.lineTo(x-s*.18,y);c.fill()}
function brokenMark(c,x,y,s){c.save();c.globalCompositeOperation='lighter';c.strokeStyle='rgba(255,226,150,.9)';c.lineWidth=4;c.setLineDash([10,8]);c.beginPath();c.ellipse(x,y,s,s*.3,0,0,7);c.stroke();c.setLineDash([]);c.restore();
 c.fillStyle='rgba(0,0,0,.5)';c.fillRect(x-60,y-s*2.6-24,120,12);c.fillStyle='#e8c06a';c.fillRect(x-60,y-s*2.6-24,120,12);c.fillStyle='#fff';c.fillRect(x-60,y-s*2.6-24,120,3)}
function finisherFx(c,x,y,s){c.save();c.globalCompositeOperation='lighter';G(c,x,y,s,'#fff2d8',.85);c.strokeStyle='rgba(255,242,216,.9)';c.lineWidth=6;c.beginPath();c.moveTo(x-s*.8,y-s*.5);c.lineTo(x+s*.8,y+s*.5);c.stroke();c.restore()}
function pullLines(c,x,y,s){c.strokeStyle=crgba(PULL,.75);c.lineWidth=2.5;c.setLineDash([7,7]);for(let i=-1;i<=1;i++){c.beginPath();c.moveTo(x+i*s*.25,y);c.lineTo(x+i*s*.25+30,y-s*1.6);c.stroke()}c.setLineDash([])}
// ---- the Cinder Warden: lamp-headed iron construct, ~4.2 m. phase: 1 frost ward, 2 pyre ward drinking, 3 alternating + rush, win
function cinderWarden(c,x,y,px,ph){c.save();c.translate(x,y);c.scale(px,px);const IR='#3a3640',IR2='#55505a',BR='#b8903a';
 // legs
 [[-.55,1],[.55,1]].forEach(([dx])=>{c.fillStyle=IR;c.fillRect(dx-.22,-1.6,.44,1.6);c.fillStyle=IR2;c.fillRect(dx-.22,-1.6,.12,1.6);c.fillStyle=BR;c.fillRect(dx-.26,-.95,.52,.1)});
 // furnace torso with grate
 c.fillStyle=IR;c.beginPath();c.roundRect(-1,-3.3,2,1.8,.25);c.fill();c.fillStyle=cmix(IR,AMB,.3);c.fillRect(.25,-3.3,.75,1.8);
 const hot=ph==='win'?.15:ph===1?.45:.95;c.save();c.globalCompositeOperation='lighter';G(c,0,-2.4,1.1,'#FF7A2E',hot);c.restore();
 c.fillStyle='#1a1418';for(let i=0;i<5;i++)c.fillRect(-.55+i*.25,-2.95,.1,.95);c.fillStyle=BR;c.fillRect(-1,-3.32,2,.1);for(let i=0;i<6;i++){c.beginPath();c.arc(-.85+i*.34,-1.62,.04,0,7);c.fill()}
 // arms
 const rush=ph===3;[[-1,1],[1,-1]].forEach(([sx])=>{c.save();c.translate(sx*1.02,-3.1);c.rotate(sx*(rush?-.75:.25));c.fillStyle=IR;c.fillRect(-.16,0,.32,1.4);c.translate(0,1.4);c.rotate(sx*(rush?-.3:-.2));c.fillRect(-.14,0,.28,1.2);c.fillStyle=BR;c.fillRect(-.18,-.05,.36,.1);
  c.save();c.globalCompositeOperation='lighter';G(c,0,1.25,.3,'#FF7A2E',hot*.8);c.restore();c.restore()});
 // neck and lamp head: caged glass lantern
 c.fillStyle=IR;c.fillRect(-.18,-3.6,.36,.32);c.fillStyle=BR;c.fillRect(-.5,-3.66,1,.1);
 const lampG=ph==='win'?'#5a4a40':'#ffcf7a';c.fillStyle=crgba(lampG,ph==='win'?.6:.85);c.beginPath();c.roundRect(-.42,-4.5,.84,.86,.12);c.fill();
 c.save();c.globalCompositeOperation='lighter';if(ph!=='win'){G(c,0,-4.05,.9,'#FF7A2E',.9);G(c,0,-4.1,.35,'#ffffff',.6)}c.restore();
 c.fillStyle=IR;for(let i=0;i<4;i++)c.fillRect(-.44+i*.27,-4.52,.06,.9);c.fillRect(-.5,-4.6,1,.12);c.beginPath();c.moveTo(-.35,-4.6);c.lineTo(0,-4.9);c.lineTo(.35,-4.6);c.fill();c.fillStyle=BR;c.beginPath();c.arc(0,-4.95,.08,0,7);c.fill();
 // wards
 if(ph===1){c.fillStyle='rgba(234,244,255,.75)';c.beginPath();c.moveTo(-.6,-3.6);c.lineTo(-.55,-4.7);c.lineTo(-.1,-5.05);c.lineTo(.5,-4.8);c.lineTo(.62,-3.62);c.fill();c.strokeStyle='#96C4FF';c.lineWidth=.04;c.stroke();c.strokeStyle='#ffffff';c.lineWidth=.02;c.beginPath();c.moveTo(-.4,-4.6);c.lineTo(0,-4.2);c.lineTo(.3,-4.7);c.stroke()}
 if(ph===2||ph===3){c.save();c.globalCompositeOperation='lighter';c.strokeStyle='rgba(255,122,46,.85)';c.lineWidth=.05;c.beginPath();for(let i=0;i<=6;i++){const a=i/6*Math.PI*2+.3;const px2=Math.cos(a)*1.6,py2=-2.6+Math.sin(a)*2.5;i?c.lineTo(px2,py2):c.moveTo(px2,py2)}c.stroke();c.fillStyle='rgba(224,68,42,.12)';c.fill();c.restore()}
 if(ph==='win'){c.rotate(0)}
 c.restore()}
function brazier(c,x,y,s,lit){c.save();c.translate(x,y);c.scale(s,s);c.fillStyle='#3a3640';c.fillRect(-.06,-1,.12,1);c.beginPath();c.moveTo(-.4,-1.2);c.lineTo(.4,-1.2);c.lineTo(.25,-.95);c.lineTo(-.25,-.95);c.fill();
 if(lit){c.globalCompositeOperation='lighter';G(c,0,-1.35,.6,'#FF7A2E',.9);c.fillStyle='rgba(255,180,90,.9)';c.beginPath();c.moveTo(-.25,-1.2);c.quadraticCurveTo(0,-1.9,.25,-1.2);c.fill()}else{c.fillStyle='rgba(150,140,130,.5)';c.beginPath();c.moveTo(-.05,-1.2);c.quadraticCurveTo(.1,-1.6,-.05,-2);c.lineTo(.02,-2);c.quadraticCurveTo(.15,-1.6,0,-1.2);c.fill()}c.restore()}
// arena seen from the side: furnace hall r16, 12 m high, round vent in the ceiling
function furnaceHall(c,W,H,ph){const g=c.createLinearGradient(0,0,0,H);const win=ph==='win';g.addColorStop(0,win?'#2a2448':'#1a1010');g.addColorStop(.6,win?'#4a3a48':'#3a1a12');g.addColorStop(1,win?'#6a4a48':'#5a2a16');c.fillStyle=g;c.fillRect(0,0,W,H);
 // vent
 c.fillStyle=win?'#d89a6a':'#120c0c';c.beginPath();c.ellipse(W/2,8,W*.08,14,0,0,7);c.fill();if(win){c.save();c.globalCompositeOperation='lighter';const sg=c.createLinearGradient(W/2,0,W/2,H);sg.addColorStop(0,'rgba(255,200,140,.45)');sg.addColorStop(1,'rgba(255,200,140,0)');c.fillStyle=sg;c.beginPath();c.moveTo(W/2-W*.07,0);c.lineTo(W/2+W*.07,0);c.lineTo(W/2+W*.16,H);c.lineTo(W/2-W*.16,H);c.fill();c.restore()}
 // back wall ribs (iron)
 c.fillStyle='rgba(0,0,0,.25)';for(let i=0;i<9;i++)c.fillRect(i*W/8-6,0,12,H*.85);c.fillStyle='#2a2226';c.fillRect(0,H*.85,W,H*.15);c.fillStyle='rgba(255,122,46,.12)';c.fillRect(0,H*.85,W,4)}
// ---- v2 (12/03): the Cult lines as the hybrids page draws them (Oriid 11/17 bases: hyena-jackal, wolf, ox-boar; Skirler crow-bat and Binder ape-constrictor are DRAFT lines).
// Shared: black goo in the seams, grey grammar plates, a pale frost tag, faint strings rising from the shoulders. Side view, facing +x then mirrored to face left.
const hcl=v=>Math.max(-.3,Math.min(.3,v));
const HYB_GOO='#120e12',HYB_PLATE='#8e9094',HYB_TAG='#dfe8ee';
function hGoo(c,x,y,r){c.fillStyle=HYB_GOO;c.beginPath();c.ellipse(x,y,r,r*.7,0,0,7);c.fill();c.beginPath();c.moveTo(x-r*.3,y);c.quadraticCurveTo(x,y+r*2.2,x+r*.3,y);c.fill()}
function hPlate(c,x,y,w,h,a=0){c.save();c.translate(x,y);c.rotate(a);c.fillStyle=HYB_PLATE;c.fillRect(-w/2,-h/2,w,h);c.fillStyle=cmix(HYB_PLATE,AMB,.35);c.fillRect(-w/2,h*.1,w,h*.4);c.strokeStyle='#4a4c50';c.lineWidth=Math.min(w,h)*.08;for(let i=0;i<3;i++){c.beginPath();c.moveTo(-w*.35,-h*.3+i*h*.25);c.lineTo(w*.3,-h*.3+i*h*.25);c.stroke()}c.restore()}
function hTag(c,x,y,s){c.strokeStyle='#6a6056';c.lineWidth=s*.08;c.beginPath();c.moveTo(x,y);c.lineTo(x+s*.15,y+s*.5);c.stroke();c.fillStyle=HYB_TAG;c.fillRect(x+s*.02,y+s*.5,s*.3,s*.42)}
function hStrings(c,pts,top){c.strokeStyle='rgba(200,190,230,.28)';c.lineWidth=.008;pts.forEach(([x,y])=>{c.beginPath();c.moveTo(x,y);c.lineTo(x+(y-top)*.05,top);c.stroke()})}
function hBody(c,cx,cy,rx,ry,a,col){c.save();c.translate(cx,cy);c.rotate(a);tband(c,()=>c.ellipse(0,0,rx,ry,0,0,7),col);c.restore()}
const HYB={
 hunter(c,P,pose){// hyena-jackal: hunched, long arms to the ground, open laughing jaw
  const hide='#9a7f56',dk='#7a6244',cr=P.crouch,w=pose==='windup'||pose==='perilous';
  const hip=[-.12,-.62+cr*.25];limb(c,hip[0],hip[1],-.5-P.legs,.38,.11,dk);limb(c,-.16,.62*-1+.2+cr*.25,.5,.0,.0,dk);
  const L1=limb(c,hip[0]+.02,hip[1],.25+P.legs,.32,.12,hide);limb(c,L1[0],L1[1],-.5,.32,.1,hide);
  const sh=[.38,-.95+cr*.3+(w?.12:0)];
  hBody(c,(hip[0]+sh[0])/2,(hip[1]+sh[1])/2,.36,.2,-.55+(w?.25:0)+(pose==='broken'?.3:0),hide);
  c.fillStyle=dk;for(let i=0;i<6;i++){c.beginPath();c.arc(-.05+i*.08,-.86+cr*.25+(i%2)*.08+i*-.01,.025,0,7);c.fill()}
  // ruff and mane
  c.fillStyle='#5a4632';c.beginPath();c.moveTo(-.1,hip[1]-.12);c.lineTo(sh[0],sh[1]-.12);c.lineTo(sh[0]-.05,sh[1]+.02);c.lineTo(-.1,hip[1]-.04);c.fill();
  // back arm, front arm long to the ground
  const aA=w?-1.6:pose==='broken'?.3:pose==='finisher'?.8:.25;limb(c,sh[0]-.05,sh[1],aA*.7,.5,.08,dk);
  const e=limb(c,sh[0],sh[1]+.02,aA,.48,.09,hide);const hnd=limb(c,e[0],e[1],aA+(w?-.6:-.2),.42,.08,hide);
  c.strokeStyle='#e0d6c0';c.lineWidth=.014;for(let i=-1;i<=1;i++){c.beginPath();c.moveTo(hnd[0],hnd[1]);c.lineTo(hnd[0]+.05+i*.02,hnd[1]+.06);c.stroke()}
  if(w)G(c,hnd[0],hnd[1],.18,pose==='perilous'?PERIL:TELL,.9);
  // head
  c.save();c.translate(sh[0]+.1,sh[1]-.04);c.rotate(pose==='broken'?.6:pose==='idle'?.25:-.1);
  c.fillStyle=hide;c.beginPath();c.ellipse(.04,0,.13,.1,0,0,7);c.fill();c.fillStyle=dk;c.beginPath();c.moveTo(.08,-.04);c.lineTo(.3,.0);c.lineTo(.28,.04);c.lineTo(.1,.05);c.fill();
  const jaw=w?(pose==='perilous'?.5:.35):.12;c.save();c.translate(.1,.05);c.rotate(jaw);c.fillStyle=dk;c.beginPath();c.moveTo(0,0);c.lineTo(.18,.0);c.lineTo(.16,.04);c.lineTo(0,.05);c.fill();c.restore();
  c.fillStyle='#f0e8d8';for(let i=0;i<3;i++){c.beginPath();c.moveTo(.14+i*.045,.03);c.lineTo(.16+i*.045,.065);c.lineTo(.18+i*.045,.03);c.fill()}
  if(w){c.fillStyle='#3a1418';c.beginPath();c.moveTo(.1,.05);c.lineTo(.26,.03);c.lineTo(.22,.05+jaw*.25);c.fill()}
  c.fillStyle=dk;c.beginPath();c.ellipse(-.04,-.1,.05,.06,-.3,0,7);c.fill();c.fillStyle=HYB_GOO;c.beginPath();c.arc(.1,-.03,.018,0,7);c.fill();
  c.restore();
  hPlate(c,sh[0]-.12,sh[1]+.03,.12,.1,-.5);hTag(c,hip[0]-.05,hip[1]-.12,.12);hGoo(c,hip[0]+.02,hip[1],.025);hGoo(c,sh[0]-.02,sh[1]+.05,.022);
  if(w){c.fillStyle='rgba(255,240,200,.7)';c.font='bold .09px sans-serif';}
  hStrings(c,[[sh[0]-.1,sh[1]-.05],[hip[0],hip[1]-.1]],-2.1)},
 warden(c,P,pose){// wolf: upright, grammar-plate armour, crook-halberd, the Hulk's chain
  const hide='#7d8086',dk='#5b5e63',H=2.1,cr=P.crouch,w=pose==='windup'||pose==='perilous';
  const hip=[0,-H*.48+cr*.4];limb(c,0,hip[1],-.25-P.legs,.55,.14,dk);const bk=[Math.sin(-.25-P.legs)*.55,hip[1]+Math.cos(-.25-P.legs)*.55];limb(c,bk[0],bk[1],.5,.45,.11,dk);
  c.save();c.translate(0,hip[1]);c.rotate(hcl(P.lean)*.5);
  // chain hand (back arm) holds the Hulk's chain
  const ca=pose==='broken'?.6:.35;const ce=limb(c,-.08,-.72,ca,.36,.1,dk);const ch=limb(c,ce[0],ce[1],ca-.4,.32,.09,dk);
  c.strokeStyle='#3a3a40';c.lineWidth=.03;c.setLineDash([.05,.03]);c.beginPath();c.moveTo(ch[0],ch[1]);c.quadraticCurveTo(ch[0]-.4,.4,ch[0]-1.0,.35);c.stroke();c.setLineDash([]);
  hBody(c,0,-.38,.27,.44,0,hide);
  // grammar plate armour
  hPlate(c,.06,-.5,.34,.26,.05);hPlate(c,.02,-.18,.3,.18,0);hPlate(c,-.04,-.78,.2,.14,-.3);
  hGoo(c,.12,-.33,.03);hTag(c,-.2,-.25,.16);
  // ruff and head
  c.fillStyle='#9a9ca0';c.beginPath();c.ellipse(.06,-.82,.2,.13,.2,0,7);c.fill();
  c.save();c.translate(.08,-.9);c.rotate(pose==='broken'?.7:pose==='finisher'?.9:w?-.15:.05);
  c.fillStyle=hide;c.beginPath();c.ellipse(0,-.06,.13,.12,0,0,7);c.fill();c.fillStyle=dk;c.beginPath();c.moveTo(.06,-.1);c.lineTo(.34,-.03);c.lineTo(.32,.02);c.lineTo(.06,.03);c.fill();
  c.fillStyle='#1a1a1e';c.beginPath();c.arc(.33,-.02,.025,0,7);c.fill();
  c.fillStyle=hide;c.beginPath();c.moveTo(-.08,-.14);c.lineTo(-.04,-.32);c.lineTo(.03,-.15);c.fill();c.fillStyle=dk;c.beginPath();c.moveTo(-.02,-.15);c.lineTo(.02,-.3);c.lineTo(.08,-.14);c.fill();
  if(w){c.fillStyle='#f0e8d8';c.beginPath();c.moveTo(.18,.02);c.lineTo(.2,.07);c.lineTo(.22,.02);c.fill()}
  c.fillStyle=HYB_GOO;c.beginPath();c.arc(.12,-.08,.02,0,7);c.fill();c.restore();
  // halberd arm
  let a=P.arm,f=P.fore;if(pose==='idle'){a=.5;f=-1.2}
  const e=limb(c,.12,-.72,a,.38,.11,hide);const hh=limb(c,e[0],e[1],a+f,.34,.1,hide);
  c.save();c.translate(hh[0],hh[1]);c.rotate(-(a+f)+(pose==='idle'?0:0));
  c.strokeStyle='#4a3a2a';c.lineWidth=.04;c.beginPath();c.moveTo(0,.9);c.lineTo(0,-1.1);c.stroke();
  c.fillStyle='#a8acb4';c.beginPath();c.moveTo(0,-1.0);c.quadraticCurveTo(.28,-1.05,.26,-.78);c.lineTo(.04,-.82);c.fill();
  c.strokeStyle='#a8acb4';c.lineWidth=.03;c.beginPath();c.arc(-.08,-1.12,.08,0,Math.PI*1.3);c.stroke();
  if(w)G(c,.15,-.95,.3,pose==='perilous'?PERIL:TELL,.9);c.restore();
  hStrings(c,[[.1,-.8],[-.1,-.8],[0,-1.1]],-3);
  c.restore();const fk=limb(c,.02,hip[1],.25+P.legs*.8,.55,.15,hide);limb(c,fk[0],fk[1],-.35,.47,.12,hide);hPlate(c,fk[0],fk[1],.12,.14,0)},
 hulk(c,P,pose){// ox-boar: hump, head low and forward, horns and tusks, chain collar
  const hide='#6b5a4a',dk='#4e4236',cr=P.crouch,w=pose==='windup'||pose==='perilous';
  const hip=[-.2,-1.25+cr*.5];
  limb(c,hip[0],hip[1],-.2-P.legs,.62,.3,dk);limb(c,hip[0]+Math.sin(-.2-P.legs)*.62,hip[1]+Math.cos(-.2-P.legs)*.62,.25,.6,.24,dk);
  const L=limb(c,hip[0]+.1,hip[1],.2+P.legs*.8,.62,.32,hide);limb(c,L[0],L[1],-.15,.6,.26,hide);
  c.fillStyle='#2e2620';c.fillRect(L[0]-.2+Math.sin(-.15)*.6,-.08,.34,.08);
  c.save();c.translate(hip[0],hip[1]);c.rotate(hcl(P.lean)*.4);
  // back fist
  let a=P.arm,f=P.fore;if(w){a=pose==='perilous'?-1.2:-2.9;f=pose==='perilous'?-.3:-.8}if(pose==='idle'){a=.25;f=.1}
  const be=limb(c,.2,-.85,a*.8,.55,.24,dk);limb(c,be[0],be[1],a*.8+f,.5,.22,dk);
  hBody(c,.15,-.55,.62,.55,-.3,hide);
  // hump with bristles
  c.fillStyle=dk;c.beginPath();c.ellipse(-.05,-1.0,.45,.32,-.4,0,7);c.fill();c.strokeStyle='#2e2620';c.lineWidth=.03;for(let i=0;i<9;i++){const bx=-.4+i*.09,by=-1.18-Math.sin(i/8*Math.PI)*.18;c.beginPath();c.moveTo(bx,by+.06);c.lineTo(bx-.03,by-.08);c.stroke()}
  hPlate(c,.3,-.45,.36,.28,-.2);hGoo(c,.0,-.3,.05);hTag(c,-.4,-.55,.2);
  // head low and forward
  c.save();c.translate(.62,-.72);c.rotate(pose==='broken'?.6:w?-.3:.15);
  c.fillStyle=hide;c.beginPath();c.ellipse(.12,.05,.26,.2,.3,0,7);c.fill();c.fillStyle=dk;c.beginPath();c.ellipse(.34,.16,.12,.1,.3,0,7);c.fill();
  c.fillStyle='#d8cfbd';c.beginPath();c.moveTo(-.02,-.1);c.quadraticCurveTo(-.15,-.35,.12,-.42);c.quadraticCurveTo(-.02,-.3,.06,-.1);c.fill();
  c.fillStyle='#f0e8d8';c.beginPath();c.moveTo(.3,.2);c.quadraticCurveTo(.42,.18,.4,.04);c.lineTo(.34,.15);c.fill();
  c.fillStyle=HYB_GOO;c.beginPath();c.arc(.18,-.02,.03,0,7);c.fill();
  c.strokeStyle='#3a3a40';c.lineWidth=.05;c.beginPath();c.arc(-.05,.1,.2,-.4,2.2);c.stroke();
  c.restore();
  c.strokeStyle='#3a3a40';c.lineWidth=.035;c.setLineDash([.06,.04]);c.beginPath();c.moveTo(.55,-.62);c.quadraticCurveTo(-.2,0,-1.0,-.2);c.stroke();c.setLineDash([]);
  const fe=limb(c,.5,-.85,a,.55,.26,hide);const fh=limb(c,fe[0],fe[1],a+f,.5,.24,hide);
  c.fillStyle=hide;c.beginPath();c.arc(fh[0],fh[1],.16,0,7);c.fill();if(pose==='perilous'){c.strokeStyle=hide;c.lineWidth=.06;for(let i=-1;i<=1;i++){c.beginPath();c.moveTo(fh[0],fh[1]);c.lineTo(fh[0]+i*.1,fh[1]+.2);c.stroke()}}
  if(w)G(c,fh[0],fh[1],.32,pose==='perilous'?PERIL:TELL,.9);
  hStrings(c,[[.3,-1.0],[-.1,-1.2]],-3.4);
  c.restore()},
 skirler(c,P,pose){// crow head, bat wing-arms, talon feet; crouched to perch
  const hide='#2e2c30',dk='#232126',mem='#3e3a44',cr=P.crouch,w=pose==='windup'||pose==='perilous';
  const hip=[0,-.75+cr*.3];const k1=limb(c,0,hip[1],-.6,.36,.07,dk);limb(c,k1[0],k1[1],.5,.4,.05,dk);const k2=limb(c,.04,hip[1],.5+P.legs,.36,.08,hide);const ft=limb(c,k2[0],k2[1],-.4,.4,.06,hide);
  c.strokeStyle='#8a7a5a';c.lineWidth=.015;for(let i=-1;i<=1;i++){c.beginPath();c.moveTo(ft[0],ft[1]);c.lineTo(ft[0]+.08+i*.04,ft[1]+.02);c.stroke()}
  c.save();c.translate(0,hip[1]);c.rotate(hcl(P.lean)*.4+.15);
  const spread=w?1:pose==='broken'?.2:.35;
  // wings: membrane between arm bones
  [[dk,-.12,.7],[mem,.06,1]].forEach(([col,ox,sc])=>{const ang=-1.9*spread-.3;const sx=ox,sy=-.62;const ex=sx+Math.sin(ang)*.5*sc,ey=sy+Math.cos(ang)*.5*sc;const tx=ex+Math.sin(ang+.9)*.55*sc,ty=ey+Math.cos(ang+.9)*.55*sc;
   c.fillStyle=col;c.beginPath();c.moveTo(sx,sy);c.lineTo(ex,ey);c.lineTo(tx,ty);c.lineTo(tx-.1,ty+.25);c.lineTo(ex-.05,ey+.4);c.lineTo(sx-.05,sy+.4);c.lineTo(sx,.0);c.closePath();c.fill();
   c.strokeStyle=hide;c.lineWidth=.035;c.beginPath();c.moveTo(sx,sy);c.lineTo(ex,ey);c.lineTo(tx,ty);c.stroke();
   if(col===mem&&w)G(c,tx,ty,.2,pose==='perilous'?PERIL:TELL,.85)});
  hBody(c,0,-.38,.17,.36,.1,hide);hPlate(c,.04,-.4,.14,.12,.1);hGoo(c,.02,-.1,.02);hTag(c,-.1,-.2,.1);
  c.save();c.translate(.06,-.8);c.rotate(pose==='broken'?.8:w?-.2:.2);
  c.fillStyle=hide;c.beginPath();c.ellipse(0,0,.1,.09,0,0,7);c.fill();
  const op=pose==='perilous'?.45:pose==='windup'?.2:.04;
  c.fillStyle='#4a4650';c.beginPath();c.moveTo(.06,-.03);c.lineTo(.28,.0-op*.2);c.lineTo(.07,.02);c.fill();c.beginPath();c.moveTo(.06,.03);c.lineTo(.24,.04+op*.3);c.lineTo(.06,.05);c.fill();
  c.fillStyle='#c8c0b0';c.beginPath();c.arc(.04,-.02,.017,0,7);c.fill();c.restore();
  hStrings(c,[[0,-.7],[-.1,-.6]],-2.8);c.restore()},
 binder(c,P,pose){// ape back and brow, flat snake eyes, arms running into coils; carries a bound person
  const hide='#4b4740',sn='#5f6b4a',snD='#4a543a',cr=P.crouch,w=pose==='windup'||pose==='perilous';
  const hip=[0,-.85+cr*.3];limb(c,0,hip[1],-.3-P.legs,.45,.14,cmix(hide,AMB,.35));const k=limb(c,.05,hip[1],.3+P.legs,.42,.15,hide);limb(c,k[0],k[1],-.2,.42,.12,hide);
  c.save();c.translate(0,hip[1]);c.rotate(hcl(P.lean)*.4+.15);
  // the bound cocoon on its back
  if(pose!=='broken'&&pose!=='finisher'){c.save();c.translate(-.34,-.62);c.rotate(-.4);c.fillStyle='#cfc6b4';c.beginPath();c.ellipse(0,0,.16,.42,0,0,7);c.fill();c.strokeStyle='#1a1418';c.lineWidth=.025;for(let i=0;i<6;i++){c.beginPath();c.moveTo(-.16,-.3+i*.12);c.lineTo(.16,-.24+i*.12);c.stroke()}c.restore()}
  hBody(c,0,-.45,.32,.45,0,hide);hPlate(c,.1,-.5,.2,.16,.1);hGoo(c,.15,-.2,.03);hTag(c,-.15,-.15,.14);
  c.save();c.translate(.16,-.95);c.rotate(pose==='broken'?.7:.1);
  c.fillStyle=hide;c.beginPath();c.ellipse(.04,0,.14,.13,0,0,7);c.fill();c.fillStyle=cmix(hide,AMB,.4);c.fillRect(.0,-.08,.18,.05);
  c.fillStyle='#7a7058';c.beginPath();c.ellipse(.14,.05,.08,.06,0,0,7);c.fill();
  c.fillStyle='#d8c860';c.fillRect(.1,-.03,.05,.018);c.fillStyle='#1a1418';c.fillRect(.12,-.03,.008,.018);c.restore();
  // coil arms
  const coil=(sx,sy,a,len,col)=>{c.strokeStyle=col;c.lineCap='round';c.lineWidth=.1;c.beginPath();c.moveTo(sx,sy);let x=sx,y=sy;for(let i=1;i<=24;i++){const t=i/24;const aa=a+Math.sin(t*9)*.35;x+=Math.sin(aa)*len/24;y+=Math.cos(aa)*len/24;c.lineTo(x,y)}c.stroke();c.lineWidth=.04;c.strokeStyle=snD;c.setLineDash([.03,.05]);c.stroke();c.setLineDash([]);return[x,y]};
  const a=w?(pose==='perilous'?-2.2:-2.9):pose==='broken'?.4:.9;
  coil(-.05,-.78,a*.8,.8,snD);const tip=coil(.12,-.78,a,1.05,sn);
  c.fillStyle=sn;c.beginPath();c.ellipse(tip[0],tip[1],.07,.05,a,0,7);c.fill();
  if(w)G(c,tip[0],tip[1],.24,pose==='perilous'?PERIL:TELL,.9);
  hStrings(c,[[.1,-.85],[-.1,-.85]],-2.9);c.restore()}};

// ---- tell ring and head mark, accessibility v2 (12/03, Combat_difficulty_and_accessibility_v1): shape leads, colour backs it, every tell has a white rim
const TELLSET={default:{ord:'#f5d76e',per:'#b0182c',n:'Default'},redgreen:{ord:'#f5d76e',per:'#a3147e',n:'Red-green'},blueyellow:{ord:'#f4e6c4',per:'#b0182c',n:'Blue-yellow'}};
let TELL_SET='default';
// ordinary: a thin single ring. perilous: a thick double ring. Both with a white rim outside.
function footRing(c,x,y,r,kind,set=TELL_SET,k=1){const T=TELLSET[set],col=kind==='perilous'?T.per:T.ord;c.save();
 const ring=(rr,w)=>{c.strokeStyle='rgba(255,255,255,.95)';c.lineWidth=(w+4)*k;c.beginPath();c.ellipse(x,y,rr,rr*.28,0,0,7);c.stroke();c.strokeStyle=col;c.lineWidth=w*k;c.beginPath();c.ellipse(x,y,rr,rr*.28,0,0,7);c.stroke()};
 if(kind==='perilous'){ring(r,7);ring(r*.74,7)}else ring(r,3);c.restore()}
// head mark on a dark backing: "!" for ordinary, the white diamond with a core for perilous
function headMark(c,x,y,s,kind,set=TELL_SET){const T=TELLSET[set];c.save();c.fillStyle='rgba(10,8,14,.78)';c.beginPath();c.arc(x,y,s*.82,0,7);c.fill();c.strokeStyle='rgba(255,255,255,.95)';c.lineWidth=Math.max(2,s*.08);c.stroke();
 if(kind==='perilous'){c.fillStyle='#fff';c.beginPath();c.moveTo(x,y-s*.62);c.lineTo(x+s*.34,y);c.lineTo(x,y+s*.62);c.lineTo(x-s*.34,y);c.fill();c.fillStyle=T.per;c.beginPath();c.moveTo(x,y-s*.34);c.lineTo(x+s*.18,y);c.lineTo(x,y+s*.34);c.lineTo(x-s*.18,y);c.fill()}
 else{c.fillStyle=T.ord;c.strokeStyle='#fff';c.lineWidth=Math.max(1.5,s*.06);c.beginPath();c.roundRect(x-s*.11,y-s*.56,s*.22,s*.68,s*.08);c.fill();c.stroke();c.beginPath();c.arc(x,y+s*.36,s*.12,0,7);c.fill();c.stroke()}c.restore()}
function perilMark(c,x,y,s){headMark(c,x,y,s*1.1,'perilous')}
