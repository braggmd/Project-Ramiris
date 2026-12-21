// Menus and UI looks v1 (DRAFT). Follows Oriid's UI direction (2026-12-02): floaty, part of the world,
// readable, not a computer interface. Talk: style C floating line above the speaker, style B boxless lower third.
// Catalogs (shops, lists) get a catalog page. Everything is drawn in 1920x1080 space; the page scales it.
const UI={brass:'#c8a056',brassL:'#e8c88a',brassD:'#8a6a44',cream:'#f4ead4',creamD:'rgba(244,234,212,.62)',ink:'#2e2014',inkL:'#6a5238',red:'#9a2a1e',
 parch:['#efe2c4','#e6d4ae','#d8c296'],glass:'#120e16',teal:'#5ad0c0',gold:'#e8b850',moon:'#e8e4d8',fmoon:'#e8c870'};
const UF={cz:'"Cinzel",Georgia,serif',al:'"Alegreya Sans","Source Sans 3",sans-serif'};
function uR(s){return function(){s=(s*16807)%2147483647;return (s-1)/2147483646}}
function ua(h,a){h=h.replace('#','');const n=parseInt(h,16);return`rgba(${n>>16&255},${n>>8&255},${n&255},${a})`}
// text with a soft shadow so it holds over the world without a box
function ut(c,t,x,y,o={}){const s=o.s||26;c.font=(o.w||(o.cz?700:500))+' '+(o.it?'italic ':'')+s+'px '+(o.cz?UF.cz:UF.al);c.textAlign=o.al||'left';c.fillStyle=o.col||UI.cream;
 if(o.sh!==false&&!o.ink){c.shadowColor='rgba(8,6,12,.85)';c.shadowBlur=o.sb||10;c.shadowOffsetY=2}c.fillText(t,x,y);c.shadowBlur=0;c.shadowOffsetY=0;return c.measureText(t).width}
