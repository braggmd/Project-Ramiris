// Set-dressing painter. Workshop toon: flat bands, no outlines. Metres * s px; origin ground centre.
function rng(s){return()=>{s=(s*16807)%2147483647;return s/2147483647}}
function G(c,x,y,r,col,a){c.save();c.globalCompositeOperation='lighter';const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,crgba('#ffffff',a*.9));g.addColorStop(.2,crgba(col,a*.8));g.addColorStop(1,crgba(col,0));c.fillStyle=g;c.fillRect(x-r,y-r,2*r,2*r);c.restore()}
const LAMPC='#ffc46b',CRYS='#e8c890';
function prop(c,X,Y,s,k,o={},lit=false){c.save();c.translate(X,Y);c.scale(s,s);const w=o.wood||'#7a5a3a',ir=o.iron||'#3a3640',st=o.stone||'#9a8e80';
 c.fillStyle='rgba(0,0,0,.2)';c.beginPath();c.ellipse(0,0,.5,.07,0,0,7);c.fill();
 const P={
 crate:()=>{box(c,-.4,-.7,.8,.7,w);c.fillStyle=cmix(w,AMB,.35);c.fillRect(-.4,-.7,.8,.06);c.fillRect(-.4,-.38,.8,.05);c.fillRect(-.4,-.06,.8,.06)},
 crates:()=>{box(c,-.75,-.6,.7,.6,w);box(c,.0,-.6,.7,.6,cmix(w,'#ffffff',.08));box(c,-.4,-1.15,.62,.55,w);c.fillStyle=cmix(w,AMB,.35);[[-.75,-.6,.7],[0,-.6,.7],[-.4,-1.15,.62]].forEach(([x,y,ww])=>{c.fillRect(x,y,ww,.05);c.fillRect(x,y+.27,ww,.04)})},
 barrel:()=>{c.fillStyle=w;c.beginPath();c.moveTo(-.3,0);c.quadraticCurveTo(-.4,-.45,-.3,-.9);c.lineTo(.3,-.9);c.quadraticCurveTo(.4,-.45,.3,0);c.fill();c.fillStyle=cmix(w,AMB,.28);c.fillRect(.12,-.9,.3,.9);c.fillStyle=ir;[-.82,-.45,-.1].forEach(y=>c.fillRect(-.36,y,.72,.05));if(o.water){c.fillStyle='#5a7a90';c.fillRect(-.27,-.92,.54,.04)}},
 sacks:()=>{[[-.3,0,'#c8b890'],[.25,0,'#b8a880'],[0,-.42,'#d8c8a0']].forEach(([x,y,col])=>{c.fillStyle=col;c.beginPath();c.ellipse(x,y-.22,.3,.24,0,0,7);c.fill();c.fillStyle=cmix(col,AMB,.25);c.beginPath();c.ellipse(x+.1,y-.2,.18,.22,0,0,7);c.fill();c.fillStyle=col;c.fillRect(x-.06,y-.5,.12,.1)})},
 bench:()=>{c.fillStyle=ir;c.fillRect(-.8,-.45,.06,.45);c.fillRect(.74,-.45,.06,.45);box(c,-.9,-.5,1.8,.08,w);box(c,-.9,-.95,1.8,.07,w);box(c,-.9,-.8,1.8,.07,w);c.fillStyle=ir;c.fillRect(-.82,-1,.04,.55);c.fillRect(.78,-1,.04,.55)},
 planter:()=>{box(c,-.5,-.5,1,.5,st);c.fillStyle=cmix(st,AMB,.4);c.fillRect(-.5,-.5,1,.05);foliage(c,0,-.5,1,'shrub',o.leaf||'#4a6a3a')},
 bollard:()=>{box(c,-.1,-.8,.2,.8,ir);c.fillStyle=cmix(ir,'#ffffff',.25);c.beginPath();c.arc(0,-.8,.12,Math.PI,0);c.fill()},
 lamppost:()=>{c.fillStyle=ir;c.fillRect(-.06,-3.6,.12,3.6);c.fillRect(-.15,-.3,.3,.3);c.fillRect(-.25,-3.62,.5,.06);c.fillRect(-.03,-3.95,.06,.33);c.fillStyle=lit?'#ffe0a0':'#8a7a5a';c.fillRect(-.16,-3.55,.32,.4);c.fillStyle=ir;c.fillRect(-.2,-3.15,.4,.05);c.beginPath();c.moveTo(-.22,-3.55);c.lineTo(0,-3.72);c.lineTo(.22,-3.55);c.fill();if(lit)G(c,0,-3.35,1.3,LAMPC,.6)},
 lampwall:()=>{c.fillStyle=ir;c.fillRect(-.04,-3.3,.08,.3);c.fillRect(0,-3.2,.55,.05);c.fillStyle=lit?'#ffe0a0':'#8a7a5a';c.fillRect(.4,-3.15,.26,.32);c.fillStyle=ir;c.fillRect(.37,-2.84,.32,.04);c.fillRect(.37,-3.18,.32,.04);if(lit)G(c,.53,-3.0,1.1,LAMPC,.55)},
 lamphang:()=>{c.strokeStyle=ir;c.lineWidth=.02;c.beginPath();c.moveTo(-1.5,-4.4);c.quadraticCurveTo(0,-4.0,1.5,-4.4);c.stroke();c.fillStyle=ir;c.fillRect(-.02,-4.2,.04,.3);c.fillStyle=lit?'#ffe0a0':'#8a7a5a';c.beginPath();c.moveTo(-.15,-3.9);c.lineTo(.15,-3.9);c.lineTo(.1,-3.55);c.lineTo(-.1,-3.55);c.fill();if(lit)G(c,0,-3.7,1.0,LAMPC,.5)},
 crystal:()=>{box(c,-.15,-2.7,.3,.5,st);c.fillStyle=lit?'#f4e0b0':'#a89a78';c.beginPath();c.moveTo(0,-2.95);c.lineTo(.1,-2.7);c.lineTo(0,-2.45);c.lineTo(-.1,-2.7);c.fill();if(lit)G(c,0,-2.7,.9,CRYS,.5)},
 grate:()=>{c.fillStyle=ir;c.beginPath();c.ellipse(0,-.03,.7,.12,0,0,7);c.fill();c.fillStyle=cmix(ir,'#000000',.4);for(let i=-3;i<=3;i++)c.fillRect(i*.17-.03,-.1,.06,.14);if(o.open){G(c,0,-.2,1.2,'#96C4FF',.35)}},
 bellpost:()=>{c.fillStyle=w;c.fillRect(-.06,-2.6,.12,2.6);c.fillRect(-.06,-2.6,.6,.08);c.fillStyle='#b8903a';c.beginPath();c.moveTo(.32,-2.48);c.quadraticCurveTo(.5,-2.5,.5,-2.15);c.lineTo(.56,-2.05);c.lineTo(.08,-2.05);c.lineTo(.14,-2.15);c.quadraticCurveTo(.14,-2.5,.32,-2.48);c.fill();c.fillStyle=cmix('#b8903a',AMB,.3);c.fillRect(.36,-2.45,.16,.4)},
 washing:()=>{c.strokeStyle='#c8b890';c.lineWidth=.015;c.beginPath();c.moveTo(-1.6,-3.6);c.quadraticCurveTo(0,-3.3,1.6,-3.6);c.stroke();['#d8ccb4','#6e2a26','#4a5a72','#e8dcc0','#8a7a62'].forEach((col,i)=>{const x=-1.2+i*.6,y=-3.55+Math.sin((i+.5)/5*Math.PI)*.25;c.fillStyle=col;c.fillRect(x-.16,y,.32,.45+(i%2)*.15);c.fillStyle=cmix(col,AMB,.25);c.fillRect(x+.06,y,.1,.45+(i%2)*.15)})},
 pipes:()=>{c.fillStyle='#6a5a4a';c.fillRect(-1.5,-2.6,3,.14);c.fillRect(1.1,-2.6,.14,2.6);c.fillStyle=cmix('#6a5a4a',AMB,.3);c.fillRect(-1.5,-2.52,3,.06);c.fillStyle=ir;[-1,-.2,.6].forEach(x=>c.fillRect(x,-2.65,.08,.24));c.fillStyle='#8a7a6a';c.beginPath();c.arc(1.17,-1.3,.16,0,7);c.fill()},
 chain:()=>{c.fillStyle=ir;c.fillRect(-.02,-5,.04,3.6);c.fillStyle='#6a6e78';c.beginPath();c.moveTo(-.04,-1.4);c.lineTo(.04,-1.4);c.lineTo(.04,-1.2);c.quadraticCurveTo(.25,-1.15,.2,-.95);c.lineTo(.12,-1);c.quadraticCurveTo(.12,-1.12,0,-1.15);c.lineTo(-.04,-1.2);c.fill()},
 notice:()=>{c.fillStyle=w;c.fillRect(-.04,-1.9,.08,1.9);box(c,-.45,-1.9,.9,.7,cmix(w,'#ffffff',.1));['#e8dcc0','#d8ccb4','#f0e6d0'].forEach((p,i)=>{c.fillStyle=p;c.fillRect(-.38+i*.27,-1.82+(i%2)*.08,.22,.3)})},
 books:()=>{['#5a2e3a','#2e3a6a','#4a5a3a','#8a6a3a','#6e2a26','#2e3a6a'].forEach((col,i)=>{box(c,-.3+(i%2)*.04,-.09-i*.09,.6-(i%3)*.06,.09,col)})},
 fishcrate:()=>{box(c,-.45,-.35,.9,.35,'#6a5a48');c.fillStyle='#d8eef4';c.fillRect(-.42,-.37,.84,.05);c.fillStyle='#8aa0a8';for(let i=0;i<4;i++){c.beginPath();c.ellipse(-.3+i*.2,-.4,.09,.04,.3,0,7);c.fill()}},
 hay:()=>{box(c,-.6,-.55,1.2,.55,'#c8b07a');c.fillStyle='#a8905a';c.fillRect(-.6,-.38,1.2,.03);c.fillRect(-.6,-.18,1.2,.03)},
 rail:()=>{c.fillStyle=ir;c.fillRect(-1.5,-1,3,.05);c.fillRect(-1.5,-.5,3,.04);for(let i=0;i<=6;i++)c.fillRect(-1.5+i*.5-.02,-1.05,.04,1.05)},
 pots:()=>{[[-.35,.32,'#a8603a'],[.1,.42,'#8a4a2a'],[.45,.26,'#b8704a']].forEach(([x,h,col])=>{c.fillStyle=col;c.beginPath();c.moveTo(x-.15,-h);c.lineTo(x+.15,-h);c.lineTo(x+.11,0);c.lineTo(x-.11,0);c.fill();foliage(c,x,-h,.45,'flowers',o.leaf||'#4a6a3a')})},
 standard:()=>{c.fillStyle=ir;c.fillRect(-.04,-3.4,.08,3.4);c.fillRect(-.04,-3.4,.75,.05);c.fillStyle=cmix(ir,'#000000',.1);c.fillRect(.08,-3.32,.6,1.1);c.fillStyle=o.col||'#6e2a26';c.fillRect(.12,-3.28,.52,1.02);c.fillStyle=cmix(o.col||'#6e2a26',AMB,.25);c.fillRect(.46,-3.28,.18,1.02);c.fillStyle=o.mark||'#d9a23a';c.beginPath();c.arc(.38,-2.82,.12,0,7);c.fill()},
 coalpile:()=>{c.fillStyle='#2a2828';c.beginPath();c.moveTo(-.7,0);c.quadraticCurveTo(-.3,-.6,0,-.65);c.quadraticCurveTo(.4,-.5,.7,0);c.fill();c.fillStyle='#4a4646';[[-.3,-.3],[.1,-.45],[.3,-.2]].forEach(([x,y])=>{c.beginPath();c.arc(x,y,.06,0,7);c.fill()})},
 crystalcrate:()=>{box(c,-.4,-.45,.8,.45,'#5a5048');c.fillStyle='#8aa4c4';[[-.2,-.45],[0,-.5],[.2,-.45]].forEach(([x,y])=>{c.beginPath();c.moveTo(x,y-.25);c.lineTo(x+.06,y);c.lineTo(x-.06,y);c.fill()});if(lit)G(c,0,-.6,.6,'#c8d8f0',.3)},
 brazier:()=>{c.fillStyle=ir;c.fillRect(-.03,-.9,.06,.9);c.fillRect(-.25,-.05,.5,.05);c.beginPath();c.moveTo(-.3,-1.2);c.lineTo(.3,-1.2);c.lineTo(.2,-.9);c.lineTo(-.2,-.9);c.fill();if(lit){c.fillStyle='#ff9a3a';c.beginPath();c.moveTo(-.2,-1.2);c.quadraticCurveTo(0,-1.7,.2,-1.2);c.fill();G(c,0,-1.3,1.2,'#ff8a3a',.5)}},
 shrine:()=>{box(c,-.35,-1.2,.7,1.2,st);c.fillStyle=cmix(st,AMB,.45);c.fillRect(-.22,-1.05,.44,.5);c.fillStyle=lit?'#f4e0b0':'#a89a78';c.beginPath();c.moveTo(0,-1.0);c.lineTo(.08,-.8);c.lineTo(0,-.6);c.lineTo(-.08,-.8);c.fill();if(lit)G(c,0,-.8,.8,CRYS,.45)},
 stall_down:()=>{c.save();c.rotate(-.25);box(c,-1,-.6,2,.6,'#a8875a');c.restore();c.fillStyle='#c8955a';c.beginPath();c.moveTo(-1.2,-.2);c.lineTo(.6,-1.5);c.lineTo(1.3,-1.1);c.lineTo(-.3,.05);c.fill();c.fillStyle='#e8dcc0';c.fillRect(.2,-1.1,.5,.1)},
 dropped:()=>{const cl=['#c84a2a','#d9a23a','#e8dcc0','#6a9a4a'];for(let i=0;i<9;i++){c.fillStyle=cl[i%4];c.beginPath();c.arc(-1+i*.25,-.05-(i%3)*.02,.05+(i%2)*.03,0,7);c.fill()}c.fillStyle='#8a4a2a';c.fillRect(.6,-.08,.4,.08)},
 };(P[k]||P.crate)();c.restore()}
