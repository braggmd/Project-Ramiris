// Thrum labyrinth (Ironroot Cathedral) environment kit v1 (DRAFT). A small inverted world of ringing iron-barked trees; the horizon curves up overhead.
// Needs dress.js (rng, G), hoarfrost_kit.js (bands, hfa, voltArc, wardRing1). Toon bands, no outlines.
const TH={sh1:'#14201c',sh2:'#1e302a',sh3:'#2e4438',bark:'#5a5a62',barkL:'#7a7a84',barkD:'#3a3a42',rust:'#8a5a3a',moss:'#6a8a4a',mossL:'#8aaa5e',mossD:'#3e5a32',shaft:'#f0e0b0',bronze:'#b8903a',bronzeL:'#e0b860',wood:'#6a4a32',woodL:'#8a6a48',thrum:'#3FE0B0',thrumL:'#b8ffe8',pyre:'#E0442A',volt:'#C77DFF',frost:'#96C4FF',gold:'#e8b850'};
function cathedral(c,x,y,w,h,seed=1){bands(c,x,y,w,h,[TH.sh3,TH.sh2,TH.sh1]);// far side of the world hangs overhead: inverted tree tops
 const R=rng(seed);c.save();c.beginPath();c.rect(x,y,w,h);c.clip();c.fillStyle=hfa(TH.mossD,.6);for(let i=0;i<22;i++){const tx=x+R()*w;c.beginPath();c.moveTo(tx-30,y);c.lineTo(tx,y+h*(.08+R()*.1));c.lineTo(tx+30,y);c.fill()}
 c.globalCompositeOperation='lighter';for(let i=0;i<5;i++){const sx=x+R()*w,g=c.createLinearGradient(sx,y,sx+80,y+h);g.addColorStop(0,hfa(TH.shaft,.28));g.addColorStop(1,hfa(TH.shaft,0));c.fillStyle=g;c.beginPath();c.moveTo(sx,y);c.lineTo(sx+40,y);c.lineTo(sx+180,y+h);c.lineTo(sx+90,y+h);c.fill()}c.restore()}
function mossFloor(c,x,y,w,h,seed=2){bands(c,x,y,w,h,[TH.mossL,TH.moss,TH.mossD]);const R=rng(seed);c.fillStyle=hfa(TH.mossD,.7);for(let i=0;i<w/30;i++){c.beginPath();c.ellipse(x+R()*w,y+6+R()*h*.5,8+R()*16,3,0,0,7);c.fill()}}
function ironTree(c,x,y,k,h=25,seed=3,o={}){// iron-barked trunk with root flare; o.ring 0..1 shows sound rings; o.lean -1..1
 const R=rng(seed),w=k*(2.2+R()*1.0);c.save();c.translate(x,y);if(o.lean)c.rotate(o.lean*.18);
 c.fillStyle=TH.barkD;c.beginPath();c.moveTo(-w*1.8,0);c.quadraticCurveTo(-w*.6,-k*.4,-w*.5,-k*2);c.lineTo(-w*.42,-h*k);c.lineTo(w*.42,-h*k);c.lineTo(w*.5,-k*2);c.quadraticCurveTo(w*.6,-k*.4,w*1.8,0);c.fill();
 c.fillStyle=TH.bark;c.beginPath();c.moveTo(-w*1.2,0);c.quadraticCurveTo(-w*.45,-k*.4,-w*.38,-k*2);c.lineTo(-w*.3,-h*k);c.lineTo(w*.05,-h*k);c.lineTo(w*.08,0);c.fill();
 c.fillStyle=TH.barkL;for(let i=0;i<h/1.5;i++){c.fillRect(-w*.3+R()*w*.3,-k*(1+i*1.5+R()),w*.12,k*.08)}c.fillStyle=hfa(TH.rust,.7);for(let i=0;i<h/2.5;i++)c.fillRect(-w*.2+R()*w*.5,-k*(1+R()*h*.9),w*.18,k*.25);
 c.fillStyle=TH.moss;c.beginPath();c.ellipse(-w*.9,-k*.2,w*.6,k*.25,0,0,7);c.fill();
 if(o.split){c.fillStyle=TH.sh1;c.beginPath();c.moveTo(-w*.08,-k*1.5);c.lineTo(w*.08,-h*k*.7);c.lineTo(-w*.04,-h*k);c.lineTo(-w*.2,-h*k*.6);c.fill();c.save();c.globalCompositeOperation='lighter';G(c,0,-h*k*.4,w,TH.thrum,.3);c.restore()}
 c.restore();if(o.ring)ringRings(c,x,y-h*k*.35,k*2,o.ring)}
