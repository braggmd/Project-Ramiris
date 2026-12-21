// Combat HUD v1 (DRAFT): posture bars, power-hand charge, weave prompt, status icons.
// Follows HUD v1: brass and dark glass, Cinzel names, Alegreya Sans small text, no damage numbers, no minimap.
const HU={brass:'#c8a056',brassL:'#e8c88a',brassD:'#8a6a44',glass:'#120e16',glass2:'#2a2430',cream:'#f4ead4',hp:'#d86a4a',hpL:'#ff9a6a',st:'#e8c88a',wind:'#ffe8b0',peril:'#b0182c',gold:'#e8b850',
 PW:{pyre:['Pyre','#E0442A','#FF7A2E','Flame arc'],hoarfrost:['Hoarfrost','#96C4FF','#EAF4FF','Shatter slam'],volt:['Volt','#C77DFF','#F2E6FF','Lightning lunge'],aqua:['Aqua','#245CDC','#6ac0d8','Undertow'],thrum:['Thrum','#3FE0B0','#b8ffe8','Ringing blow'],draw:['Draw','#6B4FA8','#2A1A4A','Reeling hook'],dawn:['Dawnlight','#FFE296','#fff6d8','Dawn cut']}};
const FN={cz:'"Cinzel",Georgia,serif',al:'"Alegreya Sans","Source Sans 3",sans-serif'};
function ha(h,a){h=h.replace('#','');const n=parseInt(h,16);return`rgba(${n>>16&255},${n>>8&255},${n&255},${a})`}
function hrr(c,x,y,w,h,r){c.beginPath();c.moveTo(x+r,y);c.arcTo(x+w,y,x+w,y+h,r);c.arcTo(x+w,y+h,x,y+h,r);c.arcTo(x,y+h,x,y,r);c.arcTo(x,y,x+w,y,r);c.closePath()}
function txt(c,t,x,y,o={}){c.font=o.f||('600 '+(o.s||18)+'px '+FN.al);c.textAlign=o.al||'left';c.fillStyle=o.col||HU.cream;if(o.sh){c.shadowColor='rgba(0,0,0,.7)';c.shadowBlur=6}c.fillText(t,x,y);c.shadowBlur=0}
function glow(c,x,y,r,col,a){c.save();c.globalCompositeOperation='lighter';const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,ha(col,a));g.addColorStop(1,ha(col,0));c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);c.restore()}

// ---- foe posture bar (over the head). v 0..1, state: fill|drain|near|broken|braced|hidden
function postureBar(c,x,y,w,v,state='fill',t=0){if(state==='hidden')return;const h=Math.max(6,w*.06);
 if(state==='broken'){// gold dashed ring that shrinks over 2.2 s; t = elapsed 0..1
  c.save();c.strokeStyle=HU.gold;c.lineWidth=5;c.setLineDash([14,9]);c.beginPath();c.ellipse(x,y,w*.42*(1-t*.35),w*.16*(1-t*.35),0,0,7);c.stroke();c.setLineDash([]);glow(c,x,y,w*.5,HU.gold,.25);c.restore();
  c.strokeStyle=HU.gold;c.lineWidth=4;c.beginPath();c.arc(x,y-w*.26,w*.06,-Math.PI/2,-Math.PI/2+Math.PI*2*(1-t));c.stroke();return}
 c.fillStyle='rgba(18,14,22,.72)';hrr(c,x-w/2-3,y-h/2-3,w+6,h+6,h/2+3);c.fill();
 if(state==='drain'){c.fillStyle='rgba(244,234,212,.35)';hrr(c,x-w/2,y-h/2,w*Math.min(1,v+.18),h,h/2);c.fill()}
 const col=state==='near'?HU.wind:'#f4ead4';c.fillStyle=col;if(v>0){hrr(c,x-w/2,y-h/2,Math.max(h,w*v),h,h/2);c.fill()}
 // centre-out read: a small notch at 50%
 c.fillStyle='rgba(18,14,22,.8)';c.fillRect(x-1,y-h/2,2,h);
 if(state==='near'){glow(c,x-w/2+w*v,y,w*.22,HU.wind,.55)}
 if(state==='braced'){c.fillStyle='#5a5060';c.fillRect(x+w/2-w*.3,y-h/2,w*.3,h);c.strokeStyle='#9a96a6';c.lineWidth=2;for(let i=0;i<4;i++){c.beginPath();c.moveTo(x+w/2-w*.3+i*w*.08,y+h/2);c.lineTo(x+w/2-w*.3+i*w*.08+h,y-h/2);c.stroke()}}}