function uwrap(c,t,x,y,mw,lh,o={}){c.font=(o.w||500)+' '+(o.it?'italic ':'')+(o.s||22)+'px '+(o.cz?UF.cz:UF.al);let line='';const L=[];t.split(' ').forEach(w=>{const tt=line?line+' '+w:w;if(c.measureText(tt).width>mw&&line){L.push(line);line=w}else line=tt});if(line)L.push(line);L.forEach((l,i)=>ut(c,l,x,y+i*lh,o));return y+L.length*lh}
// soft haze: dark, feathered, no edge. The world stays visible round it.
function uHaze(c,x,y,w,h,a=.62){c.save();const cx=x+w/2,cy=y+h/2;c.translate(cx,cy);c.scale(w/2,h/2);const g=c.createRadialGradient(0,0,0,0,0,1);g.addColorStop(0,`rgba(12,9,16,${a})`);g.addColorStop(.62,`rgba(12,9,16,${a*.78})`);g.addColorStop(1,'rgba(12,9,16,0)');c.fillStyle=g;c.beginPath();c.arc(0,0,1,0,7);c.fill();c.restore()}
// brass hairline that fades at both ends, a small diamond in the middle
function uRule(c,x1,x2,y,a=1,dia=true){const g=c.createLinearGradient(x1,0,x2,0);g.addColorStop(0,ua(UI.brass,0));g.addColorStop(.18,ua(UI.brass,.85*a));g.addColorStop(.82,ua(UI.brass,.85*a));g.addColorStop(1,ua(UI.brass,0));c.fillStyle=g;c.fillRect(x1,y-1,x2-x1,2);if(dia)uDia(c,(x1+x2)/2,y,6,UI.brassL)}
function uDia(c,x,y,s,col,stroke){c.save();c.translate(x,y);c.rotate(Math.PI/4);if(stroke){c.strokeStyle=col;c.lineWidth=2;c.strokeRect(-s/1.4,-s/1.4,s*1.41,s*1.41)}else{c.fillStyle=col;c.fillRect(-s/1.4,-s/1.4,s*1.41,s*1.41)}c.restore()}
// selection: warm glow under the line plus a brass diamond, never a box
function uSel(c,x,y,w,on=1){c.save();c.globalCompositeOperation='lighter';c.translate(x+w*.3,y-8);c.scale(w*.75,30);const g=c.createRadialGradient(0,0,0,0,0,1);g.addColorStop(0,`rgba(232,184,80,${.26*on})`);g.addColorStop(.6,`rgba(232,184,80,${.1*on})`);g.addColorStop(1,'rgba(232,184,80,0)');c.fillStyle=g;c.beginPath();c.arc(0,0,1,0,7);c.fill();c.restore();uDia(c,x-22,y-9,7,UI.brassL)}
// option column (style C beside the player, style B side column)
function uOpts(c,x,y,list,sel,o={}){const lh=o.lh||44;list.forEach((t,i)=>{const on=i===sel;if(on)uSel(c,x,y+i*lh,o.w||300);ut(c,t,x,y+i*lh,{s:o.s||26,w:on?700:500,col:on?UI.cream:(o.dim||'rgba(244,234,212,.58)')})})}
// controller glyphs (PS layout, as canon). kinds: X O Sq Tri L1 R1 L2 R2 Dpad Dud Dlr Opt Touch R3 L3
function uBtn(c,x,y,r,k){c.save();c.lineWidth=r*.14;c.strokeStyle=UI.cream;c.fillStyle='rgba(18,14,22,.75)';
 if(/^[LR][123]$/.test(k)||k==='Opt'||k==='Touch'){const w=k==='Touch'?r*3:r*2.3;c.beginPath();const h=r*1.5;c.moveTo(x-w/2+h/2,y-h/2);c.arcTo(x+w/2,y-h/2,x+w/2,y+h/2,h/2);c.arcTo(x+w/2,y+h/2,x-w/2,y+h/2,h/2);c.arcTo(x-w/2,y+h/2,x-w/2,y-h/2,h/2);c.arcTo(x-w/2,y-h/2,x+w/2,y-h/2,h/2);c.fill();c.stroke();
  c.font='700 '+Math.round(r*.9)+'px '+UF.al;c.textAlign='center';c.fillStyle=UI.cream;c.fillText(k==='Touch'?'PAD':k==='Opt'?'≡':k,x,y+r*.32);c.restore();return}
 if(k[0]==='D'){const s=r*.5;c.fillStyle='rgba(244,234,212,.3)';c.fillRect(x-s/2,y-r,s,r*2);c.fillRect(x-r,y-s/2,r*2,s);c.fillStyle=UI.cream;if(k==='Dud'||k==='Dpad'){c.fillRect(x-s/2,y-r,s,r*.8);c.fillRect(x-s/2,y+r*.2,s,r*.8)}if(k==='Dlr'||k==='Dpad'){c.fillRect(x-r,y-s/2,r*.8,s);c.fillRect(x+r*.2,y-s/2,r*.8,s)}c.restore();return}
 c.beginPath();c.arc(x,y,r,0,7);c.fill();c.strokeStyle='rgba(244,234,212,.5)';c.lineWidth=r*.1;c.stroke();c.lineWidth=r*.16;
 const q=r*.45;if(k==='X'){c.strokeStyle='#9ab8e8';c.beginPath();c.moveTo(x-q,y-q);c.lineTo(x+q,y+q);c.moveTo(x+q,y-q);c.lineTo(x-q,y+q);c.stroke()}
 if(k==='O'){c.strokeStyle='#e8908a';c.beginPath();c.arc(x,y,q,0,7);c.stroke()}
 if(k==='Sq'){c.strokeStyle='#e0a8d0';c.strokeRect(x-q*.85,y-q*.85,q*1.7,q*1.7)}
 if(k==='Tri'){c.strokeStyle='#8ad8b8';c.beginPath();c.moveTo(x,y-q);c.lineTo(x+q,y+q*.75);c.lineTo(x-q,y+q*.75);c.closePath();c.stroke()}
 c.restore()}