// foliage (origin ground)
function foliage(c,X,Y,s,k,col){c.save();c.translate(X,Y);c.scale(s,s);const d=cmix(col,AMB,.3),l=cmix(col,'#ffffff',.12);
 const blob=(x,y,r,cc)=>{c.fillStyle=cc;c.beginPath();c.arc(x,y,r,0,7);c.fill()};
 if(k==='shrub'){blob(-.2,-.2,.25,col);blob(.18,-.22,.24,d);blob(0,-.38,.25,l)}
 else if(k==='flowers'){blob(0,-.15,.18,col);['#c84a2a','#e8dcc0','#d9a23a'].forEach((f,i)=>blob(-.1+i*.1,-.25-(i%2)*.05,.05,f))}
 else if(k==='tree'){c.fillStyle='#5a4432';c.fillRect(-.12,-2.2,.24,2.2);blob(-.6,-2.6,.8,d);blob(.55,-2.7,.75,d);blob(0,-3.2,.9,col);blob(-.2,-3.4,.55,l)}
 else if(k==='topiary'){c.fillStyle='#5a4432';c.fillRect(-.05,-.9,.1,.9);blob(0,-1.25,.42,col);c.fillStyle=l;c.beginPath();c.arc(-.1,-1.35,.25,0,7);c.fill()}
 else if(k==='grass'){c.fillStyle=col;for(let i=0;i<9;i++){const x=-.4+i*.1;c.beginPath();c.moveTo(x-.04,0);c.lineTo(x+(i%3-1)*.06,-.35-(i%4)*.08);c.lineTo(x+.04,0);c.fill()}}
 else if(k==='weeds'){c.fillStyle=col;for(let i=0;i<5;i++){c.beginPath();c.moveTo(-.2+i*.1,0);c.lineTo(-.25+i*.12,-.25);c.lineTo(-.15+i*.1,0);c.fill()}blob(.1,-.06,.08,d)}
 else if(k==='moss'){c.fillStyle=col;c.beginPath();c.ellipse(0,-.04,.5,.06,0,0,7);c.fill()}
 else if(k==='crop'){for(let i=0;i<5;i++){const x=-1+i*.5;c.fillStyle=col;c.fillRect(x-.02,-1,.04,1);blob(x,-1.05,.12,'#d9a23a');blob(x-.12,-.6,.1,d);blob(x+.12,-.45,.1,d)}}
 else if(k==='pine'){c.fillStyle='#4a3a2a';c.fillRect(-.1,-1,.2,1);[[0,1.6],[.4,1.25],[.8,.9]].forEach(([h,w],i)=>{c.fillStyle=i%2?d:col;c.beginPath();c.moveTo(-w,-1-h*2);c.lineTo(0,-3.4-h*.6);c.lineTo(w,-1-h*2);c.fill()})}
 else if(k==='reeds'){c.fillStyle=col;for(let i=0;i<7;i++){c.fillRect(-.35+i*.1,-1.1+(i%3)*.15,.03,1.1);c.fillStyle=i%2?'#8a6a3a':col;c.fillRect(-.36+i*.1,-1.15+(i%3)*.15,.05,.15);c.fillStyle=col}}
 else if(k==='giant'){c.fillStyle='#3a3048';c.fillRect(-.45,-5,.9,5);c.fillRect(-1,-.4,2,.4);blob(-1.4,-5.4,1.4,d);blob(1.3,-5.6,1.3,d);blob(0,-6.4,1.7,col);for(let i=0;i<4;i++)blob(-1.2+i*.8,-4.6,.07,'#3FE0B0')}
 else if(k==='snowpine'){c.fillStyle='#4a3a2a';c.fillRect(-.1,-.8,.2,.8);[[0,1.2],[.5,.9],[1,.6]].forEach(([h,w])=>{c.fillStyle=col;c.beginPath();c.moveTo(-w,-.8-h*2);c.lineTo(0,-2.8-h*.5);c.lineTo(w,-.8-h*2);c.fill();c.fillStyle='#eef4fa';c.beginPath();c.moveTo(-w*.6,-.8-h*2-.25);c.lineTo(0,-2.8-h*.5);c.lineTo(w*.4,-.8-h*2-.4);c.fill()})}
 else if(k==='coral'){['#e0806a','#d9a23a','#8a6ac8'].forEach((cc,i)=>{c.fillStyle=cc;c.fillRect(-.4+i*.35,-.8+(i%2)*.2,.08,.8-(i%2)*.2);blob(-.36+i*.35,-.82+(i%2)*.2,.12,cc)})}
 else if(k==='grassland'){c.fillStyle=col;for(let i=0;i<14;i++){const x=-1+i*.15;c.beginPath();c.moveTo(x-.04,0);c.quadraticCurveTo(x+.05,-.6,x+.15,-1.0-(i%3)*.15);c.lineTo(x+.04,0);c.fill()}}
 c.restore()}