// ---- boss bar (top centre): name, health, posture under it, ward chips, status chips
function bossBar(c,x,y,w,o){txt(c,o.name,x,y-18,{f:'600 30px '+FN.cz,al:'center',sh:1});if(o.sub)txt(c,o.sub,x,y-60,{s:16,al:'center',col:'rgba(244,234,212,.7)'});
 c.fillStyle='rgba(18,14,22,.8)';hrr(c,x-w/2-4,y-4,w+8,26,6);c.fill();c.fillStyle='#6a2a22';c.fillRect(x-w/2,y,w,18);c.fillStyle=HU.hp;c.fillRect(x-w/2,y,w*o.hp,18);c.fillStyle=HU.hpL;c.fillRect(x-w/2,y,w*o.hp,5);
 c.strokeStyle=HU.brass;c.lineWidth=2;hrr(c,x-w/2-4,y-4,w+8,26,6);c.stroke();
 [-1,1].forEach(s=>{c.fillStyle=HU.brass;c.beginPath();c.moveTo(x+s*(w/2+6),y+9);c.lineTo(x+s*(w/2+22),y-3);c.lineTo(x+s*(w/2+22),y+21);c.fill()});
 // posture sits under health, grows from centre both ways (1.5x posture for bosses)
 const pw=w*.6;c.fillStyle='rgba(18,14,22,.75)';hrr(c,x-pw/2-2,y+30,pw+4,10,5);c.fill();if(o.post>0){c.fillStyle=o.post>.8?HU.wind:HU.cream;hrr(c,x-pw/2*o.post,y+32,pw*o.post,6,3);c.fill();if(o.post>.8)glow(c,x,y+35,pw*.5,HU.wind,.3)}
 // ward chips
 (o.ward||[]).forEach((col,i)=>{const cx=x-w/2+16+i*30;c.fillStyle=col;c.beginPath();c.moveTo(cx,y+48);c.lineTo(cx+10,y+58);c.lineTo(cx,y+68);c.lineTo(cx-10,y+58);c.fill();c.strokeStyle=HU.brass;c.lineWidth=1.5;c.stroke()});
 if(o.ward&&o.ward.length)txt(c,'ward',x-w/2+16+o.ward.length*30,y+64,{s:14,col:'rgba(244,234,212,.6)'});
 (o.stat||[]).forEach((s,i)=>statusIcon(c,x+w/2-16-i*38,y+58,15,s[0],s[1],s[2]))}

