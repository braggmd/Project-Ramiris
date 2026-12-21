// Power VFX sheets: flat toon shapes, no outlines, colours from the locked palette (Remiris Art Bible).
(function(){
const W=320,H=220;let S=1;const rnd=()=>(S=(S*16807)%2147483647)/2147483647;const seed=n=>{S=n};const f=n=>n.toFixed(1);
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
const PW={
 Pyre:{c:'#FF7A2E',rim:'#E0442A',core:'#FFD08A',ult:'Kiln Heart',fin:'Forge Fall'},
 Hoarfrost:{c:'#96C4FF',rim:'#5a8ad8',core:'#EAF4FF',ult:'Whiteout',fin:'Shatterpoint'},
 Volt:{c:'#C77DFF',rim:'#8a4ad0',core:'#F2E6FF',ult:'Stormcall',fin:'Linebreak'},
 Aqua:{c:'#245CDC',rim:'#16408a',core:'#9ac4ff',ult:'Deluge',fin:'Undertow'},
 Thrum:{c:'#3FE0B0',rim:'#1e9a78',core:'#c8fff0',ult:'Choir',fin:'Toll'},
 Draw:{c:'#6B4FA8',rim:'#2A1A4A',core:'#1a0f30',ult:'Event Horizon',fin:'Gather'},
 Dawnlight:{c:'#FFE296',rim:'#e8b84a',core:'#fffaea',ult:'High Noon',fin:'Daybreak'},
 Shadow:{c:'#0a0810',rim:'#6a3a8a',core:'#000000',ult:'Eclipse',fin:'Snuff'},
};
window.POWERS=PW;
const bg=(dark)=>`<rect width="${W}" height="${H}" fill="${dark?'#14131c':'#262838'}"/><rect y="150" width="${W}" height="70" fill="${dark?'#1c1a24':'#30323f'}"/>`;
function fig(x,y,s,pose='cast',col='#5d5141'){const sk='#d6ad8a';let g=`<g transform="translate(${x} ${y}) scale(${s})"><path d="M-6 0 L-4 -28 L6 -28 L8 0 Z" fill="${col}"/><circle cx="1" cy="-34" r="5.5" fill="${sk}"/>`;
 if(pose==='cast')g+=`<path d="M4 -26 L22 -26 L22 -22 L4 -22 Z" fill="${col}"/><circle cx="23" cy="-24" r="3.4" fill="${sk}"/>`;
 if(pose==='lunge')g=`<g transform="translate(${x} ${y}) scale(${s})"><path d="M-14 0 L-2 -24 L10 -22 L4 0 Z" fill="${col}"/><circle cx="10" cy="-30" r="5.5" fill="${sk}"/><path d="M8 -22 L30 -30 L31 -26 L9 -18 Z" fill="${col}"/><circle cx="32" cy="-28" r="3.4" fill="${sk}"/>`;
 if(pose==='up')g+=`<path d="M4 -26 L8 -46 L12 -45 L8 -24 Z" fill="${col}"/><circle cx="10" cy="-48" r="3.4" fill="${sk}"/><path d="M-4 -26 L-8 -46 L-12 -45 L-8 -24 Z" fill="${col}"/><circle cx="-10" cy="-48" r="3.4" fill="${sk}"/>`;
 if(pose==='hurt')g=`<g transform="translate(${x} ${y}) scale(${s}) rotate(-10)"><path d="M-6 0 L-6 -28 L6 -28 L8 0 Z" fill="${col}"/><circle cx="-3" cy="-34" r="5.5" fill="#c49a7a"/>`;
 return g+'</g>'}
// signature mark of each power at (x,y), size r
function mark(p,x,y,r,k=1){const P=PW[p];let s='';
 if(p==='Pyre'){for(let i=0;i<5;i++){const a=(i-2)*.45,h=r*(1.4-Math.abs(i-2)*.25);s+=`<path d="M${f(x+Math.sin(a)*r*.5-r*.2)} ${f(y)} Q${f(x+Math.sin(a)*r*.7)} ${f(y-h*.6)} ${f(x+Math.sin(a)*r*.9)} ${f(y-h)} Q${f(x+Math.sin(a)*r*.7+r*.3)} ${f(y-h*.4)} ${f(x+Math.sin(a)*r*.5+r*.2)} ${f(y)} Z" fill="${i%2?P.rim:P.c}"/>`}s+=`<ellipse cx="${x}" cy="${f(y-r*.2)}" rx="${f(r*.35)}" ry="${f(r*.5)}" fill="${P.core}"/>`;for(let i=0;i<6;i++)s+=`<rect x="${f(x+(rnd()-.5)*r*2)}" y="${f(y-r*1.2-rnd()*r)}" width="3" height="3" fill="${P.core}"/>`}
 if(p==='Hoarfrost'){for(let i=0;i<7;i++){const a=i/7*Math.PI*2,l=r*(.8+rnd()*.5);s+=`<path d="M${x} ${y} L${f(x+Math.cos(a-.12)*l*.4)} ${f(y+Math.sin(a-.12)*l*.4)} L${f(x+Math.cos(a)*l)} ${f(y+Math.sin(a)*l)} L${f(x+Math.cos(a+.12)*l*.4)} ${f(y+Math.sin(a+.12)*l*.4)} Z" fill="${i%2?P.c:P.core}"/>`}s+=`<circle cx="${x}" cy="${y}" r="${f(r*1.3)}" fill="${P.c}" opacity=".18"/>`}
 if(p==='Volt'){for(let i=0;i<4;i++){const a=i*1.6+rnd(),l=r*1.3;let px=x,py=y,d=`M${x} ${y}`;for(let j=1;j<=4;j++){px=x+Math.cos(a)*l*j/4+(rnd()-.5)*r*.4;py=y+Math.sin(a)*l*j/4+(rnd()-.5)*r*.4;d+=` L${f(px)} ${f(py)}`}s+=`<path d="${d}" stroke="${P.c}" stroke-width="${3*k}" fill="none"/><path d="${d}" stroke="${P.core}" stroke-width="${1.2*k}" fill="none"/>`}s+=`<circle cx="${x}" cy="${y}" r="${f(r*.3)}" fill="${P.core}"/>`}
 if(p==='Aqua'){s+=`<path d="M${f(x-r)} ${y} Q${x} ${f(y-r*1.6)} ${f(x+r)} ${y} Q${x} ${f(y-r*.6)} ${f(x-r)} ${y} Z" fill="${P.c}"/><path d="M${f(x-r*.6)} ${y} Q${x} ${f(y-r*.9)} ${f(x+r*.6)} ${y} Z" fill="${P.core}"/>`;for(let i=0;i<6;i++){const dx=(rnd()-.5)*r*2.4,dy=-rnd()*r*1.4;s+=`<path d="M${f(x+dx)} ${f(y+dy-5)} q4 6 0 9 q-4 -3 0 -9 Z" fill="${P.core}"/>`}}
 if(p==='Thrum'){for(let i=1;i<=4;i++)s+=`<circle cx="${x}" cy="${y}" r="${f(r*i*.38)}" fill="none" stroke="${i%2?P.c:P.core}" stroke-width="${(4-i*.6)*k}" opacity="${1-i*.18}"/>`;s+=`<circle cx="${x}" cy="${y}" r="${f(r*.16)}" fill="${P.core}"/>`}
 if(p==='Draw'){s+=`<circle cx="${x}" cy="${y}" r="${f(r*1.2)}" fill="${P.c}" opacity=".25"/>`;for(let i=0;i<5;i++){const a=i/5*Math.PI*2;s+=`<path d="M${f(x+Math.cos(a)*r*1.2)} ${f(y+Math.sin(a)*r*1.2)} Q${f(x+Math.cos(a+.9)*r*.8)} ${f(y+Math.sin(a+.9)*r*.8)} ${x} ${y}" stroke="${P.c}" stroke-width="${3*k}" fill="none"/>`}s+=`<circle cx="${x}" cy="${y}" r="${f(r*.42)}" fill="${P.rim}"/><circle cx="${x}" cy="${y}" r="${f(r*.28)}" fill="${P.core}"/>`}
 if(p==='Dawnlight'){for(let i=0;i<12;i++){const a=i/12*Math.PI*2,l=r*(i%2?1:1.5);s+=`<path d="M${f(x+Math.cos(a-.08)*r*.3)} ${f(y+Math.sin(a-.08)*r*.3)} L${f(x+Math.cos(a)*l)} ${f(y+Math.sin(a)*l)} L${f(x+Math.cos(a+.08)*r*.3)} ${f(y+Math.sin(a+.08)*r*.3)} Z" fill="${P.c}"/>`}s+=`<circle cx="${x}" cy="${y}" r="${f(r*.45)}" fill="${P.core}"/><circle cx="${x}" cy="${y}" r="${f(r*1.6)}" fill="${P.c}" opacity=".16"/>`}
 if(p==='Shadow'){for(let i=0;i<6;i++){const dx=(rnd()-.5)*r*1.4,dy=(rnd()-.5)*r*1.2,rr=r*(.35+rnd()*.35);s+=`<circle cx="${f(x+dx)}" cy="${f(y+dy)}" r="${f(rr+2)}" fill="${P.rim}"/>`}for(let i=0;i<6;i++){S-=0;}seed(S);
  let d='';for(let i=0;i<6;i++){}s+=`<circle cx="${x}" cy="${y}" r="${f(r*.75)}" fill="${P.rim}"/><circle cx="${x}" cy="${y}" r="${f(r*.7)}" fill="${P.c}"/>`;for(let i=0;i<5;i++){const a=i*1.3,dx=Math.cos(a)*r*.6,dy=Math.sin(a)*r*.5;s+=`<circle cx="${f(x+dx)}" cy="${f(y+dy)}" r="${f(r*.34)}" fill="${P.c}"/>`}}
 return s}
function travel(p,x1,y1,x2,y2,n,r){let s='';const P=PW[p];
 if(p==='Volt'){let d=`M${x1} ${y1}`;for(let j=1;j<=8;j++){d+=` L${f(x1+(x2-x1)*j/8)} ${f(y1+(y2-y1)*j/8+(j<8?(rnd()-.5)*18:0))}`}return `<path d="${d}" stroke="${P.c}" stroke-width="5" fill="none"/><path d="${d}" stroke="${P.core}" stroke-width="2" fill="none"/>`}
 if(p==='Thrum'){for(let i=1;i<=n;i++){const x=x1+(x2-x1)*i/n;s+=`<path d="M${f(x)} ${f(y1-10-i*3)} Q${f(x+10+i*2)} ${y1} ${f(x)} ${f(y1+10+i*3)}" stroke="${P.c}" stroke-width="3" fill="none" opacity="${.4+i/n*.6}"/>`}return s}
 if(p==='Dawnlight')return `<path d="M${x1} ${y1-3} L${x2} ${y2-6} L${x2} ${y2+6} L${x1} ${y1+3} Z" fill="${P.c}"/><path d="M${x1} ${y1-1} L${x2} ${y2-2} L${x2} ${y2+2} L${x1} ${y1+1} Z" fill="${P.core}"/>`;
 for(let i=0;i<n;i++){const t=i/(n-1),x=x1+(x2-x1)*t,y=y1+(y2-y1)*t;s+=mark(p,x,y,r*(.4+t*.6),.6)}
 return s}
function ward(x,y,r,col,{cracked=0,chips=null,shards=0,adapting=0}={}){let s='';
 if(shards){for(let i=0;i<10;i++){const a=rnd()*Math.PI*2,d=r*(1+rnd()*.7);s+=`<path d="M${f(x+Math.cos(a)*d)} ${f(y+Math.sin(a)*d)} l${f(6+rnd()*8)} ${f(-4+rnd()*8)} l${f(-4)} ${f(8)} Z" fill="${col}"/>`}return s+`<circle cx="${x}" cy="${y}" r="${r}" fill="${col}" opacity=".08"/>`}
 s+=`<circle cx="${x}" cy="${y}" r="${r}" fill="${col}" opacity=".16"/><circle cx="${x}" cy="${y}" r="${r}" fill="none" stroke="${col}" stroke-width="3"/><path d="M${f(x-r*.7)} ${f(y-r*.55)} A${r} ${r} 0 0 1 ${f(x+r*.2)} ${f(y-r*.95)}" stroke="#ffffff" stroke-width="3" fill="none" opacity=".45"/>`;
 if(adapting){const segs=6;for(let i=0;i<segs;i++){const a0=i/segs*Math.PI*2,a1=(i+1)/segs*Math.PI*2-.12,c=adapting[i%adapting.length];s+=`<path d="M${f(x+Math.cos(a0)*(r+8))} ${f(y+Math.sin(a0)*(r+8))} A${r+8} ${r+8} 0 0 1 ${f(x+Math.cos(a1)*(r+8))} ${f(y+Math.sin(a1)*(r+8))}" stroke="${c}" stroke-width="6" fill="none"/>`}}
 if(cracked)s+=`<path d="M${x} ${f(y-r)} L${f(x-8)} ${f(y-r*.4)} L${f(x+6)} ${y} L${f(x-4)} ${f(y+r*.5)} M${f(x+6)} ${y} L${f(x+r*.7)} ${f(y+r*.2)}" stroke="#ffffff" stroke-width="2.4" fill="none"/>`;
 if(chips)chips.forEach((c,i)=>{const a=-Math.PI/2+(i-(chips.length-1)/2)*.35;s+=`<circle cx="${f(x+Math.cos(a)*(r+12))}" cy="${f(y+Math.sin(a)*(r+12))}" r="6" fill="${c}"/>`});
 return s}
const svg=b=>`<svg viewBox="0 0 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">${b}</svg>`;
const ANSWER={Pyre:'Hoarfrost',Hoarfrost:'Pyre',Volt:'Aqua',Aqua:'Volt',Thrum:'Draw',Draw:'Thrum',Dawnlight:'Shadow',Shadow:'Dawnlight'};
function ultimate(p){const P=PW[p];let s=bg(true);
 if(p==='Pyre'){s+=`<ellipse cx="160" cy="170" rx="140" ry="22" fill="none" stroke="${P.c}" stroke-width="8"/>`;for(let i=0;i<14;i++)s+=mark('Pyre',30+i*20,172,12);s+=fig(160,90,1.6,'up')+mark('Pyre',160,150,50);s+=`<path d="M150 150 L160 60 L170 150 Z" fill="${P.core}" opacity=".6"/>`}
 if(p==='Hoarfrost'){s+=`<rect width="${W}" height="${H}" fill="${P.core}" opacity=".55"/>`;for(let i=0;i<5;i++)s+=`<g opacity=".7">${fig(50+i*55,170,1.3,'hurt','#7a8aa0')}</g><path d="M${40+i*55} 170 l6 -36 l8 0 l6 36 Z" fill="${P.c}" opacity=".6"/>`;s+=`<g opacity=".35">${fig(160,170,1.5,'cast')}</g>`}
 if(p==='Volt'){s+=`<ellipse cx="160" cy="30" rx="150" ry="36" fill="#2a2440"/>`;[60,130,200,270].forEach(x=>s+=travel('Volt',x+10,40,x,160,0,0)+mark('Volt',x,160,18)+fig(x+6,170,1.2,'hurt','#55534f'));s+=fig(30,170,1.3,'up')}
 if(p==='Aqua'){s+=`<path d="M0 220 L0 120 Q80 80 160 120 Q240 160 320 110 L320 220 Z" fill="${P.c}"/><path d="M0 220 L0 160 Q100 130 200 160 Q260 176 320 150 L320 220 Z" fill="${P.rim}"/>`;for(let i=0;i<8;i++)s+=`<path d="M${20+i*40} 120 q10 -14 22 0" stroke="${P.core}" stroke-width="3" fill="none"/>`;s+=fig(60,120,1.3,'up')+`<g transform="rotate(-30 240 140)">${fig(240,140,1.2,'hurt','#55534f')}</g>`}
 if(p==='Thrum'){for(let i=1;i<=6;i++)s+=`<circle cx="160" cy="150" r="${i*26}" fill="none" stroke="${i%2?P.c:P.core}" stroke-width="${8-i}" opacity="${1-i*.13}"/>`;s+=fig(160,170,1.5,'up')+[40,280].map(x=>`<path d="M${x-14} 170 l6 -30 l8 4 l-2 26 Z" fill="#8a8478"/><path d="M${x-8} 140 l10 -6 l4 8" stroke="${P.core}" stroke-width="2" fill="none"/>`).join('')}
 if(p==='Draw'){s+=`<circle cx="160" cy="100" r="80" fill="${P.c}" opacity=".18"/>`;for(let i=0;i<10;i++){const a=i/10*Math.PI*2;s+=`<path d="M${f(160+Math.cos(a)*150)} ${f(100+Math.sin(a)*90)} Q${f(160+Math.cos(a+.8)*60)} ${f(100+Math.sin(a+.8)*40)} 160 100" stroke="${P.c}" stroke-width="3" fill="none"/>`}s+=`<circle cx="160" cy="100" r="22" fill="${P.rim}"/><circle cx="160" cy="100" r="14" fill="#000"/>`+[[90,80,30],[230,110,-40],[200,60,70]].map(([x,y,r])=>`<g transform="rotate(${r} ${x} ${y})">${fig(x,y+20,1,'hurt','#55534f')}</g>`).join('')+fig(40,170,1.3,'cast')}
 if(p==='Dawnlight'){s+=`<rect width="${W}" height="${H}" fill="${P.c}" opacity=".3"/>`;for(let i=0;i<16;i++){const a=i/16*Math.PI*2;s+=`<path d="M160 110 L${f(160+Math.cos(a-.06)*260)} ${f(110+Math.sin(a-.06)*260)} L${f(160+Math.cos(a+.06)*260)} ${f(110+Math.sin(a+.06)*260)} Z" fill="${P.c}" opacity=".45"/>`}s+=`<circle cx="160" cy="110" r="30" fill="${P.core}"/>`+fig(160,170,1.6,'up','#fff0c0')}
 if(p==='Shadow'){s+=`<rect width="${W}" height="${H}" fill="#000" opacity=".2"/><path d="M10 170 A150 150 0 0 1 310 170 Z" fill="#050308" opacity=".85"/><path d="M10 170 A150 150 0 0 1 310 170" stroke="${P.rim}" stroke-width="3" fill="none"/>`;[70,250].forEach(x=>s+=`<rect x="${x-3}" y="120" width="6" height="50" fill="#3a2c22"/><rect x="${x-7}" y="112" width="14" height="10" fill="#2a2430"/>`);s+=`<g opacity=".5">${fig(160,170,1.5,'cast','#1a1420')}</g>`}
 return s}
window.VFX={
 cast(p){seed(p.length*13);let s=bg();s+=fig(60,170,1.8,'cast');s+=mark(p,104,126,14)+travel(p,120,126,270,126,5,14);return svg(s)},
 hit(p){seed(p.length*17);let s=bg();s+=fig(230,170,1.8,'hurt','#55534f')+mark(p,226,120,34);s+=`<path d="M190 100 l-16 -6 M188 120 l-20 0 M190 140 l-16 6" stroke="${PW[p].core}" stroke-width="3"/>`;return svg(s)},
 ward(p){seed(p.length*19);const wc=PW[ANSWER[p]].c;let s=bg();s+=fig(240,170,1.8,'cast','#55534f')+ward(240,124,46,wc==='#0a0810'?'#6a3a8a':wc,{cracked:1})+ward(240,124,52,wc==='#0a0810'?'#6a3a8a':wc,{shards:1})+mark(p,196,124,26)+travel(p,60,124,180,124,4,12);return svg(s)},
 finisher(p){seed(p.length*23);let s=bg();s+=fig(120,170,1.9,'lunge');const P=PW[p];s+=`<path d="M150 60 A110 110 0 0 1 250 170" stroke="${P.c}" stroke-width="16" fill="none"/><path d="M150 60 A110 110 0 0 1 250 170" stroke="${P.core}" stroke-width="5" fill="none"/>`+mark(p,250,150,40)+fig(270,172,1.6,'hurt','#55534f');return svg(s)},
 ultimate(p){seed(p.length*29);return svg(ultimate(p))},
 wardShell(kind){seed(kind.length*31);let s=bg(true);
  if(kind==='t2')s+=fig(160,180,2,'cast','#55534f')+ward(160,124,64,PW.Pyre.c,{chips:[PW.Hoarfrost.c]});
  if(kind==='t3')s+=fig(160,180,2,'cast','#3a3438')+ward(160,124,64,PW.Volt.c,{adapting:[PW.Volt.c,PW.Aqua.c,PW.Thrum.c],chips:[PW.Aqua.c,PW.Draw.c]});
  if(kind==='turn')s+=fig(160,180,2,'cast','#3a3438')+ward(160,124,64,PW.Aqua.c,{adapting:[PW.Aqua.c,PW.Volt.c]})+ward(160,124,70,PW.Volt.c,{shards:1});
  if(kind==='stagger')s+=fig(160,180,2,'hurt','#3a3438')+ward(160,124,64,'#ffffff',{shards:1})+`<circle cx="160" cy="100" r="16" fill="none" stroke="#ffe296" stroke-width="3" stroke-dasharray="6 5"/>`;
  return svg(s)},
};
})();