// hint row along the bottom: [[btn,label],...]
function uHints(c,x,y,H,al='left'){let w=0;c.font='500 22px '+UF.al;H.forEach(h=>{w+=46+c.measureText(h[1]).width+34});let cx=al==='right'?x-w:al==='center'?x-w/2:x;H.forEach(h=>{const wide=/^[LR][123]$|Opt|Touch/.test(h[0]);uBtn(c,cx+(wide?22:16),y-8,16,h[0]);cx+=wide?50:40;cx+=ut(c,h[1],cx,y,{s:22,col:UI.creamD})+34})}
// parchment sheet with a deckled edge, slight tilt, soft drop shadow
function uParch(c,x,y,w,h,seed=3,rot=0){const r=uR(seed);c.save();c.translate(x+w/2,y+h/2);c.rotate(rot);c.translate(-w/2,-h/2);
 const P=[];const n=40;for(let i=0;i<n;i++)P.push([w*i/n,(r()-.5)*5]);for(let i=0;i<n;i++)P.push([w+(r()-.5)*5,h*i/n]);for(let i=0;i<n;i++)P.push([w-w*i/n,h+(r()-.5)*5]);for(let i=0;i<n;i++)P.push([(r()-.5)*5,h-h*i/n]);
 c.save();c.shadowColor='rgba(0,0,0,.55)';c.shadowBlur=40;c.shadowOffsetY=16;c.beginPath();P.forEach((p,i)=>i?c.lineTo(p[0],p[1]):c.moveTo(p[0],p[1]));c.closePath();const g=c.createLinearGradient(0,0,w*.3,h);g.addColorStop(0,UI.parch[0]);g.addColorStop(.6,UI.parch[1]);g.addColorStop(1,UI.parch[2]);c.fillStyle=g;c.fill();c.restore();
 c.save();c.clip();for(let i=0;i<7;i++){const sx=r()*w,sy=r()*h,sr=40+r()*120;const sg=c.createRadialGradient(sx,sy,0,sx,sy,sr);sg.addColorStop(0,'rgba(150,110,60,.10)');sg.addColorStop(1,'rgba(150,110,60,0)');c.fillStyle=sg;c.fillRect(sx-sr,sy-sr,sr*2,sr*2)}
 const eg=c.createRadialGradient(w/2,h/2,Math.min(w,h)*.35,w/2,h/2,Math.max(w,h)*.75);eg.addColorStop(0,'rgba(120,80,40,0)');eg.addColorStop(1,'rgba(120,80,40,.28)');c.fillStyle=eg;c.fillRect(0,0,w,h);c.restore();
 c.restore()}
// ink rule on parchment
function uInkRule(c,x1,x2,y,a=.6){c.strokeStyle=ua(UI.ink,a);c.lineWidth=1.5;c.beginPath();c.moveTo(x1,y);c.lineTo(x2,y);c.stroke()}
function uHatch(c,x,y,w,h,a=.25,gap=6){c.save();c.beginPath();c.rect(x,y,w,h);c.clip();c.strokeStyle=ua(UI.ink,a);c.lineWidth=1;for(let i=-h;i<w;i+=gap){c.beginPath();c.moveTo(x+i,y+h);c.lineTo(x+i+h,y);c.stroke()}c.restore()}
// smith grade pips +1..+5 (filled = done, ring = next, dash = past the quality ceiling)
function uPips(c,x,y,lv,cap,s=10,ink){for(let i=0;i<5;i++){const px=x+i*s*2.4;c.save();c.translate(px,y);c.rotate(Math.PI/4);const col=ink?UI.ink:UI.brassL;
 if(i<lv){c.fillStyle=col;c.fillRect(-s/2,-s/2,s,s)}else if(i<cap){c.strokeStyle=col;c.lineWidth=2;c.strokeRect(-s/2,-s/2,s,s)}else{c.strokeStyle=ink?ua(UI.ink,.25):'rgba(244,234,212,.2)';c.lineWidth=1.5;c.setLineDash([2,3]);c.strokeRect(-s/2,-s/2,s,s)}c.restore()}}
// Resonant slots: rings, filled with the crystal colour
function uSlots(c,x,y,n,fill=[],r=9,ink){for(let i=0;i<n;i++){const px=x+i*r*2.8;c.strokeStyle=ink?UI.ink:UI.brass;c.lineWidth=2;c.beginPath();c.arc(px,y,r,0,7);c.stroke();if(fill[i]){c.fillStyle=fill[i];c.beginPath();c.arc(px,y,r*.62,0,7);c.fill()}}}
// edge (sharpness) as a thin line that dulls from cream to grey
function uEdge(c,x,y,w,v,ink){c.fillStyle=ink?ua(UI.ink,.2):'rgba(244,234,212,.18)';c.fillRect(x,y-2,w,4);c.fillStyle=v>.5?(ink?UI.ink:UI.cream):'#c88a5a';c.fillRect(x,y-2,w*v,4)}