// ---- status icons: roundel + glyph + time ring (t 0..1 left) + stacks
const STI={wet:['Wet','#245CDC'],burning:['Burning','#E0442A'],chilled:['Chilled','#96C4FF'],frozen:['Frozen','#EAF4FF'],charged:['Charged','#C77DFF'],stunned:['Stunned','#F2E6FF'],dazzled:['Dazzled','#FFE296'],rattled:['Rattled','#3FE0B0'],sludged:['Sludged','#5a4a58'],calcified:['Calcified','#e8e6e0'],gripped:['Gripped','#6B4FA8'],revealed:['Revealed','#FFE296']};
function glyph(c,id,x,y,r){const col=STI[id][1];c.save();c.fillStyle=col;c.strokeStyle=col;c.lineWidth=r*.14;c.lineCap='round';c.lineJoin='round';
 const P={wet:()=>{c.beginPath();c.moveTo(x,y-r*.6);c.quadraticCurveTo(x+r*.5,y,x+r*.42,y+r*.22);c.arc(x,y+r*.2,r*.42,0,Math.PI);c.quadraticCurveTo(x-r*.5,y,x,y-r*.6);c.fill()},
  burning:()=>{c.beginPath();c.moveTo(x,y-r*.65);c.quadraticCurveTo(x+r*.6,y,x+r*.35,y+r*.5);c.quadraticCurveTo(x,y+r*.7,x-r*.35,y+r*.5);c.quadraticCurveTo(x-r*.55,y,x-r*.1,y-r*.25);c.quadraticCurveTo(x,y-r*.05,x,y-r*.65);c.fill();c.fillStyle='#FF7A2E';c.beginPath();c.ellipse(x,y+r*.3,r*.16,r*.24,0,0,7);c.fill()},
  chilled:()=>{for(let i=0;i<3;i++){const a=i*Math.PI/3;c.beginPath();c.moveTo(x-Math.cos(a)*r*.6,y-Math.sin(a)*r*.6);c.lineTo(x+Math.cos(a)*r*.6,y+Math.sin(a)*r*.6);c.stroke()}},
  frozen:()=>{c.beginPath();c.moveTo(x,y-r*.6);c.lineTo(x+r*.52,y-r*.3);c.lineTo(x+r*.52,y+r*.3);c.lineTo(x,y+r*.6);c.lineTo(x-r*.52,y+r*.3);c.lineTo(x-r*.52,y-r*.3);c.closePath();c.fill();c.fillStyle='#96C4FF';c.beginPath();c.moveTo(x,y-r*.6);c.lineTo(x+r*.52,y-r*.3);c.lineTo(x,y);c.lineTo(x-r*.52,y-r*.3);c.fill()},
  charged:()=>{c.beginPath();c.moveTo(x+r*.15,y-r*.65);c.lineTo(x-r*.3,y+r*.08);c.lineTo(x,y+r*.08);c.lineTo(x-r*.15,y+r*.65);c.lineTo(x+r*.32,y-r*.1);c.lineTo(x+r*.02,y-r*.1);c.closePath();c.fill()},
  stunned:()=>{for(let i=0;i<3;i++){const a=i/3*Math.PI*2-.5;const sx=x+Math.cos(a)*r*.38,sy=y+Math.sin(a)*r*.38;c.beginPath();for(let j=0;j<5;j++){const b=j/5*Math.PI*2-Math.PI/2;c.lineTo(sx+Math.cos(b)*r*.22,sy+Math.sin(b)*r*.22);const b2=b+Math.PI/5;c.lineTo(sx+Math.cos(b2)*r*.09,sy+Math.sin(b2)*r*.09)}c.fill()}},
  dazzled:()=>{c.beginPath();c.ellipse(x,y,r*.5,r*.26,0,0,7);c.stroke();c.beginPath();c.arc(x,y,r*.12,0,7);c.fill();for(let i=0;i<5;i++){const a=-Math.PI/2+(i-2)*.45;c.beginPath();c.moveTo(x+Math.cos(a)*r*.4,y-r*.15+Math.sin(a)*r*.25);c.lineTo(x+Math.cos(a)*r*.68,y-r*.15+Math.sin(a)*r*.55);c.stroke()}},
  rattled:()=>{c.lineWidth=r*.1;[.18,.38,.58].forEach(q=>{c.beginPath();c.arc(x,y,r*q,0,7);c.stroke()})},
  sludged:()=>{c.fillStyle='#2a2228';c.beginPath();c.moveTo(x-r*.55,y-r*.4);c.lineTo(x+r*.55,y-r*.4);[.4,.1,-.25].forEach((q,i)=>{c.lineTo(x+r*q+r*.08,y-r*.3);c.quadraticCurveTo(x+r*q,y+r*(.3+i*.12),x+r*q-r*.08,y-r*.3)});c.lineTo(x-r*.55,y-r*.3);c.fill();c.fillStyle='#8a7a88';c.fillRect(x-r*.55,y-r*.46,r*1.1,r*.08)},
  calcified:()=>{c.beginPath();c.moveTo(x-r*.5,y+r*.5);c.lineTo(x-r*.35,y-r*.3);c.lineTo(x,y-r*.6);c.lineTo(x+r*.38,y-r*.25);c.lineTo(x+r*.5,y+r*.5);c.closePath();c.fill();c.strokeStyle='#8a8680';c.lineWidth=r*.07;c.beginPath();c.moveTo(x-r*.1,y-r*.45);c.lineTo(x+r*.05,y);c.lineTo(x-r*.1,y+r*.4);c.stroke()},
  gripped:()=>{c.lineWidth=r*.12;c.beginPath();c.arc(x,y,r*.45,.4,Math.PI*2-.4);c.stroke();c.beginPath();c.arc(x,y,r*.2,0,7);c.fill()},
  revealed:()=>{c.beginPath();c.moveTo(x,y-r*.6);c.lineTo(x+r*.5,y);c.lineTo(x,y+r*.6);c.lineTo(x-r*.5,y);c.closePath();c.stroke();c.beginPath();c.arc(x,y,r*.14,0,7);c.fill()}};
 (P[id]||(()=>{}))();c.restore()}
