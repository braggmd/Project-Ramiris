import html
PAINT=open('sb_paint.js').read()
CARDS=[
('Prologue','Echoes of the First King','Festival night in the Ring. The Dais in King\'s blue, the lamp row lit, the second moon rising, and a child small at the crawl-gap.',r"""
sky(c,SKY.dusk);moon(c,470,95,46,{halo:.3});skyline(c,215,'#3b3450',301,{hmin:40,hmax:110,lit:.4});paving(c,230,mix(PAL.stone,'#c7735a',.18),{vx:300});
balcony(c,120,150,360,{wall:65,col:'#4a4058'});for(let i=0;i<7;i++)fig(c,140+i*52,150,30,{col:PAL.cultGrey,hood:'#7c7e88',L:-1});
dais(c,300,272,200,44);for(let i=0;i<8;i++)lamp(c,20+i*86,236,56,1);crowd(c,300,26,302,46,{x0:20,x1:620,dy:30});
c.fillStyle='#120f22';c.fillRect(210,262,30,12);fig(c,226,274,22,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:-1});vignette(c,.55)"""),
('Act 1','After the Festival','The First King\'s temple at dusk. A column of light onto the stone, and the first heat and cold in a young pair of hands.',r"""
rect(c,0,0,W,H,'#2a2232');beam(c,330,0,330,300,60,220,'#e0905a',.3);for(let i=0;i<4;i++){part(c,()=>{c.rect(60+i*160,30,34,300)},mix(PAL.stone,'#2a2232',.45),-1)}
rect(c,0,300,W,60,'#3a3040');part(c,()=>{c.roundRect(270,230,120,70,8)},PAL.stone,-1);
fig(c,330,300,150,{col:'#5a6a7a',hair:'#3a2a20',robe:false,arms:[-.9,.9],L:-1});flames(c,282,230,40,60,PAL.pyre,11,{n:10});glow(c,282,215,40,PAL.pyre,.5);
glow(c,380,220,40,PAL.frost,.6);for(let i=0;i<8;i++){c.save();c.translate(380+(i%3-1)*10,212-i*5);c.rotate(i);poly(c,[0,-6,3,0,0,6,-3,0],PAL.frost);c.restore()}vignette(c,.55)"""),
('Act 2','Pressure Returns','The Spine gate held against a Beast assault. Crane lines overhead crackle with Volt.',r"""
sky(c,SKY.dusk);for(let i=0;i<3;i++){rect(c,80+i*210,40,6,200,PAL.iron)}c.strokeStyle=PAL.iron;c.lineWidth=2;c.beginPath();c.moveTo(0,70);c.lineTo(640,90);c.stroke();
c.save();c.globalCompositeOperation='lighter';c.strokeStyle=rgba(PAL.volt,.9);c.lineWidth=2.5;c.beginPath();c.moveTo(80,74);c.lineTo(140,110);c.lineTo(170,92);c.lineTo(230,140);c.lineTo(250,126);c.lineTo(300,170);c.stroke();c.restore();glow(c,190,110,80,PAL.volt,.35);
rect(c,0,240,W,120,'#4a3e3a');part(c,()=>{c.rect(250,120,140,130)},PAL.slate,-1);rect(c,285,170,70,80,'#1a1622');
for(let i=0;i<9;i++)fig(c,30+i*68,240,40,{sil:PAL.goo,robe:false,arms:[.9,-.9],lean:(i%3-1)*.2});for(let i=0;i<6;i++)fig(c,90+i*90,310,70,{col:PAL.guard,helm:'#3a5a8a',robe:false,L:-1,dir:-1});vignette(c,.55)"""),
('Act 3','The Open Board','The world past the wall: roads out of the city, and far off the seven labyrinths showing their colours on the horizon.',r"""
sky(c,SKY.dusk);const C=[PAL.pyre,PAL.frost,PAL.volt,PAL.aqua,PAL.thrum,PAL.draw,PAL.dawn];C.forEach((col,i)=>{const x=50+i*90,y=170+Math.sin(i*1.7)*10;beam(c,x,y,x,y-120,6,30,col,.5);glow(c,x,y,24,col,.7)});
poly(c,[0,190,120,160,260,182,400,150,520,176,640,160,640,230,0,230],'#4a4058');rect(c,0,220,W,140,'#5a6a48');
c.fillStyle=mix(PAL.cobble,'#c7735a',.2);poly(c,[300,360,340,360,330,220,322,220],mix(PAL.cobble,'#c7735a',.2));poly(c,[0,330,40,360,330,224,324,224],mix(PAL.cobble,'#c7735a',.2));
fig(c,520,330,110,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:-1,dir:1,cape:'#4a3a2a'});vignette(c,.5)"""),
('Act 4','The Clock','Late dusk in the plaza. The second moon cracked white, and the lamps going out one by one.',r"""
sky(c,SKY.blue);stars(c,60,41,160);moon(c,450,100,70,{halo:.4,crack:1});skyline(c,240,'#221e36',402,{hmin:40,hmax:110,lit:.2});paving(c,250,mix(PAL.stone,'#4a4060',.35),{vx:200});
for(let i=0;i<9;i++){const x=40+i*70,t=i/8;lamp(c,x,262+i*8,70-i*2,t<.55?1:(t<.7?.3:0))}fig(c,560,350,110,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:-1,dir:-1});vignette(c,.55)"""),
('Act 5','The Celestial','The moon gate: one line of Dawnlight across a black-violet sky, and something vast behind the prison moon.',r"""
sky(c,['#06050b','#120c20','#1d1430','#2a1a40']);stars(c,140,51,H);c.save();c.globalAlpha=.55;mass(c,400,120,380,200,'#2a1840',23,{limbs:9});c.restore();eyes(c,400,96,7,30,4,.4);moon(c,400,130,56,{col:'#cfc8d8',halo:.25});
c.save();c.globalCompositeOperation='lighter';c.fillStyle=rgba(PAL.dawn,.9);c.fillRect(0,236,W,3);c.restore();glow(c,400,237,60,'#fff6dc',.5);rect(c,0,300,W,60,'#1a1622');fig(c,400,304,46,{col:'#5a6a7a',hair:'#3a2a20',robe:false,L:0});vignette(c,.55)"""),
('Epilogue','After','Dawn over the Ring with the lamps relit and one moon. The green reaches a little further than it did.',r"""
sky(c,SKY.dawn);moon(c,540,70,26,{halo:.2});c.fillStyle='#5c8c56';c.beginPath();c.ellipse(320,380,520,140,0,0,7);c.fill();skyline(c,250,'#6a5a68',701,{hmin:30,hmax:90,lit:.6});
for(let i=0;i<8;i++)lamp(c,30+i*84,262,40,.8);crowd(c,300,30,702,40,{x0:30,x1:610,dy:20});glow(c,600,40,260,'#f3d6a8',.35);vignette(c,.4)"""),
]
cards=[];js=[]
for i,(kick,title,desc,draw) in enumerate(CARDS,1):
    cards.append(f'<figure class="card"><canvas id="t{i}" width="1920" height="1080" role="img" aria-label="{html.escape(kick)}: {html.escape(title)}. {html.escape(desc)}"></canvas><figcaption><b>{html.escape(kick)} · {html.escape(title)}</b><span>{html.escape(desc)}</span></figcaption></figure>')
    js.append(f'{{k:{kick!r},t:{title!r},d:(c)=>{{{draw}}}}}')