// ---- item icons. mode 'ink' = engraved catalog style; otherwise coloured on dark
function uItem(c,kind,x,y,s,mode,col){const ink=mode==='ink';const I=ink?UI.ink:null;c.save();c.translate(x,y);c.scale(s/100,s/100);c.lineJoin='round';c.lineCap='round';
 const F=(cc)=>{c.fillStyle=ink?UI.ink:cc;c.fill()},S=(cc,lw=4)=>{c.strokeStyle=ink?UI.ink:cc;c.lineWidth=lw;c.stroke()},H=()=>{if(ink){c.save();c.clip();c.strokeStyle='rgba(239,226,196,.55)';c.lineWidth=2;for(let i=-100;i<100;i+=7){c.beginPath();c.moveTo(i,-60);c.lineTo(i+60,60);c.stroke()}c.restore()}};
 const P=(pts)=>{c.beginPath();pts.forEach((p,i)=>i?c.lineTo(p[0],p[1]):c.moveTo(p[0],p[1]));c.closePath()};
 switch(kind){
 case'cleaver':P([[-38,30],[22,-38],[40,-44],[34,-24],[-28,40]]);F('#c8ccd6');H();c.fillStyle=ink?UI.ink:'#8a6a44';c.save();c.translate(-34,36);c.rotate(-.85);c.fillRect(-4,0,8,24);c.fillRect(-14,-3,28,6);c.restore();break;
 case'flechette':c.beginPath();c.moveTo(-36,36);c.lineTo(40,-40);S('#d8dce4',5);c.beginPath();c.arc(-28,28,10,0,7);S('#c8a056',3);c.beginPath();c.moveTo(-42,42);c.lineTo(-30,30);S('#5a3a24',6);break;
 case'needle':P([[-6,-40],[6,-40],[3,12],[-3,12]]);F('#d8dce4');H();c.fillStyle=ink?UI.ink:'#3a2a22';c.fillRect(-12,12,24,5);c.fillRect(-4,17,8,22);break;
 case'maul':c.fillStyle=ink?UI.ink:'#7a5a3a';c.save();c.rotate(.6);c.fillRect(-4,-30,8,74);P([[-24,-46],[24,-46],[24,-22],[-24,-22]]);F('#6a6e78');H();c.restore();break;
 case'helm':c.beginPath();c.arc(0,4,30,Math.PI,0);c.lineTo(34,10);c.lineTo(-34,10);c.closePath();F('#8a8e98');H();c.fillStyle=ink?'rgba(239,226,196,.9)':'#2a2430';c.fillRect(-18,-6,36,5);break;
 case'hat':c.beginPath();c.ellipse(0,12,40,9,0,0,7);F('#4a3a2e');c.beginPath();c.moveTo(-22,12);c.quadraticCurveTo(-24,-26,0,-28);c.quadraticCurveTo(24,-26,22,12);F('#5a4636');H();c.fillStyle=ink?'rgba(239,226,196,.9)':'#9a5b43';c.fillRect(-22,2,44,6);break;
 case'coat':P([[-18,-36],[18,-36],[34,-20],[30,38],[-30,38],[-34,-20]]);F('#655a48');H();c.strokeStyle=ink?'rgba(239,226,196,.9)':'#3e362c';c.lineWidth=3;c.beginPath();c.moveTo(0,-34);c.lineTo(0,38);c.moveTo(-18,-36);c.lineTo(0,-10);c.lineTo(18,-36);c.stroke();break;
 case'plate':P([[-22,-36],[22,-36],[34,-22],[28,30],[0,40],[-28,30],[-34,-22]]);F('#9aa0aa');H();c.strokeStyle=ink?'rgba(239,226,196,.9)':'#6a6e78';c.lineWidth=3;for(let i=0;i<3;i++){c.beginPath();c.moveTo(-26,i*14-8);c.quadraticCurveTo(0,i*14,26,i*14-8);c.stroke()}break;
 case'cloak':P([[-14,-38],[14,-38],[38,36],[0,30],[-38,36]]);F('#3a5a6a');H();c.fillStyle=ink?'rgba(239,226,196,.9)':'#c8a056';c.beginPath();c.arc(0,-34,5,0,7);c.fill();break;
 case'greaves':P([[-26,-36],[-8,-36],[-8,30],[-30,36]]);F('#6a5a48');P([[8,-36],[26,-36],[30,36],[8,30]]);F('#6a5a48');break;
 case'seal':c.beginPath();c.arc(0,0,30,0,7);F(col||'#c8a056');H();c.beginPath();c.arc(0,0,20,0,7);S(ink?'rgba(239,226,196,.9)':'#8a6a44',3);c.fillStyle=ink?'rgba(239,226,196,.9)':'#8a6a44';uDia(c,0,0,8,c.fillStyle);break;
 case'scarf':c.beginPath();c.moveTo(-30,-20);c.quadraticCurveTo(0,-4,30,-20);c.lineTo(30,-8);c.quadraticCurveTo(0,8,-30,-8);c.closePath();F(col||'#9a5b43');c.fillRect(8,-6,12,40);c.fillRect(-2,-4,10,36);break;
 case'crystal':P([[0,-40],[16,-12],[10,34],[-10,34],[-16,-12]]);F(col||'#E0442A');if(!ink){c.fillStyle='rgba(255,255,255,.45)';P([[0,-40],[6,-12],[0,30],[-6,-12]]);c.fill()}else H();break;
 case'vial':c.beginPath();c.moveTo(-8,-34);c.lineTo(8,-34);c.lineTo(8,-14);c.quadraticCurveTo(26,-4,24,16);c.quadraticCurveTo(22,38,0,38);c.quadraticCurveTo(-22,38,-24,16);c.quadraticCurveTo(-26,-4,-8,-14);c.closePath();F(col||'#7ad0c8');H();c.fillStyle=ink?UI.ink:'#8a6a44';c.fillRect(-10,-42,20,9);break;
 case'jar':c.beginPath();c.moveTo(-24,-20);c.lineTo(24,-20);c.lineTo(26,30);c.quadraticCurveTo(0,40,-26,30);c.closePath();F('#c8b890');H();c.fillStyle=ink?UI.ink:'#8a6a44';c.fillRect(-28,-30,56,10);break;
 case'bandage':c.beginPath();c.ellipse(0,0,30,22,0,0,7);F('#e8e0cc');H();c.beginPath();c.ellipse(0,0,12,9,0,0,7);c.fillStyle=ink?'rgba(239,226,196,.9)':'#c8b8a0';c.fill();c.fillStyle=ink?UI.ink:'#e8e0cc';c.fillRect(24,-4,22,10);break;
 case'torch':c.fillStyle=ink?UI.ink:'#7a5a3a';c.save();c.rotate(.4);c.fillRect(-5,-14,10,56);c.restore();c.beginPath();c.moveTo(-6,-24);c.quadraticCurveTo(-18,-44,0,-58);c.quadraticCurveTo(14,-40,8,-22);c.closePath();F('#ff8a2e');break;
 case'whetstone':c.save();c.rotate(-.3);c.beginPath();c.rect(-38,-10,76,20);F('#7a7e86');H();c.restore();break;
 case'ore':P([[-30,10],[-18,-22],[8,-28],[30,-6],[24,22],[-10,28]]);F('#6a5e58');H();if(!ink){c.fillStyle='#c8a056';c.fillRect(-6,-8,8,6);c.fillRect(10,4,6,5)}break;
 case'rocks':[[-14,8,14],[10,10,12],[0,-10,11]].forEach(p=>{c.beginPath();c.arc(p[0],p[1],p[2],0,7);F('#8a8478');});c.beginPath();c.moveTo(-26,4);c.quadraticCurveTo(0,26,24,4);S('#c8b890',3);break;
 case'map':c.beginPath();c.rect(-32,-24,64,48);F('#d8c8a0');H();c.strokeStyle=ink?'rgba(239,226,196,.9)':'#8a6a44';c.lineWidth=3;c.beginPath();c.moveTo(-20,10);c.quadraticCurveTo(-4,-14,18,4);c.stroke();break;
 case'lantern':c.fillStyle=ink?UI.ink:'#3a3430';c.fillRect(-16,-30,32,6);c.fillRect(-16,24,32,6);c.beginPath();c.rect(-12,-24,24,48);F('#ffd27a');H();c.beginPath();c.arc(0,-38,7,Math.PI,0);S('#3a3430',3);break;
 }
 c.restore()}

