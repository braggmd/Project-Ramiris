// Market stall + signage painter. Workshop toon: flat bands, no outlines. Units: metres * s px, origin = ground centre.
function tb(c,col,path,x0,split,L){c.beginPath();path();c.fillStyle=col;c.fill();c.save();c.clip();c.fillStyle=cmix(col,AMB,.25);c.fillRect(x0+split,-5000,5000,10000);c.restore()}
function box(c,x,y,w,h,col,sh=.3){c.fillStyle=col;c.fillRect(x,y,w,h);c.fillStyle=cmix(col,AMB,.28);c.fillRect(x+w*(1-sh),y,w*sh,h)}
function stripes(c,x,y,w,h,a,b,n){for(let i=0;i<n;i++){c.fillStyle=i%2?b:a;c.fillRect(x+i*w/n,y,w/n+.5,h)}}
function scallop(c,x,y,w,n,r,a,b){for(let i=0;i<n;i++){c.fillStyle=i%2?b:a;c.beginPath();c.arc(x+(i+.5)*w/n,y,w/n/2,0,Math.PI);c.fill()}}
function goods(c,x,y,w,kind,g){const n=Math.max(3,Math.floor(w/.22));for(let i=0;i<n;i++){const gx=x+(i+.5)*w/n,col=g[i%g.length];c.fillStyle=col;
 if(kind==='round'){c.beginPath();c.arc(gx,y-.06,.075,0,7);c.fill();c.beginPath();c.arc(gx+.05,y-.15,.07,0,7);c.fill()}
 else if(kind==='loaf'){c.beginPath();c.ellipse(gx,y-.06,.1,.06,0,0,7);c.fill();c.fillStyle=cmix(col,'#ffffff',.3);c.fillRect(gx-.05,y-.1,.1,.012)}
 else if(kind==='fish'){c.beginPath();c.ellipse(gx,y-.04,.1,.035,.2,0,7);c.fill()}
 else if(kind==='cloth'){c.fillRect(gx-.08,y-.22,.16,.22);c.fillStyle=cmix(col,AMB,.25);c.fillRect(gx+.03,y-.22,.05,.22)}
 else if(kind==='jar'){c.fillRect(gx-.05,y-.14,.1,.14);c.fillStyle='#c8b890';c.fillRect(gx-.04,y-.17,.08,.03)}
 else if(kind==='tools'){c.fillRect(gx-.01,y-.3,.02,.3);c.fillRect(gx-.05,y-.32,.1,.05)}
 else if(kind==='crystal'){c.beginPath();c.moveTo(gx,y-.22);c.lineTo(gx+.05,y-.08);c.lineTo(gx,y);c.lineTo(gx-.05,y-.08);c.fill()}
 else if(kind==='book'){c.fillRect(gx-.06,y-.16,.1,.16)}}}
