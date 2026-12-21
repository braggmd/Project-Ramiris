// Ramiris figure renderer v2: front view, Workshop toon (3 flat bands, no outlines). Units: metres -> px via scale.
const AMB='#2d2f4d';
function _hx(h){h=h.replace('#','');return[parseInt(h.slice(0,2),16),parseInt(h.slice(2,4),16),parseInt(h.slice(4,6),16)]}
function cmix(a,b,t){const A=_hx(a),B=_hx(b);return'#'+A.map((v,i)=>Math.round(v+(B[i]-v)*t).toString(16).padStart(2,'0')).join('')}
function crgba(h,a){const[r,g,b]=_hx(h);return`rgba(${r},${g},${b},${a})`}
const SKIN=['#f3d9c4','#ecc7a8','#e0b28e','#d4a07a','#c98f69','#b97d58','#a86d4b','#955e40','#7f4e35','#6a3f2b','#573323','#43271b'];
const HAIRC=['#1c1612','#2e2018','#4a3020','#6a4426','#8a5a30','#a8733c','#c8955a','#d9b77c','#8a2e1e','#b34a2a','#c9c6c0','#eeeeea'];
const HAIRS=['short','crop','long','braid','bun','mane','curls','shaved'];
const EYEC=['#3a2a1e','#5a3a22','#4a6a3a','#3a5a8a','#6a6a72','#7a5a2a'];
// three-band fill: lit, mid, shadow. light from the left (lx=-1) splits at x=cx+off
function band(ctx,path,col,cx,o={}){const L=o.L??-1;ctx.beginPath();path();ctx.fillStyle=col;ctx.fill();if(o.flat)return;ctx.save();ctx.clip();
 const w=o.w||200,s=o.split??0;ctx.fillStyle=cmix(col,AMB,.22);L<0?ctx.fillRect(cx+s,-2000,w,4000):ctx.fillRect(cx-s-w,-2000,w,4000);
 ctx.fillStyle=cmix(col,AMB,.45);const s2=s+(o.mid??4);L<0?ctx.fillRect(cx+s2,-2000,w,4000):ctx.fillRect(cx-s2-w,-2000,w,4000);ctx.restore()}
function rr(ctx,x,y,w,h,r){ctx.roundRect(x,y,w,h,Math.max(0,Math.min(r,w/2,h/2)))}
// a = outward swing of upper arm (rad), f = extra bend of forearm (same sense)
const POSES={idle:{la:.1,ra:.1,lf:-.05,rf:-.05,leg:.04},ready:{la:.35,ra:.45,lf:-.5,rf:-.9,leg:.14,sword:1},cast:{la:.2,ra:1.4,lf:-.1,rf:.15,leg:.1,cast:1},
 salute:{la:.1,ra:1.25,lf:-.05,rf:2.75,leg:.04},wave:{la:.1,ra:1.1,lf:-.05,rf:1.35,leg:.05},sit:{la:.18,ra:.18,lf:-.55,rf:-.55,leg:.1,sit:1}};