// ---- backgrounds (offscreen, so menus can blur them)
function uOff(w,h){const cv=document.createElement('canvas');cv.width=w;cv.height=h;return cv}
function uMoons(c,x,y,r,x2,y2){// the real moon, and the false moon: smaller, slightly yellow-gold
 const g=c.createRadialGradient(x,y,0,x,y,r*3);g.addColorStop(0,'rgba(232,228,216,.3)');g.addColorStop(1,'rgba(232,228,216,0)');c.fillStyle=g;c.fillRect(x-r*3,y-r*3,r*6,r*6);c.fillStyle=UI.moon;c.beginPath();c.arc(x,y,r,0,7);c.fill();c.fillStyle='rgba(180,176,168,.4)';c.beginPath();c.arc(x-r*.3,y-r*.2,r*.22,0,7);c.arc(x+r*.25,y+r*.3,r*.15,0,7);c.fill();
 const r2=r*.55,g2=c.createRadialGradient(x2,y2,0,x2,y2,r2*3);g2.addColorStop(0,'rgba(232,200,112,.35)');g2.addColorStop(1,'rgba(232,200,112,0)');c.fillStyle=g2;c.fillRect(x2-r2*3,y2-r2*3,r2*6,r2*6);c.fillStyle=UI.fmoon;c.beginPath();c.arc(x2,y2,r2,0,7);c.fill()}
