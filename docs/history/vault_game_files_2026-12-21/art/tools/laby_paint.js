// Labyrinth interiors pass 2: Volt, Aqua, Thrum, Draw, Dawnlight. Each: a Walk room, the Echo, the Keeper.
(function(){
const W=960,H=540;let S=1;const rnd=()=>(S=(S*16807)%2147483647)/2147483647;const seed=n=>{S=n};const f=n=>n.toFixed(1);
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
const dk=(c,t=.25)=>mix(c,'#000000',t);
const svg=b=>`<svg viewBox="0 0 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">${b}</svg>`;
const band=(c)=>`<rect width="${W}" height="${H}" fill="${c[0]}"/><rect y="${H*.25}" width="${W}" height="${H*.2}" fill="${c[1]}"/><rect y="${H*.45}" width="${W}" height="${H*.15}" fill="${c[2]}"/><rect y="${H*.6}" width="${W}" height="${H*.4}" fill="${c[3]}"/>`;
const glow=(x,y,r,c,o=.22)=>`<circle cx="${f(x)}" cy="${f(y)}" r="${f(r)}" fill="${c}" opacity="${o}"/><circle cx="${f(x)}" cy="${f(y)}" r="${f(r*.45)}" fill="${c}" opacity="${o*1.6}"/>`;
const bolt=(x,y,h,c='#fff6c0')=>`<path d="M${x} ${y} L${x-14} ${y+h*.4} L${x+6} ${y+h*.42} L${x-10} ${y+h}" stroke="${c}" stroke-width="4" fill="none"/>`;
function person(x,y,s,body,skin='#d6ad8a',ghost=null){const c=ghost||body,k=ghost||skin;return `<g transform="translate(${f(x)} ${f(y)}) scale(${s})" ${ghost?'opacity=".8"':''}><path d="M-7 0 L-5 -30 L5 -30 L7 0 Z" fill="${c}"/><path d="M0 -30 L5 -30 L7 0 L1 0 Z" fill="${ghost?mix(ghost,'#ffffff',.3):dk(body)}"/><circle cy="-35" r="5.5" fill="${k}"/></g>`}
const player=(x,y,s=1.6)=>person(x,y,s,'#5d5141','#d6ad8a')+`<rect x="${x-14*s}" y="${y-38*s}" width="${10*s}" height="${5*s}" fill="#9a5b43"/>`;
function pylon(x,y,h,c,lit){return `<path d="M${x-14} ${y} L${x-3} ${y-h} L${x+3} ${y-h} L${x+14} ${y} Z" fill="${c}"/><path d="M${x} ${y-h} L${x+3} ${y-h} L${x+14} ${y} L${x+2} ${y} Z" fill="${dk(c)}"/>${[.3,.55,.8].map(t=>`<rect x="${x-14+t*10}" y="${f(y-h*t)}" width="${f(28-t*20)}" height="3" fill="${dk(c,.4)}"/>`).join('')}${lit?glow(x,y-h,30,lit,.35)+`<circle cx="${x}" cy="${y-h}" r="6" fill="${lit}"/>`:`<circle cx="${x}" cy="${y-h}" r="6" fill="#3a3a44"/>`}`}
const SC={
volt_walk(){seed(401);let s=band(['#1a1c2a','#24283a','#2e3448','#3a3e4c']);
 // the Order Board room: five switches in a row, plaque, copper roots on the floor, storm overhead
 s+=`<path d="M0 0 L960 0 L960 90 Q480 150 0 90 Z" fill="#14161f"/>`;
 s+=`<path d="M0 540 L140 330 L820 330 L960 540 Z" fill="#4a4a56"/><path d="M480 330 L820 330 L960 540 L560 540 Z" fill="#3e3e4a"/>`;
 for(let i=0;i<9;i++){const x=180+i*75;s+=`<path d="M${x} 540 Q${x+20} 430 ${480+(i-4)*40} 340" stroke="#b8743a" stroke-width="4" fill="none"/>`}
 [0,1,2,3,4].forEach(i=>{const x=300+i*90,lit=i<2;s+=`<rect x="${x-14}" y="250" width="28" height="80" fill="#5a5e6a"/><rect x="${x}" y="250" width="14" height="80" fill="#4a4e5a"/><rect x="${x-8}" y="262" width="16" height="22" fill="${lit?'#c77dff':'#2a2a34'}"/>`+(lit?glow(x,272,30,'#c77dff',.3):'')});
 s+=`<rect x="420" y="150" width="120" height="60" fill="#8a7a5a"/><rect x="430" y="160" width="100" height="40" fill="#6a5a40"/>${[0,1,2,3,4].map(i=>`<rect x="${438+i*19}" y="${170+((i*2)%5)*5}" width="10" height="4" fill="#d8c8a0"/>`).join('')}`;
 s+=bolt(150,80,200,'#e8d0ff')+player(480,470,2);
 return svg(s)},
volt_echo(){seed(411);let s=band(['#1a1c2a','#262a3c','#323848','#3e424e']);
 s+=`<rect y="360" width="${W}" height="180" fill="#2e303a"/>`;
 // the last switch, broken; the young Fifth King's echo walks away, a Windborne rider echo beside him
 s+=pylon(300,360,180,'#6a6e7a',null)+`<path d="M286 250 L314 270 M290 290 L312 280" stroke="#2a2a34" stroke-width="4"/>`;
 s+=`<rect x="200" y="380" width="110" height="34" fill="#8a7a5a"/><rect x="208" y="388" width="94" height="18" fill="#6a5a40"/>`;
 const g='#d8c8ff';s+=person(560,420,3.2,null,null,g)+person(640,430,2.8,null,null,'#c8b8f0')+glow(590,330,140,'#c77dff',.12);
 for(let i=0;i<20;i++)s+=`<circle cx="${f(500+rnd()*200)}" cy="${f(260+rnd()*180)}" r="${f(1+rnd()*2)}" fill="#efe0ff"/>`;
 s+=`<path d="M0 540 L0 450 L960 470 L960 540 Z" fill="#1e2028"/>`;
 return svg(s)},
volt_keeper(){seed(421);let s=band(['#141622','#1e2232','#2a2e40','#343848']);
 // a thunderhead with a bright eye over a ring of six pylons; the Linesman, long-limbed, re-closing a switch
 s+=`<ellipse cx="480" cy="70" rx="420" ry="90" fill="#22263a"/><ellipse cx="480" cy="80" rx="60" ry="26" fill="#efe0ff"/><ellipse cx="480" cy="80" rx="22" ry="22" fill="#c77dff"/>`;
 s+=`<ellipse cx="480" cy="420" rx="360" ry="80" fill="#3e4050"/><ellipse cx="480" cy="430" rx="360" ry="60" fill="#2e3040"/>`;
 for(let i=0;i<6;i++){const a=Math.PI*(.15+i*.14),x=480+Math.cos(a)*-340,y=400+Math.sin(a)*-40;s+=pylon(f(x)*1,y,120,'#5a5e6a',i<4?'#c77dff':null)}
 s+=bolt(480,100,260);
 // Linesman
 s+=`<g transform="translate(700 420)"><path d="M-10 0 L-30 -140 L-10 -150 L6 -30 Z" fill="#3a3448"/><path d="M10 0 L24 -140 L40 -132 L22 0 Z" fill="#2a2438"/><rect x="-20" y="-220" width="44" height="80" fill="#3a3448"/><circle cx="2" cy="-236" r="16" fill="#2a2438"/><path d="M22 -210 L110 -150 L104 -140 L20 -196 Z" fill="#3a3448"/><circle cx="2" cy="-236" r="5" fill="#c77dff"/><ellipse cx="2" cy="-180" rx="48" ry="70" fill="none" stroke="#c77dff" stroke-width="3" opacity=".6"/></g>`;
 s+=player(330,470,2);
 return svg(s)},
aqua_walk(){seed(431);let s=band(['#5a8a7a','#6ea88a','#8ac4a0','#a8d8c0']); // green sky
 // coral rib hall with rising water
 for(let i=0;i<7;i++){const x=80+i*130,h=300+((i%2)*40);s+=`<path d="M${x-40} 540 Q${x-50} ${540-h} ${x} ${540-h-20} Q${x+50} ${540-h} ${x+40} 540 L${x+26} 540 Q${x+34} ${560-h} ${x} ${550-h} Q${x-34} ${560-h} ${x-26} 540 Z" fill="${i%2?'#e08a8a':'#c8707a'}"/>`}
 s+=`<rect y="400" width="${W}" height="140" fill="#3fb6b0" opacity=".85"/><rect y="440" width="${W}" height="100" fill="#2a9a9a" opacity=".9"/>`;
 for(let i=0;i<14;i++)s+=`<rect x="${f(rnd()*W)}" y="${f(405+rnd()*120)}" width="${f(20+rnd()*60)}" height="2" fill="#ffffff" opacity=".25"/>`;
 // wounded stone face door
 s+=`<g transform="translate(480 330)"><rect x="-70" y="-120" width="140" height="160" fill="#a8a090"/><rect x="0" y="-120" width="70" height="160" fill="#8a8274"/><circle cx="-24" cy="-60" r="9" fill="#5a5448"/><circle cx="24" cy="-60" r="9" fill="#5a5448"/><path d="M-24 -10 Q0 -24 24 -10" stroke="#5a5448" stroke-width="6" fill="none"/><path d="M-50 -110 L-20 -40 L-36 10" stroke="#2a2420" stroke-width="5" fill="none"/></g>`;
 s+=player(330,420,2)+`<circle cx="345" cy="350" r="14" fill="#245cdc"/>`+glow(345,350,40,'#245cdc',.3)+`<path d="M345 350 Q410 300 440 280" stroke="#7ab0ff" stroke-width="3" fill="none" opacity=".7"/>`;
 return svg(s)},
aqua_echo(){seed(441);let s=band(['#6a9a82','#80b494','#9acca8','#c0e0c8']);
 s+=`<rect y="330" width="${W}" height="210" fill="#e2d4a8"/><rect y="330" width="${W}" height="20" fill="#7ad0c0"/>`;
 // the Second King's echo kneeling over a wounded creature on the flat
 s+=`<ellipse cx="480" cy="440" rx="200" ry="30" fill="#7ad0c0" opacity=".6"/>`;
 s+=`<g transform="translate(560 440)"><ellipse rx="60" ry="20" fill="#d8c8a8"/><ellipse cx="40" cy="-10" rx="18" ry="12" fill="#c8b898"/></g>`;
 s+=`<g opacity=".85"><path d="M440 450 L452 400 L480 380 L496 410 L500 450 Z" fill="#c8f0ff"/><circle cx="478" cy="368" r="12" fill="#e8faff"/><path d="M496 410 L540 430 L536 438 L494 422 Z" fill="#c8f0ff"/></g>`+glow(480,410,110,'#7ad8ff',.18);
 s+=`<path d="M720 330 L728 160 L740 140 L746 190 L752 130 L760 180 L766 330 Z" fill="#c78a8a"/>`;
 s+=player(260,470,1.8);
 return svg(s)},
aqua_keeper(){seed(451);let s=band(['#4a7a6a','#5a9080','#72a890','#2a7a8a']);
 s+=`<rect y="300" width="${W}" height="240" fill="#2a8a8a"/><rect y="400" width="${W}" height="140" fill="#1e6e74"/>`;
 // the Drowned Mercy: huge pale sick creature with five sludge sores
 s+=`<g transform="translate(560 330)"><ellipse rx="260" ry="120" fill="#e8e0d8"/><ellipse cy="30" rx="260" ry="80" fill="#c8c0b8"/><ellipse cx="-200" cy="-40" rx="90" ry="70" fill="#f0e8e0"/><circle cx="-230" cy="-60" r="10" fill="#3a3a4a"/><path d="M-260 -10 Q-220 10 -180 -6" stroke="#8a8078" stroke-width="5" fill="none"/>${[[-80,-60],[0,-80],[80,-50],[140,10],[-20,20]].map(([x,y])=>`<ellipse cx="${x}" cy="${y}" rx="22" ry="14" fill="#100c14"/><ellipse cx="${x}" cy="${y}" rx="10" ry="6" fill="#2a1c34"/>`).join('')}</g>`;
 s+=`<path d="M560 320 L540 300" stroke="#245cdc" stroke-width="0"/>`;
 // one sore cleansed (healing ignores the ward)
 s+=glow(640,250,40,'#7ab0ff',.4)+player(240,470,2)+`<path d="M258 400 Q440 300 636 252" stroke="#7ab0ff" stroke-width="4" fill="none" opacity=".75"/>`;
 return svg(s)},
thrum_walk(){seed(461);let s=band(['#1e3a2a','#2a4a34','#3a5e40','#2a4a30']);
 // inside-out sphere: forest curving up overhead
 for(let i=0;i<24;i++){const a=i/24*Math.PI*2,x=480+Math.cos(a)*560,y=520+Math.sin(a)*560;if(y>560)continue;s+=`<path d="M${f(x)} ${f(y)} L${f(480+(x-480)*.72)} ${f(520+(y-520)*.72)}" stroke="#2e4a2a" stroke-width="18"/><circle cx="${f(480+(x-480)*.7)}" cy="${f(520+(y-520)*.7)}" r="30" fill="#3e6a36"/>`}
 s+=`<ellipse cx="480" cy="520" rx="420" ry="80" fill="#4a7a3e"/>`;
 // rings of Thrum light on the moss, a hidden path shown for a moment
 for(let r=1;r<=4;r++)s+=`<ellipse cx="400" cy="490" rx="${r*70}" ry="${r*16}" fill="none" stroke="#3fe0b0" stroke-width="3" opacity="${.6/r}"/>`;
 s+=`<path d="M420 480 Q560 460 700 470" stroke="#3fe0b0" stroke-width="6" fill="none" stroke-dasharray="14 12"/>`;
 // light shafts
 [[300,0],[600,0]].forEach(([x])=>s+=`<path d="M${x} 0 L${x+60} 0 L${x+140} 520 L${x+80} 520 Z" fill="#e8f2a0" opacity=".08"/>`);
 s+=player(400,490,1.8);
 return svg(s)},
thrum_echo(){seed(471);let s=band(['#1e3a2a','#28462e','#345a38','#2a4a30']);
 // the Third Door asks for health: a root door with an open bowl; the Sixth King's echo gives
 s+=`<rect y="380" width="${W}" height="160" fill="#2e4a2a"/>`;
 s+=`<path d="M320 380 Q320 120 480 100 Q640 120 640 380 Z" fill="#4a3a28"/><path d="M360 380 Q360 160 480 146 Q600 160 600 380 Z" fill="#2a2018"/>`;
 for(let i=0;i<8;i++)s+=`<path d="M${330+i*40} 380 Q${340+i*40} ${280} ${360+i*30} 200" stroke="#5a4632" stroke-width="10" fill="none"/>`;
 s+=`<ellipse cx="480" cy="360" rx="40" ry="10" fill="#8a7a5a"/><ellipse cx="480" cy="356" rx="30" ry="6" fill="#e8743a" opacity=".7"/>`;
 s+=person(560,400,3,null,null,'#c8ffe8')+glow(560,330,90,'#3fe0b0',.15)+player(330,430,1.8);
 return svg(s)},
thrum_keeper(){seed(481);let s=band(['#16301e','#1e3a24','#284a2e','#1e3a24']);
 // the Bellwright hangs overhead: a tree that has rung for 900 years
 s+=`<g transform="translate(480 0)"><path d="M-30 0 L30 0 L20 120 L-20 120 Z" fill="#4a3a28"/><path d="M-160 300 Q-150 140 0 110 Q150 140 160 300 Z" fill="#6a5a38"/><path d="M0 110 Q150 140 160 300 L40 300 Z" fill="#4e4228"/><ellipse cy="300" rx="160" ry="26" fill="#3a2e1e"/><circle cy="320" r="26" fill="#8a7a4a"/></g>`;
 for(let r=1;r<=3;r++)s+=`<ellipse cx="480" cy="300" rx="${180+r*60}" ry="${40+r*16}" fill="none" stroke="#3fe0b0" stroke-width="4" opacity="${.5/r}"/>`;
 s+=`<ellipse cx="480" cy="500" rx="420" ry="60" fill="#3a5a30"/>`;
 s+=player(400,500,2)+`<circle cx="418" cy="430" r="12" fill="#3fe0b0"/>`+glow(418,430,40,'#3fe0b0',.3);
 s+=person(560,506,1.7,'#8f8a6a','#c49a7a'); // Kaelin humming the next ring
 return svg(s)},
draw_walk(){seed(491);let s=`<rect width="${W}" height="${H}" fill="#2a1e16"/>`;
 // the Bent Hall: earthen tunnel looping up the wall and overhead, lanterns keep their own down
 s+=`<ellipse cx="480" cy="270" rx="430" ry="250" fill="#5a4030"/><ellipse cx="480" cy="270" rx="330" ry="170" fill="#3a2a1e"/><ellipse cx="480" cy="270" rx="300" ry="150" fill="#2a1e16"/>`;
 for(let i=0;i<12;i++){const a=i/12*Math.PI*2,x=480+Math.cos(a)*380,y=270+Math.sin(a)*210,deg=a*180/Math.PI+90;
  s+=`<g transform="translate(${f(x)} ${f(y)}) rotate(${f(deg)})"><rect x="-2" y="-30" width="4" height="22" fill="#3a2c22"/><rect x="-7" y="-40" width="14" height="12" fill="#f6c46a"/></g>`+glow(x,y,26,'#f6c46a',.16);
  if(i%3==0)s+=`<g transform="translate(${f(480+Math.cos(a)*400)} ${f(270+Math.sin(a)*228)}) rotate(${f(deg)})"><rect x="-20" y="0" width="40" height="8" fill="#7a5a3e"/></g>`}
 s+=`<g transform="translate(480 500)">${player(0,0,1.8)}</g><g transform="translate(480 46) rotate(180)">${person(0,0,1.6,'#7a6a55','#cdb79c')}</g>`;
 s+=`<circle cx="500" cy="430" r="12" fill="#9a7bd0"/>`+glow(500,430,40,'#9a7bd0',.3);
 return svg(s)},
draw_echo(){seed(501);let s=`<rect width="${W}" height="${H}" fill="#2a1e16"/><rect y="380" width="${W}" height="160" fill="#4a3424"/>`;
 // the First King kneeling to the first hundred volunteers of the Warren Corps
 for(let r=0;r<4;r++)for(let i=0;i<14;i++){const x=180+i*46+(r%2)*20,y=300+r*22;s+=`<g opacity=".7"><ellipse cx="${x-4}" cy="${y-48}" rx="3" ry="12" fill="#e8d8c0"/><ellipse cx="${x+4}" cy="${y-48}" rx="3" ry="12" fill="#e8d8c0"/>${person(x,y,1,'#e8d8c0','#f0e4d0','#efe2cc')}</g>`}
 s+=`<g opacity=".9"><path d="M440 470 L450 420 L490 412 L500 470 Z" fill="#fff0c8"/><circle cx="470" cy="402" r="12" fill="#fff6dc"/></g>`+glow(470,430,90,'#ffe0a0',.2);
 s+=`<g transform="translate(200 500)">${person(0,0,1.8,'#7a6a55','#cdb79c')}<ellipse cx="-4" cy="-82" rx="4" ry="16" fill="#b9a48c"/><ellipse cx="6" cy="-82" rx="4" ry="16" fill="#b9a48c"/></g>`+player(780,500,1.8);
 return svg(s)},
draw_keeper(){seed(511);let s=`<rect width="${W}" height="${H}" fill="#24180f"/>`;
 // the Last Listener: not a fight. A small room, a fire, an old Listener telling her story
 s+=`<path d="M0 540 L0 60 Q480 -40 960 60 L960 540 Z" fill="#3a2a1c"/><path d="M80 540 L80 120 Q480 30 880 120 L880 540 Z" fill="#4a3624"/>`;
 s+=`<rect y="420" width="${W}" height="120" fill="#5a4230"/>`;
 s+=`<g transform="translate(480 440)"><path d="M-30 0 L30 0 L20 -8 L-20 -8 Z" fill="#3a2a1c"/><path d="M-18 -8 Q-20 -40 0 -60 Q20 -40 18 -8 Z" fill="#ff8a3a"/><path d="M-8 -8 Q-9 -26 0 -36 Q9 -26 8 -8 Z" fill="#ffd08a"/></g>`+glow(480,410,180,'#ff8a3a',.12);
 s+=`<g transform="translate(600 440)"><path d="M-20 0 L-16 -50 L16 -50 L20 0 Z" fill="#6b5a46"/><circle cy="-60" r="13" fill="#cdb79c"/><ellipse cx="-8" cy="-92" rx="5" ry="24" fill="#b9a48c" transform="rotate(-40 -8 -80)"/><ellipse cx="8" cy="-92" rx="5" ry="24" fill="#b9a48c" transform="rotate(30 8 -80)"/><path d="M-16 -50 L16 -50 L18 -30 L-18 -30 Z" fill="#a5533a"/></g>`;
 s+=`<g transform="translate(360 444)">${player(0,0,1.7)}</g>`;
 // her words as shapes of light on the walls
 for(let i=0;i<9;i++)s+=`<rect x="${f(200+rnd()*560)}" y="${f(140+rnd()*160)}" width="${f(30+rnd()*50)}" height="4" fill="#ffd08a" opacity=".35"/>`;
 return svg(s)},
dawn_walk(){seed(521);let s=band(['#e8c890','#f0d8a8','#f4e4c0','#e8d4a8']);
 // the Sunstone Waste: pale dunes, standing stones, a huge slow sun; the Long Light crossing the floor
 s+=`<circle cx="700" cy="160" r="110" fill="#fff6dc"/>`;
 s+=`<path d="M0 360 Q240 320 480 350 Q720 380 960 340 L960 540 L0 540 Z" fill="#e2c898"/><path d="M0 420 Q300 390 600 420 Q800 440 960 410 L960 540 L0 540 Z" fill="#d4b482"/>`;
 [[160,380],[300,360],[820,370]].forEach(([x,y])=>s+=`<rect x="${x-14}" y="${y-90}" width="28" height="90" fill="#b8a07a"/><rect x="${x}" y="${y-90}" width="14" height="90" fill="#9a845e"/>`);
 s+=`<g transform="translate(560 360)"><path d="M-120 0 L-90 -40 L-60 -40 L-40 -80 L40 -80 L60 -40 L90 -40 L120 0 Z" fill="#c8b08a"/><path d="M0 -80 L40 -80 L60 -40 L90 -40 L120 0 L0 0 Z" fill="#a8906a"/><rect x="-14" y="-70" width="28" height="40" fill="#e2b34a"/></g>`;
 s+=`<path d="M0 470 L960 430 L960 470 L0 510 Z" fill="#fff6dc" opacity=".65"/>`;
 s+=player(300,494,1.8);
 return svg(s)},
dawn_echo(){seed(531);let s=`<rect width="${W}" height="${H}" fill="#3a3024"/>`;
 // the First King in his last days, writing the seal, waiting
 s+=`<rect x="100" y="40" width="760" height="400" fill="#5a4a36"/><rect x="480" y="40" width="380" height="400" fill="#4a3c2c"/>`;
 s+=`<path d="M400 40 L560 40 L680 540 L280 540 Z" fill="#fff0c0" opacity=".18"/>`;
 s+=`<rect y="440" width="${W}" height="100" fill="#6a5a44"/>`;
 s+=`<g opacity=".9"><path d="M380 300 L640 300 L620 320 L400 320 Z" fill="#fff0c8"/><rect x="400" y="320" width="10" height="120" fill="#fff0c8"/><rect x="610" y="320" width="10" height="120" fill="#fff0c8"/><path d="M500 440 L504 340 L540 330 L556 440 Z" fill="#fff6dc"/><circle cx="526" cy="318" r="14" fill="#fffaec"/><path d="M540 340 L580 300 L586 304 L548 350 Z" fill="#fff6dc"/></g>`;
 s+=`<rect x="420" y="290" width="120" height="10" fill="#fffaec"/>${[0,1,2,3].map(i=>`<rect x="${426+i*22}" y="292" width="14" height="3" fill="#c8a060"/>`).join('')}`+glow(500,330,150,'#ffe8a8',.18);
 s+=player(230,500,1.8);
 return svg(s)},
dawn_keeper(){seed(541);let s=`<rect width="${W}" height="${H}" fill="#1c1820"/>`;
 // the King's Shadow: the First King's own wrath. His height, a crown's outline, no face, unlit black with a red-gold ember behind the ribs. The light cycles.
 s+=`<rect y="400" width="${W}" height="140" fill="#2a2430"/>`;
 s+=`<path d="M120 540 L240 400 L460 400 L420 540 Z" fill="#fff0c0" opacity=".55"/><path d="M180 0 L300 0 L460 400 L240 400 Z" fill="#fff0c0" opacity=".12"/>`;
 s+=`<g transform="translate(660 470)"><path d="M-40 0 L-30 -190 L30 -190 L40 0 Z" fill="#0c0a10"/><circle cy="-212" r="26" fill="#0c0a10"/><path d="M-30 -180 L-110 -100 L-100 -90 L-24 -160 Z" fill="#0c0a10"/><rect x="-40" y="-170" width="80" height="18" fill="#141018"/><path d="M-24 -232 L-24 -250 L-12 -238 L0 -256 L12 -238 L24 -250 L24 -232 Z" fill="#0c0a10"/><circle cx="6" cy="-140" r="9" fill="#e0a040"/><circle cx="6" cy="-140" r="18" fill="#e0a040" opacity=".25"/></g>`;
 s+=`<g transform="translate(660 470)" opacity=".35"><ellipse cy="-100" rx="110" ry="160" fill="none" stroke="#FFE296" stroke-width="4"/></g>`;
 // the echo still waiting at the side
 s+=`<g opacity=".6"><path d="M840 470 L846 400 L870 396 L878 470 Z" fill="#fff0c8"/><circle cx="860" cy="386" r="10" fill="#fffaec"/></g>`;
 s+=player(320,480,2)+`<circle cx="340" cy="402" r="14" fill="#FFE296"/>`+glow(340,402,50,'#FFE296',.35);
 return svg(s)},
};
window.LABY=SC;
})();
