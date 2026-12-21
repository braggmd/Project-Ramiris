// Co-op tandem moves v1 (DRAFT). Two players' weave arts meeting on one foe. Needs fig2.js, dress.js (G, rng), combat.js, power_arts.js.
const P1C='#e8b850',P2C='#3fb8b0';
const HERO2={pose:'ready',body:'A',garment:'coat',c1:'#3e4a5a',c2:'#c8ccd0',hair:'long',hairC:'#6a3a22',skin:'#e0b494',scarf:'#3fb8b0'};
const PK=['Pyre','Hoarfrost','Volt','Aqua','Thrum','Draw','Dawnlight'];
const AB={Pyre:'Py',Hoarfrost:'Ho',Volt:'Vo',Aqua:'Aq',Thrum:'Th',Draw:'Dr',Dawnlight:'Da'};
// tandem table: key = two abbreviations in PK order. name, what happens (gameplay guess), how it looks
const TANDEMS={
 PyPy:['Twin Flame arc','The same art from both players: a doubled posture hit.','Two orange crescents from opposite sides join into one ring; tongues lean inward.'],
 PyHo:['Thermal Crack','Fire on frost: a burst of steam and a deep posture crack.','A frost-white shell on the foe with orange light pouring out of the cracks, then a gold broken ring.'],
 PyVo:['Arc Bloom','A 3 m blast that sets every foe in it alight.','A violet spark that blooms into a 3 m ball of fire, flames standing round its rim.'],
 PyAq:['Scald Veil','A 4 m cloud of steam that soaks and dazzles.','A big white steam puff with an orange heart; foes inside drop to grey shapes.'],
 PyTh:['Bellows','A 3 m ring of fire and a posture hit.','Teal rings carrying a band of fire outward from the foe like a blown ember.'],
 PyDr:['Ember Tether','Pulls foes within 5 m into one blaze.','A dark violet tether, the burning foe on it, and a trail of fire left on everyone it passed.'],
 PyDa:['Sunfire','Dazzles and burns within 4 m.','A white-gold star burst with an orange halo and long cross rays.'],
 HoHo:['Twin Shatter slam','The same art from both players: a doubled posture hit.','A wide ice field with tall shards, foes locked in pale blue shells.'],
 HoVo:['Glass Shock','The foe goes rigid and its guard shatters. Ice never carries the charge.','A violet spark at the point of contact and pale shards bursting out; no arcs run through the ice.'],
 HoAq:['Deep Freeze','Frozen solid, and the ground round it ices over.','Water caught mid-splash turned to glass; a pale sheet spreading on the ground.'],
 HoTh:['Shatterbell','Posture breaks outright.','Teal rings and a burst of ice shards from each frozen foe, like a bell breaking.'],
 HoDr:['Ice Anchor','The foe is pinned to the ground.','Ice spikes rise round its feet and a violet tether drags it down onto them.'],
 HoDa:['Frost Prism','Dazzles every foe within 5 m.','A frost crystal at the foe with fanned beams in gold and pale blue.'],
 VoVo:['Twin Lightning lunge','The same art from both players: a doubled posture hit.','An X of violet lightning on the foe with three thin chains off to others.'],
 VoAq:['Live Tide','A 4 m shock: every foe in it is stunned.','The puddle under the pack lit violet from below with arcs dancing across it.'],
 VoTh:['Thunderclap','A 3.5 m clap that throws foes.','Teal rings with violet crackle riding their edge.'],
 VoDr:['Lightning Reel','Reels a foe in from 6 m and stuns it.','A violet tether pulling a glowing foe, arcs branching off to either side.'],
 VoDa:['Sunbolt','Reveals and stuns within 5 m.','A pure white flash with a violet edge; everything nearby washed pale for a beat.'],
 AqAq:['Twin Undertow','The same art from both players: a doubled posture hit.','A tall blue wave curling over the pack, droplets catching the light.'],
 AqTh:['Riptide Ring','A 4 m soak with knockback.','Teal rings driving a low blue wave outward.'],
 AqDr:['Undertow Pull','Drags foes within 6 m into a knot.','A blue spiral on the ground with a dark violet eye; foes tilted toward it.'],
 AqDa:['Dawn Spring','Heals both players 15%.','A soft blue-gold mist with sparkles; both players rimmed with gold.'],
 ThTh:['Twin Ringing blow','The same art from both players: a doubled posture hit.','Huge overlapping teal rings and gold broken rings on each foe.'],
 ThDr:['Hammer and Anvil','A huge posture hit.','A violet tether bent down into the floor, teal rings bursting from the impact.'],
 ThDa:['Clarion','Reveals and rattles within 6 m.','Gold rings spreading over a dark street, hidden figures outlined in gold.'],
 DrDr:['Twin Reeling hook','The same art from both players: a doubled posture hit.','Two violet tethers to the foe from opposite sides, the foe lifted onto its toes.'],
 DrDa:['Eclipse Hook','Drags the foe out of its stance, dazzled.','A violet tether ending in a gold lantern glow round the foe.'],
 DaDa:['Twin Dawn cut','The same art from both players: a doubled posture hit.','A tall gold column from the sky onto the foe, light pooled on the ground.'],
};
function tkey(a,b){return PK.indexOf(a)<=PK.indexOf(b)?AB[a]+AB[b]:AB[b]+AB[a]}
function hero2(c,x,y,k,pw,o={}){drawPerson(c,x,y,k,Object.assign({},HERO2,o));if(pw){const H=1.79*k;G(c,x+H*.2,y-H*.44,H*.16,PWC[pw][0],.9);G(c,x+H*.2,y-H*.44,H*.07,PWC[pw][1],.9)}}
function seatMedal(c,x,y,r,n){c.fillStyle=n===1?P1C:P2C;c.beginPath();c.arc(x,y,r,0,7);c.fill();c.fillStyle='#14121a';c.font=`700 ${r*1.1}px "Bricolage Grotesque",sans-serif`;c.textAlign='center';c.textBaseline='middle';c.fillText('P'+n,x,y+1);c.textBaseline='alphabetic'}
// the tandem mark: the first art leaves a ring on the foe's feet in that player's seat colour, with the power colour inside
function tMark(c,x,y,r,pw,seat){c.save();c.strokeStyle=seat===1?P1C:P2C;c.lineWidth=4;c.setLineDash([18,10]);c.beginPath();c.ellipse(x,y,r,r*.28,0,0,7);c.stroke();c.setLineDash([]);c.strokeStyle=crgba(PWC[pw][0],.85);c.lineWidth=3;c.beginPath();c.ellipse(x,y,r*.78,r*.2,0,0,7);c.stroke();c.restore()}
function tether(c,x1,y1,x2,y2,col,w=6,dash=0){c.save();c.strokeStyle=col;c.lineWidth=w;if(dash)c.setLineDash([16,10]);c.beginPath();c.moveTo(x1,y1);c.quadraticCurveTo((x1+x2)/2,Math.min(y1,y2)-40,x2,y2);c.stroke();c.restore()}
function rings(c,x,y,r,n,col,col2,w=6,flat=1){c.save();c.globalCompositeOperation='lighter';for(let i=0;i<n;i++){c.strokeStyle=crgba(i%2?col2:col,.85-i*.12);c.lineWidth=w-i*.6;c.beginPath();c.ellipse(x,y,r*(.3+i*.7/n),r*(.3+i*.7/n)*flat,0,0,7);c.stroke()}c.restore()}
function puff(c,x,y,r,col,a,seed=1,n=9){const R=rng(seed);for(let i=0;i<n;i++){const px=x+(R()-.5)*r*1.4,py=y+(R()-.5)*r*.8,pr=r*(.3+R()*.35);c.fillStyle=crgba(col,a);c.beginPath();c.arc(px,py,pr,0,7);c.fill()}}
function flames(c,x,y,w,h,seed=2,n=10){const R=rng(seed);c.save();c.globalCompositeOperation='lighter';for(let i=0;i<n;i++){const fx=x+(R()-.5)*w,fh=h*(.5+R()*.5);c.fillStyle=crgba(i%3?'#FF7A2E':'#ffd27a',.75);c.beginPath();c.moveTo(fx-fh*.18,y);c.quadraticCurveTo(fx+(R()-.5)*fh*.3,y-fh*1.1,fx+fh*.18,y);c.fill()}c.restore()}
function shards(c,x,y,r,a,b,seed=3,n=14,out=1){const R=rng(seed);for(let i=0;i<n;i++){const t=R()*Math.PI*2,l=r*(.4+R()*.6),px=x+Math.cos(t)*l*out,py=y+Math.sin(t)*l*.7;c.fillStyle=i%2?a:b;c.save();c.translate(px,py);c.rotate(t);c.beginPath();c.moveTo(0,-5);c.lineTo(r*.18,0);c.lineTo(0,5);c.fill();c.restore()}}
function iceShell(c,x,y,H,a='#EAF4FF',b='#96C4FF'){c.save();c.fillStyle=crgba(b,.38);c.strokeStyle=crgba(a,.9);c.lineWidth=3;c.beginPath();c.moveTo(x-H*.2,y);c.lineTo(x-H*.24,y-H*.6);c.lineTo(x-H*.12,y-H*1.06);c.lineTo(x+H*.1,y-H*1.08);c.lineTo(x+H*.24,y-H*.55);c.lineTo(x+H*.2,y);c.closePath();c.fill();c.stroke();c.restore()}
function brokenRing(c,x,y,r){c.save();c.strokeStyle='#e8b850';c.lineWidth=5;c.setLineDash([22,12]);c.beginPath();c.ellipse(x,y,r,r*.28,0,0,7);c.stroke();c.restore()}
function sparkArc(c,x1,y1,x2,y2,seed=4){bolt(c,x1,y1,x2,y2,crgba('#C77DFF',.9),4,seed);bolt(c,x1,y1,x2,y2,crgba('#F2E6FF',.8),1.5,seed+1)}
// the tandem itself, drawn over the foe group. fx = foe x, gy = ground, H = foe height, foes = [x...]
function tfx(c,key,fx,gy,H,foes){const m=gy-H*.55;
 switch(key){
 case 'PyPy':c.save();c.globalCompositeOperation='lighter';for(let i=0;i<10;i++){c.strokeStyle=crgba(i%2?'#FF7A2E':'#E0442A',.12+i*.06);c.lineWidth=10+i*3;c.beginPath();c.ellipse(fx,gy,H*.75,H*.2,0,0,7);c.stroke()}c.restore();flames(c,fx-H*.6,gy,H*.4,H*.6,5,7);flames(c,fx+H*.6,gy,H*.4,H*.6,6,7);flames(c,fx,gy+8,H*1.1,H*.35,7,10);break;
 case 'PyHo':iceShell(c,fx,gy,H);c.save();c.globalCompositeOperation='lighter';for(let i=0;i<6;i++){const y=gy-H*(.15+i*.15);c.strokeStyle=crgba('#ff9a40',.9);c.lineWidth=4;c.beginPath();c.moveTo(fx-H*.2,y);c.lineTo(fx-H*.05,y-12);c.lineTo(fx+H*.08,y+8);c.lineTo(fx+H*.22,y-6);c.stroke()}G(c,fx,m,H*.5,'#FF7A2E',.6);c.restore();brokenRing(c,fx,gy,H*.4);break;
 case 'PyVo':c.save();c.globalCompositeOperation='lighter';G(c,fx,m,H*1.1,'#FF7A2E',.75);G(c,fx,m,H*.5,'#ffd27a',.9);for(let i=0;i<8;i++){const t=i/8*Math.PI*2;sparkArc(c,fx,m,fx+Math.cos(t)*H*.9,m+Math.sin(t)*H*.6,140+i)}c.restore();flames(c,fx,gy,H*2.2,H*.45,12,16);break;
 case 'PyAq':puff(c,fx,m-H*.1,H*.55,'#ffffff',.55,21,14);c.save();c.globalCompositeOperation='lighter';G(c,fx,m,H*.35,'#FF7A2E',.6);c.restore();puff(c,fx,m-H*.35,H*.4,'#e8eef4',.4,22,8);break;
 case 'PyTh':rings(c,fx,gy-H*.3,H*1.1,5,'#3FE0B0','#b8ffe8',7,.45);foes.forEach((x,i)=>flames(c,x,gy,H*.25,H*.4,30+i,5));c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba('#FF7A2E',.7);c.lineWidth=14;c.beginPath();c.ellipse(fx,gy-H*.3,H*1.05,H*.47,0,0,7);c.stroke();c.restore();break;
 case 'PyDr':tether(c,fx-H*1.6,gy-H*.7,fx,gy-H*.6,'#6B4FA8',7,1);flames(c,fx,gy-H*.1,H*.3,H*.5,41,6);foes.forEach((x,i)=>{if(x!==fx)flames(c,x,gy,H*.22,H*.35,42+i,4)});c.save();c.globalCompositeOperation='lighter';c.strokeStyle=crgba('#FF7A2E',.45);c.lineWidth=18;c.beginPath();c.moveTo(fx+H*1.2,gy-6);c.lineTo(fx,gy-6);c.stroke();c.restore();break;
 case 'PyDa':c.save();c.globalCompositeOperation='lighter';G(c,fx,m,H*1.2,'#FF7A2E',.6);G(c,fx,m,H*.6,'#fff6d8',.95);for(let i=0;i<4;i++){c.strokeStyle=crgba('#fff6d8',.7);c.lineWidth=5;const t=i*Math.PI/4;c.beginPath();c.moveTo(fx-Math.cos(t)*H*1.3,m-Math.sin(t)*H*1.3);c.lineTo(fx+Math.cos(t)*H*1.3,m+Math.sin(t)*H*1.3);c.stroke()}c.restore();break;
 case 'HoHo':c.fillStyle=crgba('#EAF4FF',.55);c.beginPath();c.ellipse(fx,gy,H*1.5,H*.26,0,0,7);c.fill();foes.forEach(x=>iceShell(c,x,gy,H*.95));shards(c,fx,gy-H*.1,H*1.2,'#EAF4FF','#96C4FF',51,24);break;
 case 'HoVo':iceShell(c,fx,gy,H);c.save();c.globalCompositeOperation='lighter';G(c,fx-H*.1,m,H*.4,'#C77DFF',.9);c.restore();shards(c,fx,m,H*.9,'#EAF4FF','#96C4FF',61,26);brokenRing(c,fx,gy,H*.4);break;
 case 'HoAq':c.fillStyle=crgba('#cfe4f4',.7);c.beginPath();c.ellipse(fx,gy+4,H*1.15,H*.2,0,0,7);c.fill();iceShell(c,fx,gy,H);c.fillStyle=crgba('#EAF4FF',.85);for(let i=0;i<9;i++){const t=-2.6+i*.28;c.beginPath();c.moveTo(fx+Math.cos(t)*H*.25,m+Math.sin(t)*H*.25);c.lineTo(fx+Math.cos(t)*H*.62,m+Math.sin(t)*H*.55);c.lineTo(fx+Math.cos(t+.1)*H*.3,m+Math.sin(t+.1)*H*.3);c.fill()}break;
 case 'HoTh':foes.forEach((x,i)=>{rings(c,x,gy-H*.5,H*.6,3,'#3FE0B0','#b8ffe8',5,1);shards(c,x,gy-H*.5,H*.6,'#EAF4FF','#96C4FF',70+i,16)});break;
 case 'HoDr':c.fillStyle=crgba('#EAF4FF',.6);c.beginPath();c.ellipse(fx,gy,H*.6,H*.12,0,0,7);c.fill();for(let i=0;i<7;i++){const t=i/7*Math.PI*2;c.fillStyle=i%2?'#EAF4FF':'#96C4FF';c.beginPath();c.moveTo(fx+Math.cos(t)*H*.32-8,gy+Math.sin(t)*H*.06);c.lineTo(fx+Math.cos(t)*H*.22,gy-H*(.35+(i%3)*.1));c.lineTo(fx+Math.cos(t)*H*.32+8,gy+Math.sin(t)*H*.06);c.fill()}tether(c,fx-H*1.6,gy-H*.75,fx,gy-H*.5,'#6B4FA8',7,1);break;
 case 'HoDa':c.save();c.globalCompositeOperation='lighter';for(let i=0;i<7;i++){const t=-.5+i/6,col=i%2?'#FFE296':'#96C4FF';c.strokeStyle=crgba(col,.6);c.lineWidth=10;c.beginPath();c.moveTo(fx,m);c.lineTo(fx+Math.cos(t)*H*1.8,m+Math.sin(t)*H*.8);c.stroke()}c.restore();c.fillStyle=crgba('#EAF4FF',.9);c.beginPath();c.moveTo(fx,m-H*.2);c.lineTo(fx+H*.12,m);c.lineTo(fx,m+H*.2);c.lineTo(fx-H*.12,m);c.fill();break;
 case 'VoVo':c.save();c.globalCompositeOperation='lighter';sparkArc(c,fx-H*.6,m-H*.4,fx+H*.6,m+H*.4,91);sparkArc(c,fx-H*.6,m+H*.4,fx+H*.6,m-H*.4,92);G(c,fx,m,H*.45,'#C77DFF',.8);foes.forEach((x,i)=>{if(x!==fx)sparkArc(c,fx,m,x,gy-H*.5,93+i)});c.restore();break;
 case 'VoAq':c.save();c.fillStyle=crgba('#245CDC',.55);c.beginPath();c.ellipse(fx,gy+2,H*1.25,H*.22,0,0,7);c.fill();c.globalCompositeOperation='lighter';c.fillStyle=crgba('#C77DFF',.35);c.beginPath();c.ellipse(fx,gy+2,H*1.25,H*.22,0,0,7);c.fill();for(let i=0;i<7;i++){const x1=fx-H*1.15+i*H*.33;sparkArc(c,x1,gy,x1+H*.35,gy-H*.12,100+i)}foes.forEach((x,i)=>sparkArc(c,x,gy,x+8,gy-H*.85,110+i));c.restore();break;
 case 'VoTh':rings(c,fx,gy-H*.3,H*1.2,5,'#3FE0B0','#b8ffe8',6,.45);c.save();c.globalCompositeOperation='lighter';for(let i=0;i<10;i++){const t=i/10*Math.PI*2;const x=fx+Math.cos(t)*H*1.1,y=gy-H*.3+Math.sin(t)*H*.5;sparkArc(c,x,y,x+Math.cos(t+1.6)*40,y+Math.sin(t+1.6)*20,120+i)}c.restore();break;
 case 'VoDr':tether(c,fx-H*1.6,gy-H*.7,fx,gy-H*.6,'#6B4FA8',7,1);c.save();c.globalCompositeOperation='lighter';G(c,fx,m,H*.4,'#C77DFF',.7);foes.forEach((x,i)=>{if(x!==fx)sparkArc(c,fx,m,x,gy-H*.55,130+i)});sparkArc(c,fx-H*.8,gy-H*.75,fx-H*.7,gy,135);c.restore();break;
 case 'VoDa':c.save();c.globalCompositeOperation='lighter';G(c,fx,m,H*1.4,'#ffffff',.75);G(c,fx,m,H*1.9,'#C77DFF',.35);sparkArc(c,fx-H*.3,m-H*.9,fx+H*.1,m,141);c.restore();break;
 case 'AqAq':c.fillStyle=crgba('#245CDC',.78);c.beginPath();c.moveTo(fx-H*1.6,gy);c.quadraticCurveTo(fx-H*.6,gy-H*1.6,fx+H*.6,gy-H*1.1);c.quadraticCurveTo(fx,gy-H*.9,fx+H*.1,gy-H*.5);c.lineTo(fx+H*1.4,gy);c.closePath();c.fill();c.fillStyle=crgba('#7fb0ff',.7);c.beginPath();c.moveTo(fx-H*1.2,gy-H*.4);c.quadraticCurveTo(fx-H*.5,gy-H*1.4,fx+H*.6,gy-H*1.1);c.quadraticCurveTo(fx-H*.3,gy-H*1.05,fx-H*.6,gy-H*.3);c.fill();puff(c,fx+H*.5,gy-H*1.1,H*.25,'#d8ecf8',.8,151,8);break;
 case 'AqTh':rings(c,fx-H*.4,gy-H*.3,H*.9,4,'#3FE0B0','#b8ffe8',6,.45);c.fillStyle=crgba('#245CDC',.72);c.beginPath();c.moveTo(fx-H*.2,gy);c.quadraticCurveTo(fx+H*.4,gy-H*.5,fx+H*1.3,gy-H*.25);c.lineTo(fx+H*1.5,gy);c.fill();puff(c,fx+H*1.2,gy-H*.3,H*.18,'#d8ecf8',.8,161,6);break;
 case 'AqDr':c.save();c.lineWidth=8;for(let i=0;i<4;i++){c.strokeStyle=crgba(i%2?'#7fb0ff':'#245CDC',.8);c.beginPath();c.ellipse(fx,gy,H*(.25+i*.28),H*(.07+i*.06),0,i*.9,i*.9+5.2);c.stroke()}c.fillStyle='#2A1A4A';c.beginPath();c.ellipse(fx,gy,H*.18,H*.05,0,0,7);c.fill();c.restore();break;
 case 'AqDa':puff(c,fx,m-H*.2,H*1.1,'#7fb0ff',.18,171,16);c.save();c.globalCompositeOperation='lighter';const R=rng(172);for(let i=0;i<30;i++){G(c,fx+(R()-.5)*H*2.6,m-H*.2+(R()-.5)*H*1.2,8,'#FFE296',.9)}c.restore();break;
 case 'ThTh':rings(c,fx,gy-H*.5,H*1.5,6,'#3FE0B0','#b8ffe8',8,1);foes.forEach(x=>brokenRing(c,x,gy,H*.32));break;
 case 'ThDr':tether(c,fx-H*1.4,gy-H*.8,fx,gy-H*.1,'#6B4FA8',7,1);rings(c,fx,gy,H*1.0,4,'#3FE0B0','#b8ffe8',7,.3);brokenRing(c,fx,gy,H*.4);puff(c,fx,gy-H*.05,H*.3,'#a89a84',.6,181,8);break;
 case 'ThDa':rings(c,fx,gy-H*.4,H*1.6,5,'#FFE296','#fff6d8',6,.6);foes.forEach(x=>{c.save();c.strokeStyle=crgba('#FFE296',.9);c.lineWidth=3;c.strokeRect(x-H*.18,gy-H*1.02,H*.36,H*1.02);c.restore()});break;
 case 'DrDr':tether(c,fx-H*1.7,gy-H*.7,fx-H*.08,gy-H*.62,'#6B4FA8',7,1);tether(c,fx+H*1.7,gy-H*.7,fx+H*.08,gy-H*.62,'#6B4FA8',7,1);c.save();c.strokeStyle='#6B4FA8';c.lineWidth=5;for(let i=0;i<3;i++){c.beginPath();c.arc(fx,gy-H*.62,H*(.12+i*.06),i,i+4.2);c.stroke()}c.restore();break;
 case 'DrDa':tether(c,fx-H*1.6,gy-H*.7,fx,gy-H*.6,'#6B4FA8',7,1);c.save();c.globalCompositeOperation='lighter';G(c,fx,m,H*.8,'#FFE296',.8);c.restore();foes.forEach(x=>{if(x!==fx){c.fillStyle=crgba('#FFE296',.9);for(let j=0;j<3;j++){c.beginPath();c.arc(x+(j-1)*14,gy-H*1.08,5,0,7);c.fill()}}});break;
 case 'DaDa':c.save();c.globalCompositeOperation='lighter';const g=c.createLinearGradient(0,gy-H*2.4,0,gy);g.addColorStop(0,crgba('#FFE296',0));g.addColorStop(.5,crgba('#FFE296',.5));g.addColorStop(1,crgba('#fff6d8',.9));c.fillStyle=g;c.fillRect(fx-H*.35,gy-H*2.4,H*.7,H*2.4);G(c,fx,gy,H*1.0,'#FFE296',.7);c.restore();break;
 }}