function uSkyline(c,y,w,seed,col,win,hMax=260){const r=uR(seed);let x=-20;while(x<w){const bw=60+r()*120,bh=80+r()*hMax;c.fillStyle=col;c.fillRect(x,y-bh,bw,bh+400);if(r()<.4){c.beginPath();c.moveTo(x-6,y-bh);c.lineTo(x+bw/2,y-bh-30-r()*40);c.lineTo(x+bw+6,y-bh);c.fill()}if(r()<.25){c.fillRect(x+bw*.6,y-bh-50,12,50)}
  if(win)for(let wy=y-bh+20;wy<y-10;wy+=28)for(let wx=x+10;wx<x+bw-14;wx+=22)if(r()<.28){c.fillStyle=r()<.5?'#ffd27a':'#e8a050';c.fillRect(wx,wy,8,12);c.fillStyle=col}x+=bw+4}}
function uDusk(c,w,h,o={}){const g=c.createLinearGradient(0,0,0,h*.75);g.addColorStop(0,'#1e1c34');g.addColorStop(.45,'#4a3a5a');g.addColorStop(.8,'#c8785a');g.addColorStop(1,'#e8a868');c.fillStyle=g;c.fillRect(0,0,w,h);if(o.moons!==false)uMoons(c,o.mx||w*.78,o.my||h*.2,o.mr||46,o.fx||w*.88,o.fy||h*.32)}
// a dusk city street with people; 1920x1080
function bgStreet(seed=1,o={}){const cv=uOff(1920,1080),c=cv.getContext('2d');uDusk(c,1920,1080,o);uSkyline(c,700,1920,seed+5,'#3a3048',false,330);uSkyline(c,760,1920,seed,'#2a2236',true,240);
 const gg=c.createLinearGradient(0,760,0,1080);gg.addColorStop(0,'#4a3e46');gg.addColorStop(1,'#2a2228');c.fillStyle=gg;c.fillRect(0,760,1920,320);c.strokeStyle='rgba(255,210,122,.08)';c.lineWidth=2;for(let i=0;i<14;i++){c.beginPath();c.moveTo(0,780+i*22);c.lineTo(1920,780+i*22);c.stroke()}
 // street lamps
 [180,760,1340,1820].forEach(x=>{c.fillStyle='#1e1a22';c.fillRect(x-4,520,8,250);c.fillRect(x-24,520,48,8);const lg=c.createRadialGradient(x,540,0,x,540,140);lg.addColorStop(0,'rgba(255,210,122,.55)');lg.addColorStop(1,'rgba(255,210,122,0)');c.fillStyle=lg;c.fillRect(x-140,400,280,280);c.fillStyle='#ffd27a';c.fillRect(x-8,528,16,20)});
 if(o.stall)stall(c,o.stall[0],930,150,'awning',{wood:'#6a4a30',cloth:'#9a3a2a',gk:'jar',goods:['#c8b890','#7ad0c8','#e8e0cc','#8a6a44']});
 (o.people||[]).forEach(p=>drawPerson(c,p[0],p[1]||930,p[2]||140,p[3]));
 const vg=c.createRadialGradient(960,540,400,960,540,1150);vg.addColorStop(0,'rgba(0,0,0,0)');vg.addColorStop(1,'rgba(0,0,0,.5)');c.fillStyle=vg;c.fillRect(0,0,1920,1080);return cv}
