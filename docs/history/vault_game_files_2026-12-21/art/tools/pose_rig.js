// Slice pose rig: side view, facing right, Blend proportions (about 1:7 heads), Workshop toon (flat bands, no outlines).
// Angles in degrees: limbs measured from straight down, positive swings forward (to the right). lean: torso forward tilt.
(function(){
const mix=(a,b,t)=>{const A=parseInt(a.slice(1),16),B=parseInt(b.slice(1),16);const c=i=>Math.round(((A>>i)&255)*(1-t)+((B>>i)&255)*t);return '#'+((1<<24)+(c(16)<<16)+(c(8)<<8)+c(0)).toString(16).slice(1)};
const dk=(c,t=.28)=>mix(c,'#000000',t),lt=(c,t=.18)=>mix(c,'#ffffff',t);
const R=d=>d*Math.PI/180;const f=n=>n.toFixed(1);
const P=(a,L,o)=>[o[0]+Math.sin(R(a))*L,o[1]+Math.cos(R(a))*L];
function seg(a,b,w1,w2,col,shadeSide){const dx=b[0]-a[0],dy=b[1]-a[1],L=Math.hypot(dx,dy)||1,nx=-dy/L,ny=dx/L;
 const p=[[a[0]+nx*w1,a[1]+ny*w1],[b[0]+nx*w2,b[1]+ny*w2],[b[0]-nx*w2,b[1]-ny*w2],[a[0]-nx*w1,a[1]-ny*w1]];
 let s=`<path d="M${p.map(q=>f(q[0])+' '+f(q[1])).join(' L')} Z" fill="${col}"/><circle cx="${f(b[0])}" cy="${f(b[1])}" r="${f(w2)}" fill="${col}"/><circle cx="${f(a[0])}" cy="${f(a[1])}" r="${f(w1)}" fill="${col}"/>`;
 if(shadeSide){const q=[[a[0]-nx*w1*.1,a[1]-ny*w1*.1],[b[0]-nx*w2*.1,b[1]-ny*w2*.1],p[2],p[3]];s+=`<path d="M${q.map(z=>f(z[0])+' '+f(z[1])).join(' L')} Z" fill="${dk(col,.18)}"/>`}
 return s}
const DIM={head:13,neck:8,torso:60,uarm:33,farm:31,thigh:46,shin:45,foot:15};
window.figurePose=function(C,k,opt={}){
 const lean=(k.lean||0)+(C.leanBias||0),rot=k.rot||0;
 const two=C.twoHand&&k.two!==false;
 let aFu=k.aFu??4,aFf=k.aFf??10,aBu=k.aBu??-4,aBf=k.aBf??4;
 aFu+=C.armBias||0;aFf+=C.armBias||0;aBu+=C.armBias||0;aBf+=C.armBias||0;
 if(two&&k.aFu!==undefined&&Math.abs(k.aFu)>40){aBu=aFu-8;aBf=aFf-6}
 const hip=[0,0];
 const sh=P(180-lean,DIM.torso,hip);// shoulder: up and forward with lean
 const nk=P(180-lean-(k.neck||0)*.5,DIM.neck,sh);
 const hd=P(180-lean-(k.tH||0)-(C.headBias||0),DIM.head,nk);
 const legs=['B','F'].map(sd=>{const t=k['l'+sd+'t']??0,s=k['l'+sd+'s']??0;const kn=P(t,DIM.thigh,hip),an=P(s,DIM.shin,kn),toe=P(s+90-(k['l'+sd+'f']||0),DIM.foot,an);return{kn,an,toe}});
 const arms=[['B',aBu,aBf],['F',aFu,aFf]].map(([sd,u,fa])=>{const el=P(u,DIM.uarm,sh),hn=P(fa,DIM.farm,el);return{el,hn,fa}});
 // collect points to ground the figure (lowest point to y=0) after whole-body rotation
 const rotP=p=>{const c=Math.cos(R(rot)),s=Math.sin(R(rot));return [p[0]*c-p[1]*s,p[0]*s+p[1]*c]};
 const all=[hd,sh,...legs.flatMap(l=>[l.kn,l.an,l.toe]),...arms.flatMap(a=>[a.el,a.hn])].map(rotP);
 const lowest=Math.max(...all.map(p=>p[1]))+(k.air||0)*-1;
 const ty=-lowest+(k.y||0);
 const stone=k.stone,col=x=>stone?(x==='dark'?'#c9c4b8':'#e9e5dc'):x;
 const skin=col(C.skin),cl=col(C.cloth),cl2=col(C.cloth2||dk(C.cloth,.12)),leg=col(C.legs||'#4a4038'),boot=col(C.boot||'#3a2c22'),hair=col(C.hair||'#3b2a1e');
 const bk=c=>stone?'#bdb8ac':dk(c,.3);
 let s='';
 // back arm, back leg
 const A=arms[0],L0=legs[0];
 s+=seg(sh,A.el,6,5,bk(C.sleeve?col(C.sleeve):cl))+seg(A.el,A.hn,5,4.2,bk(C.sleeve?col(C.sleeve):cl))+`<circle cx="${f(A.hn[0])}" cy="${f(A.hn[1])}" r="5" fill="${bk(skin)}"/>`;
 s+=seg(hip,L0.kn,8,6.5,bk(leg))+seg(L0.kn,L0.an,6.5,5,bk(leg))+seg(L0.an,L0.toe,5.5,4,bk(boot));
 // cape behind
 if(C.cape)s+=`<path d="M${f(sh[0]-4)} ${f(sh[1])} Q${f(sh[0]-26-(k.capeFly||0))} ${f(sh[1]+40)} ${f(hip[0]-20-(k.capeFly||0)*1.6)} ${f(hip[1]+30)} L${f(hip[0]-2)} ${f(hip[1]+10)} Z" fill="${col(C.cape)}"/>`;
 // torso
 s+=seg(hip,sh,11,13,cl,true);
 if(C.tabard)s+=seg([hip[0]+1,hip[1]+16],[sh[0]+1,sh[1]+12],9,10,col(C.tabard));
 if(C.sash)s+=seg(P(180-lean,12,hip),P(180-lean,40,hip),3,3,col(C.sash));
 if(C.plate)s+=`<circle cx="${f(sh[0])}" cy="${f(sh[1]+3)}" r="11" fill="${col(C.plate)}"/>`;
 // front leg
 const L1=legs[1];s+=seg(hip,L1.kn,8,6.5,leg,true)+seg(L1.kn,L1.an,6.5,5,leg,true)+seg(L1.an,L1.toe,5.5,4,boot);
 // neck + head
 s+=seg(sh,nk,4,4,skin);
 const hr=DIM.head*(C.headScale||1);
 if(C.skull){s+=`<g transform="translate(${f(hd[0])} ${f(hd[1])}) rotate(${f(lean+(k.tH||0)+(C.headBias||0))})"><ellipse rx="${hr*1.05}" ry="${hr*.9}" fill="${col('#e8e0d0')}"/><ellipse cx="${hr*.5}" cy="${hr*.35}" rx="${hr*.6}" ry="${hr*.4}" fill="${col('#d8d0c0')}"/><circle cx="${hr*.35}" cy="-2" r="3" fill="${stone?'#c9c4b8':'#1a1612'}"/><path d="M-4 ${-hr*.7} Q-${hr*1.4} ${-hr*1.6} -${hr*1.8} ${-hr*.6}" stroke="${col('#c8c0b0')}" stroke-width="4" fill="none"/></g>`}
 else{s+=`<circle cx="${f(hd[0])}" cy="${f(hd[1])}" r="${hr}" fill="${skin}"/><path d="M${f(hd[0])} ${f(hd[1]-hr)} A${hr} ${hr} 0 0 0 ${f(hd[0])} ${f(hd[1]+hr)} Z" fill="${dk(skin,.14)}" opacity="${stone?.5:1}" transform="rotate(${f(lean)} ${f(hd[0])} ${f(hd[1])})"/>`;
  // brow ridge (hard brows) and nose toward facing
  s+=`<g transform="translate(${f(hd[0])} ${f(hd[1])}) rotate(${f(lean+(k.tH||0))})"><rect x="${hr*.25}" y="-4" width="${hr*.78}" height="3.2" fill="${stone?'#c9c4b8':dk(hair,.2)}"/><path d="M${hr*.92} -2 L${hr*1.18} 4 L${hr*.92} 6 Z" fill="${skin}"/>`;
  if(C.hood)s+=`<path d="M-${hr*1.15} ${hr*.9} Q-${hr*1.3} -${hr*1.4} ${hr*.2} -${hr*1.25} Q${hr*1.1} -${hr*1.1} ${hr*1.0} -${hr*.2} L${hr*.4} -${hr*.3} Q${hr*.3} ${hr*.4} -${hr*.2} ${hr*1.1} Z" fill="${col(C.hood)}"/>`;
  else if(C.helm)s+=`<path d="M-${hr*1.1} ${hr*.3} Q-${hr*1.2} -${hr*1.3} ${hr*.1} -${hr*1.2} Q${hr*1.15} -${hr*1.1} ${hr*1.1} -${hr*.1} L${hr*.2} -${hr*.1} L${hr*.2} ${hr*.6} Z" fill="${col(C.helm)}"/>`;
  else s+=`<path d="M-${hr*1.05} ${hr*.35} Q-${hr*1.15} -${hr*1.25} ${hr*.2} -${hr*1.12} Q${hr*1.05} -${hr*.95} ${hr*.85} -${hr*.45} L${hr*.2} -${hr*.55} Q-${hr*.3} -${hr*.2} -${hr*.5} ${hr*.5} Z" fill="${hair}"/>`;
  if(C.mask)s+=`<path d="M${hr*.1} -${hr*.6} L${hr*1.05} -${hr*.5} L${hr*1.1} ${hr*.15} L${hr*.1} ${hr*.1} Z" fill="${col(C.mask)}"/>`;
  s+=`</g>`}
 // weapon then front arm
 const F=arms[1];const wa=(k.w!==undefined?k.w-90:F.fa-70)+(C.wBias||0);
 if(C.weapon&&k.noWeapon!==true){const wl={sword:70,longsword:96,knife:24,club:46,pole:110}[C.weapon]||0;
  const tip=P(wa+90,wl,F.hn),grip=P(wa+90,-14,F.hn),wc=col(C.weapon==='club'?'#6a4a30':'#a8adb4');
  if(C.weapon==='pole')s+=seg(grip,tip,2,2,col('#3a2c22'))+`<rect x="${f(tip[0]-5)}" y="${f(tip[1]-6)}" width="10" height="10" fill="${col('#f6c46a')}"/>`;
  else s+=seg(grip,F.hn,2.4,2.4,col('#3a2c22'))+seg(F.hn,tip,C.weapon==='club'?4:2.6,C.weapon==='club'?6:1.2,wc)+(C.weapon!=='knife'&&C.weapon!=='club'?seg(P(wa,8,F.hn),P(wa+180,8,F.hn),2,2,col('#5a4232')):'');
  if(k.trail)s+=`<path d="M${f(P(wa+90-60,wl,F.hn)[0])} ${f(P(wa+90-60,wl,F.hn)[1])} A${wl} ${wl} 0 0 1 ${f(tip[0])} ${f(tip[1])}" stroke="${C.trail||'#fff2d0'}" stroke-width="6" fill="none" opacity=".55"/>`}
 if(C.claws)s+=[0,1,2].map(i=>seg(F.hn,P(F.fa+20+i*14,14,F.hn),1.6,.6,col('#e8e0d0'))).join('');
 s+=seg(sh,F.el,6,5,C.sleeve?col(C.sleeve):cl,true)+seg(F.el,F.hn,5,4.2,C.sleeve?col(C.sleeve):cl,true)+`<circle cx="${f(F.hn[0])}" cy="${f(F.hn[1])}" r="5" fill="${skin}"/>`;
 if(C.handGlow&&!stone)s+=`<circle cx="${f(F.hn[0])}" cy="${f(F.hn[1])}" r="${k.cast?16:9}" fill="${C.handGlow}" opacity=".45"/><circle cx="${f(F.hn[0])}" cy="${f(F.hn[1])}" r="${k.cast?7:4}" fill="${C.handGlow}"/>`;
 if(C.scarf)s+=seg(P(180-lean,DIM.torso-4,hip),P(180-lean-60-(k.capeFly||0)*2,22,P(180-lean,DIM.torso-4,hip)),5,3,col(C.scarf));
 // effects
 let fx='';
 if(k.wound&&!stone){const w=P(180-lean,DIM.torso*.6,hip);fx+=C.goo?`<circle cx="${f(w[0]+6)}" cy="${f(w[1])}" r="6" fill="#100c14"/><path d="M${f(w[0]+6)} ${f(w[1])} l3 12" stroke="#100c14" stroke-width="3"/>`:`<circle cx="${f(w[0]+8)}" cy="${f(w[1])}" r="9" fill="#fff4d0" opacity=".55"/><circle cx="${f(w[0]+8)}" cy="${f(w[1])}" r="3.5" fill="#fffaea"/>`}
 if(k.flash)fx+=`<circle cx="10" cy="-50" r="80" fill="#ffffff" opacity=".5"/><circle cx="10" cy="-50" r="45" fill="#ffffff" opacity=".6"/>`;
 if(k.dust)fx+=`<ellipse cx="0" cy="${f(-ty+2)}" rx="60" ry="6" fill="#e9e5dc" opacity=".7"/>`;
 return `<g transform="translate(0 ${f(ty)}) rotate(${rot})">${s}</g>${fx?`<g transform="translate(0 ${f(ty)})">${fx}</g>`:''}`;
};
// keyframes per action (name, ms hold at 30 fps)
window.ACTIONS={
 idle:[['Breath in',{lean:2,aFu:4,aFf:12,aBu:-4,aBf:4,lBt:-5,lBs:-5,lFt:6,lFs:5}],['Breath out',{lean:3,y:1.5,tH:3,aFu:5,aFf:16,aBu:-3,aBf:7,lBt:-5,lBs:-5,lFt:6,lFs:5}]],
 walk:[['Contact',{lean:4,lFt:28,lFs:18,lBt:-22,lBs:-40,lBf:-20,aFu:-22,aFf:-8,aBu:24,aBf:38}],['Down',{lean:5,y:3,lFt:16,lFs:4,lBt:-16,lBs:-58,lBf:-10,aFu:-12,aFf:0,aBu:14,aBf:26}],['Passing',{lean:4,lFt:-2,lFs:-6,lBt:24,lBs:-28,aFu:0,aFf:10,aBu:0,aBf:10}],['Up',{lean:3,y:-3,lFt:-16,lFs:-14,lFf:-15,lBt:30,lBs:14,aFu:14,aFf:30,aBu:-16,aBf:-6}]],
 attack:[['Wind-up',{lean:-8,tH:-4,aFu:170,aFf:215,aBu:40,aBf:70,lFt:22,lFs:12,lBt:-24,lBs:-20,w:215,capeFly:4}],['Strike',{lean:16,tH:6,aFu:80,aFf:95,aBu:-20,aBf:0,lFt:34,lFs:16,lBt:-28,lBs:-34,w:100,trail:1,capeFly:10}],['Follow-through',{lean:20,aFu:30,aFf:40,aBu:-30,aBf:-10,lFt:36,lFs:18,lBt:-30,lBs:-36,w:50}],['Recover',{lean:6,aFu:40,aFf:80,aBu:10,aBf:40,lFt:18,lFs:8,lBt:-16,lBs:-16,w:110}]],
 hit:[['Impact',{lean:-16,tH:-18,aFu:-30,aFf:-10,aBu:30,aBf:50,lFt:16,lFs:20,lBt:-10,lBs:-6,wound:1,capeFly:8}],['Recoil',{lean:-22,tH:-10,y:0,aFu:-20,aFf:10,aBu:20,aBf:40,lFt:26,lFs:30,lBt:-24,lBs:-20,wound:1}],['Recover',{lean:4,aFu:30,aFf:70,aBu:0,aBf:30,lFt:16,lFs:8,lBt:-14,lBs:-14,w:100,wound:1}]],
 death:[['Stagger',{lean:-14,tH:-20,aFu:-10,aFf:10,aBu:30,aBf:40,lFt:10,lFs:24,lBt:-14,lBs:-10,wound:1,noWeapon:true}],['Knees go',{lean:18,tH:20,aFu:10,aFf:30,aBu:-10,aBf:20,lFt:80,lFs:-10,lBt:10,lBs:-80,lBf:-60,wound:1,noWeapon:true}],['Flash',{lean:24,tH:26,aFu:20,aFf:40,aBu:0,aBf:30,lFt:84,lFs:-8,lBt:6,lBs:-84,lBf:-60,flash:1,noWeapon:true}],['White stone',{lean:24,tH:26,aFu:20,aFf:40,aBu:0,aBf:30,lFt:84,lFs:-8,lBt:6,lBs:-84,lBf:-60,stone:1,dust:1,noWeapon:true}]],
 flee:[['Push off',{lean:22,tH:-6,lFt:-20,lFs:-30,lBt:40,lBs:0,aFu:-50,aFf:-30,aBu:60,aBf:100,capeFly:10}],['Air',{lean:24,air:6,lFt:40,lFs:10,lBt:-40,lBs:-90,aFu:50,aFf:100,aBu:-50,aBf:-30,capeFly:14}],['Land',{lean:20,lFt:30,lFs:20,lBt:-30,lBs:-60,aFu:20,aFf:60,aBu:-20,aBf:0,capeFly:10}],['Cower',{lean:30,tH:30,y:0,lFt:90,lFs:-20,lBt:40,lBs:-80,lBf:-50,aFu:150,aFf:200,aBu:140,aBf:190}]],
};
})();