// one tandem panel: P1 left, P2 right, foes between. pwA = P1's art, pwB = P2's art (the second, the one that fires the tandem)
function tandemPanel(c,x0,y0,w,h,pwA,pwB,o={}){c.save();c.beginPath();c.rect(x0,y0,w,h);c.clip();c.translate(x0,y0);
 sky(c,w,h,'#1c1a2a','#2e2a3e','#3e3446');const gy=h-60,k=h*.36/1.79,H=k*1.79*.95;floor(c,0,gy,w);
 const fx=w*.5,foes=[fx-H*.75,fx,fx+H*.75];
 const key=tkey(pwA,pwB);
 if(o.stage===0){foes.forEach((x,i)=>foe(c,x,gy,k*.95));hero(c,w*.12,gy,k,pwA);hero2(c,w*.88,gy,k,pwB);artFx(c,pwA,w*.12+k*.55,gy-k*1.0,k*.75);tMark(c,fx,gy,H*.4,pwA,1)}
 else if(o.stage===1){foes.forEach((x,i)=>foe(c,x,gy,k*.95));hero(c,w*.12,gy,k,pwA);hero2(c,w*.88,gy,k,pwB);tMark(c,fx,gy,H*.4,pwA,1);c.save();c.translate(w*.88-k*.55,gy-k*1.0);c.scale(-1,1);artFx(c,pwB,0,0,k*.75);c.restore();
  tether(c,w*.12,gy-k*1.6,w*.88,gy-k*1.6,crgba('#ffffff',.25),3,1)}
 else{const back=['PyHo','HoHo','HoVo','HoAq'].includes(key);foes.forEach((x,i)=>foe(c,x,gy,k*.95));hero(c,w*.12,gy,k,pwA);hero2(c,w*.88,gy,k,pwB);tfx(c,key,fx,gy,H,foes)}
 seatMedal(c,w*.12,gy+34,16,1);seatMedal(c,w*.88,gy+34,16,2);c.restore()}
// a small glyph for the matrix cell: two half discs in the two powers' colours, overlapped
function tGlyph(c,x,y,r,a,b){const [a1,a2]=PWC[a],[b1,b2]=PWC[b];c.save();c.fillStyle=a1;c.beginPath();c.arc(x-r*.35,y,r,0,7);c.fill();c.globalCompositeOperation='lighter';c.fillStyle=crgba(b1,.9);c.beginPath();c.arc(x+r*.35,y,r,0,7);c.fill();c.restore();c.strokeStyle='rgba(255,255,255,.5)';c.lineWidth=2;c.beginPath();c.arc(x-r*.35,y,r,0,7);c.stroke();c.beginPath();c.arc(x+r*.35,y,r,0,7);c.stroke()}
