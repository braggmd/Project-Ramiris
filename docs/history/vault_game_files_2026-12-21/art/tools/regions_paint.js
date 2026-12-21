// Region concept painter: layered toon bands, no outlines. Each scene returns an SVG string (960 x 540).
(function(){
const W=960,H=540;
let S=1;const rnd=()=>(S=(S*16807)%2147483647)/2147483647;const seed=n=>{S=n};
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
const f=n=>n.toFixed(1);
function sky(c){ // c: [top, mid, low, horizon], hard bands
 return `<rect width="${W}" height="${H}" fill="${c[0]}"/><rect y="${H*.22}" width="${W}" height="${H*.2}" fill="${c[1]}"/><rect y="${H*.42}" width="${W}" height="${H*.14}" fill="${c[2]}"/><rect y="${H*.56}" width="${W}" height="${H*.44}" fill="${c[3]}"/>`}
function ridge(y,amp,step,col,{sharp=0,base=H}={}){let p=`M0 ${base} L0 ${f(y)}`;let x=0,v=0;
 while(x<=W+step){v+=(rnd()-.5)*amp;v*=.82;const yy=y+v+(sharp?(rnd()>.6?-amp*rnd()*sharp:0):0);p+=` L${f(x)} ${f(yy)}`;x+=step*(.6+rnd()*.8)}
 return `<path d="${p} L${W} ${base} Z" fill="${col}"/>`}
function hills(y,n,rmin,rmax,col,col2){let s='';for(let i=0;i<n;i++){const x=rnd()*W,r=rmin+rnd()*(rmax-rmin);
 s+=`<ellipse cx="${f(x)}" cy="${f(y)}" rx="${f(r*1.6)}" ry="${f(r)}" fill="${col}"/>`;if(col2)s+=`<path d="M${f(x)} ${f(y-r)} A${f(r*1.6)} ${f(r)} 0 0 1 ${f(x+r*1.6)} ${f(y)} L${f(x+r*.5)} ${f(y)} Z" fill="${col2}"/>`}return s}
function roundTrees(y0,y1,n,r,cols){let s='';for(let i=0;i<n;i++){const x=rnd()*W,y=y0+rnd()*(y1-y0),rr=r*(.7+rnd()*.6);
 s+=`<circle cx="${f(x)}" cy="${f(y)}" r="${f(rr)}" fill="${cols[0]}"/><path d="M${f(x)} ${f(y-rr)} A${f(rr)} ${f(rr)} 0 0 1 ${f(x)} ${f(y+rr)} Z" fill="${cols[1]}"/><circle cx="${f(x-rr*.35)}" cy="${f(y-rr*.35)}" r="${f(rr*.42)}" fill="${cols[2]}"/>`}return s}
function pines(y0,y1,n,h,cols){let s='';for(let i=0;i<n;i++){const x=rnd()*W,y=y0+rnd()*(y1-y0),hh=h*(.7+rnd()*.6),w=hh*.32;
 s+=`<path d="M${f(x)} ${f(y-hh)} L${f(x+w)} ${f(y)} L${f(x-w)} ${f(y)} Z" fill="${cols[0]}"/><path d="M${f(x)} ${f(y-hh)} L${f(x+w)} ${f(y)} L${f(x+w*.2)} ${f(y)} Z" fill="${cols[1]}"/>`}return s}
function trunk(x,w,lean,cols,top=-20,bot=H+10){const dx=lean*(bot-top);
 return `<path d="M${f(x-w/2)} ${bot} L${f(x-w/2+dx)} ${top} L${f(x+w/2+dx)} ${top} L${f(x+w/2)} ${bot} Z" fill="${cols[0]}"/><path d="M${f(x+w*.1)} ${bot} L${f(x+w*.1+dx)} ${top} L${f(x+w/2+dx)} ${top} L${f(x+w/2)} ${bot} Z" fill="${cols[1]}"/><path d="M${f(x-w/2)} ${bot} L${f(x-w/2+dx)} ${top} L${f(x-w*.36+dx)} ${top} L${f(x-w*.36)} ${bot} Z" fill="${cols[2]}"/>`}
function glow(x,y,r,c,o=.22){return `<circle cx="${f(x)}" cy="${f(y)}" r="${f(r)}" fill="${c}" opacity="${o}"/><circle cx="${f(x)}" cy="${f(y)}" r="${f(r*.45)}" fill="${c}" opacity="${o*1.6}"/>`}
function moons(x,y){return `<circle cx="${x}" cy="${y}" r="22" fill="#e6e3da"/><circle cx="${x+56}" cy="${y+30}" r="13" fill="#e3cc8e"/><circle cx="${x+56}" cy="${y+30}" r="17" fill="none" stroke="#e3cc8e" stroke-width="1.4" opacity=".6"/>`}
function hut(x,y,s,wall,roof,lit=true){return `<g transform="translate(${f(x)} ${f(y)}) scale(${s})"><rect x="-14" y="-18" width="28" height="18" fill="${wall}"/><rect x="2" y="-18" width="12" height="18" fill="${mix(wall,'#000000',.25)}"/><path d="M-18 -18 L0 -34 L18 -18 Z" fill="${roof}"/><path d="M0 -34 L18 -18 L4 -18 Z" fill="${mix(roof,'#000000',.25)}"/>${lit?`<rect x="-8" y="-12" width="6" height="6" fill="#f6c46a"/>`:''}</g>`}
function stilts(x,y,s,wall,roof,post){return `<g transform="translate(${f(x)} ${f(y)}) scale(${s})"><rect x="-12" y="-4" width="3" height="26" fill="${post}"/><rect x="9" y="-4" width="3" height="26" fill="${post}"/><rect x="-18" y="-6" width="36" height="4" fill="${post}"/></g>`+hut(x,y-6*s,s,wall,roof)}
function bridge(x1,y1,x2,y2,c){const mx=(x1+x2)/2,my=Math.max(y1,y2)+18;return `<path d="M${x1} ${y1} Q${mx} ${my} ${x2} ${y2}" stroke="${c}" stroke-width="3" fill="none"/><path d="M${x1} ${y1-10} Q${mx} ${my-10} ${x2} ${y2-10}" stroke="${c}" stroke-width="1.4" fill="none"/>`}
function water(y,cols,lines){let s=`<rect y="${y}" width="${W}" height="${H-y}" fill="${cols[0]}"/>`;if(cols[1])s+=`<rect y="${y+(H-y)*.35}" width="${W}" height="${(H-y)*.65}" fill="${cols[1]}"/>`;if(cols[2])s+=`<rect y="${y+(H-y)*.7}" width="${W}" height="${(H-y)*.3}" fill="${cols[2]}"/>`;
 for(let i=0;i<(lines||0);i++){const yy=y+6+rnd()*(H-y-10),x=rnd()*W,l=20+rnd()*80;s+=`<rect x="${f(x)}" y="${f(yy)}" width="${f(l)}" height="2" fill="#ffffff" opacity="${.08+rnd()*.12}"/>`}return s}
function fireflies(n,y0,y1,c){let s='';for(let i=0;i<n;i++)s+=`<circle cx="${f(rnd()*W)}" cy="${f(y0+rnd()*(y1-y0))}" r="${f(1.2+rnd()*1.8)}" fill="${c}" opacity="${.5+rnd()*.5}"/>`;return s}
function label(t){return ''}
const svg=b=>`<svg viewBox="0 0 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">${b}</svg>`;

const SCENES={
// ---------------- AZURE COAST ----------------
azure_mouth(){seed(11);let s=sky(['#2d3456','#5a4f74','#d08a6a','#e8a878']);
 s+=moons(140,70);
 s+=`<rect y="250" width="${W}" height="20" fill="#3a5f86"/>`; // deep sea horizon (the Veils)
 s+=water(270,['#2f7f8f','#36a3a0','#5cc4b0'],30);
 // sky-whale
 s+=`<g transform="translate(640 120)"><ellipse rx="70" ry="16" fill="#4a4a6a"/><path d="M60 0 L98 -16 L92 0 L98 16 Z" fill="#4a4a6a"/><ellipse rx="70" ry="6" cy="6" fill="#3a3a58"/><circle cx="-50" cy="-2" r="2.4" fill="#f6e2a6"/></g>`;
 // land arms with river delta
 s+=`<path d="M0 300 L120 292 L230 312 L300 340 L330 380 L290 420 L200 470 L0 480 Z" fill="#6b7a4a"/><path d="M0 330 L160 330 L250 360 L270 400 L200 450 L0 470 Z" fill="#55663c"/>`;
 s+=`<path d="M960 290 L820 296 L700 318 L640 350 L620 400 L680 450 L800 480 L960 480 Z" fill="#62704a"/><path d="M960 320 L840 328 L740 350 L700 390 L740 440 L960 470 Z" fill="#4c5a38"/>`;
 // river coming from the north (from the city)
 s+=`<path d="M330 540 Q420 470 400 420 Q380 370 470 330 L520 330 Q450 380 470 430 Q500 480 640 540 Z" fill="#3f8fa0"/><path d="M420 540 Q470 480 440 430 L470 430 Q500 480 560 540 Z" fill="#5cb4b8"/>`;
 // sandbars and Focusing Blooms
 s+=`<ellipse cx="520" cy="300" rx="80" ry="7" fill="#e6c79a"/><ellipse cx="380" cy="292" rx="40" ry="5" fill="#d8b888"/>`;
 for(let i=0;i<14;i++){const x=300+rnd()*420,y=278+rnd()*30;s+=`<circle cx="${f(x)}" cy="${f(y)}" r="3" fill="#ff9ad0"/>`+glow(x,y,10,'#ff9ad0',.16)}
 // Reefborn stilt village on the shallows
 [[560,296,1],[600,300,1.1],[640,294,.9],[680,302,1.2],[520,306,.8]].forEach(([x,y,k])=>s+=stilts(x,y,k,'#c9a87a','#8a5a3a','#5a4030'));
 s+=bridge(566,286,598,289,'#5a4030')+bridge(606,289,636,284,'#5a4030');
 // near foreground grasses and a lookout
 s+=`<path d="M0 540 L0 480 L120 470 L260 490 L300 540 Z" fill="#3a4630"/><path d="M960 540 L960 470 L820 476 L700 500 L680 540 Z" fill="#36422c"/>`;
 s+=`<g transform="translate(860 470)"><rect x="-4" y="-80" width="8" height="80" fill="#3a2c22"/><path d="M-26 -80 L26 -80 L18 -96 L-18 -96 Z" fill="#5a4030"/><rect x="-10" y="-92" width="20" height="10" fill="#f6c46a"/></g>`;
 return svg(s)},
azure_pool(){seed(23);let s=sky(['#2b3b5a','#4f6a86','#9ab8a8','#c8d8b0']);
 s+=`<path d="M720 260 L728 120 L740 100 L746 150 L752 90 L760 140 L766 260 Z" fill="#c78a8a"/><path d="M746 150 L752 90 L760 140 L766 260 L748 260 Z" fill="#a86a70"/>`; // coral spire on horizon
 s+=water(262,['#4aa8a8','#5cc4b8','#7ad8c4'],40);
 // tidal flat sand bands
 s+=`<path d="M0 340 Q240 320 480 336 Q720 352 960 330 L960 540 L0 540 Z" fill="#e2c898"/><path d="M0 400 Q300 380 600 396 Q800 408 960 392 L960 540 L0 540 Z" fill="#cfb282"/>`;
 // the stone-ringed tide pool (Aqua gate): its water shows a green sky
 s+=`<ellipse cx="420" cy="430" rx="200" ry="56" fill="#8a8a7e"/><ellipse cx="420" cy="430" rx="200" ry="20" cy="448" fill="#6e6e64"/>`;
 for(let i=0;i<16;i++){const a=i/16*Math.PI*2,x=420+Math.cos(a)*196,y=430+Math.sin(a)*52;s+=`<path d="M${f(x-12)} ${f(y+8)} L${f(x-8)} ${f(y-14-(i%3)*6)} L${f(x+8)} ${f(y-16-(i%2)*8)} L${f(x+12)} ${f(y+8)} Z" fill="${i%2?'#9c9a8c':'#7e7c70'}"/>`}
 s+=`<ellipse cx="420" cy="430" rx="168" ry="38" fill="#7fd88a"/><ellipse cx="420" cy="436" rx="150" ry="28" fill="#5cc07a"/><ellipse cx="380" cy="424" rx="60" ry="8" fill="#c8f2b0"/><ellipse cx="470" cy="440" rx="40" ry="5" fill="#a8e8a0"/>`;
 s+=glow(420,430,190,'#7fd88a',.12);
 // Focusing Blooms around
 for(let i=0;i<20;i++){const x=rnd()*W,y=350+rnd()*170;if(Math.abs(x-420)<220&&Math.abs(y-430)<70)continue;s+=`<path d="M${f(x)} ${f(y)} l-6 -10 l6 3 l6 -3 Z" fill="#ff9ad0"/>`+glow(x,y-4,9,'#ff9ad0',.18)}
 // a Reefborn diver, small for scale
 s+=`<g transform="translate(700 470)"><rect x="-4" y="-34" width="8" height="24" fill="#3f6f7a"/><circle cy="-40" r="6" fill="#b88a68"/><rect x="-4" y="-10" width="3" height="12" fill="#2f4f5a"/><rect x="1" y="-10" width="3" height="12" fill="#2f4f5a"/><rect x="6" y="-52" width="2" height="40" fill="#5a4030"/></g>`;
 return svg(s)},
azure_grave(){seed(37);let s=sky(['#1c2236','#2e3450','#4a4a64','#5a5a70']);
 // storm wall and war-current lines
 s+=`<path d="M0 0 L960 0 L960 170 Q700 210 480 180 Q240 150 0 200 Z" fill="#262a40"/>`;
 s+=`<path d="M610 60 L590 120 L612 118 L586 190" stroke="#e8f0ff" stroke-width="3" fill="none"/>`;
 s+=water(280,['#1e3a5a','#183050','#10263e'],26);
 for(let i=0;i<5;i++){const y=320+i*40;s+=`<path d="M0 ${y} Q240 ${y-12} 480 ${y} T960 ${y}" stroke="#4a7aa8" stroke-width="2" fill="none" opacity=".35"/>`}
 // wreck masts (Abyssal Graveyard)
 [[120,300,90,-.1],[220,310,60,.15],[760,296,110,.06],[850,312,70,-.2],[330,306,40,.3]].forEach(([x,y,h,l])=>{s+=`<path d="M${x} ${y} L${f(x+l*h)} ${y-h} L${f(x+l*h+4)} ${y-h} L${x+5} ${y} Z" fill="#2a2620"/><path d="M${f(x+l*h*.7-18)} ${f(y-h*.7)} L${f(x+l*h*.7+20)} ${f(y-h*.7-4)}" stroke="#2a2620" stroke-width="3"/>`});
 // Stormcaller ship with lanterns
 s+=`<g transform="translate(520 330)"><path d="M-120 0 L120 0 L96 30 L-100 30 Z" fill="#3a2a22"/><path d="M-100 10 L100 10 L96 30 L-100 30 Z" fill="#2a1e18"/><rect x="-4" y="-150" width="6" height="150" fill="#2a1e18"/><rect x="60" y="-110" width="5" height="110" fill="#2a1e18"/><path d="M-70 -140 L-4 -146 L-4 -30 L-80 -36 Z" fill="#6a3a3a"/><path d="M-80 -36 L-4 -30 L-4 -50 L-76 -56 Z" fill="#4a2a2a"/><path d="M66 -104 L120 -70 L66 -40 Z" fill="#5a3434"/>${[-80,-40,0,40,80].map(x=>`<rect x="${x}" y="2" width="6" height="5" fill="#f6c46a"/>`).join('')}</g>`;
 s+=glow(440,300,30,'#f6c46a',.2)+glow(600,300,30,'#f6c46a',.2);
 // drowned legion glints under water
 for(let i=0;i<9;i++){const x=rnd()*W,y=420+rnd()*100;s+=`<circle cx="${f(x)}" cy="${f(y)}" r="2" fill="#9ad8ff" opacity=".7"/>`}
 s+=`<path d="M0 540 L0 470 L90 452 L180 480 L210 540 Z" fill="#14141c"/>`;
 return svg(s)},
// ---------------- VERDANT VEIL ----------------
veil_trunks(){seed(51);let s=sky(['#1f2a36','#2e3e44','#3e5446','#2a3a30']);
 s+=glow(480,250,260,'#c7e6a0',.08);
 // far trunks
 for(let i=0;i<14;i++)s+=trunk(rnd()*W,18+rnd()*16,(rnd()-.5)*.02,['#3a4a40','#34443a','#46584a']);
 // canopy mass
 s+=`<path d="M0 0 L960 0 L960 120 Q820 160 700 120 Q560 170 420 120 Q280 170 140 126 Q60 150 0 130 Z" fill="#1a2620"/>`;
 // canopy village: platforms, huts, bridges, warm windows
 const plats=[[200,190],[330,160],[470,200],[620,170],[760,210]];
 plats.forEach(([x,y])=>{s+=`<rect x="${x-46}" y="${y}" width="92" height="7" fill="#4a3424"/>`+hut(x-16,y,1.1,'#7a5a3a','#3f5a34')+hut(x+20,y,.8,'#6a4a32','#36502c')+glow(x,y-10,40,'#f6c46a',.12)});
 for(let i=0;i<plats.length-1;i++)s+=bridge(plats[i][0]+46,plats[i][1],plats[i+1][0]-46,plats[i+1][1],'#5a4030');
 // mid trunks carrying the platforms
 plats.forEach(([x,y])=>s+=trunk(x,40,0,['#4a3c30','#3a2e24','#5e4c3c'],y+6));
 // near giant trunks, framing
 s+=trunk(60,150,.03,['#3a2e26','#2a2018','#4e3e32'])+trunk(900,190,-.02,['#36291f','#261c14','#4a3a2c']);
 s+=`<path d="M0 540 L0 470 Q240 440 480 470 Q720 500 960 460 L960 540 Z" fill="#1e2a1e"/><path d="M0 540 L0 500 Q300 480 560 510 Q800 530 960 500 L960 540 Z" fill="#16201a"/>`;
 // ferns
 for(let i=0;i<12;i++){const x=rnd()*W;s+=`<path d="M${f(x)} 540 q-30 -50 -60 -54 q30 14 50 54 Z" fill="#2e4a2a"/><path d="M${f(x)} 540 q30 -56 64 -60 q-34 16 -54 60 Z" fill="#284226"/>`}
 s+=fireflies(60,200,520,'#e8f2a0');
 return svg(s)},
veil_cathedral(){seed(67);let s=sky(['#16222a','#1f3032','#2a423a','#203028']);
 // perspective nave: leaning giant trees meeting overhead
 const N=6;for(let i=N;i>=1;i--){const k=i/N,cx=480,sp=60+k*400,top=60+(1-k)*120,bot=540-(1-k)*170,w=14+k*70;
  const cols=[mix('#3a3428','#2a3a34',1-k),mix('#2a2218','#24322c',1-k),mix('#4e4434','#36483c',1-k)];
  s+=trunk(cx-sp,w,.25*k,cols,top,bot)+trunk(cx+sp,w,-.25*k,cols,top,bot);
  // seed-pod bells hanging
  for(let j=0;j<2;j++){const x=cx+(j?1:-1)*sp*.55,y=top+30;s+=`<path d="M${f(x)} ${f(top-20)} L${f(x)} ${f(y)}" stroke="#2a2a22" stroke-width="1.5"/><path d="M${f(x-8*k-3)} ${f(y+14*k+6)} Q${f(x)} ${f(y-6)} ${f(x+8*k+3)} ${f(y+14*k+6)} Z" fill="${mix('#8a7a4a','#5a6a4a',1-k)}"/>`}}
 // the split ringing tree at the end (Thrum gate)
 s+=`<g transform="translate(480 300)"><path d="M-70 120 L-40 -140 L-8 -150 L-10 120 Z" fill="#3e3a2e"/><path d="M70 120 L40 -140 L8 -150 L10 120 Z" fill="#2e2a22"/><path d="M-10 120 L-8 -150 L8 -150 L10 120 Z" fill="#3fe0b0"/></g>`;
 s+=glow(480,250,130,'#3fe0b0',.18);
 // sound rings
 for(let r=1;r<=3;r++)s+=`<ellipse cx="480" cy="250" rx="${60*r}" ry="${30*r}" fill="none" stroke="#3fe0b0" stroke-width="2" opacity="${.35/r}"/>`;
 // floor: root ridges toward the gate
 s+=`<path d="M0 540 L360 400 L600 400 L960 540 Z" fill="#26322a"/><path d="M200 540 L430 410 L530 410 L760 540 Z" fill="#2e3c30"/>`;
 for(let i=0;i<7;i++){const x=120+i*120;s+=`<path d="M${x} 540 Q${f((x+480)/2)} ${470} 480 410" stroke="#3a3428" stroke-width="${10-i%3*2}" fill="none"/>`}
 // pilgrims (Verdant Kin) for scale
 [[420,440],[540,452]].forEach(([x,y])=>s+=`<g transform="translate(${x} ${y})"><path d="M-7 0 L-5 -26 L5 -26 L7 0 Z" fill="#3d5a34"/><circle cy="-31" r="5" fill="#b88a68"/></g>`);
 s+=fireflies(30,150,480,'#9af2d0');
 return svg(s)},
veil_wound(){seed(83);let s=sky(['#1a1826','#2a2236','#3a2a44','#2a2232']);
 s+=glow(560,300,320,'#9a5ad8',.08);
 // living forest on the left, dying grey toward the right, then the wound
 for(let i=0;i<12;i++){const x=i*60+rnd()*20,dead=x>420;s+=trunk(x,20+rnd()*16,(rnd()-.5)*.04,dead?['#5a5660','#4a4650','#6a6670']:['#3a4434','#2e382a','#4a5440'],60+rnd()*60)}
 s+=roundTrees(60,180,10,40,['#2e4a2a','#243c22','#3e5e36']).replace(/cx="(\d+)/g,(m,x)=>+x>420?`cx="${x-460}`:m);
 // the wound: a violet scar in the ground and air
 s+=`<path d="M600 540 L620 420 L590 380 L640 330 L610 280 L680 230 L700 290 L670 340 L720 390 L690 440 L730 540 Z" fill="#c78aff"/><path d="M640 540 L650 430 L630 390 L668 340 L650 300 L686 270 L690 320 L676 360 L700 400 L684 450 L700 540 Z" fill="#f2d8ff"/>`;
 s+=glow(660,400,200,'#9a5ad8',.25);
 // black corruption sludge spreading
 s+=`<path d="M420 540 Q500 470 600 480 Q700 470 780 490 Q880 500 960 470 L960 540 Z" fill="#100c14"/><path d="M500 540 Q560 500 640 506 Q720 500 820 520 L860 540 Z" fill="#1c1424"/>`;
 // calcified traveller at the colour line
 s+=`<g transform="translate(430 470)"><path d="M-9 0 L-7 -36 L7 -36 L9 0 Z" fill="#e9e5dc"/><circle cy="-43" r="7" fill="#e9e5dc"/><path d="M7 -30 L22 -44 L24 -40 L9 -24 Z" fill="#e9e5dc"/><path d="M0 -36 L7 -36 L9 0 L2 0 Z" fill="#c9c4b8"/></g>`;
 // lantern of a Verdant Kin warden at left, warm against the violet
 s+=`<path d="M0 540 L0 480 Q140 470 300 500 L340 540 Z" fill="#1c2a1c"/><g transform="translate(150 470)"><path d="M-8 0 L-6 -40 L6 -40 L8 0 Z" fill="#3d5a34"/><circle cy="-46" r="7" fill="#b88a68"/><rect x="10" y="-40" width="2" height="22" fill="#3a2c22"/><rect x="6" y="-18" width="10" height="10" fill="#f6c46a"/></g>`+glow(161,452,30,'#f6c46a',.22);
 s+=fireflies(26,120,440,'#d8b0ff');
 return svg(s)},
// ---------------- VERDANT CROWNS ----------------
crowns_vista(){seed(97);let s=sky(['#2d2f4d','#5a4466','#c7735a','#e0905a']);
 s+=moons(760,60);
 // west mountains behind (the ice range is past them), toon bands
 s+=ridge(250,40,40,'#6a5a7a',{sharp:1.2})+ridge(280,30,50,'#584a68');
 // the crowns: rounded hills each capped with a crown of trees
 const crowns=[[160,360,120],[400,330,150],[640,350,130],[850,370,110]];
 crowns.forEach(([x,y,r],i)=>{s+=`<ellipse cx="${x}" cy="${y+r*.6}" rx="${r*1.5}" ry="${r}" fill="${['#5a6a3e','#4e5e36','#56663a','#4a5a34'][i]}"/><path d="M${x} ${y-r*.4} A${r*1.5} ${r} 0 0 1 ${x+r*1.5} ${y+r*.6} L${x+r*.4} ${y+r*.6} Z" fill="#3e4c2c"/>`;
  for(let k=0;k<9;k++){const a=Math.PI*(1.15+k*.08),tx=x+Math.cos(a)*r*1.1+r*.55,ty=y-r*.3+Math.sin(a)*r*.15;s+=`<circle cx="${f(tx)}" cy="${f(ty)}" r="${f(14+rnd()*8)}" fill="${k%2?'#3e5a2e':'#4a6a36'}"/>`}});
 // the Aetherium Observatory on the high crown: green copper dome
 s+=`<g transform="translate(470 210)"><rect x="-40" y="-10" width="80" height="40" fill="#b8a888"/><rect x="10" y="-10" width="30" height="40" fill="#8a7a62"/><path d="M-44 -10 A44 40 0 0 1 44 -10 Z" fill="#5aa08a"/><path d="M8 -50 A44 40 0 0 1 44 -10 L8 -10 Z" fill="#3e7a68"/><rect x="-3" y="-60" width="18" height="6" fill="#3e7a68" transform="rotate(-24)"/><rect x="-30" y="4" width="8" height="10" fill="#f6c46a"/><rect x="-12" y="4" width="8" height="10" fill="#f6c46a"/></g>`+glow(450,210,60,'#f6c46a',.12);
 // quarry cut on a crown
 s+=`<path d="M760 380 L800 344 L860 350 L880 390 Z" fill="#c8b48a"/><path d="M800 344 L860 350 L880 390 L840 390 Z" fill="#a8946a"/>`;
 // road winding up, with lamps
 s+=`<path d="M300 540 Q360 470 420 440 Q480 410 470 260" stroke="#c8a878" stroke-width="10" fill="none"/>`;
 [[330,500],[380,456],[440,424],[468,360],[470,300]].forEach(([x,y])=>s+=`<rect x="${x}" y="${y-18}" width="3" height="18" fill="#3a2c22"/><rect x="${x-2}" y="${y-24}" width="7" height="7" fill="#f6c46a"/>`+glow(x+1,y-20,12,'#f6c46a',.2));
 s+=`<path d="M0 540 L0 460 Q200 440 320 480 L360 540 Z" fill="#2e3a22"/><path d="M960 540 L960 470 Q800 460 700 500 L680 540 Z" fill="#2a3420"/>`;
 s+=pines(470,540,10,60,['#22301c','#1a2616']);
 return svg(s)},
crowns_pyre(){seed(109);let s=sky(['#2a2440','#4a3450','#a8584a','#c86a4a']);
 // hillside face with the Pyre arch cut into it
 s+=`<path d="M0 540 L0 160 Q300 100 560 140 Q800 170 960 130 L960 540 Z" fill="#6a5040"/><path d="M560 140 Q800 170 960 130 L960 540 L620 540 Z" fill="#54402f"/>`;
 // trees on the crown above
 s+=roundTrees(110,160,16,26,['#3e5a2e','#2e4622','#5a7a3e']);
 // the observatory dome peeking at top left
 s+=`<path d="M120 116 A40 34 0 0 1 200 116 Z" fill="#5aa08a"/><path d="M160 82 A40 34 0 0 1 200 116 L160 116 Z" fill="#3e7a68"/>`;
 // the arch with ember seams
 s+=`<path d="M380 540 L380 330 Q480 230 580 330 L580 540 Z" fill="#2a1c18"/><path d="M400 540 L400 336 Q480 256 560 336 L560 540 Z" fill="#120c0c"/>`;
 for(let i=0;i<8;i++){const x=330+rnd()*300,y=220+rnd()*300;s+=`<path d="M${f(x)} ${f(y)} l${f(10+rnd()*20)} ${f(20+rnd()*20)} l${f(-8)} ${f(18)}" stroke="#ff8a3a" stroke-width="2.6" fill="none"/>`}
 s+=glow(480,420,160,'#ff7a2e',.14);
 // stair and cold braziers
 for(let i=0;i<6;i++)s+=`<rect x="${360-i*20}" y="${540-i*16-16}" width="${240+i*40}" height="16" fill="${i%2?'#8a7a68':'#7a6a58'}"/>`;
 [[330,440],[630,440]].forEach(([x,y])=>s+=`<rect x="${x-6}" y="${y}" width="12" height="40" fill="#4a3a2e"/><path d="M${x-18} ${y} L${x+18} ${y} L${x+12} ${y-14} L${x-12} ${y-14} Z" fill="#5a4a3a"/>`);
 // a Scholar and a quarry crew member for scale
 s+=`<g transform="translate(700 500)"><path d="M-8 0 L-6 -38 L6 -38 L8 0 Z" fill="#4a5a7a"/><circle cy="-44" r="7" fill="#d9b391"/><rect x="8" y="-30" width="12" height="16" fill="#e8dcc0"/></g>`;
 return svg(s)},
crowns_backview(){seed(131);let s=sky(['#2d2f4d','#5a4466','#c7735a','#d88a5e']);
 // looking east from the crowns: the west mountains below and Lucendra with the Lumen Ring halo far beyond
 s+=moons(140,60);
 s+=ridge(300,10,40,'#8a6a78');
 // the city on the horizon: lights and halo ring
 s+=`<path d="M560 300 L580 284 L600 290 L620 270 L640 286 L660 260 L672 250 L684 262 L700 278 L720 270 L740 290 L760 300 Z" fill="#5a4a5e"/>`;
 s+=`<ellipse cx="660" cy="268" rx="70" ry="12" fill="none" stroke="#f6c46a" stroke-width="2.4"/>`+glow(660,268,80,'#f6c46a',.14);
 for(let i=0;i<20;i++)s+=`<rect x="${f(570+rnd()*180)}" y="${f(272+rnd()*24)}" width="2" height="2" fill="#f6c46a"/>`;
 // the river leaving the city south toward the sea (a thin bright line)
 s+=`<path d="M670 300 Q690 330 760 340 Q860 350 960 346" stroke="#9ac8d8" stroke-width="3" fill="none" opacity=".8"/>`;
 // west mountains in front (snowy tops), we stand beyond them
 s+=ridge(330,60,50,'#5a5070',{sharp:1.5});
 for(let i=0;i<7;i++){const x=80+i*130+rnd()*40,y=330-rnd()*40;s+=`<path d="M${f(x)} ${f(y-30)} L${f(x+22)} ${f(y)} L${f(x-22)} ${f(y)} Z" fill="#e8e4f0"/>`}
 s+=ridge(380,40,60,'#46405a');
 // quarry terraces in the foreground with a crane
 for(let i=0;i<5;i++)s+=`<path d="M0 ${430+i*22} L${520-i*60} ${430+i*22} L${540-i*60} ${452+i*22} L0 ${452+i*22} Z" fill="${['#c8b48a','#b8a47a','#a8946a','#98845e','#887452'][i]}"/>`;
 s+=`<path d="M0 540 L0 520 L560 520 L960 470 L960 540 Z" fill="#3a3a2a"/>`;
 s+=`<g transform="translate(300 430)"><rect x="-4" y="-120" width="8" height="120" fill="#4a3424"/><path d="M0 -120 L140 -100 L140 -96 L0 -112 Z" fill="#4a3424"/><path d="M130 -98 L130 -40" stroke="#2a2018" stroke-width="2"/><rect x="118" y="-40" width="24" height="18" fill="#c8b48a"/></g>`;
 s+=`<g transform="translate(220 430)"><path d="M-7 0 L-5 -30 L5 -30 L7 0 Z" fill="#8a5a3a"/><circle cy="-35" r="6" fill="#c49a7a"/></g>`;
 return svg(s)},
};
window.REGION_SCENES=SCENES;
})();