// facade strip: buildings behind props
function facade(c,W,H,f,night){const g=c.createLinearGradient(0,0,0,H);if(night){g.addColorStop(0,'#10142a');g.addColorStop(1,'#2a3058')}else{g.addColorStop(0,'#33304a');g.addColorStop(.7,'#b8705a');g.addColorStop(1,'#e8a870')}c.fillStyle=g;c.fillRect(0,0,W,H);
 const base=H*.82;let x=0,i=0;while(x<W){const bw=W*(.16+((i*53)%7)*.02),bh=H*(.5+((i*37)%5)*.06);const wc=f.walls[i%f.walls.length];const wcol=night?cmix(wc,'#141830',.55):wc;
  c.fillStyle=wcol;c.fillRect(x,base-bh,bw-3,bh);c.fillStyle=cmix(wcol,AMB,.3);c.fillRect(x+bw*.78,base-bh,bw*.22-3,bh);c.fillStyle=night?cmix(f.trim,'#141830',.5):f.trim;c.fillRect(x,base-bh,bw-3,H*.025);c.fillRect(x,base-H*.2,bw-3,H*.015);
  if(f.roof){c.fillStyle=night?cmix(f.roof,'#141830',.5):f.roof;c.beginPath();c.moveTo(x-4,base-bh);c.lineTo(x+bw/2,base-bh-H*.07);c.lineTo(x+bw+1,base-bh);c.fill()}
  const rows=Math.floor(bh/(H*.16));for(let r=0;r<rows;r++)for(let k=0;k<2;k++){const wx=x+bw*(.18+k*.4),wy=base-bh+H*.06+r*H*.15;const litw=night?((i+r+k)%3!==0):false;c.fillStyle=litw?'#f0a868':cmix(wcol,'#141830',.5);c.fillRect(wx,wy,bw*.18,H*.08);if(litw)G(c,wx+bw*.09,wy+H*.04,H*.07,'#f0a868',.3)}
  c.fillStyle=cmix(wcol,'#000000',.35);c.fillRect(x+bw*.4,base-H*.15,bw*.18,H*.15);x+=bw;i++}
 c.fillStyle=night?cmix(f.ground,'#141830',.5):f.ground;c.fillRect(0,base,W,H-base);c.fillStyle='rgba(0,0,0,.12)';for(let k=0;k<5;k++)c.fillRect(0,base+k*k*2.5,W,1.5)}