// p: params. Returns nothing; draws feet-centre at (x,y), pxPerM scale.
function drawPerson(ctx,x,y,k,p){
 const age=p.age||'adult',blend=p.blend??.5,build=p.build??.4,bodyB=p.body==='B';
 const AG={child:{h:1.22,head:1.22,brow:0},teen:{h:1.58,head:1.06,brow:.5},adult:{h:1.79,head:1,brow:1},middle:{h:1.77,head:1,brow:1},elder:{h:1.72,head:1,brow:.9}}[age];
 const Hm=AG.h*(p.height??1)*(bodyB?1:.95);const s=k*Hm/100; // units of 1/100 height
 const headS=AG.head*(1.12-.2*blend)*(age==='child'?1.05:1); const handS=1.25-.17*blend; const sh=(bodyB?13.4:11.4)*(1+build*.35); const hip=(bodyB?10.6:11.8)*(1+build*.45);
 const P=POSES[p.pose||'idle'];const skin=p.skin||SKIN[3],hair=p.hairC||HAIRC[2],c1=p.c1||'#655a48',c2=p.c2||'#d8ccb4',c3=p.c3||'#2b2d3a';const L=-1;
 ctx.save();ctx.translate(x,y);ctx.scale(s,s);if(P.sit){band(ctx,()=>{rr(ctx,-22,-27,44,27,2)},p.seat||'#5a4432',0,{split:6});ctx.translate(0,22)}if(age==='elder')ctx.rotate(.03);
 const hy=-100+15.5*headS*.8; // head centre y
 const neckY=-100+15.5*headS*1.45; const shY=neckY+3, waist=-52, crotch=-46;
 // back hair
 const hs=p.hair||'short';const hr=8.6*headS;
 if(['long','braid','mane'].includes(hs))band(ctx,()=>{rr(ctx,-hr*1.05,hy-hr*.6,hr*2.1,hs==='mane'?hr*3.4:hr*4.2,hr)},hair,0,{split:1});
 if(p.cape)band(ctx,()=>{ctx.moveTo(-sh,shY);ctx.lineTo(sh,shY);ctx.lineTo(sh*1.35,-8);ctx.lineTo(-sh*1.35,-6)},p.cape,0,{split:2});
 // legs
 const kneel=0,sit=P.sit;const spread=P.leg*100;
 const legW=5.6*(1+build*.35),boot=p.boots||'#3a2e26';
 if(p.skirt){band(ctx,()=>{ctx.moveTo(-hip,waist);ctx.lineTo(hip,waist);ctx.lineTo(hip*1.35+spread*.3,kneel?-16:-6);ctx.lineTo(-hip*1.35-spread*.3,kneel?-16:-6)},p.skirt,0,{split:2})}
 const legY=kneel?-24:0;
 if(sit){[-1,1].forEach(sd=>{const fx=sd*(hip*.55+spread*.2);band(ctx,()=>{rr(ctx,sd<0?-hip*1.0:hip*0.05,crotch-1,hip*.95,9,3)},p.legs||cmix(c3,'#000000',.1),0,{split:sd<0?-30:1});band(ctx,()=>{rr(ctx,fx-legW*.5,crotch+6,legW,-crotch-6-22,2)},p.legs||cmix(c3,'#000000',.1),0,{split:sd<0?-30:1});band(ctx,()=>{rr(ctx,fx-legW*.6,-31,legW*1.25,9,2)},boot,0,{})})}
 else [[-1,L],[1,L]].forEach(([sd])=>{const fx=sd*(hip*.48+spread*.25);band(ctx,()=>{ctx.moveTo(sd*hip*.15,crotch);ctx.lineTo(sd*hip*.95,crotch);ctx.lineTo(fx+sd*legW*.5,legY);ctx.lineTo(fx-sd*legW*.5,legY)},p.legs||cmix(c3,'#000000',.1),0,{split:sd<0?-30:1});
  band(ctx,()=>{rr(ctx,fx-legW*.55,legY-9,legW*1.1,9,2);rr(ctx,fx-legW*.6,legY-3,legW*1.3+(sd>0?2:0),3,1.5)},boot,0,{split:sd<0?-30:fx-fx})});
 
 // torso / garment
 const g=p.garment||'coat';
 const tTop=shY, tBot=g==='coat'||g==='robe'?(g==='robe'?-4:-30):(g==='dress'?-6:crotch+2);
 band(ctx,()=>{ctx.moveTo(-sh,tTop);ctx.lineTo(sh,tTop);ctx.quadraticCurveTo(sh*.95,(tTop+waist)/2,(bodyB?sh*.72:hip*.82),waist);ctx.lineTo((g==='coat'||g==='robe'||g==='dress')?hip*1.2:hip,tBot);ctx.lineTo((g==='coat'||g==='robe'||g==='dress')?-hip*1.2:-hip,tBot);ctx.lineTo((bodyB?-sh*.72:-hip*.82),waist);ctx.quadraticCurveTo(-sh*.95,(tTop+waist)/2,-sh,tTop)},c1,0,{split:2,mid:3});
 if(g==='coat'){ctx.fillStyle=cmix(c1,AMB,.5);ctx.fillRect(-.6,tTop+4,1.2,tBot-tTop-4);band(ctx,()=>{ctx.moveTo(-4,tTop);ctx.lineTo(0,tTop+12);ctx.lineTo(4,tTop);ctx.closePath()},c2,0,{flat:1})}
 if(p.lining&&g==='coat'){ctx.fillStyle=p.lining;ctx.fillRect(-1.8,waist+2,3.6,tBot-waist-2)}
 if(g==='apron')band(ctx,()=>{rr(ctx,-hip*.8,waist-2,hip*1.6,30,2)},c2,0,{split:2});
 if(g==='plate'){band(ctx,()=>{rr(ctx,-sh*.85,tTop+2,sh*1.7,24,6)},p.metal||'#7a7e88',0,{split:1});ctx.fillStyle=crgba('#ffffff',.25);ctx.fillRect(-sh*.55,tTop+6,3,4)}
 if(g==='tabard')band(ctx,()=>{rr(ctx,-sh*.55,tTop,sh*1.1,tBot-tTop+10,2)},c2,0,{split:1});
 if(p.belt!==false){ctx.fillStyle=p.belt||'#4a3628';ctx.fillRect(-hip*.98,waist-1.5,hip*1.96,3);ctx.fillStyle='#967848';ctx.fillRect(-1.5,waist-1.5,3,3)}
 if(p.sash){ctx.save();ctx.beginPath();ctx.moveTo(-sh*.9,tTop+2);ctx.lineTo(-sh*.5,tTop);ctx.lineTo(hip*.9,waist+2);ctx.lineTo(hip*.6,waist+5);ctx.closePath();ctx.fillStyle=p.sash;ctx.fill();ctx.restore()}
 if(p.satchel){ctx.strokeStyle='#5a4030';ctx.lineWidth=1.6;ctx.beginPath();ctx.moveTo(-sh*.8,tTop+1);ctx.lineTo(hip*.9,waist-4);ctx.stroke();band(ctx,()=>{rr(ctx,hip*.6,waist-8,10,9,2)},'#6a4a32',0,{})}
 // arms
 const armL=33,aw=5*(1+build*.3);
 const arm=(sd,a,f,col)=>{ctx.save();ctx.translate(sd*(sh-aw*.4),shY+2);ctx.rotate(-sd*a);band(ctx,()=>{rr(ctx,-aw/2,0,aw,armL*.52,aw/2)},col,0,{split:sd<0?-1:1,w:20});ctx.translate(0,armL*.48);ctx.rotate(-sd*f);band(ctx,()=>{rr(ctx,-aw*.45,0,aw*.9,armL*.5,aw/2)},col,0,{split:1,w:20});
  ctx.translate(0,armL*.5);band(ctx,()=>{ctx.ellipse(0,2.2*handS,2.6*handS,3.1*handS,0,0,7)},skin,0,{split:.5,w:20});ctx.restore()};
 const sleeve=p.sleeve||c1;
 arm(-1,P.la,P.lf,sleeve);
 // neck + head
 band(ctx,()=>{rr(ctx,-3.2,neckY-5,6.4,9,2)},skin,0,{split:.6});
 if(p.scarf)band(ctx,()=>{rr(ctx,-6.5,neckY-1,13,5,2.5)},p.scarf,0,{split:1});
 const jaw=p.jaw??.5;
 band(ctx,()=>{ctx.moveTo(-hr*.95,hy-hr*.2);ctx.quadraticCurveTo(-hr*.98,hy-hr*1.05,0,hy-hr*1.08);ctx.quadraticCurveTo(hr*.98,hy-hr*1.05,hr*.95,hy-hr*.2);
  ctx.quadraticCurveTo(hr*(.75+jaw*.2),hy+hr*(.75+jaw*.1),hr*(.25+jaw*.2),hy+hr*1.08);ctx.lineTo(-hr*(.25+jaw*.2),hy+hr*1.08);ctx.quadraticCurveTo(-hr*(.75+jaw*.2),hy+hr*(.75+jaw*.1),-hr*.95,hy-hr*.2)},skin,0,{split:hr*.25,mid:hr*.2});
 if(p.ears==='rabbit'){[-1,1].forEach(sd=>band(ctx,()=>{ctx.ellipse(sd*hr*.55,hy-hr*2,hr*.28,hr*1.1,sd*.15,0,7)},p.fur||'#a89078',0,{split:.5}))}
 else{[-1,1].forEach(sd=>band(ctx,()=>{ctx.ellipse(sd*hr*.98,hy+hr*.05,hr*.14,hr*.24,0,0,7)},skin,0,{flat:sd<0}))}
 // face
 const brow=(p.brow??.6)*AG.brow, eyeY=hy+hr*.08, ex=hr*.38, ec=p.eyeC||EYEC[0], eyeS=(age==='child'?1.25:1)*(1.15-.2*blend);
 ctx.fillStyle='#f4efe6';[-1,1].forEach(sd=>{ctx.beginPath();ctx.ellipse(sd*ex,eyeY,hr*.17*eyeS,hr*.11*eyeS,0,0,7);ctx.fill()});
 ctx.fillStyle=ec;[-1,1].forEach(sd=>{ctx.beginPath();ctx.arc(sd*ex+hr*.02,eyeY,hr*.085*eyeS,0,7);ctx.fill()});
 if(p.eyeGlow){ctx.fillStyle=p.eyeGlow;[-1,1].forEach(sd=>{ctx.fillRect(sd*ex,eyeY-.6,1.2,1.2)})}
 ctx.fillStyle=cmix(hair,'#000000',.25);[-1,1].forEach(sd=>{ctx.save();ctx.translate(sd*ex,eyeY-hr*(.2+.03*brow));ctx.rotate(sd*(-.12-.18*brow));ctx.fillRect(-hr*.2,-hr*(.03+.035*brow),hr*.4,hr*(.06+.07*brow));ctx.restore()});
 const nose=p.nose??.5;ctx.fillStyle=cmix(skin,AMB,.32);ctx.beginPath();ctx.moveTo(hr*.02,eyeY+hr*.05);ctx.lineTo(hr*(.08+nose*.08),eyeY+hr*(.38+nose*.12));ctx.lineTo(-hr*.02,eyeY+hr*(.4+nose*.12));ctx.closePath();ctx.fill();
 ctx.fillStyle=cmix(skin,'#6a2e2a',.35);rr(ctx,-hr*.2,hy+hr*.66,hr*.4,hr*.07,hr*.03);ctx.fill();
 if(p.freck){ctx.fillStyle=cmix(skin,'#6a3a22',.35);[[-.5,.32],[-.36,.4],[-.6,.42],[.5,.32],[.36,.4],[.6,.42],[-.45,.5],[.45,.5]].forEach(([a,b])=>{ctx.beginPath();ctx.arc(hr*a,hy+hr*b,hr*.035,0,7);ctx.fill()})}
 if(p.scar){ctx.strokeStyle=cmix(skin,'#ffffff',.3);ctx.lineWidth=.5;ctx.beginPath();ctx.moveTo(hr*.5,hy-hr*.1);ctx.lineTo(hr*.7,hy+hr*.4);ctx.stroke()}
 if(age==='elder'||age==='middle'){ctx.strokeStyle=cmix(skin,AMB,.3);ctx.lineWidth=.35;[-1,1].forEach(sd=>{ctx.beginPath();ctx.moveTo(sd*hr*.2,hy+hr*.45);ctx.quadraticCurveTo(sd*hr*.38,hy+hr*.55,sd*hr*.32,hy+hr*.75);ctx.stroke()})}
 // front hair
 const hairTop=()=>{ctx.moveTo(-hr*1.02,hy-hr*.05);ctx.quadraticCurveTo(-hr*1.12,hy-hr*1.3,0,hy-hr*1.28);ctx.quadraticCurveTo(hr*1.12,hy-hr*1.3,hr*1.02,hy-hr*.05)};
 if(hs==='shaved'){band(ctx,()=>{hairTop();ctx.quadraticCurveTo(hr*.7,hy-hr*.85,0,hy-hr*.9);ctx.quadraticCurveTo(-hr*.7,hy-hr*.85,-hr*1.02,hy-hr*.05)},cmix(hair,skin,.55),0,{split:hr*.2})}
 else if(hs==='crop'){band(ctx,()=>{hairTop();ctx.lineTo(hr*.9,hy-hr*.45);ctx.quadraticCurveTo(0,hy-hr*.75,-hr*.9,hy-hr*.45)},hair,0,{split:hr*.2})}
 else if(hs==='curls'){for(let i=0;i<11;i++){const a=Math.PI*(1.05+i*.09);band(ctx,()=>{ctx.arc(Math.cos(a)*hr*.95,hy-hr*.15+Math.sin(a)*hr*1.05,hr*.34,0,7)},hair,0,{split:hr*.2})}}
 else{band(ctx,()=>{hairTop();ctx.lineTo(hr*.95,hy-hr*.25);ctx.quadraticCurveTo(hr*.3,hy-hr*.62,-hr*.25,hy-hr*.48);ctx.quadraticCurveTo(-hr*.7,hy-hr*.42,-hr*.98,hy-hr*.05)},hair,0,{split:hr*.2})}
 if(hs==='bun')band(ctx,()=>{ctx.arc(0,hy-hr*1.35,hr*.45,0,7)},hair,0,{split:hr*.1});
 if(hs==='braid')band(ctx,()=>{for(let i=0;i<5;i++)ctx.ellipse(hr*.85,hy+hr*(.5+i*.55),hr*.26,hr*.32,0,0,7)},hair,0,{split:hr*.7});
 if(hs==='mane')band(ctx,()=>{ctx.moveTo(-hr*1.15,hy-hr*.4);ctx.lineTo(-hr*1.35,hy+hr*1.5);ctx.lineTo(-hr*.8,hy+hr*.8);ctx.lineTo(-hr*1.02,hy-hr*.05)},hair,0,{flat:1});
 if(p.hood)band(ctx,()=>{ctx.moveTo(-hr*1.3,hy+hr*1.2);ctx.quadraticCurveTo(-hr*1.45,hy-hr*1.6,0,hy-hr*1.55);ctx.quadraticCurveTo(hr*1.45,hy-hr*1.6,hr*1.3,hy+hr*1.2);ctx.lineTo(hr*.95,hy+hr*.9);ctx.quadraticCurveTo(hr*1.05,hy-hr*1.15,0,hy-hr*1.15);ctx.quadraticCurveTo(-hr*1.05,hy-hr*1.15,-hr*.95,hy+hr*.9)},p.hood,0,{split:hr*.3});
 if(p.hat==='brim'){band(ctx,()=>{ctx.ellipse(0,hy-hr*.95,hr*1.6,hr*.28,0,0,7)},p.hatC||'#3a3040',0,{split:2});band(ctx,()=>{rr(ctx,-hr*.85,hy-hr*1.75,hr*1.7,hr*.85,hr*.25)},p.hatC||'#3a3040',0,{split:2})}
 if(p.hat==='cap')band(ctx,()=>{ctx.ellipse(0,hy-hr*.85,hr*1.1,hr*.55,0,Math.PI,0)},p.hatC||'#4a4e63',0,{split:2});
 if(p.helm)band(ctx,()=>{ctx.moveTo(-hr*1.1,hy+hr*.3);ctx.quadraticCurveTo(-hr*1.2,hy-hr*1.4,0,hy-hr*1.38);ctx.quadraticCurveTo(hr*1.2,hy-hr*1.4,hr*1.1,hy+hr*.3);ctx.lineTo(hr*.7,hy-hr*.2);ctx.lineTo(-hr*.7,hy-hr*.2)},p.helm,0,{split:hr*.2});
 if(p.circlet){ctx.fillStyle='#9aa2b4';ctx.fillRect(-hr*.95,hy-hr*.64,hr*1.9,hr*.1);ctx.fillStyle='#EAF4FF';ctx.fillRect(-hr*.12,hy-hr*.7,hr*.24,hr*.2)}
 if(p.mask){ctx.fillStyle=p.mask;ctx.fillRect(-hr*.8,eyeY-hr*.25,hr*1.6,hr*.4)}
 // soul mark
 if(p.soul){ctx.save();ctx.globalCompositeOperation='lighter';const gr=ctx.createRadialGradient(0,shY+9,0,0,shY+9,9);gr.addColorStop(0,'rgba(255,226,150,.95)');gr.addColorStop(1,'rgba(255,226,150,0)');ctx.fillStyle=gr;ctx.fillRect(-10,shY,20,20);ctx.restore()}
 arm(1,P.ra,P.rf,sleeve);
 if(P.sword&&p.weapon!==false){ctx.save();ctx.translate(sh-aw*.4,shY+2);ctx.rotate(-P.ra);ctx.translate(0,armL*.48);ctx.rotate(-P.rf);ctx.translate(0,armL*.5+2);ctx.rotate(2.75);ctx.fillStyle='#c8ccd6';ctx.fillRect(-.8,0,1.6,p.child?20:34);ctx.fillStyle='#967848';ctx.fillRect(-3,-1,6,1.6);ctx.restore()}
 if(P.cast&&p.power){ctx.save();ctx.translate(sh-aw*.4,shY+2);ctx.rotate(-P.ra);ctx.translate(0,armL*.48);ctx.rotate(-P.rf);ctx.translate(0,armL*.5+3);ctx.globalCompositeOperation='lighter';const gr=ctx.createRadialGradient(0,0,0,0,0,12);gr.addColorStop(0,crgba('#ffffff',.8));gr.addColorStop(.3,crgba(p.power,.8));gr.addColorStop(1,crgba(p.power,0));ctx.fillStyle=gr;ctx.fillRect(-12,-12,24,24);ctx.restore()}

 if(p.prop&&!P.sword&&!P.cast){ctx.save();ctx.translate(sh-aw*.4,shY+2);ctx.rotate(-P.ra);ctx.translate(0,armL*.48);ctx.rotate(-P.rf);ctx.translate(0,armL*.5+2.5*handS);ctx.rotate(P.ra+P.rf);const pr=p.prop,pc=p.propC;
  if(pr==='spear'||pr==='staff'||pr==='pole'){ctx.fillStyle=pr==='spear'?'#655a48':'#5b4231';ctx.fillRect(-.9,-70,1.8,92);if(pr==='spear'){ctx.fillStyle='#c8ccd6';ctx.beginPath();ctx.moveTo(-2,-70);ctx.lineTo(0,-80);ctx.lineTo(2,-70);ctx.fill()}
   if(pr==='pole'){ctx.fillStyle='#3a3640';ctx.fillRect(-.6,-74,5,1.2);ctx.fillRect(3.8,-74,1.2,4)}
   if(pc){ctx.globalCompositeOperation='lighter';const gy=pr==='spear'?-74:-71;const gr=ctx.createRadialGradient(0,gy,0,0,gy,7);gr.addColorStop(0,crgba('#ffffff',.7));gr.addColorStop(.4,crgba(pc,.7));gr.addColorStop(1,crgba(pc,0));ctx.fillStyle=gr;ctx.fillRect(-7,gy-7,14,14)}}
  else if(pr==='book'){ctx.fillStyle=pc||'#5a2e3a';rr(ctx,-4,-5,8,10,1);ctx.fill();ctx.fillStyle='#e8dcc0';ctx.fillRect(3,-4,1,8)}
  else if(pr==='basket'){ctx.fillStyle='#a8733c';rr(ctx,-6,-2,12,8,2);ctx.fill();ctx.strokeStyle='#7a5228';ctx.lineWidth=1;ctx.beginPath();ctx.arc(0,-2,5,Math.PI,0);ctx.stroke();ctx.fillStyle=pc||'#c84a2a';[-3,0,3].forEach(x=>{ctx.beginPath();ctx.arc(x,-2,2,0,7);ctx.fill()})}
  else if(pr==='hammer'){ctx.fillStyle='#5b4231';ctx.fillRect(-.8,-2,1.6,16);ctx.fillStyle='#6a6e78';ctx.fillRect(-4,12,8,4)}
  else if(pr==='fish'){ctx.fillStyle='#8aa0a8';ctx.beginPath();ctx.ellipse(0,8,2.2,7,0,0,7);ctx.fill();ctx.beginPath();ctx.moveTo(0,14);ctx.lineTo(-3,18);ctx.lineTo(3,18);ctx.fill()}
  else if(pr==='scroll'){ctx.fillStyle='#e8dcc0';rr(ctx,-1.5,-6,3,12,1.5);ctx.fill()}
  else if(pr==='chimes'){ctx.fillStyle='#967848';ctx.fillRect(-5,-2,10,1);ctx.fillStyle='#d8c890';[-4,-1.5,1,3.5].forEach((x,i)=>ctx.fillRect(x,-1,1,5+i*1.5))}
  else if(pr==='rope'){ctx.strokeStyle='#a89068';ctx.lineWidth=1.4;ctx.beginPath();ctx.arc(0,4,4,0,7);ctx.stroke()}
  else if(pr==='pitchfork'){ctx.fillStyle='#5b4231';ctx.fillRect(-.8,-60,1.6,82);ctx.fillStyle='#6a6e78';ctx.fillRect(-3,-62,6,1);[-3,0,2.4].forEach(x=>ctx.fillRect(x,-68,.8,7))}
  else if(pr==='sword'){ctx.fillStyle='#c8ccd6';ctx.fillRect(-.8,0,1.6,30);ctx.fillStyle='#967848';ctx.fillRect(-3,-.5,6,1.6)}
  ctx.restore()}
 if(p.wrist){ctx.save();ctx.translate(-(sh-aw*.4),shY+2);ctx.rotate(P.la);ctx.translate(0,armL*.48);ctx.rotate(P.lf);ctx.fillStyle=p.wrist;ctx.fillRect(-aw*.5,armL*.42,aw,2.2);ctx.restore()}
 ctx.restore()}