// mat: {wood, wood2, cloth, cloth2, trim, goods:[cols], gk}
function stall(c,X,Y,s,type,m){c.save();c.translate(X,Y);c.scale(s,s);
 const W=m.w||2.2,wood=m.wood,cl=m.cloth,cl2=m.cloth2||cmix(m.cloth,'#ffffff',.55);
 c.fillStyle='rgba(0,0,0,.22)';c.beginPath();c.ellipse(0,0,W*.62,.12,0,0,7);c.fill();
 if(type==='awning'){[-1,1].forEach(sd=>box(c,sd*W/2-(sd>0?.08:0),-2.3,.08,2.3,wood));box(c,-W/2,-.95,W,.95,m.wood2||cmix(wood,'#ffffff',.12));c.fillStyle=cmix(wood,AMB,.4);c.fillRect(-W/2,-.95,W,.06);
  goods(c,-W/2+.08,-.95,W-.16,m.gk,m.goods);
  c.beginPath();c.moveTo(-W/2-.25,-1.95);c.lineTo(W/2+.25,-1.95);c.lineTo(W/2+.05,-2.5);c.lineTo(-W/2-.05,-2.5);c.closePath();c.save();c.clip();stripes(c,-W/2-.3,-2.6,W+.6,.7,cl,cl2,9);c.fillStyle='rgba(0,0,0,.12)';c.fillRect(-W,-2.1,2*W,.2);c.restore();scallop(c,-W/2-.25,-1.95,W+.5,9,.1,cl,cl2)}
 if(type==='cart'){const wy=-.38;c.fillStyle=cmix(wood,AMB,.35);c.fillRect(W/2-.1,-.9,1.0,.06);box(c,-W/2,-1.05,W,.6,wood);goods(c,-W/2+.08,-1.05,W-.16,m.gk,m.goods);
  [-W/3,W/3].forEach(wx=>{c.fillStyle=cmix(wood,AMB,.45);c.beginPath();c.arc(wx,wy,.38,0,7);c.fill();c.fillStyle=cmix(wood,'#ffffff',.1);c.beginPath();c.arc(wx,wy,.3,0,7);c.fill();c.fillStyle=cmix(wood,AMB,.45);for(let k=0;k<6;k++){c.save();c.translate(wx,wy);c.rotate(k*Math.PI/3);c.fillRect(-.015,0,.03,.3);c.restore()}c.beginPath();c.arc(wx,wy,.06,0,7);c.fill()});
  box(c,-W/2+.05,-2.2,.05,1.15,wood);box(c,W/2-.1,-2.2,.05,1.15,wood);c.beginPath();c.moveTo(-W/2-.15,-2.0);c.quadraticCurveTo(0,-2.55,W/2+.15,-2.0);c.lineTo(W/2+.15,-1.9);c.quadraticCurveTo(0,-2.4,-W/2-.15,-1.9);c.fillStyle=cl;c.fill();c.fillRect(-W/2-.15,-2.0,W+.3,.1)}
 if(type==='booth'){box(c,-W/2,-2.6,W,2.6,wood,.18);c.fillStyle=cmix(wood,AMB,.55);c.fillRect(-W/2+.15,-2.1,W-.3,1.0);goods(c,-W/2+.25,-1.35,W-.5,m.gk,m.goods);goods(c,-W/2+.25,-1.75,W-.5,m.gk,m.goods.slice().reverse());
  box(c,-W/2-.08,-1.12,W+.16,.12,m.trim||cmix(wood,'#ffffff',.2));c.fillStyle=cl;c.beginPath();c.moveTo(-W/2-.2,-2.6);c.lineTo(0,-3.15);c.lineTo(W/2+.2,-2.6);c.fill();c.fillStyle=cmix(cl,AMB,.25);c.beginPath();c.moveTo(0,-3.15);c.lineTo(W/2+.2,-2.6);c.lineTo(0,-2.6);c.fill();
  c.fillStyle=cmix(wood,AMB,.25);c.fillRect(-W/2+.15,-1.1,.05,1.1)}
 if(type==='rack'){[-1,1].forEach(sd=>box(c,sd*W/2-(sd>0?.07:0),-2.1,.07,2.1,wood));c.fillStyle=cmix(wood,AMB,.3);c.fillRect(-W/2,-2.05,W,.06);c.fillRect(-W/2,-1.1,W,.05);
  const g=m.goods;for(let i=0;i<6;i++){c.fillStyle=g[i%g.length];const x=-W/2+.2+i*(W-.4)/6;c.beginPath();c.moveTo(x,-2.0);c.lineTo(x+.28,-2.0);c.lineTo(x+.32,-1.2);c.lineTo(x-.04,-1.2);c.fill();c.fillStyle=cmix(g[i%g.length],AMB,.25);c.fillRect(x+.18,-2.0,.12,.8)}
  box(c,-W/2+.1,-.55,W-.2,.08,cmix(wood,'#ffffff',.1));goods(c,-W/2+.15,-.55,W-.3,'jar',g)}
 if(type==='tent'){c.fillStyle=cl;c.beginPath();c.moveTo(-W/2-.3,0);c.lineTo(-W/2,-1.9);c.lineTo(0,-3.0);c.lineTo(W/2,-1.9);c.lineTo(W/2+.3,0);c.fill();c.save();c.clip();stripes(c,-W,-3.1,2*W,3.2,cl,cl2,11);c.fillStyle='rgba(0,0,0,.14)';c.fillRect(0,-3.2,W,3.3);c.restore();
  c.fillStyle=cmix(cl,AMB,.6);c.beginPath();c.moveTo(-.55,0);c.lineTo(-.5,-1.6);c.lineTo(.5,-1.6);c.lineTo(.55,0);c.fill();c.fillStyle=cl2;c.beginPath();c.moveTo(-.5,-1.6);c.lineTo(-.85,0);c.lineTo(-.55,0);c.fill();c.beginPath();c.moveTo(.5,-1.6);c.lineTo(.85,0);c.lineTo(.55,0);c.fill();
  box(c,-.4,-.7,.8,.7,wood);goods(c,-.36,-.7,.72,m.gk,m.goods);c.fillStyle=m.trim||'#b8903a';c.fillRect(-.03,-3.3,.06,.32);c.beginPath();c.arc(0,-3.32,.07,0,7);c.fill()}
 if(type==='coldbox'){[-1,1].forEach(sd=>box(c,sd*W/2-(sd>0?.08:0),-2.2,.08,2.2,wood));c.fillStyle=cl;c.fillRect(-W/2-.15,-2.3,W+.3,.25);scallop(c,-W/2-.15,-2.05,W+.3,8,.1,cl,cl2);
  box(c,-W/2+.05,-.95,W-.1,.95,'#5a6e78');c.fillStyle='#d8eef4';c.fillRect(-W/2+.12,-.95,W-.24,.1);goods(c,-W/2+.15,-.92,W-.3,'fish',['#8aa0a8','#a8b8b0','#c8a080']);
  c.save();c.globalCompositeOperation='lighter';const gr=c.createLinearGradient(0,-1,0,-.5);gr.addColorStop(0,'rgba(150,196,255,.35)');gr.addColorStop(1,'rgba(150,196,255,0)');c.fillStyle=gr;c.fillRect(-W/2+.05,-1,W-.1,.5);c.restore();
  c.fillStyle='#96C4FF';c.beginPath();c.arc(W/2-.3,-.55,.07,0,7);c.fill()}
 if(type==='festival'){[-1,1].forEach(sd=>box(c,sd*W/2-(sd>0?.08:0),-2.6,.08,2.6,wood));box(c,-W/2,-1.0,W,1.0,m.wood2||cmix(wood,'#ffffff',.15));goods(c,-W/2+.1,-1,W-.2,m.gk,m.goods);
  c.fillStyle=cl;c.fillRect(-W/2-.1,-2.75,W+.2,.35);scallop(c,-W/2-.1,-2.4,W+.2,7,.1,cl,cl2);
  c.strokeStyle='#3a3640';c.lineWidth=.02;c.beginPath();c.moveTo(-W/2,-2.75);c.quadraticCurveTo(0,-2.45,W/2,-2.75);c.stroke();c.save();c.globalCompositeOperation='lighter';for(let i=0;i<7;i++){const t=(i+.5)/7,fx=-W/2+t*W,fy=-2.75+Math.sin(t*Math.PI)*.22+.06;const gr=c.createRadialGradient(fx,fy,0,fx,fy,.18);gr.addColorStop(0,'rgba(255,220,150,.95)');gr.addColorStop(.3,'rgba(255,196,107,.5)');gr.addColorStop(1,'rgba(255,196,107,0)');c.fillStyle=gr;c.fillRect(fx-.2,fy-.2,.4,.4)}c.restore();
  c.fillStyle='#3a3640';for(let i=0;i<7;i++){const t=(i+.5)/7;c.fillRect(-W/2+t*W-.02,-2.75+Math.sin(t*Math.PI)*.22,.04,.04)}}
 c.restore()}