function ringRings(c,x,y,r,a=1,col=TH.thrum){c.save();c.globalCompositeOperation='lighter';for(let i=0;i<3;i++){c.strokeStyle=hfa(col,(.8-i*.22)*a);c.lineWidth=4-i;c.beginPath();c.ellipse(x,y,r*(1+i*.6),r*(1+i*.6)*.45,0,0,7);c.stroke()}c.restore()}
function pathRings(c,x,y,w,k,a=1){c.save();c.globalCompositeOperation='lighter';for(let i=0;i<6;i++){c.strokeStyle=hfa(TH.thrum,.75*a);c.lineWidth=3;c.beginPath();c.ellipse(x+i*w/6+w/12,y,k*.5,k*.14,0,0,7);c.stroke()}G(c,x+w/2,y,w*.5,TH.thrum,.18*a);c.restore()}
function livingDoor(c,x,y,k,ask='item',state='asks'){// door of living wood with a bowl; ask: item|power|health; state: asks|given|open
 const w=k*3,h=k*4.4;ironTree(c,x-w*.75,y,k*.9,6,40);ironTree(c,x+w*.75,y,k*.9,6,41);c.fillStyle=TH.wood;c.beginPath();c.moveTo(x-w/2,y);c.lineTo(x-w/2,y-h+w/2);c.arc(x,y-h+w/2,w/2,Math.PI,0);c.lineTo(x+w/2,y);c.fill();
 if(state==='open'){c.fillStyle=TH.sh1;c.beginPath();c.moveTo(x-w*.4,y);c.lineTo(x-w*.4,y-h+w/2);c.arc(x,y-h+w/2,w*.4,Math.PI,0);c.lineTo(x+w*.4,y);c.fill();c.save();c.globalCompositeOperation='lighter';G(c,x,y-h*.4,w*.5,TH.shaft,.35);c.restore();return}
 c.strokeStyle=TH.woodL;c.lineWidth=k*.12;for(let i=0;i<5;i++){c.beginPath();c.moveTo(x-w*.4+i*w*.2,y);c.quadraticCurveTo(x-w*.35+i*w*.2,y-h*.5,x-w*.2+i*w*.1,y-h+k*.4);c.stroke()}
 c.fillStyle=TH.bronze;c.beginPath();c.ellipse(x,y-h*.42,k*.5,k*.16,0,0,Math.PI);c.fill();c.fillStyle=TH.bronzeL;c.fillRect(x-k*.5,y-h*.42-k*.04,k,k*.06);
 const glyph=ask==='item'?TH.bronzeL:ask==='power'?TH.thrum:'#e06a6a';c.save();c.globalCompositeOperation='lighter';G(c,x,y-h*.62,k*(state==='given'?1.2:.6),glyph,state==='given'?.8:.5);c.restore();
 c.fillStyle=glyph;if(ask==='item'){c.fillRect(x-k*.15,y-h*.68,k*.3,k*.22)}else if(ask==='power'){c.beginPath();c.arc(x,y-h*.62,k*.16,0,7);c.fill()}else{c.beginPath();c.moveTo(x,y-h*.55);c.bezierCurveTo(x-k*.3,y-h*.62,x-k*.15,y-h*.72,x,y-h*.64);c.bezierCurveTo(x+k*.15,y-h*.72,x+k*.3,y-h*.62,x,y-h*.55);c.fill()}
 if(state==='given'){c.fillStyle=glyph;c.beginPath();c.arc(x,y-h*.44,k*.12,0,7);c.fill()}}
