// Ramiris portrait engine: Workshop toon busts (flat bands, no outlines, dusk key light from the left).
// portrait(cfg, expr, uid) -> SVG string (viewBox 0 0 300 360)
(function(){
const shade=(hex,f)=>{let n=parseInt(hex.slice(1),16),r=n>>16,g=n>>8&255,b=n&255;
 const t=f<0?0:255,p=Math.abs(f);r=Math.round((t-r)*p+r);g=Math.round((t-g)*p+g);b=Math.round((t-b)*p+b);
 return '#'+((1<<24)+(r<<16)+(g<<8)+b).toString(16).slice(1)};
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
const P=pts=>pts.map((p,i)=>(i?'L':'M')+p[0].toFixed(1)+' '+p[1].toFixed(1)).join(' ')+' Z';

// Expression presets. brow: [innerDY, outerDY] (negative = up), lid: upper lid drop 0..1, open: eye openness,
// mouth: {w, curve (+ smile), open, skew (+ = right corner up), teeth}, tilt deg, cheek: lift 0..1
const EX={
 neutral:{brow:[0,0],lid:.12,open:1,iris:1,mouth:{w:1,curve:0,open:0,skew:0},tilt:0,cheek:0},
 glad:{brow:[-4,-2],lid:.05,open:.78,iris:1,mouth:{w:1.25,curve:10,open:6,skew:0,teeth:1},tilt:-3,cheek:1},
 angry:{brow:[10,-5],lid:.4,open:.88,iris:.92,mouth:{w:1,curve:-6,open:5,skew:0,teeth:1},tilt:2,cheek:0,flare:1},
 afraid:{brow:[-11,2],lid:0,open:1.38,iris:.7,mouth:{w:.8,curve:-3,open:10,skew:0},tilt:-4,cheek:0,back:1},
 sly:{brow:[-1,-6],lid:.4,open:.9,iris:1,mouth:{w:1.05,curve:3,open:0,skew:9},tilt:5,cheek:.4,side:1,browAsym:1},
 // romance and companion extras
 tender:{brow:[-3,0],lid:.3,open:.86,iris:1.05,mouth:{w:.95,curve:4,open:0,skew:0},tilt:-6,cheek:.6,blush:.6},
 flustered:{brow:[-6,0],lid:.06,open:1.08,iris:1,mouth:{w:.75,curve:1,open:3,skew:-2},tilt:6,cheek:.3,blush:1,glance:1},
 hurt:{brow:[-7,3],lid:.32,open:.9,iris:1,mouth:{w:.9,curve:-4,open:0,skew:0},tilt:-2,cheek:0,tear:1},
 longing:{brow:[-5,1],lid:.26,open:.95,iris:1,mouth:{w:.92,curve:1,open:2,skew:0},tilt:-4,cheek:.1,glance:-1},
 devoted:{brow:[-2,-1],lid:.18,open:.95,iris:1.05,mouth:{w:1.1,curve:6,open:2,skew:0,teeth:0},tilt:-2,cheek:.8,blush:.35,shine:1},
 resolve:{brow:[3,-2],lid:.24,open:.95,iris:1,mouth:{w:.95,curve:-1,open:0,skew:0},tilt:0,cheek:0},
 grief:{brow:[-8,4],lid:.42,open:.8,iris:1,mouth:{w:.9,curve:-5,open:2,skew:0},tilt:-7,cheek:0,tear:1},
};
// Per-character damping: some people show less (Wade is silent, Cassius never raises his voice)
function tune(e,cfg){const k=cfg.reserve||0;if(!k)return e;const m=Object.assign({},e.mouth);
 m.curve*=1-k;m.open*=1-k*.9;m.skew*=1-k*.4;if(k>.5)m.teeth=0;
 return Object.assign({},e,{mouth:m,brow:[e.brow[0]*(1-k*.4),e.brow[1]*(1-k*.4)],tilt:e.tilt*(1-k*.5),cheek:e.cheek*(1-k),open:1+(e.open-1)*(1-k*.5)})}

window.RAMIRIS_EX=EX;
window.portrait=function(cfg,exprName,uid){
 const E=tune(EX[exprName]||EX.neutral,cfg);
 const skin=cfg.skin||'#d9b391',sk2=shade(skin,-.2),sk3=shade(skin,-.34),skH=mix(skin,'#ffd2a0',.35);
 const hairC=cfg.hairC||'#3b2a1e',h2=shade(hairC,-.32),hH=mix(hairC,'#ffc890',.3);
 const cl=cfg.cloth||'#6b6255',cl2=shade(cl,-.28),clH=mix(cl,'#ffc890',.22);
 const fw=cfg.fw||1,jaw=cfg.jaw||1,age=cfg.age||0;
 const cx=150,cy=150; // head centre
 const id=s=>s+uid;
 let back='',body='',head='',front='';

 // ---------- backdrop: dusk in three hard bands ----------
 const sky=cfg.sky||['#2d2f4d','#5a4466','#c7735a'];
 let bg=`<rect width="300" height="360" fill="${sky[0]}"/><rect y="150" width="300" height="110" fill="${sky[1]}"/><rect y="260" width="300" height="100" fill="${sky[2]}"/>`;
 if(cfg.bgGlow)bg+=`<circle cx="70" cy="90" r="60" fill="${cfg.bgGlow}" opacity=".18"/>`;

 // ---------- body / clothes ----------
 const sh=cfg.shoulders||1;
 const bodyPath=P([[150-112*sh,360],[150-100*sh,292],[150-58,262],[150+58,262],[150+100*sh,292],[150+112*sh,360]]);
 body+=`<path d="${bodyPath}" fill="${cl}"/>`;
 body+=`<path d="${P([[150+20,262],[150+58,262],[150+100*sh,292],[150+112*sh,360],[150+30,360]])}" fill="${cl2}"/>`; // shadow side
 body+=`<path d="${P([[150-112*sh,360],[150-100*sh,292],[150-92*sh,288],[150-100*sh,360]])}" fill="${clH}"/>`; // rim from dusk key
 // neck
 body+=`<path d="${P([[cx-21*fw,200],[cx+21*fw,200],[cx+24*fw,268],[cx-24*fw,268]])}" fill="${skin}"/>`;
 body+=`<path d="${P([[cx-21*fw,200],[cx+21*fw,200],[cx+22*fw,232],[cx-20*fw,226]])}" fill="${sk3}"/>`;
 body+=`<path d="${P([[cx+6,226],[cx+21*fw,200],[cx+24*fw,268],[cx+8,268]])}" fill="${sk2}"/>`;
 // clothing details
 const C=cfg.costume||{};
 if(C.collar==='high'){ // Cassius court coat
  body+=`<path d="${P([[cx-40,262],[cx-32,214],[cx-22,222],[cx-14,272]])}" fill="${C.coat||cl}"/><path d="${P([[cx+40,262],[cx+32,214],[cx+22,222],[cx+14,272]])}" fill="${shade(C.coat||cl,-.25)}"/>`;
  body+=`<path d="${P([[cx-14,272],[cx,300],[cx+14,272],[cx+8,262],[cx-8,262]])}" fill="${C.shirt||'#e8e4dc'}"/>`;
 }
 if(C.vneck){body+=`<path d="${P([[cx-26,262],[cx,300],[cx+26,262]])}" fill="${C.vneck}"/>`}
 if(C.coatOpen){const c=C.coatOpen;body+=`<path d="${P([[cx-112*sh,360],[cx-100*sh,292],[cx-58,262],[cx-30,262],[cx-18,360]])}" fill="${c}"/><path d="${P([[cx+112*sh,360],[cx+100*sh,292],[cx+58,262],[cx+30,262],[cx+18,360]])}" fill="${shade(c,-.28)}"/>`}
 if(C.plate){const p=C.plate;body+=`<path d="${P([[cx-112*sh,330],[cx-108*sh,290],[cx-70,272],[cx-52,300],[cx-60,334]])}" fill="${p}"/><path d="${P([[cx+112*sh,330],[cx+108*sh,290],[cx+70,272],[cx+52,300],[cx+60,334]])}" fill="${shade(p,-.3)}"/><path d="${P([[cx-108*sh,292],[cx-70,274],[cx-66,282],[cx-102*sh,300]])}" fill="${shade(p,.25)}"/>`}
 if(C.tabard){body+=`<path d="${P([[cx-44,268],[cx+44,268],[cx+48,360],[cx-48,360]])}" fill="${C.tabard}"/><path d="${P([[cx+10,268],[cx+44,268],[cx+48,360],[cx+14,360]])}" fill="${shade(C.tabard,-.22)}"/>`;if(C.tabardMark)body+=`<circle cx="${cx-2}" cy="318" r="12" fill="${shade(C.tabard,-.1)}"/>`}
 if(C.breastplate){body+=`<path d="${P([[cx-50,272],[cx+50,272],[cx+46,340],[cx,356],[cx-46,340]])}" fill="${C.breastplate}"/><path d="${P([[cx+6,272],[cx+50,272],[cx+46,340],[cx+4,356]])}" fill="${shade(C.breastplate,-.25)}"/><path d="${P([[cx-50,272],[cx-14,272],[cx-30,290],[cx-48,292]])}" fill="${shade(C.breastplate,.28)}"/>`}
 if(C.harness){body+=`<path d="${P([[cx-70,268],[cx-58,262],[cx+46,352],[cx+34,360]])}" fill="${C.harness}"/>`}
 if(C.cape){body+=`<path d="${P([[cx+60,262],[cx+108*sh,290],[cx+124*sh,360],[cx+90,360]])}" fill="${C.cape}"/><path d="${P([[cx-60,262],[cx-108*sh,290],[cx-120*sh,360],[cx-100*sh,360],[cx-90,300]])}" fill="${shade(C.cape,.12)}"/>`}
 if(C.scarf){body+=`<path d="${P([[cx-46,256],[cx+46,256],[cx+52,284],[cx+20,296],[cx-20,296],[cx-52,284]])}" fill="${C.scarf}"/><path d="${P([[cx+12,262],[cx+46,256],[cx+52,284],[cx+20,296]])}" fill="${shade(C.scarf,-.25)}"/><path d="${P([[cx-30,290],[cx-12,292],[cx-18,346],[cx-36,340]])}" fill="${C.scarf}"/>`}
 if(C.shawl){body+=`<path d="${P([[cx-108*sh,320],[cx-80,266],[cx-30,262],[cx,300],[cx+30,262],[cx+80,266],[cx+108*sh,320],[cx+60,330],[cx,350],[cx-60,330]])}" fill="${C.shawl}"/><path d="${P([[cx+30,262],[cx+80,266],[cx+108*sh,320],[cx+60,330],[cx+20,342]])}" fill="${shade(C.shawl,-.25)}"/>`}
 if(C.hide){body+=`<path d="${P([[cx-110*sh,330],[cx-96*sh,288],[cx-56,266],[cx-40,290],[cx-60,310],[cx-80,340]])}" fill="${C.hide}"/><path d="${P([[cx+110*sh,330],[cx+96*sh,288],[cx+56,266],[cx+40,290],[cx+60,310],[cx+80,340]])}" fill="${shade(C.hide,-.25)}"/>`}
 if(C.sash){body+=`<path d="${P([[cx-70,272],[cx-56,264],[cx+70,350],[cx+54,360]])}" fill="${C.sash}"/>`}
 if(C.reeds){for(let i=-5;i<=5;i++){const x=cx+i*19;body+=`<path d="${P([[x-6,270+Math.abs(i)*3],[x+6,270+Math.abs(i)*3],[x+8,360],[x-8,360]])}" fill="${i%2?C.reeds:shade(C.reeds,i>0?-.25:-.08)}"/>`}}
 if(C.moss){body+=`<path d="${P([[cx-112*sh,360],[cx-96*sh,300],[cx-60,276],[cx-40,300],[cx-56,330],[cx-30,360]])}" fill="${C.moss}"/><path d="${P([[cx+112*sh,360],[cx+96*sh,300],[cx+60,276],[cx+40,300],[cx+56,330],[cx+30,360]])}" fill="${shade(C.moss,-.25)}"/>`;
  for(let i=0;i<5;i++)body+=`<circle cx="${cx-80+i*10}" cy="${296+i*9}" r="5" fill="${shade(C.moss,.25)}"/>`}
 if(cfg.neckScars)body+=`<path d="M${cx+8} 236 l12 -6 M${cx+6} 244 l14 -4 M${cx+10} 252 l10 -2" stroke="#b78a86" stroke-width="2.6"/>`;
 if(C.pin)body+=`<path d="M${cx-38} 280 a10 10 0 1 0 12 -12 a7 7 0 1 1 -12 12 Z" fill="#e2b34a"/>`;
 if(C.whistle)body+=`<rect x="${cx-26}" y="300" width="18" height="6" rx="3" fill="#d8a84a"/><rect x="${cx-26}" y="300" width="18" height="2.5" rx="1.2" fill="#f3d48a"/><path d="M${cx-17} 300 L${cx-8} 270" stroke="#3a2c22" stroke-width="1.5"/>`;
 if(C.key)body+=`<path d="M${cx} 262 L${cx-4} 306" stroke="#5a4232" stroke-width="1.5"/><circle cx="${cx-4}" cy="310" r="5" fill="#d8a84a"/><rect x="${cx-5}" y="313" width="2.5" height="11" fill="#d8a84a"/>`;
 if(C.pendant)body+=`<circle cx="${cx}" cy="292" r="6" fill="${C.pendant}"/>`;
 if(C.shards){for(let i=0;i<5;i++){const x=cx-48+i*11,y=296+Math.sin(i)*4;body+=`<path d="${P([[x,y-6],[x+4,y],[x,y+7],[x-4,y]])}" fill="${i===2?C.shards:shade(C.shards,-.25)}"/>`}body+=`<path d="M${cx-54} 290 Q${cx-26} 306 ${cx+2} 292" stroke="#6b5236" stroke-width="1.5" fill="none"/>`}
 if(C.beads){for(let i=0;i<3;i++)body+=`<circle cx="${cx+62+i*3}" cy="${250+i*14}" r="4.2" fill="${C.beads}"/>`}
 if(C.mask){} // drawn on head

 // ---------- head transform (tilt) ----------
 const tilt=E.tilt+(cfg.tiltBias||0);
 const backShift=E.back?4:0,sideShift=E.side?4:0;

 // hair behind head
 const H=cfg.hair||'short';
 if(H==='long'||H==='mirela'){back+=`<path d="M${cx-66*fw} 120 Q${cx-80*fw} 220 ${cx-74*fw} 300 L${cx+74*fw} 300 Q${cx+80*fw} 220 ${cx+66*fw} 120 Z" fill="${h2}"/><path d="M${cx-66*fw} 120 Q${cx-78*fw} 220 ${cx-72*fw} 296 L${cx-44*fw} 296 Q${cx-52*fw} 210 ${cx-50*fw} 140 Z" fill="${hairC}"/>`}
 if(H==='mane'){back+=`<path d="${P([[cx-70,110],[cx-96,150],[cx-84,170],[cx-104,200],[cx-82,214],[cx-96,244],[cx-60,236],[cx+60,236],[cx+100,250],[cx+86,214],[cx+108,196],[cx+88,170],[cx+100,140],[cx+70,100]])}" fill="${h2}"/><path d="${P([[cx-70,110],[cx-96,150],[cx-84,170],[cx-104,200],[cx-82,214],[cx-96,244],[cx-60,236],[cx-54,150]])}" fill="${hairC}"/>`}
 if(H==='braid'){back+=`<path d="M${cx-60*fw} 120 Q${cx-70*fw} 180 ${cx-60*fw} 214 L${cx+60*fw} 214 Q${cx+70*fw} 180 ${cx+60*fw} 120 Z" fill="${h2}"/>`}
 if(H==='hood'){const hc=cfg.hoodC||'#2f3036',hl=cfg.hoodLining||'#3b3f78';back+=`<path d="M${cx-84} 300 Q${cx-96} 150 ${cx-60} 76 Q${cx} 40 ${cx+60} 76 Q${cx+96} 150 ${cx+84} 300 Z" fill="${hc}"/><path d="M${cx-74} 290 Q${cx-84} 160 ${cx-56} 92 Q${cx} 60 ${cx+56} 92 Q${cx+84} 160 ${cx+74} 290 Z" fill="${hl}"/><path d="M${cx-66} 280 Q${cx-74} 160 ${cx-50} 100 Q${cx} 74 ${cx+50} 100 Q${cx+74} 160 ${cx+66} 280 Z" fill="${shade(hl,-.45)}"/>`;
  if(cfg.hoodHair)back+=`<path d="M${cx-56} 120 Q${cx-62} 190 ${cx-50} 236 L${cx-40} 236 Q${cx-48} 180 ${cx-44} 120 Z" fill="${cfg.hoodHair}"/><path d="M${cx+56} 120 Q${cx+62} 190 ${cx+50} 236 L${cx+40} 236 Q${cx+48} 180 ${cx+44} 120 Z" fill="${shade(cfg.hoodHair,-.2)}"/>`}
 if(cfg.ears){const e=cfg.ears,e2=shade(e,-.25),ei=cfg.earInner||'#e4c4b0';
  back+=`<g transform="rotate(-16 ${cx-30} 90)"><ellipse cx="${cx-30}" cy="40" rx="15" ry="58" fill="${e}"/><ellipse cx="${cx-30}" cy="44" rx="7" ry="44" fill="${ei}"/></g><g transform="rotate(${cfg.earDroop?58:18} ${cx+30} 90)"><ellipse cx="${cx+30}" cy="40" rx="15" ry="58" fill="${e2}"/><ellipse cx="${cx+30}" cy="44" rx="7" ry="44" fill="${shade(ei,-.2)}"/></g>`}
 if(cfg.wings){back+=`<path d="M${cx-60} 270 Q${cx-150} 170 ${cx-140} 60 Q${cx-110} 150 ${cx-70} 210 Z" fill="${cfg.wings}"/><path d="M${cx+60} 270 Q${cx+150} 170 ${cx+140} 60 Q${cx+110} 150 ${cx+70} 210 Z" fill="${shade(cfg.wings,-.18)}"/>${[0,1,2].map(i=>`<path d="M${cx-70-i*18} ${236-i*40} q-30 -10 -44 -40" stroke="${shade(cfg.wings,-.12)}" stroke-width="4" fill="none"/>`).join('')}`}

 // face shape (hard jaw)
 const fx=w=>cx+w*fw, jy=200+ (cfg.jawDrop||0);
 const face=`M${fx(-54)} 118 Q${fx(-58)} 150 ${fx(-55)} 168 L${fx(-47*jaw)} ${jy} L${fx(-18)} ${jy+26} L${fx(18)} ${jy+26} L${fx(47*jaw)} ${jy} L${fx(55)} 168 Q${fx(58)} 150 ${fx(54)} 118 Q${cx} 70 ${fx(-54)} 118 Z`;
 head+=`<defs><clipPath id="${id('f')}"><path d="${face}"/></clipPath></defs>`;
 head+=`<path d="${face}" fill="${skin}"/>`;
 // toon shadow band: right side + under the brow ridge + under jaw
 head+=`<g clip-path="url(#${id('f')})"><path d="M${cx+16} 60 Q${cx+30} 150 ${cx+8} 240 L${cx+90} 240 L${cx+90} 60 Z" fill="${sk2}"/>
  <path d="M${cx-70} 214 L${cx+70} 214 L${cx+70} 260 L${cx-70} 260 Z" fill="${sk2}" opacity=".0"/>
  <path d="M${fx(-56)} 118 L${fx(-50)} 118 Q${fx(-54)} 160 ${fx(-44)} 200 L${fx(-56)} 200 Z" fill="${skH}"/>
 </g>`;
 // ears (human)
 if(!cfg.noEars){head+=`<path d="M${fx(-55)} 140 q-12 -4 -12 12 q0 16 12 18 Z" fill="${skin}"/><path d="M${fx(55)} 140 q12 -4 12 12 q0 16 -12 18 Z" fill="${sk2}"/>`}
 if(cfg.muzzle){head+=`<ellipse cx="${cx}" cy="180" rx="${17*fw}" ry="12" fill="${cfg.muzzle}" opacity=".8"/><ellipse cx="${cx}" cy="172" rx="6" ry="4" fill="#a07a72"/>`}
 // cheek lift (glad)
 if(E.cheek>0){[-1,1].forEach(s=>head+=`<path d="M${cx+s*22} 166 q${s*12} ${-5*E.cheek} ${s*24} 0 q${-s*12} ${3} ${-s*24} 0 Z" fill="${s<0?sk2:sk3}" opacity="${.55+.3*E.cheek}"/>`)}
 if(E.blush){[-1,1].forEach(s=>head+=`<ellipse cx="${cx+s*32*fw}" cy="172" rx="13" ry="6" fill="#d9605a" opacity="${.32*E.blush}"/>`)}
 // age lines
 if(age>0){[-1,1].forEach(s=>{head+=`<path d="M${cx+s*14} 178 q${s*10} 14 ${s*16} 30" stroke="${sk3}" stroke-width="${1.6+age}" fill="none"/>`;if(age>1)head+=`<path d="M${cx+s*40} 142 l${s*8} -2 M${cx+s*40} 148 l${s*9} 1" stroke="${sk3}" stroke-width="1.5"/>`});head+=`<path d="M${cx-22} 106 q22 -4 44 0" stroke="${sk3}" stroke-width="${1+age*.5}" fill="none"/>`}
 // scars
 

 // eyes
 const eyeY=146,eyeDX=24*fw,ew=16.5,eh=8*E.open,eye=cfg.eyes||'#3d3028';
 const glanceX=(E.glance||0)*4+(E.side?3:0);
 [-1,1].forEach(s=>{const ex=cx+s*eyeDX;
  const lid=E.lid+(E.browAsym&&s>0?.12:0);
  head+=`<path d="M${ex-ew} ${eyeY} Q${ex} ${eyeY-eh*1.5} ${ex+ew} ${eyeY} Q${ex} ${eyeY+eh*1.1} ${ex-ew} ${eyeY} Z" fill="#f1ece4"/>`;
  head+=`<defs><clipPath id="${id('e'+s)}"><path d="M${ex-ew} ${eyeY} Q${ex} ${eyeY-eh*1.5} ${ex+ew} ${eyeY} Q${ex} ${eyeY+eh*1.1} ${ex-ew} ${eyeY} Z"/></clipPath></defs>`;
  head+=`<g clip-path="url(#${id('e'+s)})"><circle cx="${ex+glanceX}" cy="${eyeY}" r="${7.4*E.iris}" fill="${eye}"/><circle cx="${ex+glanceX}" cy="${eyeY}" r="${3.6*E.iris}" fill="${cfg.pupil||'#141010'}"/>
   <circle cx="${ex+glanceX-2.6}" cy="${eyeY-2.6}" r="${E.shine?2.4:1.6}" fill="#fff"/>
   <path d="M${ex-ew-2} ${eyeY-eh*1.6} L${ex+ew+2} ${eyeY-eh*1.6} L${ex+ew+2} ${eyeY-eh*1.6+eh*2.6*lid+3} L${ex-ew-2} ${eyeY-eh*1.6+eh*2.6*lid+3} Z" fill="${sk2}"/></g>`;
  // upper lash band (shape, not an outline)
  head+=`<path d="M${ex-ew-1} ${eyeY+.5} Q${ex} ${eyeY-eh*1.5-1.5+eh*2.2*lid} ${ex+ew+1} ${eyeY-.5} Q${ex} ${eyeY-eh*1.5+2.2+eh*2.2*lid} ${ex-ew-1} ${eyeY+.5} Z" fill="${shade(hairC,-.5)}"/>`;
  if(cfg.lashes)head+=`<path d="M${ex+s*ew} ${eyeY-1} l${s*5} -4 l${-s*1} 5 Z" fill="${shade(hairC,-.5)}"/>`;
  if(E.tear&&s<0)head+=`<path d="M${ex-4} ${eyeY+8} q-3 8 0 12 q3 -4 0 -12 Z" fill="#cfe6f2"/>`;
 });
 // brows: hard, angular slabs
 const bt=cfg.browT||5.5,bc=cfg.browC||shade(hairC,-.2);
 [-1,1].forEach(s=>{const inX=cx+s*9*fw,outX=cx+s*(eyeDX+19),y0=128-(cfg.browY||0);
  let dyIn=E.brow[0],dyOut=E.brow[1];if(E.browAsym&&s>0){dyIn+=4;dyOut+=6}if(E.browAsym&&s<0){dyIn-=2;dyOut-=4}
  const midX=cx+s*(eyeDX+4);
  head+=`<path d="${P([[inX,y0+dyIn],[midX,y0-4+(dyIn+dyOut)/2-2],[outX,y0+4+dyOut],[outX-s*2,y0+4+dyOut+bt*.7],[midX,y0-4+(dyIn+dyOut)/2+bt],[inX,y0+dyIn+bt]])}" fill="${bc}"/>`;
  // brow ridge shadow
  head+=`<path d="${P([[inX,y0+dyIn+bt],[midX,y0+(dyIn+dyOut)/2+bt-4],[outX,y0+4+dyOut+bt],[outX,y0+8+dyOut+bt],[inX,y0+dyIn+bt+3]])}" fill="${sk2}" opacity=".7"/>`;
  if(E.angry||E.flare)head+=`<path d="M${cx+s*5} ${y0+dyIn+2} l${s*2} 9" stroke="${sk3}" stroke-width="1.6"/>`;
 });
 if(E.flare)head+=`<path d="M${cx-3} ${126} l0 8 M${cx+3} 126 l0 8" stroke="${sk3}" stroke-width="1.5"/>`;
 // nose: shadow plane on the right, nostril
 const nl=cfg.nose||1;
 head+=`<path d="${P([[cx+2,142],[cx+7,144+24*nl],[cx+12,172*nl+ (1-nl)*170],[cx+2,176]])}" fill="${sk2}"/>`;
 head+=`<path d="M${cx-9} 174 q9 6 18 0 q-9 3 -18 0 Z" fill="${sk3}"/>`;
 if(cfg.noseBridge)head+=`<path d="${P([[cx-3,140],[cx+2,140],[cx+4,170],[cx-1,170]])}" fill="${skH}" opacity=".6"/>`;
 // mouth
 const m=E.mouth,mw=18*m.w*(cfg.mouthW||1),my=192+(cfg.mouthY||0),cu=m.curve,sk=m.skew;
 const L=[cx-mw,my-cu-(-sk)*.5],Rr=[cx+mw,my-cu-sk*.5];
 if(m.open>0.5){
  head+=`<path d="M${L[0]} ${L[1]} Q${cx} ${my+cu*.4-1} ${Rr[0]} ${Rr[1]} Q${cx} ${my+m.open*2+cu*.6} ${L[0]} ${L[1]} Z" fill="#4a2424"/>`;
  if(m.teeth)head+=`<path d="M${L[0]+3} ${L[1]+.6} Q${cx} ${my+cu*.4+1} ${Rr[0]-3} ${Rr[1]+.6} Q${cx} ${my+cu*.4+4} ${L[0]+3} ${L[1]+.6} Z" fill="#efe9de"/>`;
 }else{
  head+=`<path d="M${L[0]} ${L[1]} Q${cx} ${my+cu*.7} ${Rr[0]} ${Rr[1]} Q${cx} ${my+cu*.7+3.2} ${L[0]} ${L[1]} Z" fill="${cfg.lip||shade(skin,-.42)}"/>`;
 }
 head+=`<path d="M${cx-mw*.7} ${my+7+Math.max(0,m.open)*1.6} q${mw*.7} 5 ${mw*1.4} 0 q${-mw*.7} 2 ${-mw*1.4} 0 Z" fill="${sk2}"/>`; // lower lip shadow
 if(cfg.stubble)head+=`<path d="${P([[fx(-46*jaw),jy-6],[fx(-18),jy+26],[fx(18),jy+26],[fx(46*jaw),jy-6],[cx+mw+6,my+4],[cx,my+10],[cx-mw-6,my+4]])}" fill="${cfg.stubble}" opacity=".35"/>`;
 if(cfg.beard){const b=cfg.beard;head+=`<path d="M${fx(-50*jaw)} ${jy-24} L${fx(-47*jaw)} ${jy} L${fx(-18)} ${jy+30} L${fx(18)} ${jy+30} L${fx(47*jaw)} ${jy} L${fx(50*jaw)} ${jy-24} L${cx+mw+8} ${my-2} Q${cx} ${my+12} ${cx-mw-8} ${my-2} Z" fill="${b}"/><path d="M${cx+8} ${my+6} L${fx(50*jaw)} ${jy-24} L${fx(47*jaw)} ${jy} L${fx(18)} ${jy+30} L${cx+6} ${jy+30} Z" fill="${shade(b,-.25)}"/><path d="M${cx-mw-6} ${my-6} q${mw+6} -8 ${2*mw+12} 0 l-4 4 q${-mw-2} -5 ${-2*mw-4} 0 Z" fill="${b}"/>`}

 // ---------- front hair / headwear ----------
 const hairFront={
  short:`<path d="M${fx(-58)} 140 Q${fx(-64)} 84 ${cx} 76 Q${fx(64)} 84 ${fx(58)} 140 L${fx(52)} 118 L${cx+30} 104 L${cx+4} 112 L${cx-26} 100 L${fx(-50)} 120 Z" fill="${hairC}"/><path d="M${cx+10} 78 Q${fx(64)} 84 ${fx(58)} 140 L${fx(52)} 118 L${cx+30} 104 L${cx+14} 108 Z" fill="${h2}"/><path d="M${fx(-50)} 96 Q${cx-20} 80 ${cx+2} 80 Q${cx-26} 88 ${fx(-46)} 104 Z" fill="${hH}"/>`,
  tousled:`<path d="${P([[fx(-60),142],[fx(-66),100],[cx-30,74],[cx+16,72],[fx(62),92],[fx(60),140],[fx(52),114],[cx+38,110],[cx+22,96],[cx+6,112],[cx-10,98],[cx-28,112],[fx(-50),104],[fx(-52),124]])}" fill="${hairC}"/><path d="${P([[cx+16,72],[fx(62),92],[fx(60),140],[fx(52),114],[cx+38,110],[cx+22,96]])}" fill="${h2}"/><path d="${P([[fx(-60),104],[cx-30,78],[cx-4,76],[cx-34,88]])}" fill="${hH}"/>`,
  long:`<path d="M${fx(-60)} 160 Q${fx(-66)} 84 ${cx} 74 Q${fx(66)} 84 ${fx(60)} 160 L${fx(52)} 124 Q${cx+30} 96 ${cx+6} 94 Q${cx-30} 108 ${fx(-52)} 140 Z" fill="${hairC}"/><path d="M${cx+8} 76 Q${fx(66)} 84 ${fx(60)} 160 L${fx(52)} 124 Q${cx+30} 96 ${cx+6} 94 Z" fill="${h2}"/><path d="M${fx(-56)} 108 Q${cx-24} 80 ${cx-2} 80 Q${cx-30} 94 ${fx(-54)} 124 Z" fill="${hH}"/>`,
  braid:`<path d="M${fx(-58)} 140 Q${fx(-62)} 84 ${cx} 76 Q${fx(62)} 84 ${fx(58)} 140 Q${fx(48)} 100 ${cx+2} 96 Q${fx(-48)} 100 ${fx(-58)} 140 Z" fill="${hairC}"/><path d="M${cx+2} 76 Q${fx(62)} 84 ${fx(58)} 140 Q${fx(48)} 100 ${cx+2} 96 Z" fill="${h2}"/><path d="M${cx-1} 77 L${cx+3} 77 L${cx+2} 96 L${cx} 96 Z" fill="${h2}"/>`+[0,1,2,3,4,5].map(i=>`<ellipse cx="${fx(-58)+i*2}" cy="${218+i*20}" rx="${11-i*.8}" ry="12" fill="${i%2?h2:hairC}"/>`).join('')+`<rect x="${fx(-62)+12}" y="${330}" width="10" height="6" fill="${cfg.tie||'#6f7f4e'}"/>`,
  bun:`<circle cx="${cx-10}" cy="74" r="24" fill="${hairC}"/><circle cx="${cx-2}" cy="78" r="16" fill="${h2}"/><path d="M${fx(-58)} 138 Q${fx(-62)} 84 ${cx} 80 Q${fx(62)} 84 ${fx(58)} 138 Q${fx(50)} 104 ${cx+20} 100 Q${cx-10} 100 ${fx(-58)} 138 Z" fill="${hairC}"/><path d="M${cx+4} 80 Q${fx(62)} 84 ${fx(58)} 138 Q${fx(50)} 104 ${cx+20} 100 Z" fill="${h2}"/><path d="M${fx(-56)} 128 q-4 20 4 40 l4 0 q-4 -20 0 -36 Z" fill="${hairC}"/>`,
  mane:`<path d="${P([[fx(-60),150],[fx(-70),96],[cx-40,70],[cx,62],[cx+44,68],[fx(70),96],[fx(62),150],[fx(54),112],[cx+30,96],[cx,92],[cx-30,98],[fx(-52),118]])}" fill="${hairC}"/><path d="${P([[cx,62],[cx+44,68],[fx(70),96],[fx(62),150],[fx(54),112],[cx+30,96],[cx,92]])}" fill="${h2}"/><path d="${P([[fx(-66),100],[cx-40,74],[cx-6,66],[cx-36,84]])}" fill="${hH}"/>`,
  silver:`<path d="M${fx(-56)} 136 Q${fx(-60)} 80 ${cx} 70 Q${fx(60)} 80 ${fx(56)} 136 L${fx(52)} 108 Q${cx+20} 92 ${cx} 104 Q${cx-20} 92 ${fx(-52)} 108 Z" fill="${hairC}"/><path d="M${cx} 70 Q${fx(60)} 80 ${fx(56)} 136 L${fx(52)} 108 Q${cx+20} 92 ${cx} 104 Z" fill="${h2}"/>`+[0,1,2].map(i=>`<path d="M${cx-40+i*14} 82 Q${cx-10+i*14} 74 ${cx+30+i*8} 80" stroke="${hH}" stroke-width="2.5" fill="none"/>`).join(''),
  hood:`${cfg.hoodHair?`<path d="M${fx(-54)} 138 Q${fx(-56)} 92 ${cx} 86 Q${fx(56)} 92 ${fx(54)} 138 Q${cx+20} 100 ${cx-4} 104 Q${cx-30} 104 ${fx(-54)} 138 Z" fill="${cfg.hoodHair}"/><path d="M${cx} 86 Q${fx(56)} 92 ${fx(54)} 138 Q${cx+20} 100 ${cx-4} 104 Z" fill="${shade(cfg.hoodHair,-.2)}"/>`:''}<path d="M${cx-84} 300 Q${cx-96} 150 ${cx-60} 76 Q${cx} 40 ${cx+60} 76 Q${cx+96} 150 ${cx+84} 300 L${cx+70} 300 Q${cx+82} 160 ${cx+52} 96 Q${cx} 66 ${cx-52} 96 Q${cx-82} 160 ${cx-70} 300 Z" fill="${cfg.hoodC||'#2f3036'}"/><path d="M${cx+30} 52 Q${cx+90} 90 ${cx+92} 200 L${cx+84} 300 L${cx+70} 300 Q${cx+82} 160 ${cx+52} 96 Q${cx+40} 84 ${cx+22} 76 Z" fill="${shade(cfg.hoodC||'#2f3036',-.3)}"/>`,
  elder:`<path d="M${fx(-56)} 130 Q${fx(-58)} 86 ${cx} 82 Q${fx(58)} 86 ${fx(56)} 130 Q${cx+20} 98 ${cx} 100 Q${cx-20} 98 ${fx(-56)} 130 Z" fill="${hairC}"/><path d="M${cx} 82 Q${fx(58)} 86 ${fx(56)} 130 Q${cx+20} 98 ${cx} 100 Z" fill="${h2}"/>`,
  mirela:`<path d="M${fx(-60)} 170 Q${fx(-64)} 100 ${cx} 96 Q${fx(64)} 100 ${fx(60)} 170 L${fx(52)} 126 Q${cx} 108 ${fx(-52)} 126 Z" fill="${hairC}"/><path d="M${cx} 96 Q${fx(64)} 100 ${fx(60)} 170 L${fx(52)} 126 Q${cx+20} 112 ${cx} 112 Z" fill="${h2}"/>`,
 };
 front+=hairFront[H]||hairFront.short;
 if(cfg.circlet)front+=`<path d="M${fx(-56)} 112 Q${cx} 94 ${fx(56)} 112" stroke="#d8dbe2" stroke-width="3" fill="none"/><path d="M${cx-4} 99 L${cx} 93 L${cx+4} 99 Z" fill="#eef0f4"/>`;
 if(cfg.hat==='brim'){const hc=cfg.hatC||'#2b2a2e';front+=`<path d="M${cx-96} 108 Q${cx} 88 ${cx+96} 108 Q${cx} 124 ${cx-96} 108 Z" fill="${hc}"/><path d="M${cx-52} 104 Q${cx-56} 54 ${cx} 50 Q${cx+56} 54 ${cx+52} 104 Q${cx} 96 ${cx-52} 104 Z" fill="${shade(hc,.14)}"/><path d="M${cx+8} 50 Q${cx+56} 54 ${cx+52} 104 Q${cx+30} 99 ${cx+10} 98 Z" fill="${hc}"/><path d="M${cx-52} 92 Q${cx} 84 ${cx+52} 92 L${cx+52} 98 Q${cx} 90 ${cx-52} 98 Z" fill="${cfg.hatBand||'#8a5a2a'}"/>`}
 if(cfg.helm){}
 if(cfg.mask){front+=`<path d="M${fx(-58)} 124 L${fx(58)} 124 L${fx(56)} 162 L${cx+14} 168 L${cx} 160 L${cx-14} 168 L${fx(-56)} 162 Z" fill="${cfg.mask}"/>`}
 if(cfg.scarFace){}
 // power glow at the hand (bottom left), placed in front
 if(cfg.glow){front+=``}
 let prop='';
 if(cfg.prop==='shard')prop=`<g transform="translate(74 300)"><path d="M0 -26 L10 0 L0 22 L-10 0 Z" fill="${cfg.glowC||'#3fe0b0'}"/><circle r="26" fill="${cfg.glowC||'#3fe0b0'}" opacity=".16"/></g>`;
 if(cfg.prop==='lamp')prop=`<g transform="translate(236 100)"><rect x="-2" y="-96" width="4" height="70" fill="#3a2c22"/><rect x="-12" y="-28" width="24" height="30" rx="3" fill="#3a2c22"/><rect x="-8" y="-24" width="16" height="22" fill="#f6c46a"/><circle r="36" cy="-12" fill="#f6c46a" opacity=".16"/></g>`;
 if(cfg.prop==='spearTip')prop=`<g transform="translate(240 70)"><rect x="-3" y="0" width="6" height="280" fill="#5a4030"/><path d="M0 -44 L9 0 L-9 0 Z" fill="#9aa0a8"/><circle cy="-22" r="16" fill="${cfg.glowC||'#c77dff'}" opacity=".35"/></g>`;
 if(cfg.prop==='staff')prop=`<g transform="translate(238 64)"><path d="M-4 300 L-2 0 Q8 -24 -2 -40 Q-14 -24 2 0 L4 300 Z" fill="#6a5034"/><circle cy="-38" r="9" fill="${cfg.glowC||'#245cdc'}"/><circle cy="-38" r="22" fill="${cfg.glowC||'#245cdc'}" opacity=".2"/><path d="M-2 60 q-16 -6 -20 -22 q14 4 20 22 Z" fill="#6f9a4a"/></g>`;
 if(cfg.prop==='sword')prop=`<g transform="translate(240 150)"><rect x="-4" y="0" width="8" height="240" fill="#a8adb4"/><rect x="-4" y="0" width="3" height="240" fill="#d7dade"/><rect x="-20" y="-6" width="40" height="8" fill="#5a4232"/><rect x="-4" y="-40" width="8" height="34" fill="#3a2c22"/><circle cy="-44" r="6" fill="#7a6a58"/></g>`;
 if(cfg.prop==='cane')prop=`<g transform="translate(66 236)"><rect x="-3" y="0" width="6" height="140" fill="#6a5034"/><path d="M-3 0 Q-4 -20 14 -20 L14 -12 Q4 -12 3 0 Z" fill="#6a5034"/></g>`;
 if(cfg.prop==='hand'){prop=`<g transform="translate(78 300)"><ellipse rx="22" ry="16" fill="${skin}"/><ellipse cx="6" cy="2" rx="12" ry="12" fill="${sk2}"/><circle r="30" fill="${cfg.glowC}" opacity=".22"/><circle r="12" cy="-12" fill="${cfg.glowC}" opacity=".7"/></g>`}

 const rot=`rotate(${tilt} 150 210) translate(${sideShift} ${backShift})`;
 const vb=cfg.vb||'40 46 220 264';return `<svg viewBox="${vb}" xmlns="http://www.w3.org/2000/svg">${bg}${prop.includes('sword')||cfg.prop==='staff'||cfg.prop==='spearTip'||cfg.prop==='lamp'?prop:''}<g transform="${rot}">${back}</g><g transform="translate(0 -10)">${body}</g><g transform="${rot}">${head}${front}</g>${prop.includes('sword')||cfg.prop==='staff'||cfg.prop==='spearTip'||cfg.prop==='lamp'?'':prop}</svg>`;
};
})();
