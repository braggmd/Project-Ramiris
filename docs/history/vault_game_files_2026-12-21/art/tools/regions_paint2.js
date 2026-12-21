// Region concepts pass 3: ice range, Frostshatter edge, Endless Reach raid cycle, Old Castle Town, Citadel interior.
(function(){
const W=960,H=540;let S=1;const rnd=()=>(S=(S*16807)%2147483647)/2147483647;const seed=n=>{S=n};
const f=n=>n.toFixed(1);
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
const dk=(c,t=.25)=>mix(c,'#000000',t),lt=(c,t=.2)=>mix(c,'#ffffff',t);
const svg=b=>`<svg viewBox="0 0 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">${b}</svg>`;
function sky(c){return `<rect width="${W}" height="${H}" fill="${c[0]}"/><rect y="${H*.22}" width="${W}" height="${H*.2}" fill="${c[1]}"/><rect y="${H*.42}" width="${W}" height="${H*.14}" fill="${c[2]}"/><rect y="${H*.56}" width="${W}" height="${H*.44}" fill="${c[3]}"/>`}
function ridge(y,amp,step,col,sharp=0){let p=`M0 ${H} L0 ${f(y)}`;let x=0,v=0;while(x<=W+step){v+=(rnd()-.5)*amp;v*=.82;const yy=y+v-(sharp&&rnd()>.6?amp*rnd()*sharp:0);p+=` L${f(x)} ${f(yy)}`;x+=step*(.6+rnd()*.8)}return `<path d="${p} L${W} ${H} Z" fill="${col}"/>`}
function peaks(base,n,hmin,hmax,col,snow){let s='';for(let i=0;i<n;i++){const x=i*W/(n-1)+(rnd()-.5)*60,h=hmin+rnd()*(hmax-hmin),w=h*(.5+rnd()*.4);
 s+=`<path d="M${f(x-w)} ${base} L${f(x)} ${f(base-h)} L${f(x+w)} ${base} Z" fill="${col}"/><path d="M${f(x)} ${f(base-h)} L${f(x+w)} ${base} L${f(x+w*.2)} ${base} Z" fill="${dk(col,.25)}"/>`;
 if(snow)s+=`<path d="M${f(x-w*.3)} ${f(base-h*.7)} L${f(x)} ${f(base-h)} L${f(x+w*.3)} ${f(base-h*.7)} L${f(x+w*.1)} ${f(base-h*.64)} L${f(x-w*.1)} ${f(base-h*.72)} Z" fill="${snow}"/>`}return s}
function glow(x,y,r,c,o=.22){return `<circle cx="${f(x)}" cy="${f(y)}" r="${f(r)}" fill="${c}" opacity="${o}"/><circle cx="${f(x)}" cy="${f(y)}" r="${f(r*.45)}" fill="${c}" opacity="${o*1.6}"/>`}
function moons(x,y){return `<circle cx="${x}" cy="${y}" r="22" fill="#e6e3da"/><circle cx="${x+56}" cy="${y+30}" r="13" fill="#e3cc8e"/><circle cx="${x+56}" cy="${y+30}" r="17" fill="none" stroke="#e3cc8e" stroke-width="1.4" opacity=".6"/>`}
function house(x,y,s,wall,roof,{lit=1,burnt=0,ruin=0,scaffold=0,chimney=0}={}){const w=dk(wall),r2=dk(roof);let g=`<g transform="translate(${f(x)} ${f(y)}) scale(${s})">`;
 if(ruin){g+=`<path d="M-20 0 L-20 -16 L-12 -22 L-6 -14 L0 -20 L8 -12 L20 -18 L20 0 Z" fill="${burnt?'#2a2420':wall}"/><path d="M4 0 L8 -12 L20 -18 L20 0 Z" fill="${burnt?'#1a1612':w}"/>`}
 else{g+=`<rect x="-20" y="-22" width="40" height="22" fill="${burnt?'#3a302a':wall}"/><rect x="4" y="-22" width="16" height="22" fill="${burnt?'#2a221e':w}"/>`;
  if(!burnt)g+=`<path d="M-25 -22 L0 -42 L25 -22 Z" fill="${roof}"/><path d="M0 -42 L25 -22 L6 -22 Z" fill="${r2}"/>`;else g+=`<path d="M-22 -22 L-8 -32 L-4 -26 L2 -36 L6 -22 Z" fill="#1c1814"/>`;
  if(lit&&!burnt)g+=`<rect x="-12" y="-15" width="7" height="7" fill="#f6c46a"/>`;else g+=`<rect x="-12" y="-15" width="7" height="7" fill="#1a1612"/>`;
  if(chimney)g+=`<rect x="10" y="-44" width="6" height="14" fill="${w}"/>`}
 if(scaffold)g+=`<path d="M-26 0 L-26 -30 M-26 -30 L26 -30 M26 0 L26 -30 M-26 -15 L26 -15" stroke="#c8a878" stroke-width="2" fill="none"/>`;
 return g+`</g>`}
function smoke(x,y,h,c='#4a4450'){let s='';for(let i=0;i<6;i++)s+=`<circle cx="${f(x+i*8+rnd()*10)}" cy="${f(y-i*h/6)}" r="${f(10+i*4)}" fill="${c}" opacity="${.5-i*.06}"/>`;return s}
function fire(x,y,s=1){return `<path d="M${x-10*s} ${y} Q${x-12*s} ${y-20*s} ${x} ${y-34*s} Q${x+12*s} ${y-20*s} ${x+10*s} ${y} Z" fill="#ff7a2e"/><path d="M${x-5*s} ${y} Q${x-6*s} ${y-12*s} ${x} ${y-20*s} Q${x+6*s} ${y-12*s} ${x+5*s} ${y} Z" fill="#ffd08a"/>`+glow(x,y-12*s,30*s,'#ff7a2e',.18)}
function person(x,y,s,body,skin='#c49a7a',{hood=0,sash=null,pose=0}={}){let g=`<g transform="translate(${f(x)} ${f(y)}) scale(${s})"><path d="M-7 0 L-5 -30 L5 -30 L7 0 Z" fill="${body}"/><path d="M0 -30 L5 -30 L7 0 L1 0 Z" fill="${dk(body)}"/>`;
 g+=hood?`<path d="M-7 -30 Q0 -46 7 -30 Z" fill="${dk(body,.1)}"/>`:`<circle cy="-35" r="5.5" fill="${skin}"/>`;
 if(sash)g+=`<path d="M-6 -28 L6 -12 L6 -9 L-6 -25 Z" fill="${sash}"/>`;
 if(pose===1)g+=`<path d="M5 -26 L18 -36 L19 -33 L6 -22 Z" fill="${body}"/><rect x="16" y="-52" width="2" height="34" fill="#a8adb4"/>`;
 return g+`</g>`}
function fence(y,x0,x1,c){let s=`<rect x="${x0}" y="${y-10}" width="${x1-x0}" height="2" fill="${c}"/>`;for(let x=x0;x<=x1;x+=14)s+=`<rect x="${x}" y="${y-14}" width="2" height="14" fill="${c}"/>`;return s}
function field(y0,y1,c1,c2){let s='';for(let i=0;i<8;i++){const y=y0+(y1-y0)*i/8;s+=`<rect y="${f(y)}" width="${W}" height="${f((y1-y0)/8)}" fill="${i%2?c1:c2}"/>`}return s}
function wall(x0,x1,y,h,c){let s=`<rect x="${x0}" y="${y-h}" width="${x1-x0}" height="${h}" fill="${c}"/><rect x="${x0}" y="${y-h}" width="${x1-x0}" height="5" fill="${lt(c,.15)}"/>`;for(let x=x0;x<x1;x+=16)s+=`<rect x="${x}" y="${y-h-7}" width="9" height="7" fill="${c}"/>`;return s}
function tower(x,y,w,h,c,roof){return `<rect x="${x-w/2}" y="${y-h}" width="${w}" height="${h}" fill="${c}"/><rect x="${x}" y="${y-h}" width="${w/2}" height="${h}" fill="${dk(c)}"/>${roof?`<path d="M${x-w/2-4} ${y-h} L${x} ${y-h-w*1.1} L${x+w/2+4} ${y-h} Z" fill="${roof}"/><path d="M${x} ${y-h-w*1.1} L${x+w/2+4} ${y-h} L${x} ${y-h} Z" fill="${dk(roof)}"/>`:''}<rect x="${x-w/4}" y="${y-h*.7}" width="${w/5}" height="${w/4}" fill="#f6c46a"/>`}

// raid cycle: one settlement, five states
function settlement(state){seed(301);let s=sky(state==='burned'?['#2a2228','#4a3036','#8a4a3a','#7a5a3a']:state==='watched'?['#2d2f4d','#4a4060','#8a6a6a','#c8a868']:['#2d2f4d','#5a4466','#c7735a','#d8b070']);
 s+=ridge(300,12,40,'#7a8a5a');
 s+=field(320,540,state==='burned'?'#3a3226':'#b8a058',state==='burned'?'#2e281e':state==='rebuilding'?'#8a9a5a':'#c8b068');
 if(state==='burned')s+=`<rect y="320" width="${W}" height="220" fill="#000" opacity=".15"/>`;
 // the lake on the left (north lake edge)
 s+=`<path d="M0 300 L220 300 Q260 320 200 340 L0 350 Z" fill="${state==='burned'?'#3a4a5a':'#6a9ab0'}"/>`;
 const H=[[360,380,1.4],[450,370,1.2],[540,392,1.5],[630,374,1.1],[720,388,1.3],[300,410,1.2]];
 H.forEach(([x,y,k],i)=>{const o={lit:state!=='burned',burnt:state==='burned'&&i%2==0||state==='raided'&&i===2,ruin:state==='burned'&&i%2==1,scaffold:state==='rebuilding'&&i<3,chimney:1};
  if(state==='rebuilding'&&i<3){o.ruin=i===1;o.burnt=0}
  s+=house(x,y,k,'#c8a878','#7a4a32',o)});
 // mill / watchtower
 s+=`<g transform="translate(820 380)"><rect x="-8" y="-90" width="16" height="90" fill="${state==='burned'?'#2a221e':'#8a6a4a'}"/><path d="M-18 -90 L0 -110 L18 -90 Z" fill="${state==='burned'?'#1a1612':'#6a3a2a'}"/>${state==='burned'?'':`<path d="M0 -80 L40 -110 M0 -80 L-40 -50 M0 -80 L30 -40 M0 -80 L-30 -120" stroke="#e8d8b8" stroke-width="4"/>`}</g>`;
 if(state==='thriving'){s+=fence(470,80,900,'#8a6a4a');[[400,450],[480,456],[600,446],[700,460]].forEach(([x,y],i)=>s+=person(x,y,1.3,['#8a5a3a','#5a6a8a','#a5533a','#6a7a4a'][i]));s+=`<g transform="translate(520 470)"><rect x="-30" y="-14" width="60" height="14" fill="#8a6a4a"/><circle cx="-18" r="9" fill="#4a3424"/><circle cx="18" r="9" fill="#4a3424"/><ellipse cy="-20" rx="24" ry="8" fill="#d8c070"/></g>`}
 if(state==='watched'){s+=fence(470,80,900,'#8a6a4a');s+=person(500,450,1.3,'#5a6a8a');// raider scouts on the ridge
  [[140,298],[180,294],[210,300]].forEach(([x,y])=>s+=person(x,y,.9,'#55534f','#c49a7a',{hood:1,sash:'#7a7a7a'}));s+=`<rect x="160" y="250" width="3" height="46" fill="#3a2c22"/><path d="M163 250 L190 258 L163 266 Z" fill="#55534f"/>`}
 if(state==='raided'){s+=smoke(540,330,160)+fire(540,372,1.4)+fire(460,350,.9);
  [[600,456,1],[680,450,1],[420,466,1]].forEach(([x,y])=>s+=person(x,y,1.3,'#55534f','#c49a7a',{hood:1,sash:'#7a7a7a',pose:1}));
  s+=person(350,470,1.3,'#8a5a3a')+person(320,476,1,'#a5533a');s+=fence(480,80,260,'#8a6a4a')}
 if(state==='burned'){s+=smoke(400,330,200,'#3a3438')+smoke(640,340,200,'#3a3438');for(let i=0;i<10;i++)s+=`<rect x="${f(rnd()*W)}" y="${f(360+rnd()*160)}" width="${f(10+rnd()*30)}" height="4" fill="#1a1612"/>`;
  s+=`<g transform="translate(560 470)"><path d="M-9 0 L-7 -36 L7 -36 L9 0 Z" fill="#e9e5dc"/><circle cy="-43" r="7" fill="#e9e5dc"/><path d="M0 -36 L7 -36 L9 0 L2 0 Z" fill="#c9c4b8"/></g>`}
 if(state==='rebuilding'){s+=fence(470,80,500,'#c8a878');[[360,450],[420,456],[640,460]].forEach(([x,y],i)=>s+=person(x,y,1.3,['#8a5a3a','#5a6a8a','#6a7a4a'][i]));s+=`<g transform="translate(560 470)"><rect x="-40" y="-8" width="80" height="8" fill="#c8a878"/><rect x="-36" y="-16" width="72" height="8" fill="#b89868"/></g>`}
 if(state==='safe'){s+=fence(470,60,920,'#8a6a4a');[[380,450],[440,456],[600,446],[700,460],[760,452]].forEach(([x,y],i)=>s+=person(x,y,1.3,['#8a5a3a','#5a6a8a','#a5533a','#6a7a4a','#7a5a7a'][i]));
  s+=house(860,400,1.2,'#c8a878','#7a4a32',{chimney:1})+house(240,430,1.2,'#c8a878','#7a4a32',{chimney:1});
  s+=`<g transform="translate(560 476)"><rect x="-2" y="-70" width="4" height="70" fill="#5a4030"/><path d="M2 -70 L40 -62 L2 -52 Z" fill="#4f6078"/></g>`}
 return svg(s)}

const SCENES={
ice_camp(){seed(201);let s=sky(['#2a3450','#4a5a7a','#a8b8d0','#d8e0ea']);
 s+=moons(120,70);s+=peaks(330,7,140,220,'#7a8aa8','#eef2f8');s+=peaks(380,6,80,140,'#5a6a88','#e2e8f2');
 s+=`<path d="M0 540 L0 380 Q240 360 480 386 Q720 410 960 372 L960 540 Z" fill="#e8eef4"/><path d="M0 540 L0 440 Q300 420 600 446 Q800 460 960 430 L960 540 Z" fill="#cfd8e4"/>`;
 // ice spikes
 for(let i=0;i<9;i++){const x=rnd()*W,y=400+rnd()*100,h=30+rnd()*60;s+=`<path d="M${f(x-8)} ${f(y)} L${f(x)} ${f(y-h)} L${f(x+8)} ${f(y)} Z" fill="#9fd4ec"/><path d="M${f(x)} ${f(y-h)} L${f(x+8)} ${f(y)} L${f(x+2)} ${f(y)} Z" fill="#6aaed0"/>`}
 // cutters' huts with warm windows, sled, cut ice blocks
 [[300,430,1.6],[380,440,1.3],[460,426,1.4]].forEach(([x,y,k])=>s+=house(x,y,k,'#6a5444','#e8eef4',{chimney:1}));
 s+=smoke(395,350,80,'#b8c0d0');
 for(let i=0;i<6;i++)s+=`<rect x="${560+i*26}" y="${470-(i%2)*14}" width="22" height="14" fill="#bfe4f4"/><rect x="${572+i*26}" y="${470-(i%2)*14}" width="10" height="14" fill="#8ac4e0"/>`;
 s+=person(540,476,1.3,'#5a4434','#c49a7a')+person(700,468,1.3,'#4a5a6a','#c49a7a');
 return svg(s)},
ice_hoarfrost(){seed(211);let s=sky(['#1f2a44','#34466a','#6a86a8','#a8c0d8']);
 s+=peaks(380,5,220,320,'#5a6a8a','#e6eef8');
 // frozen doorway: clear blue arch in a glacier wall
 s+=`<path d="M220 540 L220 300 Q480 180 740 300 L740 540 Z" fill="#a8d0e8"/><path d="M480 220 Q620 240 740 300 L740 540 L560 540 Z" fill="#7ab4d8"/>`;
 s+=`<path d="M400 540 L400 380 Q480 300 560 380 L560 540 Z" fill="#dff4ff"/><path d="M420 540 L420 386 Q480 326 540 386 L540 540 Z" fill="#5aa8d8"/>`+glow(480,420,120,'#9fd4ec',.25);
 for(let i=0;i<7;i++){const x=250+i*72;s+=`<path d="M${x} 300 L${x+6} ${330+rnd()*40} L${x+12} 300 Z" fill="#eef8ff"/>`}
 s+=`<path d="M0 540 L0 470 Q480 450 960 476 L960 540 Z" fill="#e8eef4"/>`;
 s+=person(480,500,1.6,'#5d5141','#d6ad8a')+`<rect x="470" y="500" width="20" height="40" fill="#cfd8e4" opacity=".0"/>`;
 // the White Wall glimpsed far left
 s+=`<rect x="0" y="120" width="90" height="300" fill="#e8ecf4" opacity=".45"/>`;
 return svg(s)},
frost_edge(){seed(223);let s=sky(['#202638','#3a4258','#7a8098','#b8bccc']);
 // the White Wall: glass-dust curtain as tall as the sky, lightning
 s+=`<rect x="520" y="0" width="440" height="${H}" fill="#e8ecf4" opacity=".55"/><rect x="600" y="0" width="360" height="${H}" fill="#f4f6fa" opacity=".55"/>`;
 s+=`<path d="M760 40 L740 120 L766 116 L738 220" stroke="#ffffff" stroke-width="4" fill="none"/><path d="M860 80 L846 150 L866 146 L850 210" stroke="#e8f0ff" stroke-width="3" fill="none"/>`;
 s+=peaks(420,6,200,330,'#6a7088','#f2f4f8');
 // anchor stone with blue rings
 s+=`<g transform="translate(400 380)"><path d="M-30 0 L-22 -150 L0 -170 L22 -150 L30 0 Z" fill="#8a8a9a"/><path d="M0 -170 L22 -150 L30 0 L4 0 Z" fill="#6a6a7a"/>${[0,1,2].map(i=>`<ellipse cy="${-60-i*36}" rx="${50+i*8}" ry="10" fill="none" stroke="#7ab8ff" stroke-width="3" opacity="${.8-i*.2}"/>`).join('')}</g>`+glow(400,280,110,'#7ab8ff',.15);
 s+=`<path d="M0 540 L0 420 Q300 400 520 430 Q760 460 960 420 L960 540 Z" fill="#dfe4ee"/><path d="M0 540 L0 470 Q300 456 600 480 L960 470 L960 540 Z" fill="#c4cad8"/>`;
 // warning cairn and a calcified climber
 s+=`<g transform="translate(200 470)"><rect x="-14" y="-12" width="28" height="12" fill="#7a7a8a"/><rect x="-10" y="-24" width="20" height="12" fill="#8a8a9a"/><rect x="-6" y="-34" width="12" height="10" fill="#9a9aaa"/><rect x="0" y="-70" width="3" height="40" fill="#3a2c22"/><path d="M3 -70 L24 -64 L3 -58 Z" fill="#a5533a"/></g>`;
 s+=`<g transform="translate(640 470)"><path d="M-9 0 L-7 -36 L7 -36 L9 0 Z" fill="#f2f0ea"/><circle cy="-43" r="7" fill="#f2f0ea"/><path d="M-7 -30 L-22 -18 L-20 -14 L-6 -24 Z" fill="#f2f0ea"/></g>`;
 return svg(s)},
castle_overlook(){seed(241);let s=sky(['#2d2f4d','#5a4466','#c7735a','#d8946a']);
 s+=moons(780,60);
 // mountain ring around the basin
 s+=peaks(300,8,120,200,'#5a5070',null)+ridge(320,30,40,'#4a4460');
 // basin floor
 s+=`<path d="M0 540 L0 330 Q480 300 960 330 L960 540 Z" fill="#6a7a4a"/><path d="M0 540 L0 400 Q480 380 960 400 L960 540 Z" fill="#5a6a3e"/>`;
 // pond with the island castle and ring tower (the prison gate)
 s+=`<ellipse cx="300" cy="380" rx="150" ry="34" fill="#5a8aa8"/><ellipse cx="300" cy="386" rx="150" ry="14" fill="#4a7898"/>`;
 s+=`<g transform="translate(300 378)">${wall(-60,60,0,22,'#9a9488')}${tower(-40,-4,16,40,'#a8a294','#5a5a6a')}<g transform="translate(30 -10)"><rect x="-14" y="-60" width="28" height="60" fill="#b8b2a4"/><rect x="0" y="-60" width="14" height="60" fill="#8a8478"/><ellipse cy="-64" rx="22" ry="6" fill="none" stroke="#c8d0e0" stroke-width="4"/></g></g>`;
 // Old Castle on its rocky plateau, plainest and oldest
 s+=`<path d="M560 400 L600 330 L840 320 L900 400 Z" fill="#a8a294"/><path d="M720 322 L840 320 L900 400 L760 400 Z" fill="#8a8478"/>`;
 s+=`<g transform="translate(720 330)">${wall(-110,110,0,40,'#b8b0a0')}${tower(-100,0,28,80,'#b8b0a0','#5a4a4a')}${tower(100,0,28,80,'#b8b0a0','#5a4a4a')}${tower(0,-10,46,110,'#c2baa8','#5a4a4a')}</g>`;
 // Old Castle Town: the long parallel walls with roofs between
 s+=wall(380,940,470,24,'#a89c88')+wall(380,940,510,24,'#a89c88');
 for(let i=0;i<14;i++){const x=400+i*38;s+=house(x,494,.8,'#c8b090','#7a4a32',{chimney:i%3==0})}
 // foreground: the overlook parapet of the back inner gate
 s+=`<path d="M0 540 L0 500 L960 520 L960 540 Z" fill="#3a3430"/>`;for(let x=0;x<W;x+=40)s+=`<rect x="${x}" y="${492+x*.02}" width="24" height="14" fill="#4a4440"/>`;
 s+=person(140,500,1.5,'#5d5141','#d6ad8a');
 return svg(s)},
castle_street(){seed(251);let s=sky(['#2d2f4d','#5a4466','#c7735a','#b8946a']);
 // between the parallel walls: narrow old street, plain stone, warm windows
 s+=`<path d="M0 0 L300 120 L300 540 L0 540 Z" fill="#8a8070"/><path d="M960 0 L660 120 L660 540 L960 540 Z" fill="#6a6254"/>`;
 for(let i=0;i<5;i++){const y=160+i*70;s+=`<rect x="${40+i*30}" y="${y}" width="40" height="30" fill="#f6c46a"/><rect x="${880-i*30}" y="${y}" width="40" height="30" fill="#e8a84a"/>`}
 s+=`<path d="M300 120 L660 120 L560 300 L400 300 Z" fill="#5a4466" opacity=".0"/>`;
 // the Old Castle keep at the street's end
 s+=`<g transform="translate(480 300)"><rect x="-60" y="-160" width="120" height="160" fill="#b8b0a0"/><rect x="0" y="-160" width="60" height="160" fill="#8a8478"/><path d="M-66 -160 L0 -210 L66 -160 Z" fill="#5a4a4a"/><rect x="-14" y="-40" width="28" height="40" fill="#2a2420"/><rect x="-30" y="-120" width="10" height="16" fill="#f6c46a"/></g>`;
 // cobbled street
 s+=`<path d="M300 540 L400 300 L560 300 L660 540 Z" fill="#7a6e5e"/>`;for(let i=0;i<10;i++){const y=320+i*24;s+=`<rect x="${f(400-i*10)}" y="${y}" width="${f(160+i*20)}" height="2" fill="#5a5044"/>`}
 // lamplighter, a Veiled Flame knight in a doorway (half-mask, ember lining), townsfolk
 s+=person(380,470,2.2,'#3c3f4e','#d8b494')+`<rect x="398" y="330" width="3" height="140" fill="#3a2c22"/><rect x="393" y="322" width="13" height="13" fill="#f6c46a"/>`+glow(400,328,30,'#f6c46a',.25);
 s+=`<g transform="translate(610 440)"><rect x="-20" y="-80" width="40" height="80" fill="#1a1614"/></g>`+person(610,440,2,'#24232a','#d6ad8a',{sash:'#8a3a22'})+`<rect x="602" y="356" width="17" height="5" fill="#141318"/>`;
 s+=person(520,400,1.2,'#8a6f5a')+person(450,410,1.2,'#6a7a4a');
 return svg(s)},
castle_hall(){seed(261);let s=`<rect width="${W}" height="${H}" fill="#2a2228"/>`;
 // the King's house hall: plain, old, long table, one hearth; the Veiled Flame behind a door
 s+=`<rect x="120" y="60" width="720" height="360" fill="#5a4c44"/><rect x="480" y="60" width="360" height="360" fill="#4a3e38"/>`;
 for(let i=0;i<4;i++)s+=`<rect x="${180+i*180}" y="60" width="30" height="360" fill="#3a302a"/>`;
 // tall windows with dusk
 [[250,100],[430,100],[610,100]].forEach(([x,y])=>s+=`<path d="M${x} ${y+140} L${x} ${y+30} Q${x+30} ${y} ${x+60} ${y+30} L${x+60} ${y+140} Z" fill="#c7735a"/><rect x="${x}" y="${y+30}" width="60" height="40" fill="#5a4466"/><rect x="${x+28}" y="${y+10}" width="4" height="130" fill="#3a302a"/>`);
 // floor
 s+=`<path d="M0 540 L120 420 L840 420 L960 540 Z" fill="#6a5a4a"/><path d="M480 420 L840 420 L960 540 L560 540 Z" fill="#5a4c3e"/>`;
 // long table
 s+=`<path d="M300 470 L360 430 L620 430 L680 470 Z" fill="#7a5a3a"/><path d="M300 470 L680 470 L680 480 L300 480 Z" fill="#5a4028"/>`;
 // hearth
 s+=`<rect x="760" y="300" width="70" height="120" fill="#3a302a"/><rect x="772" y="340" width="46" height="80" fill="#1a1412"/>`+fire(795,416,1.2);
 // the plain chair, no throne
 s+=`<rect x="460" y="380" width="40" height="50" fill="#6a4a2a"/><rect x="460" y="346" width="40" height="40" fill="#5a3c22"/>`;
 // a door ajar with ember light: the Veiled Flame's side
 s+=`<rect x="140" y="300" width="60" height="120" fill="#1a1412"/><rect x="140" y="300" width="20" height="120" fill="#e8743a" opacity=".5"/>`+glow(160,360,50,'#e8743a',.15);
 s+=person(170,420,2,'#24232a','#d6ad8a',{sash:'#8a3a22'})+`<rect x="162" y="340" width="17" height="5" fill="#141318"/>`;
 return svg(s)},
cit_office(){seed(271);let s=`<rect width="${W}" height="${H}" fill="#3a2e28"/>`;
 // Gate Ward Office: ledgers, Katrina's desk, a window onto the Citadel stair
 s+=`<rect x="60" y="40" width="840" height="380" fill="#8a7458"/><rect x="560" y="40" width="340" height="380" fill="#6e5c46"/>`;
 // shelves of ledgers
 for(let r=0;r<4;r++){s+=`<rect x="80" y="${80+r*70}" width="300" height="8" fill="#5a4030"/>`;for(let i=0;i<22;i++){const c=['#7a3a2a','#3a4a6a','#5a6a3a','#8a6a3a','#4a3a5a'][(i+r)%5];s+=`<rect x="${86+i*13}" y="${f(80+r*70-40-rnd()*10)}" width="11" height="${f(40+rnd()*10)}" fill="${c}"/>`}}
 // window onto the stair: star bastion walls in dusk
 s+=`<rect x="600" y="80" width="200" height="200" fill="#c7735a"/><rect x="600" y="80" width="200" height="80" fill="#5a4466"/><path d="M600 280 L640 200 L700 200 L700 160 L760 160 L760 120 L800 120 L800 280 Z" fill="#9a9488"/><path d="M640 200 L700 200 L700 280 L640 280 Z" fill="#7a7468"/><rect x="696" y="80" width="8" height="200" fill="#4a3a2c"/><rect x="600" y="176" width="200" height="8" fill="#4a3a2c"/>`;
 // floor and desk
 s+=`<path d="M0 540 L60 420 L900 420 L960 540 Z" fill="#5a4636"/>`;
 s+=`<path d="M380 470 L420 430 L760 430 L800 470 Z" fill="#7a5a3a"/><rect x="380" y="470" width="420" height="50" fill="#5a4028"/>`;
 // papers stacked neat, lamp, pen
 s+=`<rect x="460" y="436" width="60" height="22" fill="#efe6d2"/><rect x="530" y="438" width="50" height="18" fill="#e8dcc4"/><rect x="680" y="400" width="14" height="34" fill="#c99a45"/><rect x="674" y="390" width="26" height="14" fill="#f6c46a"/>`+glow(687,396,60,'#f6c46a',.18);
 // the brass ledger key hanging on a hook
 s+=`<rect x="420" y="300" width="3" height="30" fill="#3a2c22"/><circle cx="421" cy="336" r="6" fill="#d8a84a"/><rect x="419" y="340" width="4" height="12" fill="#d8a84a"/>`;
 s+=person(600,470,2.2,'#8a6f5a','#e0bc9c',{sash:'#6f7f4e'});
 return svg(s)},
cit_stair(){seed(281);let s=sky(['#2d2f4d','#5a4466','#c7735a','#c7735a']);
 // the Citadel stair inside the star bastion: switchback stair, Guard posts, the gate at top
 s+=`<path d="M0 0 L260 0 L320 540 L0 540 Z" fill="#9a9488"/><path d="M960 0 L700 0 L640 540 L960 540 Z" fill="#7a7468"/>`;
 for(let i=0;i<14;i++){const y=540-i*30,x0=320-i*6+(i%2?40:0),w=320+i*12-(i%2?40:0);s+=`<rect x="${f(x0)}" y="${y-30}" width="${f(w)}" height="30" fill="${i%2?'#b8b0a0':'#a8a090'}"/><rect x="${f(x0)}" y="${y-30}" width="${f(w)}" height="5" fill="#c8c0b0"/>`}
 s+=`<g transform="translate(480 120)"><path d="M-80 0 L-80 -60 Q0 -110 80 -60 L80 0 Z" fill="#6a6458"/><path d="M-60 0 L-60 -56 Q0 -96 60 -56 L60 0 Z" fill="#2a2228"/>${[-1,1].map(s2=>`<rect x="${s2*90-6}" y="-60" width="12" height="60" fill="#8a8478"/>`).join('')}</g>`;
 // wall lamps
 [[270,200],[690,200],[270,380],[690,380]].forEach(([x,y])=>s+=`<rect x="${x-5}" y="${y}" width="10" height="14" fill="#f6c46a"/>`+glow(x,y+6,30,'#f6c46a',.2));
 // Guards with brass whistles and blue-grey capes
 s+=person(380,470,2,'#5a5e6a','#cfa284')+`<path d="M392 420 L404 470 L388 470 Z" fill="#4f6078"/>`+person(600,350,1.6,'#5a5e6a','#cfa284');
 // banner of the Citadel (no lamp lore): sun and bastion star
 s+=`<rect x="150" y="80" width="70" height="160" fill="#4f6078"/><path d="M150 240 L185 220 L220 240 Z" fill="#9a9488"/><circle cx="185" cy="140" r="18" fill="#e2b34a"/>`;
 return svg(s)},
cit_muster(){seed(291);let s=sky(['#2d2f4d','#5a4466','#c7735a','#9a9488']);
 // star courtyard: pointed bastion walls, muster yard, Council Hall rising behind
 s+=`<g transform="translate(700 140)"><rect x="-120" y="-20" width="240" height="140" fill="#c2baa8"/><rect x="0" y="-20" width="120" height="140" fill="#9a9284"/><path d="M-130 -20 L0 -80 L130 -20 Z" fill="#4f6078"/>${[-80,-40,0,40,80].map(x=>`<rect x="${x-6}" y="20" width="12" height="20" fill="#f6c46a"/>`).join('')}</g>`;
 s+=`<path d="M0 260 L200 200 L480 250 L760 200 L960 260 L960 300 L0 300 Z" fill="#a8a090"/><path d="M480 250 L760 200 L960 260 L960 300 L480 300 Z" fill="#8a8478"/>`;
 s+=`<rect y="300" width="${W}" height="240" fill="#b8ae98"/>`;for(let i=0;i<8;i++)s+=`<rect y="${320+i*28}" width="${W}" height="2" fill="#a89e88"/>`;
 // ranks of Guards drilling
 for(let r=0;r<3;r++)for(let i=0;i<9;i++)s+=person(220+i*60+r*10,380+r*40,1.3+r*.15,'#5a5e6a','#cfa284');
 // Aldric on a step with the red cape
 s+=`<rect x="100" y="420" width="120" height="30" fill="#9a9284"/>`+person(160,420,2,'#8a8f98','#cfa284')+`<path d="M168 360 L182 420 L162 420 Z" fill="#9a2a22"/>`;
 return svg(s)},
reach_thriving(){return settlement('thriving')},reach_watched(){return settlement('watched')},reach_raided(){return settlement('raided')},reach_burned(){return settlement('burned')},reach_rebuilding(){return settlement('rebuilding')},reach_safe(){return settlement('safe')},
};
Object.assign(window.REGION_SCENES=window.REGION_SCENES||{},SCENES);
})();
