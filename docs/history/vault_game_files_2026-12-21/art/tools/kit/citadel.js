// The Citadel v2 (DRAFT): a very large castle on a raised hill west of the city, a bit over the Lumen Ring,
// pale Inheritance stone, library and event halls; its front (city-facing, east) half was never built.
// [Oriid Direct - 06:57 - 12/02/2026], canon fix 12/03 (star bastion superseded). Drawn in 1920x1080 space.
const CT={st:'#e2d8c4',stM:'#c4b8a0',stD:'#968a74',stDD:'#6e6454',roof:'#4e5a6e',roofD:'#36404e',roofL:'#6a7890',glass:'#ffd27a',hill:['#6a7a4a','#566640','#424e34'],rock:['#8a8070','#6a6254','#4e483e'],guard:'#2a4a7a',gold:'#b8903a'};
function ctR(s){return function(){s=(s*16807)%2147483647;return (s-1)/2147483646}}
function ctMix(a,b,t){const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const r=(A>>16)+((B>>16)-(A>>16))*t,g=(A>>8&255)+((B>>8&255)-(A>>8&255))*t,bl=(A&255)+((B&255)-(A&255))*t;return'#'+((1<<24)+(Math.round(r)<<16)+(Math.round(g)<<8)+Math.round(bl)).toString(16).slice(1)}
// light: tint toward the sky colour (night = blue, dusk = warm)
function ctTint(col,tod){return tod==='night'?ctMix(col,'#2a3450',.55):tod==='dusk'?ctMix(col,'#c08070',.18):col}
// a tower with a conical slate roof; lit windows; s = px per m
function ctTower(c,x,y,w,h,s,tod,o={}){const L=ctTint(CT.st,tod),M=ctTint(CT.stM,tod),D=ctTint(CT.stD,tod);
 c.fillStyle=M;c.fillRect(x-w/2,y-h,w,h);c.fillStyle=L;c.fillRect(x-w/2,y-h,w*.45,h);c.fillStyle=D;c.fillRect(x+w*.3,y-h,w*.2,h);
 // string course and machicolation
 c.fillStyle=D;c.fillRect(x-w/2-2,y-h+6,w+4,4);if(!o.noCrenel){for(let i=0;i<5;i++)c.fillRect(x-w/2+i*w/5,y-h-8,w/10,8)}
 if(o.roof!==false){const rh=o.rh||w*1.3,ov=w*.12;c.fillStyle=ctTint(CT.roof,tod);c.beginPath();c.moveTo(x-w/2-ov,y-h);c.lineTo(x,y-h-rh);c.lineTo(x+w/2+ov,y-h);c.fill();c.fillStyle=ctTint(CT.roofL,tod);c.beginPath();c.moveTo(x-w/2-ov,y-h);c.lineTo(x,y-h-rh);c.lineTo(x-w*.1,y-h);c.fill();c.fillStyle=CT.gold;c.fillRect(x-1.5,y-h-rh-10,3,12)}
 const r=ctR(Math.round(x*7+h));for(let wy=y-h+30;wy<y-20;wy+=Math.max(26,s*3.2)){if(r()<.75){const lit=tod!=='day'&&r()<.7;c.fillStyle=lit?CT.glass:ctTint('#2a2a34',tod);c.beginPath();const ww=Math.max(4,w*.12);c.moveTo(x-ww/2,wy+ww*2);c.lineTo(x-ww/2,wy+ww*.5);c.arc(x,wy+ww*.5,ww/2,Math.PI,0);c.lineTo(x+ww/2,wy+ww*2);c.fill();if(lit){c.save();c.globalCompositeOperation='lighter';const g=c.createRadialGradient(x,wy+ww,0,x,wy+ww,ww*3);g.addColorStop(0,'rgba(255,210,122,.35)');g.addColorStop(1,'rgba(255,210,122,0)');c.fillStyle=g;c.fillRect(x-ww*3,wy-ww*2,ww*6,ww*6);c.restore()}}}}