// decal swatches (top-down)
function decal(c,x,y,w,h,k,col){c.save();c.beginPath();c.rect(x,y,w,h);c.clip();const r=rng((k.length*131)|0);
 const fill=(cc)=>{c.fillStyle=cc;c.fillRect(x,y,w,h)};
 if(k==='ring'){fill(col);c.strokeStyle='#b8a888';c.lineWidth=3;for(let i=1;i<6;i++){c.beginPath();c.arc(x-w*.3,y+h*1.3,i*w*.28,0,7);c.stroke()}c.lineWidth=1.5;for(let a=0;a<12;a++){c.beginPath();c.moveTo(x-w*.3,y+h*1.3);c.lineTo(x-w*.3+Math.cos(-a*.25)*w*2,y+h*1.3+Math.sin(-a*.25)*w*2);c.stroke()}}
 else if(k==='cobble'){fill(cmix(col,'#000000',.3));for(let j=0;j<h/14+1;j++)for(let i=0;i<w/16+1;i++){c.fillStyle=cmix(col,'#ffffff',r()*.15);c.beginPath();c.ellipse(x+i*16+(j%2)*8,y+j*14,7,6,0,0,7);c.fill()}}
 else if(k==='flag'){fill(cmix(col,'#000000',.25));for(let j=0;j<4;j++)for(let i=0;i<4;i++){c.fillStyle=cmix(col,'#ffffff',r()*.12);c.fillRect(x+i*w/4+(j%2)*w/8+2,y+j*h/4+2,w/4-4,h/4-4)}}
 else if(k==='brick'){fill(cmix(col,'#000000',.3));for(let j=0;j<h/10+1;j++)for(let i=0;i<w/24+1;i++){c.fillStyle=cmix(col,'#ffffff',r()*.12);c.fillRect(x+i*24+(j%2)*12+1,y+j*10+1,22,8)}}
 else if(k==='dirt'){fill(col);for(let i=0;i<60;i++){c.fillStyle=cmix(col,i%2?'#000000':'#ffffff',.15);c.fillRect(x+r()*w,y+r()*h,2+r()*3,2)}c.strokeStyle=cmix(col,'#000000',.2);c.lineWidth=3;c.beginPath();c.moveTo(x,y+h*.4);c.lineTo(x+w,y+h*.5);c.moveTo(x,y+h*.65);c.lineTo(x+w,y+h*.75);c.stroke()}
 else if(k==='plate'){fill(col);c.strokeStyle=cmix(col,'#000000',.35);c.lineWidth=2;for(let i=0;i<3;i++)c.strokeRect(x+i*w/3,y,w/3,h);c.fillStyle=cmix(col,'#ffffff',.25);for(let i=0;i<3;i++)for(let j=0;j<4;j++){c.beginPath();c.arc(x+i*w/3+5,y+5+j*h/4,1.6,0,7);c.fill()}}
 else if(k==='gravel'){fill(col);for(let i=0;i<120;i++){c.fillStyle=cmix(col,r()>.5?'#ffffff':'#000000',.2);c.beginPath();c.arc(x+r()*w,y+r()*h,1+r()*2,0,7);c.fill()}}
 else{fill(col);const base=col;
  if(k==='puddle'){c.fillStyle='rgba(90,120,150,.75)';c.beginPath();c.ellipse(x+w*.5,y+h*.55,w*.35,h*.22,.2,0,7);c.fill();c.fillStyle='rgba(255,196,107,.35)';c.fillRect(x+w*.4,y+h*.5,w*.15,2)}
  if(k==='soot'){const g=c.createRadialGradient(x+w/2,y+h/2,0,x+w/2,y+h/2,w*.5);g.addColorStop(0,'rgba(20,20,24,.7)');g.addColorStop(1,'rgba(20,20,24,0)');c.fillStyle=g;c.fillRect(x,y,w,h)}
  if(k==='oil'){c.fillStyle='rgba(30,26,30,.6)';c.beginPath();c.ellipse(x+w*.45,y+h*.5,w*.3,h*.18,0,0,7);c.fill();c.fillStyle='rgba(106,58,138,.25)';c.beginPath();c.ellipse(x+w*.5,y+h*.48,w*.12,h*.06,0,0,7);c.fill()}
  if(k==='straw'){c.strokeStyle='#d8c07a';c.lineWidth=1.5;for(let i=0;i<40;i++){const a=r()*7,sx=x+r()*w,sy=y+r()*h;c.beginPath();c.moveTo(sx,sy);c.lineTo(sx+Math.cos(a)*10,sy+Math.sin(a)*10);c.stroke()}}
  if(k==='petals'){['#e8dcc0','#c84a2a','#d9a23a','#e0806a'].forEach((cc,j)=>{c.fillStyle=cc;for(let i=0;i<14;i++){c.beginPath();c.ellipse(x+r()*w,y+r()*h,2.5,1.5,r()*3,0,7);c.fill()}})}
  if(k==='leaves'){['#8a5a2a','#a8733c','#6a4a2a'].forEach(cc=>{c.fillStyle=cc;for(let i=0;i<14;i++){c.beginPath();c.ellipse(x+r()*w,y+r()*h,4,2,r()*3,0,7);c.fill()}})}
  if(k==='chalk'){c.strokeStyle='rgba(240,236,228,.8)';c.lineWidth=2;for(let i=0;i<4;i++)c.strokeRect(x+w*.12+i*w*.19,y+h*.35,w*.17,h*.3);c.beginPath();c.arc(x+w*.85,y+h*.5,6,0,7);c.stroke()}
  if(k==='snow'){c.fillStyle='rgba(238,244,250,.85)';for(let i=0;i<6;i++){c.beginPath();c.ellipse(x+r()*w,y+r()*h,10+r()*14,5+r()*6,0,0,7);c.fill()}}
  if(k==='crack'){c.strokeStyle=cmix(base,'#000000',.5);c.lineWidth=1.5;c.beginPath();c.moveTo(x+w*.1,y+h*.2);c.lineTo(x+w*.4,y+h*.45);c.lineTo(x+w*.35,y+h*.7);c.moveTo(x+w*.4,y+h*.45);c.lineTo(x+w*.8,y+h*.55);c.stroke()}
  if(k==='mossd'){c.fillStyle='rgba(74,106,58,.7)';for(let i=0;i<8;i++){c.beginPath();c.ellipse(x+r()*w,y+r()*h,6+r()*8,3+r()*4,0,0,7);c.fill()}}
  if(k==='wax'){c.fillStyle='rgba(240,230,200,.8)';for(let i=0;i<10;i++){c.beginPath();c.arc(x+r()*w,y+r()*h,1.5+r()*2.5,0,7);c.fill()}}
  if(k==='glass'){c.fillStyle='rgba(200,220,240,.7)';for(let i=0;i<12;i++){const sx=x+r()*w,sy=y+r()*h;c.beginPath();c.moveTo(sx,sy);c.lineTo(sx+4,sy+1);c.lineTo(sx+1,sy+4);c.fill()}}}
 c.restore()}