out=f"""<title>Ramiris Act Title Cards</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Cinzel:wght@500;700&family=Alegreya+Sans:wght@500;700&family=Bricolage+Grotesque:opsz,wght@12..96,700&family=Source+Sans+3:wght@400;600&family=JetBrains+Mono:wght@600&display=swap">
<style>
:root{{--bg:#17182a;--panel:#212338;--line:#34364f;--fg:#ede4d4;--muted:#a59fb2;--brass:#d2a862;color-scheme:dark}}
body{{background:var(--bg);color:var(--fg);font:15px/1.55 "Source Sans 3",system-ui,sans-serif}}
.wrap{{max-width:1180px;margin:0 auto;padding-block:36px 72px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px));display:flex;flex-direction:column;gap:28px}}
.eyebrow{{font:600 12px/1.3 "JetBrains Mono",monospace;letter-spacing:.12em;text-transform:uppercase;color:var(--brass)}}
h1{{font:700 clamp(32px,5vw,52px)/1.04 "Bricolage Grotesque",system-ui,sans-serif;margin:6px 0 10px}}
header p{{max-width:72ch;margin:0;color:var(--muted)}}
.cards{{display:flex;flex-direction:column;gap:30px}}
.card{{margin:0;display:flex;flex-direction:column;gap:10px;min-width:0}}
.card canvas{{width:100%;max-width:100%;aspect-ratio:16/9;border-radius:4px;background:#0b0a12;display:block}}
figcaption{{display:flex;flex-direction:column;gap:2px;max-width:80ch}}
figcaption b{{font:700 16px "Bricolage Grotesque",system-ui,sans-serif}}
figcaption span{{color:var(--muted)}}
.rules{{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:12px 24px;font-size:14px;color:var(--muted);border-top:1px solid var(--line);padding-top:18px}}
.rules b{{display:block;font:600 11px "JetBrains Mono",monospace;letter-spacing:.1em;text-transform:uppercase;color:var(--brass)}}
.rules p{{margin:0}}
</style>
<div class="wrap"><header><div class="eyebrow">Splash art · v1 DRAFT · 7 cards</div><h1>Act Title Cards</h1>
<p>One card for each chapter break, from the Prologue to the Epilogue, in the Workshop toon dusk look. Each card names the act in the same lettering family as the logo tests, sits over one scene that sums the act up, and keeps the lower left clear for the text.</p></header>
<section class="cards">{''.join(cards)}</section>
<div class="rules">
<div><b>Lettering</b><p>Act label in Alegreya Sans, tracked wide. Title in Cinzel, brass light (#E8C88A) with a soft dark drop. Swap for the final logo face once Oriid picks it.</p></div>
<div><b>Timing</b><p>Uses the UI motion story token: 600 ms fade in, hold 2.4 s, 600 ms fade out. Reduced motion uses a plain cut and the same hold.</p></div>
<div><b>Safe area</b><p>Text sits inside the lower-left third with a 6 percent margin, clear of the subtitle band. Scenes keep their focal point in the right two thirds.</p></div>
<div><b>Light</b><p>Dusk for the Prologue to Act 4, black-violet with Dawnlight for Act 5, dawn only for the Epilogue. Power colours use the locked hexes.</p></div>
</div></div>
<script>
{PAINT}
const CARDS=[{','.join(js)}];
function letter(c,k,t){{c.save();const g=c.createLinearGradient(0,H*.55,0,H);g.addColorStop(0,'rgba(10,8,20,0)');g.addColorStop(1,'rgba(10,8,20,.65)');c.fillStyle=g;c.fillRect(0,H*.55,W,H*.45);
c.fillStyle='rgba(237,228,212,.85)';c.font='700 11px "Alegreya Sans", sans-serif';c.letterSpacing='4px';c.fillText(k.toUpperCase(),38,H-86);
c.shadowColor='rgba(10,8,20,.7)';c.shadowBlur=10;c.shadowOffsetY=2;c.fillStyle='#e8c88a';c.letterSpacing='1px';let fs=40;c.font=`700 ${{fs}}px Cinzel, Georgia, serif`;while(c.measureText(t).width>W*.6&&fs>22){{fs-=2;c.font=`700 ${{fs}}px Cinzel, Georgia, serif`}}c.fillText(t,36,H-44);
c.shadowColor='transparent';c.fillStyle='rgba(232,200,138,.7)';c.fillRect(38,H-74,46,2);c.restore()}}
function draw(){{CARDS.forEach((cd,i)=>{{const c=document.getElementById('t'+(i+1)).getContext('2d');c.setTransform(3,0,0,3,0,0);c.clearRect(0,0,W,H);try{{cd.d(c);letter(c,cd.k,cd.t)}}catch(e){{console.error(e)}}}})}}
draw();Promise.all([document.fonts.load('700 40px Cinzel'),document.fonts.load('700 11px "Alegreya Sans"')]).then(draw,()=>{{}});
</script>
"""
open('act_title_cards.html','w').write(out)