// a hall block with a pitched roof and tall windows (library: very tall arched windows)
function ctHall(c,x,y,w,h,tod,o={}){const L=ctTint(CT.st,tod),M=ctTint(CT.stM,tod),D=ctTint(CT.stD,tod);c.fillStyle=M;c.fillRect(x,y-h,w,h);c.fillStyle=L;c.fillRect(x,y-h,w,h*.12);
 const rh=o.rh||h*.45;c.fillStyle=ctTint(CT.roof,tod);c.beginPath();c.moveTo(x-6,y-h);c.lineTo(x+w*.08,y-h-rh);c.lineTo(x+w*.92,y-h-rh);c.lineTo(x+w+6,y-h);c.fill();c.fillStyle=ctTint(CT.roofL,tod);c.fillRect(x+w*.08,y-h-rh,w*.84,rh*.18);
 const n=o.n||Math.max(3,Math.floor(w/40)),ww=w/n*.38,wh=o.lib?h*.62:h*.34,r=ctR(Math.round(x+w));for(let i=0;i<n;i++){const wx=x+(i+.5)*w/n,wy=y-h*(o.lib?.82:.6);const lit=tod!=='day'&&r()<.8;c.fillStyle=lit?CT.glass:ctTint('#2e2e38',tod);c.beginPath();c.moveTo(wx-ww/2,wy+wh);c.lineTo(wx-ww/2,wy+ww/2);c.arc(wx,wy+ww/2,ww/2,Math.PI,0);c.lineTo(wx+ww/2,wy+wh);c.fill();if(o.lib&&lit){c.strokeStyle=ctTint(CT.stD,tod);c.lineWidth=1.5;c.beginPath();c.moveTo(wx,wy);c.lineTo(wx,wy+wh);c.moveTo(wx-ww/2,wy+wh*.45);c.lineTo(wx+ww/2,wy+wh*.45);c.stroke()}}
 c.fillStyle=D;c.fillRect(x,y-8,w,8);for(let i=0;i<n+1;i++)c.fillRect(x+i*w/n-3,y-h,6,h)}
// a curtain wall with crenels
function ctWall(c,x,y,w,h,tod,o={}){c.fillStyle=ctTint(CT.stM,tod);c.fillRect(x,y-h,w,h);c.fillStyle=ctTint(CT.stD,tod);c.fillRect(x,y-h,w,5);for(let i=0;i<w;i+=16)c.fillRect(x+i,y-h-8,9,8);c.fillStyle=ctTint(CT.stDD,tod);c.fillRect(x,y-4,w,4)}
// the never-built front: footings, wall stubs, a cut tower, the open inner face of the built half
function ctUnbuilt(c,x,y,w,s,tod,seed=3){const r=ctR(seed),M=ctTint(CT.stM,tod),D=ctTint(CT.stD,tod);
 // footings: low courses of stone tracing the plan
 for(let i=0;i<6;i++){const fx=x+i*w/6+r()*10,fh=8+r()*22;c.fillStyle=M;c.fillRect(fx,y-fh,w/6-18,fh);c.fillStyle=D;c.fillRect(fx,y-fh,w/6-18,3)}
 // two wall stubs stepped like a broken stair
 [[x+w*.1,60],[x+w*.55,90]].forEach(p=>{c.fillStyle=M;c.beginPath();c.moveTo(p[0],y);c.lineTo(p[0],y-p[1]);for(let k=0;k<5;k++){c.lineTo(p[0]+k*22+22,y-p[1]+k*p[1]/5);c.lineTo(p[0]+k*22+22,y-p[1]+(k+1)*p[1]/5)}c.lineTo(p[0]+130,y);c.fill()});
 // a tower raised only to one storey, open on top
 const tx=x+w*.82;c.fillStyle=M;c.fillRect(tx-30,y-110,60,110);c.fillStyle=ctTint(CT.st,tod);c.fillRect(tx-30,y-110,24,110);c.fillStyle=D;c.beginPath();c.moveTo(tx-30,y-110);c.lineTo(tx-10,y-124);c.lineTo(tx+8,y-108);c.lineTo(tx+30,y-118);c.lineTo(tx+30,y-110);c.fill();
 // grass and saplings in the footings
 c.fillStyle=ctTint('#6a8a4a',tod);for(let i=0;i<40;i++){const gx=x+r()*w;c.fillRect(gx,y-3-r()*6,3,6)}for(let i=0;i<3;i++){const gx=x+r()*w;c.fillStyle=ctTint('#4a6a3a',tod);c.beginPath();c.arc(gx,y-26,14,0,7);c.fill();c.fillRect(gx-1.5,y-26,3,26)}}