// trade icons in a unit box (-1..1)
function icon(c,x,y,r,tr,col){c.save();c.translate(x,y);c.scale(r,r);c.fillStyle=col;c.strokeStyle=col;c.lineWidth=.16;c.lineCap='round';c.beginPath();
 const P={bread:()=>{c.ellipse(0,.1,.85,.45,0,0,7);c.fill();c.fillStyle=AMB;[-.4,0,.4].forEach(a=>{c.save();c.translate(a,0);c.rotate(.5);c.fillRect(-.05,-.25,.1,.4);c.restore()})},
 fish:()=>{c.ellipse(-.1,0,.7,.35,0,0,7);c.fill();c.beginPath();c.moveTo(.5,0);c.lineTo(.95,-.4);c.lineTo(.95,.4);c.fill();c.fillStyle=AMB;c.beginPath();c.arc(-.5,-.06,.08,0,7);c.fill()},
 anvil:()=>{c.moveTo(-.9,-.35);c.lineTo(.7,-.35);c.quadraticCurveTo(.95,-.3,.95,-.1);c.lineTo(.3,-.05);c.lineTo(.35,.35);c.lineTo(.6,.6);c.lineTo(-.6,.6);c.lineTo(-.35,.35);c.lineTo(-.3,-.05);c.lineTo(-.7,-.1);c.closePath();c.fill()},
 map:()=>{c.moveTo(-.85,-.6);c.lineTo(-.3,-.75);c.lineTo(.3,-.6);c.lineTo(.85,-.75);c.lineTo(.85,.6);c.lineTo(.3,.75);c.lineTo(-.3,.6);c.lineTo(-.85,.75);c.closePath();c.fill();c.strokeStyle=AMB;c.lineWidth=.08;c.beginPath();c.moveTo(-.6,.3);c.quadraticCurveTo(0,-.4,.55,.1);c.stroke()},
 chime:()=>{c.fillRect(-.8,-.8,1.6,.14);[-.6,-.2,.2,.6].forEach((a,i)=>c.fillRect(a-.07,-.66,.14,.7+i*.15))},
 mug:()=>{c.fillRect(-.6,-.6,.95,1.25);c.lineWidth=.2;c.beginPath();c.arc(.45,0,.3,-1.4,1.4);c.stroke();c.fillStyle=cmix(col,'#ffffff',.6);c.beginPath();c.ellipse(-.12,-.62,.5,.15,0,0,7);c.fill()},
 needle:()=>{c.lineWidth=.12;c.moveTo(-.7,.7);c.lineTo(.6,-.6);c.stroke();c.beginPath();c.arc(.62,-.62,.14,0,7);c.stroke();c.lineWidth=.06;c.beginPath();c.moveTo(.62,-.62);c.bezierCurveTo(.9,0,-.2,.2,0,.8);c.stroke()},
 herb:()=>{c.fillRect(-.05,-.2,.1,1);[-1,1].forEach(sd=>{[-.1,.25].forEach(h=>{c.beginPath();c.ellipse(sd*.3,h,.32,.14,sd*-.6,0,7);c.fill()})});c.beginPath();c.ellipse(0,-.45,.16,.3,0,0,7);c.fill()},
 book:()=>{c.moveTo(0,-.5);c.quadraticCurveTo(-.5,-.7,-.9,-.55);c.lineTo(-.9,.6);c.quadraticCurveTo(-.5,.45,0,.65);c.quadraticCurveTo(.5,.45,.9,.6);c.lineTo(.9,-.55);c.quadraticCurveTo(.5,-.7,0,-.5);c.fill();c.fillStyle=AMB;c.fillRect(-.03,-.5,.06,1.15)},
 crystal:()=>{c.moveTo(0,-.9);c.lineTo(.45,-.2);c.lineTo(.25,.85);c.lineTo(-.25,.85);c.lineTo(-.45,-.2);c.closePath();c.fill();c.fillStyle=cmix(col,'#ffffff',.45);c.beginPath();c.moveTo(0,-.9);c.lineTo(.1,-.2);c.lineTo(0,.85);c.lineTo(-.25,.85);c.lineTo(-.45,-.2);c.fill()},
 bed:()=>{c.fillRect(-.9,0,1.8,.35);c.fillRect(-.9,-.45,.18,1.05);c.fillRect(.72,-.2,.18,.8);c.beginPath();c.ellipse(-.45,-.1,.25,.15,0,0,7);c.fill()},
 key:()=>{c.lineWidth=.18;c.arc(-.45,0,.32,0,7);c.stroke();c.beginPath();c.moveTo(-.13,0);c.lineTo(.85,0);c.moveTo(.6,0);c.lineTo(.6,.3);c.moveTo(.8,0);c.lineTo(.8,.25);c.stroke()},
 shoe:()=>{c.moveTo(-.7,-.6);c.lineTo(-.25,-.6);c.lineTo(-.2,0);c.quadraticCurveTo(.6,.05,.85,.35);c.lineTo(.85,.55);c.lineTo(-.75,.55);c.closePath();c.fill()},
 board:()=>{c.fillRect(-.85,-.7,1.7,1.3);c.fillStyle=AMB;[[-.65,-.5],[.05,-.5],[-.65,0],[.05,0]].forEach(([a,b])=>c.fillRect(a,b,.55,.4))}};
 (P[tr]||P.board)();c.restore()}