function rootWall(c,x,y,k,state='solid'){// solid | humming | burning | blasted | open
 const w=k*6,h=k*5;c.save();c.strokeLinecap='round';for(let i=0;i<14;i++){c.strokeStyle=i%2?TH.barkD:TH.bark;c.lineWidth=k*.4;c.beginPath();c.moveTo(x-w/2+i*w/13,y);c.bezierCurveTo(x-w/2+i*w/13+k,y-h*.4,x-w/2+i*w/13-k,y-h*.7,x-w/2+i*w/13+k*.4,y-h);c.stroke()}c.restore();
 const hx=x,hy=y-h*.4;if(state==='humming')ringRings(c,hx,hy,k*.9,1);
 if(state==='burning'){c.save();c.globalCompositeOperation='lighter';G(c,hx,hy,k*2,TH.pyre,.8);G(c,hx,hy,k,'#FF7A2E',.8);c.restore()}
 if(state==='blasted'){voltArc(c,[[hx-k*1.4,hy-k],[hx,hy],[hx+k*1.4,hy+k*.4]],70,1);c.save();c.globalCompositeOperation='lighter';G(c,hx,hy,k*2,TH.volt,.6);c.restore()}
 if(state==='open'){c.fillStyle=TH.sh1;c.beginPath();c.ellipse(hx,hy+k*.4,k*1.3,k*1.6,0,0,7);c.fill();c.fillStyle=TH.barkD;for(let i=0;i<6;i++)c.fillRect(hx-k*1.6+i*k*.6,y-k*.2,k*.4,k*.2)}}
function bell(c,x,y,k,swing=0,ring=0){c.save();c.translate(x,y);c.rotate(swing);c.strokeStyle=TH.barkD;c.lineWidth=k*.08;c.beginPath();c.moveTo(0,0);c.lineTo(0,k*.3);c.stroke();c.fillStyle=TH.bronze;c.beginPath();c.moveTo(-k*.15,k*.3);c.quadraticCurveTo(-k*.25,k*.7,-k*.45,k*1.0);c.lineTo(k*.45,k*1.0);c.quadraticCurveTo(k*.25,k*.7,k*.15,k*.3);c.fill();c.fillStyle=TH.bronzeL;c.fillRect(-k*.12,k*.32,k*.08,k*.6);c.restore();if(ring)ringRings(c,x,y+k*.7,k*.8,ring)}
function fungus(c,x,y,k,state='whole'){if(state==='shattered'){c.fillStyle='#d8c8a0';for(let i=0;i<6;i++)c.fillRect(x-k*.5+i*k*.18,y-4-(i%2)*4,k*.12,5);c.save();c.globalCompositeOperation='lighter';G(c,x,y-k*.4,k*.8,TH.thrumL,.4);c.restore();return}
 c.fillStyle=TH.bark;c.fillRect(x-k*.2,y-k*1.4,k*.4,k*1.4);[0,1,2].forEach(i=>{if(state==='cracked'&&i===1)return;c.fillStyle='#d8c8a0';c.beginPath();c.ellipse(x+(i%2?k*.35:-k*.35),y-k*(.4+i*.4),k*.4,k*.12,0,Math.PI,0);c.fill()})}
function deadLog(c,x,y,k,state='whole'){if(state==='shattered'){for(let i=0;i<6;i++){c.fillStyle=i%2?TH.wood:TH.woodL;c.fillRect(x-k*1.2+i*k*.4,y-k*.2-(i%2)*6,k*.35,k*.2)}return}
 c.fillStyle=TH.wood;c.beginPath();c.ellipse(x,y-k*.35,k*1.3,k*.35,0,0,7);c.fill();c.fillStyle=TH.woodL;c.beginPath();c.ellipse(x+k*1.2,y-k*.35,k*.15,k*.33,0,0,7);c.fill();if(state==='cracked'){c.strokeStyle=TH.sh1;c.lineWidth=3;c.beginPath();c.moveTo(x-k*.3,y-k*.68);c.lineTo(x,y-k*.3);c.lineTo(x+k*.2,y-k*.05);c.stroke()}}