function statusIcon(c,x,y,r,id,t=1,stacks=0){c.save();c.fillStyle='rgba(18,14,22,.85)';c.beginPath();c.arc(x,y,r,0,7);c.fill();c.strokeStyle=HU.brassD;c.lineWidth=r*.1;c.stroke();
 glyph(c,id,x,y,r*.92);
 if(t<1){c.strokeStyle=STI[id][1];c.lineWidth=r*.14;c.beginPath();c.arc(x,y,r*1.1,-Math.PI/2,-Math.PI/2+Math.PI*2*t);c.stroke()}
 if(stacks){for(let i=0;i<3;i++){c.fillStyle=i<stacks?STI[id][1]:'rgba(244,234,212,.25)';c.beginPath();c.arc(x-r*.5+i*r*.5,y+r*1.45,r*.16,0,7);c.fill()}}
 c.restore()}

// ---- player vitals (bottom left): health tube, stamina under it, brass age medal, status row above
function vitals(c,x,y,s,o){const w=360*s;// medal
 c.fillStyle=HU.brass;c.beginPath();c.arc(x,y,30*s,0,7);c.fill();c.fillStyle=HU.glass;c.beginPath();c.arc(x,y,23*s,0,7);c.fill();c.fillStyle=HU.brassL;c.beginPath();c.arc(x,y,12*s,0,7);c.fill();
 const tx=x+36*s;c.fillStyle='rgba(18,14,22,.8)';hrr(c,tx,y-22*s,w,20*s,10*s);c.fill();c.fillStyle='#6a2a22';hrr(c,tx+3*s,y-19*s,w-6*s,14*s,7*s);c.fill();
 c.fillStyle=HU.hp;hrr(c,tx+3*s,y-19*s,(w-6*s)*o.hp,14*s,7*s);c.fill();c.fillStyle=HU.hpL;c.fillRect(tx+8*s,y-17*s,(w-16*s)*o.hp,3*s);
 c.strokeStyle=HU.brass;c.lineWidth=2*s;hrr(c,tx,y-22*s,w,20*s,10*s);c.stroke();
 // stamina: thin; a block drains it; at zero the guard breaks (cracked tube)
 const sw=w*.8;c.fillStyle='rgba(18,14,22,.8)';hrr(c,tx,y+4*s,sw,10*s,5*s);c.fill();c.fillStyle=o.guardBroken?'#8a3a30':HU.st;hrr(c,tx+2*s,y+6*s,Math.max(4*s,(sw-4*s)*o.st),6*s,3*s);c.fill();
 if(o.blockCost){c.fillStyle='rgba(244,234,212,.35)';c.fillRect(tx+2*s+(sw-4*s)*o.st,y+6*s,(sw-4*s)*o.blockCost,6*s)}
 if(o.guardBroken){c.strokeStyle=HU.cream;c.lineWidth=2*s;c.beginPath();c.moveTo(tx+sw*.3,y+3*s);c.lineTo(tx+sw*.33,y+9*s);c.lineTo(tx+sw*.3,y+15*s);c.moveTo(tx+sw*.6,y+3*s);c.lineTo(tx+sw*.57,y+10*s);c.lineTo(tx+sw*.61,y+15*s);c.stroke();txt(c,'GUARD BROKEN',tx+sw+10*s,y+15*s,{s:15*s,col:HU.wind,f:'700 '+(15*s)+'px '+FN.al})}
 (o.stat||[]).forEach((q,i)=>statusIcon(c,tx+14*s+i*36*s,y-46*s,13*s,q[0],q[1],q[2]))}