function bgForge(){const cv=uOff(1920,1080),c=cv.getContext('2d');c.fillStyle='#1a1416';c.fillRect(0,0,1920,1080);
 const r=uR(9);for(let y=0;y<760;y+=48)for(let x=(y/48%2)*40;x<1920;x+=80){c.fillStyle=`rgba(${70+r()*30},${46+r()*16},${40+r()*10},1)`;c.fillRect(x+2,y+2,76,44)}c.fillStyle='rgba(14,10,12,.45)';c.fillRect(0,0,1920,760);
 // forge mouth
 const fx=1560,fy=640;c.fillStyle='#2a201c';c.fillRect(fx-200,fy-300,400,330);c.fillStyle='#0e0a0a';c.beginPath();c.arc(fx,fy-60,130,Math.PI,0);c.lineTo(fx+130,fy+20);c.lineTo(fx-130,fy+20);c.fill();
 const fg=c.createRadialGradient(fx,fy-20,0,fx,fy-20,520);fg.addColorStop(0,'rgba(255,170,70,.95)');fg.addColorStop(.25,'rgba(255,110,40,.45)');fg.addColorStop(1,'rgba(255,110,40,0)');c.fillStyle=fg;c.fillRect(fx-520,fy-540,1040,1040);
 c.fillStyle='#ffd27a';c.beginPath();c.ellipse(fx,fy+4,100,24,0,0,7);c.fill();
 const gg=c.createLinearGradient(0,760,0,1080);gg.addColorStop(0,'#3a2c26');gg.addColorStop(1,'#1a1414');c.fillStyle=gg;c.fillRect(0,760,1920,320);
 // anvil
 c.fillStyle='#3a3a40';c.fillRect(840,800,120,130);c.beginPath();c.moveTo(780,760);c.lineTo(1040,760);c.lineTo(990,800);c.lineTo(800,800);c.fill();c.fillStyle='#5a5a62';c.fillRect(790,750,250,14);
 drawPerson(c,1200,930,150,{pose:'idle',body:'A',build:1.2,garment:'apron',c1:'#4a3e34',c2:'#2a2420',hair:'short',hairC:'#3a2a20',skin:'#b07a58',age:'middle'});
 const vg=c.createRadialGradient(960,540,400,960,540,1150);vg.addColorStop(0,'rgba(0,0,0,0)');vg.addColorStop(1,'rgba(0,0,0,.55)');c.fillStyle=vg;c.fillRect(0,0,1920,1080);return cv}
function uBlit(c,cv,blur=0,dim=0){c.save();if(blur)c.filter=`blur(${blur}px)`;c.drawImage(cv,0,0,1920,1080);c.restore();if(dim){c.fillStyle=`rgba(10,8,14,${dim})`;c.fillRect(0,0,1920,1080)}}
// style C floating line over a speaker
function uFloat(c,x,y,name,line,o={}){uHaze(c,x-300,y-74,600,128,.5);ut(c,name,x,y-26,{cz:true,s:20,al:'center',col:UI.brassL});ut(c,line,x,y+12,{s:o.s||28,al:'center'})}
// a two-hand roundel for menus (weapon or crystal magazine)
function uHand(c,x,y,r,h){c.save();c.fillStyle='rgba(18,14,22,.8)';c.beginPath();c.arc(x,y,r,0,7);c.fill();c.strokeStyle=UI.brass;c.lineWidth=3;c.stroke();
 if(h.weapon){uItem(c,h.weapon,x,y,r*1.3)}else if(h.p){const P=HU.PW[h.p];const g=c.createRadialGradient(x,y,0,x,y,r*1.6);g.addColorStop(0,ua(P[1],.45));g.addColorStop(1,ua(P[1],0));c.save();c.globalCompositeOperation='lighter';c.fillStyle=g;c.fillRect(x-r*1.6,y-r*1.6,r*3.2,r*3.2);c.restore();uItem(c,'crystal',x,y,r*1.2,null,P[1]);
  for(let i=0;i<5;i++){const a=-Math.PI*.75+i*Math.PI*.375;c.fillStyle=i<(h.ch==null?5:h.ch)?P[2]:'rgba(244,234,212,.18)';c.beginPath();c.arc(x+Math.cos(a)*r*1.18,y+Math.sin(a)*r*1.18,4,0,7);c.fill()}}
 else{c.setLineDash([5,6]);c.strokeStyle='rgba(244,234,212,.3)';c.beginPath();c.arc(x,y,r*.6,0,7);c.stroke()}c.restore()}