const TRADES=[['bread','Bakery'],['fish','Fishmonger'],['anvil','Smith'],['map','Map seller'],['chime','Chime-seller'],['mug','Tavern'],['bed','Inn'],['needle','Tailor'],['herb','Herbalist'],['book','Bookseller'],['crystal','Crystal goods'],['shoe','Cobbler'],['key','Locksmith'],['board','Orders board']];
// sign kinds; origin = mounting point
function sign(c,X,Y,s,kind,tr,m){c.save();c.translate(X,Y);c.scale(s,s);const wood=m.wood||'#6a4a32',face=m.face||cmix(wood,'#ffffff',.2),ink=m.ink||'#2a2018',metal=m.metal||'#3a3640';
 if(kind==='bracket'){c.fillStyle=metal;c.fillRect(-.06,-.12,.12,.3);c.fillRect(0,-.04,1.0,.05);c.beginPath();c.moveTo(0,.16);c.quadraticCurveTo(.45,.12,.75,-.02);c.lineTo(.75,.02);c.quadraticCurveTo(.45,.18,0,.2);c.fill();
  c.fillRect(.25,0,.02,.12);c.fillRect(.83,0,.02,.12);if(m.shape==='round'){box(c,.15,.12,.8,0,wood);c.fillStyle=wood;c.beginPath();c.arc(.55,.5,.38,0,7);c.fill();c.fillStyle=face;c.beginPath();c.arc(.55,.5,.31,0,7);c.fill();icon(c,.55,.5,.2,tr,ink)}
  else if(m.shape==='cut'){icon(c,.55,.45,.36,tr,m.cutCol||wood);}
  else{box(c,.15,.12,.8,.66,wood,.15);c.fillStyle=face;c.fillRect(.21,.18,.68,.54);icon(c,.55,.45,.22,tr,ink)}}
 if(kind==='board'){box(c,-1.1,-.42,2.2,.84,wood,.12);c.fillStyle=face;c.fillRect(-1.02,-.34,2.04,.68);icon(c,-.7,0,.22,tr,ink);c.fillStyle=ink;c.fillRect(-.35,-.12,1.15,.08);c.fillRect(-.35,.04,.8,.06);c.fillStyle=m.metal||'#967848';[-1,1].forEach(a=>[-1,1].forEach(b=>{c.beginPath();c.arc(a*1.0,b*.32,.03,0,7);c.fill()}))}
 if(kind==='lit'){c.fillStyle=metal;c.fillRect(-.06,-.1,.12,.25);c.fillRect(0,-.03,.8,.05);c.fillRect(.4,0,.02,.15);box(c,.12,.15,.58,.72,metal,.2);c.fillStyle='#ffd9a0';c.fillRect(.18,.21,.46,.6);
  c.save();c.globalCompositeOperation='lighter';const gr=c.createRadialGradient(.41,.5,0,.41,.5,.9);gr.addColorStop(0,'rgba(255,190,110,.55)');gr.addColorStop(1,'rgba(255,190,110,0)');c.fillStyle=gr;c.fillRect(-.6,-.4,2,1.8);c.restore();icon(c,.41,.5,.2,tr,'#5a3a1e')}
 if(kind==='banner'||kind==='plate'){c.fillStyle=metal;c.fillRect(-.05,-.05,.9,.05);c.fillRect(.15,0,.02,.12);c.fillRect(.63,0,.02,.12);c.fillStyle=cmix(metal,'#000000',.1);rr(c,0,.12,.8,.8,.08);c.fill();c.fillStyle=m.cloth||'#6e2a26';rr(c,.05,.17,.7,.7,.06);c.fill();c.fillStyle=cmix(m.cloth||'#6e2a26',AMB,.25);c.fillRect(.55,.17,.2,.7);c.fillStyle='rgba(255,255,255,.25)';c.fillRect(.1,.2,.12,.03);icon(c,.4,.52,.24,tr,m.face||'#e8dcc0')}
 if(kind==='orders'){box(c,-.06,-1.9,.1,1.9,wood);box(c,1.36,-1.9,.1,1.9,wood);box(c,-.1,-1.95,1.6,.12,wood);box(c,0,-1.75,1.4,.95,cmix(wood,'#ffffff',.08),.1);const pc=['#e8dcc0','#d8ccb4','#f0e6d0','#e0c890'];
  for(let i=0;i<7;i++){const px=.08+(i%4)*.33,py=-1.68+Math.floor(i/4)*.45;c.save();c.translate(px+.12,py+.17);c.rotate((i*37%7-3)*.03);c.fillStyle=pc[i%4];c.fillRect(-.12,-.17,.24,.34);c.fillStyle=ink;c.fillRect(-.08,-.1,.16,.025);c.fillRect(-.08,-.04,.12,.02);c.fillRect(-.08,.01,.14,.02);c.fillStyle='#E0442A';c.beginPath();c.arc(0,-.15,.025,0,7);c.fill();c.restore()}
  c.fillStyle=m.metal||'#967848';c.fillRect(.45,-2.05,.5,.12);icon(c,.7,-2.25,.14,'board',m.metal||'#967848')}
 c.restore()}