// ---- power dial (bottom right): two hand roundels, energy arc, charge ring, weave diamond
// o: {L:{p,charge,weapon,heavy}, R:{...}, energy:0..1, weaveReady, weaveSpent, overload}
function handRoundel(c,x,y,r,h,o={}){if(h.weapon){c.fillStyle='rgba(18,14,22,.85)';c.beginPath();c.arc(x,y,r,0,7);c.fill();c.strokeStyle=HU.brassD;c.lineWidth=3;c.stroke();
  c.strokeStyle='#c8c0b0';c.lineWidth=r*.12;c.beginPath();c.moveTo(x-r*.45,y+r*.45);c.lineTo(x+r*.45,y-r*.45);c.stroke();c.strokeStyle=HU.brass;c.beginPath();c.moveTo(x-r*.5,y+r*.1);c.lineTo(x-r*.1,y+r*.5);c.stroke();txt(c,h.weapon,x,y+r+22,{s:15,al:'center',col:'rgba(244,234,212,.7)'});return}
 const P=HU.PW[h.p];c.fillStyle='rgba(18,14,22,.85)';c.beginPath();c.arc(x,y,r,0,7);c.fill();
 if(h.charge>0)glow(c,x,y,r*(1.3+h.charge*.6),P[1],.25+h.charge*.35);
 c.fillStyle=P[1];c.beginPath();c.arc(x,y,r*.55,0,7);c.fill();c.fillStyle=P[2];c.beginPath();c.arc(x-r*.15,y-r*.15,r*.22,0,7);c.fill();
 // charge ring: light under the notch, heavy past it (notch at 40%), full at 100%
 c.strokeStyle='rgba(244,234,212,.18)';c.lineWidth=r*.16;c.beginPath();c.arc(x,y,r*.82,0,7);c.stroke();
 if(h.charge>0){c.strokeStyle=h.charge>=1?HU.cream:P[1];c.beginPath();c.arc(x,y,r*.82,-Math.PI/2,-Math.PI/2+Math.PI*2*h.charge);c.stroke()}
 const na=-Math.PI/2+Math.PI*2*.4;c.strokeStyle=HU.brassL;c.lineWidth=3;c.beginPath();c.moveTo(x+Math.cos(na)*r*.68,y+Math.sin(na)*r*.68);c.lineTo(x+Math.cos(na)*r*.98,y+Math.sin(na)*r*.98);c.stroke();
 c.strokeStyle=HU.brass;c.lineWidth=3;c.beginPath();c.arc(x,y,r,0,7);c.stroke();
 if(h.charge>=1){c.save();c.setLineDash([4,6]);c.strokeStyle=P[2];c.lineWidth=2;c.beginPath();c.arc(x,y,r*1.18,0,7);c.stroke();c.restore()}
 txt(c,P[0],x,y+r+22,{s:15,al:'center',col:'rgba(244,234,212,.8)'})}
function powerDial(c,x,y,s,o){const R=110*s;// energy arc behind
 c.fillStyle='rgba(18,14,22,.55)';c.beginPath();c.arc(x,y,R,0,7);c.fill();
 const a0=Math.PI*.8,a1=Math.PI*2.2,span=a1-a0;c.lineCap='round';c.strokeStyle='rgba(244,234,212,.15)';c.lineWidth=10*s;c.beginPath();c.arc(x,y,R,a0,a1);c.stroke();
 c.strokeStyle=o.overload?'#8a3a30':HU.cream;c.beginPath();c.arc(x,y,R,a0,a0+span*o.energy);c.stroke();
 if(o.weaveCost){const e=o.energy,cst=.14;const ok=e>=cst;c.strokeStyle=ok?ha(HU.wind,.95):'rgba(176,24,44,.9)';c.lineWidth=12*s;c.beginPath();c.arc(x,y,R,a0+span*Math.max(0,e-cst),a0+span*e);c.stroke()}
 c.lineCap='butt';for(let i=1;i<10;i++){const a=a0+span*i/10;c.strokeStyle='rgba(18,14,22,.8)';c.lineWidth=2;c.beginPath();c.moveTo(x+Math.cos(a)*(R-7*s),y+Math.sin(a)*(R-7*s));c.lineTo(x+Math.cos(a)*(R+7*s),y+Math.sin(a)*(R+7*s));c.stroke()}
 handRoundel(c,x-44*s,y,34*s,o.L);handRoundel(c,x+44*s,y,34*s,o.R);
 // quick-swap pips (HUD v1)
 for(let i=0;i<4;i++){c.fillStyle=i===o.slot?HU.brassL:'rgba(244,234,212,.3)';c.beginPath();c.arc(x-27*s+i*18*s,y-R*.68,4*s,0,7);c.fill()}
 if(o.weaveReady){const hx=o.weaveHand==='L'?x-44*s:x+44*s,P=HU.PW[(o.weaveHand==='L'?o.L:o.R).p];c.save();c.translate(hx,y-58*s);c.rotate(Math.PI/4);c.fillStyle=P[1];c.fillRect(-11*s,-11*s,22*s,22*s);c.strokeStyle=HU.cream;c.lineWidth=2;c.strokeRect(-11*s,-11*s,22*s,22*s);c.restore();glow(c,hx,y-58*s,30*s,P[1],.6)}
 if(o.overload){c.strokeStyle='#8a3a30';c.lineWidth=4;c.beginPath();c.arc(x,y,R+16*s,0,7);c.stroke();txt(c,'OVERLOAD SEAL',x,y-R-26*s,{s:15,al:'center',col:'#ff9a6a',f:'700 15px '+FN.al})}}