// the raised hill with rock bands and the switchback road
function ctHill(c,cx,y,w,h,tod){const r=ctR(11);c.fillStyle=ctTint(CT.hill[2],tod);c.beginPath();c.moveTo(cx-w*.62,y+40);c.bezierCurveTo(cx-w*.45,y-h*.2,cx-w*.38,y-h,cx-w*.1,y-h);c.lineTo(cx+w*.22,y-h);c.bezierCurveTo(cx+w*.4,y-h,cx+w*.45,y-h*.3,cx+w*.62,y+40);c.fill();
 c.fillStyle=ctTint(CT.hill[1],tod);c.beginPath();c.moveTo(cx-w*.5,y+40);c.bezierCurveTo(cx-w*.4,y-h*.3,cx-w*.34,y-h*.95,cx-w*.1,y-h*.97);c.lineTo(cx+w*.05,y-h*.97);c.bezierCurveTo(cx-w*.1,y-h*.5,cx-w*.05,y,cx+w*.05,y+40);c.fill();
 for(let i=0;i<6;i++){const ry=y-h*.15-i*h*.13,rw=w*(.5-i*.05);c.fillStyle=ctTint(CT.rock[i%3],tod);c.beginPath();c.moveTo(cx-rw*.7+r()*20,ry);c.lineTo(cx-rw*.4,ry-14-r()*10);c.lineTo(cx+rw*.1,ry-6);c.lineTo(cx+rw*.3,ry+4);c.closePath();c.fill()}
 // switchback road from the Spine street, climbing the east (city) flank
 c.strokeStyle=ctTint('#b8a888',tod);c.lineWidth=6;c.beginPath();let px=cx+w*.55,py=y+30;c.moveTo(px,py);for(let i=0;i<5;i++){const nx=i%2?cx+w*.45:cx+w*.22,ny=py-h*.19;c.lineTo(nx,ny);px=nx;py=ny}c.stroke();c.strokeStyle=ctTint('#8a7a60',tod);c.lineWidth=2;c.stroke()}
// the whole castle as seen from the south-east (east, the city side, to the right). s = px per m
function citadel(c,cx,y,s,tod='dusk',o={}){
 // back range (built half), back to front
 ctWall(c,cx-34*s,y,64*s,14*s,tod);
 ctTower(c,cx-36*s,y,9*s,26*s,s,tod);ctTower(c,cx+26*s,y,8*s,22*s,s,tod);
 ctHall(c,cx-28*s,y,30*s,16*s,tod,{lib:true,n:7,rh:6*s});// the library
 // the keep and its bell tower (the Spine bell)
 ctTower(c,cx+8*s,y,13*s,34*s,s,tod,{rh:10*s});ctTower(c,cx+10*s,y-34*s,5*s,10*s,s,tod,{rh:9*s,noCrenel:true});
 c.fillStyle=ctTint('#2a2a30',tod);c.beginPath();c.arc(cx+10*s,y-40*s,1.6*s,Math.PI,0);c.fill();c.fillStyle=CT.gold;c.beginPath();c.arc(cx+10*s,y-39.2*s,1*s,0,7);c.fill();
 ctHall(c,cx-6*s,y,20*s,12*s,tod,{n:5,rh:5*s});// the event hall
 ctTower(c,cx-18*s,y,6*s,30*s,s,tod,{rh:9*s});ctTower(c,cx+30*s,y,6*s,18*s,s,tod);
 // banners
 [[cx+8*s,y-28*s],[cx-36*s,y-22*s]].forEach(b=>{c.fillStyle=ctTint(CT.guard,tod);c.fillRect(b[0]-1.2*s,b[1],2.4*s,6*s);c.fillStyle=CT.gold;c.fillRect(b[0]-1.2*s,b[1],2.4*s,.5*s);c.beginPath();c.moveTo(b[0]-1.2*s,b[1]+6*s);c.lineTo(b[0],b[1]+7*s);c.lineTo(b[0]+1.2*s,b[1]+6*s);c.fill()});
 // the unbuilt front half: the open inner face of the built range shows to the east
 if(o.front!==false)ctUnbuilt(c,cx+34*s,y,40*s,s,tod);
}
