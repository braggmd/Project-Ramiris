// Lighting cards: one test scene (road, lamp post, tree, figure, city skyline) under each light preset.
(function(){
const W=480,H=270;let S=1;const rnd=()=>(S=(S*16807)%2147483647)/2147483647;const f=n=>n.toFixed(1);
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
window.LIGHTS=[
 {k:'dawn',n:'Dawn',g:'Morning, 6:00',sky:['#5a6a9a','#b89ab8','#f0b89a','#f6d8a8'],key:'#ffd8b0',amb:'#8a90b8',shadow:.32,sat:.85,lamp:0,sun:[120,150,20,'#fff0d0'],fog:['#f0d0c0',.15],elev:6,energy:.7,density:.012},
 {k:'day',n:'Midday',g:'Clear, 12:00',sky:['#5a9ad8','#7ab4e8','#a8d0f0','#cfe4f4'],key:'#fff8ec',amb:'#a8c0e0',shadow:.22,sat:1,lamp:0,sun:[380,40,18,'#fffaf0'],fog:['#d8e8f4',.05],elev:62,energy:1.1,density:.004},
 {k:'dusk',n:'Dusk (signature)',g:'The game\'s look, 18:30',sky:['#2d2f4d','#5a4466','#c7735a','#e0905a'],key:'#ffa868',amb:'#9fb0e0',shadow:.34,sat:1,lamp:1,sun:[90,170,24,'#ffd0a0'],fog:['#c87a6a',.12],elev:4,energy:.9,density:.01,sig:1},
 {k:'night',n:'Night, two moons',g:'22:00',sky:['#12142a','#1c1f3a','#262a48','#2e3252'],key:'#b8c8ff',amb:'#3a4070',shadow:.45,sat:.6,lamp:1,moons:1,fog:['#2a3050',.18],elev:-20,energy:.25,density:.016},
 {k:'rain',n:'Rain',g:'Overcast, any hour',sky:['#4a5060','#5a6070','#6a7080','#7a808a'],key:'#d0d8e0',amb:'#6a7488',shadow:.16,sat:.6,lamp:1,rain:1,fog:['#7a808a',.25],elev:30,energy:.45,density:.03},
 {k:'thunder',n:'Thunderstep storm',g:'Endless Reach',sky:['#1c1a2a','#2e2a44','#4a3e5e','#5a4e6a'],key:'#e8d0ff',amb:'#4a4268',shadow:.4,sat:.7,lamp:1,rain:1,bolt:1,fog:['#4a3e5e',.2],elev:20,energy:.5,density:.025},
 {k:'chime',n:'Chime Storm',g:'Whispering Groves',sky:['#2a3a3a','#3e5a4e','#6a8a6a','#8aa87a'],key:'#e0ffd0',amb:'#5a7a68',shadow:.3,sat:.85,lamp:0,sparks:'#b8ffb0',fog:['#8aa87a',.2],elev:20,energy:.6,density:.02},
 {k:'veil',n:'Veil Storm',g:'Verdant Veil',sky:['#1a1826','#2a2236','#3a2a44','#2a2232'],key:'#d8b0ff',amb:'#3a2a50',shadow:.42,sat:.75,lamp:1,sparks:'#c78aff',wind:1,fog:['#3a2a44',.25],elev:10,energy:.35,density:.03},
 {k:'snow',n:'Snow',g:'Ice range and Frostshatter',sky:['#6a7a98','#8a9ab8','#b8c4d8','#dfe4ee'],key:'#f0f4ff',amb:'#a8b4d0',shadow:.2,sat:.6,lamp:1,snow:1,ground:'#e8eef4',fog:['#dfe4ee',.3],elev:15,energy:.7,density:.03},
 {k:'heal',n:'Healing band',g:'The city and its edge',sky:['#2d2f4d','#5a4466','#c7735a','#e0905a'],key:'#ffb070',amb:'#a0b8d8',shadow:.3,sat:1.1,lamp:1,band:'heal',fog:['#d89870',.1],elev:4,energy:.95,density:.008},
 {k:'calc',n:'Calcification band',g:'Most of the regions',sky:['#3a3c50','#5a5466','#a07a6a','#b8987a'],key:'#f0d0b0',amb:'#8a90a8',shadow:.3,sat:.7,lamp:0,band:'calc',fog:['#a8988a',.16],elev:4,energy:.8,density:.014},
 {k:'rot',n:'Rotting edge',g:'Near the edge storm',sky:['#1c1a20','#2a2630','#3a3238','#2a2428'],key:'#c8b8c8',amb:'#2a2430',shadow:.5,sat:.3,lamp:0,band:'rot',fog:['#1a1418',.35],elev:4,energy:.4,density:.04},
 {k:'wall',n:'The Hem / White Wall',g:'The edge storm itself',sky:['#3a3e50','#7a8098','#c8ccd8','#e8ecf4'],key:'#ffffff',amb:'#c0c8dc',shadow:.15,sat:.4,lamp:0,wall:1,bolt:1,fog:['#eef0f6',.5],elev:10,energy:1.2,density:.08},
 {k:'stopped',n:'Stopped time',g:'Final fight, tier 2',sky:['#5a5a66','#6a6a74','#7a7a82','#8a8a90'],key:'#ffffff',amb:'#8a8a94',shadow:.25,sat:0,lamp:1,frozen:1,fog:['#8a8a90',.1],elev:4,energy:.9,density:.01},
];
const desat=(c,s)=>{const n=parseInt(c.slice(1),16);const r=n>>16,g=(n>>8)&255,b=n&255;const L=Math.round(r*.3+g*.59+b*.11);const m=x=>Math.round(L+(x-L)*s);return '#'+((1<<24)+(m(r)<<16)+(m(g)<<8)+m(b)).toString(16).slice(1)};
window.lightScene=function(L){S=77;const s0=L.sat;const D=c=>desat(c,s0);const tint=(c,t=.25)=>D(mix(c,L.key,t));
 const sky=L.sky;let s=`<rect width="${W}" height="${H}" fill="${sky[0]}"/><rect y="60" width="${W}" height="50" fill="${sky[1]}"/><rect y="110" width="${W}" height="36" fill="${sky[2]}"/><rect y="146" width="${W}" height="20" fill="${sky[3]}"/>`;
 if(L.sun&&L.elev>0)s+=`<circle cx="${L.sun[0]}" cy="${L.sun[1]}" r="${L.sun[2]}" fill="${L.sun[3]}"/>`;
 if(L.moons)s+=`<circle cx="380" cy="50" r="18" fill="#e6e3da"/><circle cx="420" cy="80" r="11" fill="#e3cc8e"/><circle cx="420" cy="80" r="15" fill="none" stroke="#e3cc8e" stroke-width="1.2" opacity=".6"/>`;
 if(L.wall)s+=`<rect x="300" y="0" width="180" height="${H}" fill="#f4f6fa" opacity=".6"/><rect x="340" y="0" width="140" height="${H}" fill="#ffffff" opacity=".5"/>`;
 // skyline
 const sk=L.band==='rot'?'#141016':D(mix('#3a2e40',sky[2],.3));
 s+=`<path d="M0 166 L0 140 L30 140 L30 126 L44 116 L58 126 L58 140 L100 140 L100 112 L110 100 L120 112 L120 140 L170 140 L170 128 L200 128 L200 150 L240 150 L240 120 L252 104 L264 120 L264 146 L300 146 L300 166 Z" fill="${sk}"/>`;
 if(L.lamp&&L.band!=='rot')for(let i=0;i<10;i++)s+=`<rect x="${f(10+rnd()*280)}" y="${f(120+rnd()*24)}" width="2.5" height="3" fill="#f6c46a"/>`;
 // ground and road
 let gr=L.ground||(L.band==='rot'?'#1a1418':L.band==='calc'?'#8a8a70':'#6a7a4a');gr=D(mix(gr,L.amb,.2));
 s+=`<rect y="166" width="${W}" height="${H-166}" fill="${gr}"/><path d="M180 ${H} L230 166 L260 166 L330 ${H} Z" fill="${D(mix(L.ground?'#d8dce4':'#b8a07a',L.amb,.2))}"/>`;
 if(L.band==='rot')s+=`<path d="M0 ${H} L0 200 Q120 186 240 206 Q360 220 480 196 L480 ${H} Z" fill="#0c0a0e"/>`;
 // shadow band across the ground from the key light (toon: one flat band)
 s+=`<path d="M300 ${H} L340 200 L480 200 L480 ${H} Z" fill="#000000" opacity="${L.shadow}"/>`;
 // tree
 const tc=L.band==='rot'||L.band==='calc'?(L.band==='rot'?'#3a343a':'#8a8478'):'#3e5a2e';
 s+=`<rect x="80" y="150" width="10" height="50" fill="${D('#4a3424')}"/><circle cx="85" cy="140" r="30" fill="${D(tc)}"/><path d="M85 110 A30 30 0 0 1 85 170 Z" fill="${D(mix(tc,'#000000',.25))}"/><circle cx="74" cy="130" r="12" fill="${tint(tc,.35)}"/>`;
 // lamp post
 s+=`<rect x="352" y="140" width="5" height="80" fill="${D('#2a2420')}"/><rect x="345" y="128" width="19" height="14" fill="${D('#2a2420')}"/><rect x="349" y="131" width="11" height="9" fill="${L.lamp?'#f6c46a':D('#5a5048')}"/>`;
 if(L.lamp)s+=`<circle cx="354" cy="136" r="26" fill="#f6c46a" opacity=".18"/><ellipse cx="354" cy="222" rx="40" ry="8" fill="#f6c46a" opacity=".16"/>`;
 // figure (the player) with three toon bands: lit, mid, shadow
 const cl='#5d5141',sk2='#d6ad8a';
 s+=`<g transform="translate(250 230)"><path d="M-9 0 L-7 -44 L7 -44 L9 0 Z" fill="${tint(cl)}"/><path d="M0 -44 L7 -44 L9 0 L1 0 Z" fill="${D(mix(cl,'#000000',L.shadow*.8))}"/><path d="M-9 0 L-7 -44 L-4 -44 L-6 0 Z" fill="${D(mix(cl,L.key,.45))}"/><circle cy="-52" r="8" fill="${tint(sk2,.2)}"/><path d="M0 -60 A8 8 0 0 1 0 -44 Z" fill="${D(mix(sk2,'#000000',L.shadow*.7))}"/><rect x="-10" y="-46" width="20" height="5" fill="${tint('#9a5b43')}"/></g>`;
 if(L.frozen)s=`<g style="filter:grayscale(1)">${s}</g>`+`<g transform="translate(250 230)"><path d="M-9 0 L-7 -44 L7 -44 L9 0 Z" fill="#5d5141"/><path d="M0 -44 L7 -44 L9 0 L1 0 Z" fill="#3e352b"/><circle cy="-52" r="8" fill="#d6ad8a"/><rect x="-10" y="-46" width="20" height="5" fill="#9a5b43"/></g><circle cx="262" cy="200" r="6" fill="#FFE296"/>`+Array.from({length:30},()=>`<rect x="${f(rnd()*W)}" y="${f(rnd()*H)}" width="2" height="6" fill="#d8dce4" opacity=".7"/>`).join('');
 // weather
 if(L.rain)for(let i=0;i<90;i++){const x=rnd()*W,y=rnd()*H;s+=`<path d="M${f(x)} ${f(y)} l-4 12" stroke="#c8d4e4" stroke-width="1.3" opacity=".55"/>`}
 if(L.snow)for(let i=0;i<70;i++)s+=`<circle cx="${f(rnd()*W)}" cy="${f(rnd()*H)}" r="${f(1+rnd()*2)}" fill="#ffffff" opacity=".85"/>`;
 if(L.sparks)for(let i=0;i<40;i++)s+=`<circle cx="${f(rnd()*W)}" cy="${f(rnd()*H)}" r="${f(1+rnd()*1.6)}" fill="${L.sparks}"/>`;
 if(L.wind)for(let i=0;i<14;i++){const y=20+rnd()*200,x=rnd()*W;s+=`<path d="M${f(x)} ${f(y)} q30 -6 60 0" stroke="#c78aff" stroke-width="1.5" fill="none" opacity=".4"/>`}
 if(L.bolt)s+=`<path d="M${L.wall?400:150} 0 L${L.wall?386:136} 50 L${L.wall?404:154} 48 L${L.wall?388:138} 110" stroke="#ffffff" stroke-width="3" fill="none"/>`;
 if(L.band==='calc')s+=`<g transform="translate(140 214)"><path d="M-7 0 L-5 -30 L5 -30 L7 0 Z" fill="#e9e5dc"/><circle cy="-36" r="6" fill="#e9e5dc"/></g>`;
 s+=`<rect width="${W}" height="${H}" fill="${L.fog[0]}" opacity="${L.fog[1]*.6}"/>`;
 return `<svg viewBox="0 0 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">${s}</svg>`};
})();