// ---- weave prompt (low centre): the string's step pips, the cancel window ring, the power diamond
// o: {steps:['Rising cut','Return cut','Cleave'], at: index done, p: power, win: 0..1 window left, state:'ready'|'spent'|'low'|'none'}
function weavePrompt(c,x,y,s,o){const n=o.steps.length,gap=150*s,x0=x-gap*(n-1)/2;
 c.strokeStyle='rgba(244,234,212,.25)';c.lineWidth=2*s;c.beginPath();c.moveTo(x0,y);c.lineTo(x0+gap*(n-1),y);c.stroke();
 o.steps.forEach((st,i)=>{const px=x0+i*gap,done=i<=o.at,next=i===o.at+1,fin=i===n-1;
  let col=done?HU.cream:'rgba(244,234,212,.25)';if(o.state==='spent'&&next)col=HU.PW[o.p][1];
  c.fillStyle='rgba(18,14,22,.85)';c.beginPath();c.arc(px,y,(fin?15:11)*s,0,7);c.fill();c.fillStyle=col;c.beginPath();c.arc(px,y,(fin?11:7)*s,0,7);c.fill();if(fin){c.strokeStyle=HU.brass;c.lineWidth=2*s;c.beginPath();c.arc(px,y,15*s,0,7);c.stroke()}
  txt(c,(o.state==='spent'&&next)?HU.PW[o.p][3]:st,px,y+50*s,{s:16*s,al:'center',col:(o.state==='spent'&&next)?HU.PW[o.p][2]:done?'rgba(244,234,212,.85)':'rgba(244,234,212,.45)',f:(o.state==='spent'&&next?'700 '+(19*s)+'px '+FN.cz:'600 '+(16*s)+'px '+FN.al),sh:1});
  if(next&&o.state!=='none'){// cancel window ring
   c.strokeStyle=o.state==='low'?'rgba(244,234,212,.4)':HU.wind;c.lineWidth=3*s;c.beginPath();c.arc(px,y,(22+o.win*14)*s,0,7);c.stroke();
   if(o.state==='ready'||o.state==='spent'){const P=HU.PW[o.p];c.save();c.translate(px,y-42*s);c.rotate(Math.PI/4);c.fillStyle=P[1];c.fillRect(-10*s,-10*s,20*s,20*s);c.strokeStyle=HU.cream;c.lineWidth=2;c.strokeRect(-10*s,-10*s,20*s,20*s);c.restore();glow(c,px,y-42*s,30*s,P[1],o.state==='spent'?.9:.5)}
   if(o.state==='low'){c.save();c.translate(px,y-42*s);c.rotate(Math.PI/4);c.strokeStyle='rgba(244,234,212,.4)';c.setLineDash([4,4]);c.lineWidth=2;c.strokeRect(-10*s,-10*s,20*s,20*s);c.restore()}}})
}
