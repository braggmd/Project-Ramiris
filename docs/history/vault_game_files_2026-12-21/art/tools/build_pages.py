import json,sys
eng=open('portrait_engine.js').read(); cast=open('cast_data.js').read()
CSS='''<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Cinzel:wght@600;700&family=Alegreya+Sans:wght@400;500;700&display=swap" rel="stylesheet">
<style>
/* Layout: one band per character, five portraits in a row that wraps on phones */
:root{--bg:#efe7da;--fg:#2a2420;--mut:#6d6458;--card:#fbf6ee;--line:#dccfbb;--acc:#9a5a1c;--chip:#e6dccb;--ink:#2a2420;
 --disp:Cinzel,Georgia,serif;--body:"Alegreya Sans",system-ui,sans-serif}
@media (prefers-color-scheme:dark){:root:not([data-theme="light"]){--bg:#15161d;--fg:#ece6da;--mut:#a9a294;--card:#1e1f28;--line:#33354a;--acc:#e8b060;--chip:#2a2c38;color-scheme:dark}}
:root[data-theme="dark"]{--bg:#15161d;--fg:#ece6da;--mut:#a9a294;--card:#1e1f28;--line:#33354a;--acc:#e8b060;--chip:#2a2c38;color-scheme:dark}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--fg);font:15px/1.5 var(--body)}
.wrap{max-width:1200px;margin:0 auto;padding-block:28px 48px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px))}
.eyebrow{font-size:12px;letter-spacing:.08em;text-transform:uppercase;color:var(--acc)}
h1{font:700 30px/1.2 var(--disp);margin:4px 0 8px;text-wrap:balance}
.lede{color:var(--mut);max-width:780px;margin:0 0 6px}
h2{font:700 21px/1.3 var(--disp);margin:36px 0 6px}
.char{display:grid;grid-template-columns:220px 1fr;gap:18px;padding:18px 0;border-top:1px solid var(--line)}
.char h3{font:700 18px/1.25 var(--disp);margin:0}
.role{color:var(--acc);font-size:13px;margin:2px 0 6px}
.char p{margin:0;color:var(--mut);font-size:14px}
.row{display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:10px;min-width:0}
.row.r7{grid-template-columns:repeat(7,minmax(0,1fr))}
figure{margin:0;min-width:0}
figure svg{display:block;width:100%;height:auto;border-radius:6px}
figcaption{font-size:12px;color:var(--mut);text-align:center;margin-top:4px;letter-spacing:.04em}
.legend{display:flex;flex-wrap:wrap;gap:8px;margin:10px 0 0}
.legend span{background:var(--chip);border-radius:20px;padding:3px 10px;font-size:13px}
.mock{margin-top:14px;max-width:900px;border-radius:10px;overflow:hidden;position:relative}
.mock svg{display:block;width:100%;height:auto}
ul.rules{color:var(--mut);max-width:820px;padding-left:20px}
@media (max-width:760px){.char{grid-template-columns:1fr}.row,.row.r7{grid-template-columns:repeat(3,minmax(0,1fr))}}
</style>'''
def page(title,body,script):
    return f'''<title>{title}</title>
<meta name="claude:viewport-fit-sides" content="cover">
{CSS}
<div class="wrap">{body}</div>
<script>{eng}</script><script>{cast}</script><script>{script}</script>
'''
which=sys.argv[1]
if which=='dialogue':
    body='''<div class="eyebrow">Draft · Workshop toon look · dialogue portraits</div>
<h1>Dialogue Portraits</h1>
<p class="lede">Twelve main characters, each with five expressions for the dialogue box: neutral, glad, angry, afraid and sly. They are painted in the locked look: flat toon bands with no outlines, the dusk key light from the left, hard brows and jaws, slightly lean faces. Looks follow the cast lineup. Every face is built from the same rig, so new expressions or new characters cost minutes, not days.</p>
<div class="legend"><span>Neutral</span><span>Glad</span><span>Angry</span><span>Afraid</span><span>Sly</span></div>
<h2>In the dialogue box</h2>
<p class="lede">How a portrait sits in play: bottom left, over the scene, with the speaker's name on a brass tab. The portrait swaps expression on the line that changes mood.</p>
<div class="mock" id="mock"></div>
<h2>The cast</h2>
<div id="cast"></div>
<h2>Rules I followed</h2>
<ul class="rules">
<li>Wade never speaks, so his faces are held back: the glad one is barely a smile, and his anger lives in the brows.</li>
<li>Cassius never raises his voice: his angry face is a narrowing, not a shout. Scarlet pupils and silver hair per the cast lineup.</li>
<li>Saiya's sly face is her lie-tell: the eyes slide away while she turns the crescent pin.</li>
<li>Rabbit Folk are people first: Irena has long ears and a slight muzzle, no costume.</li>
<li>Brin Calder stands in for the four household parents, who share the same rig with their own looks.</li>
<li>Power colours appear only on hands and tools (Pyre on the player's hand, Volt on Rhen's spear, Thrum in Kaelin's shard, Aqua on Lirael's staff).</li>
</ul>'''
    script='''let u=0;const host=document.getElementById('cast');
CAST.forEach(c=>{const d=document.createElement('section');d.className='char';
 d.innerHTML=`<div><h3>${c.n}</h3><div class="role">${c.role}</div><p>${c.notes}</p></div><div class="row">${EXPR5.map(([e,l])=>`<figure>${portrait(c.cfg,e,'p'+(u++))}<figcaption>${l}</figcaption></figure>`).join('')}</div>`;host.appendChild(d)});
// mock dialogue box
const k=CAST.find(c=>c.id==='katrina');
const p=portrait(k.cfg,'afraid','mk').replace('<svg ','<svg x="40" y="150" width="230" height="276" ');
document.getElementById('mock').innerHTML=`<svg viewBox="0 0 900 460" role="img" aria-label="Dialogue box mock-up with Katrina">
<rect width="900" height="460" fill="#2d2f4d"/><rect y="180" width="900" height="140" fill="#5a4466"/><rect y="320" width="900" height="140" fill="#c7735a"/>
<path d="M0 330 L0 300 L60 300 L60 270 L80 254 L100 270 L100 296 L170 296 L170 240 L186 222 L202 240 L202 290 L300 290 L300 260 L340 260 L340 230 L352 214 L364 230 L364 286 L470 286 L470 250 L520 250 L520 290 L620 290 L620 236 L640 216 L660 236 L660 292 L760 292 L760 268 L820 268 L820 300 L900 300 L900 330 Z" fill="#1d1a22"/>
<rect y="330" width="900" height="130" fill="#1d1a22"/>
<rect x="200" y="330" width="680" height="110" rx="8" fill="#1b1820" opacity=".94"/>
<rect x="276" y="330" width="604" height="5" fill="#c99a45"/>
<rect x="34" y="144" width="242" height="288" rx="6" fill="#c99a45"/><rect x="34" y="144" width="242" height="10" rx="4" fill="#f3d48a"/>
${p}
<rect x="270" y="312" width="150" height="30" rx="4" fill="#c99a45"/><rect x="270" y="312" width="150" height="11" rx="4" fill="#f3d48a"/>
<text x="345" y="333" text-anchor="middle" font-family="Cinzel" font-weight="700" font-size="16" fill="#3a2610">Katrina</text>
<text x="290" y="378" font-family="Alegreya Sans" font-size="21" fill="#f1e8d8">Eyes on me. I've got you. Don't look at the square,</text>
<text x="290" y="406" font-family="Alegreya Sans" font-size="21" fill="#f1e8d8">look at me. We're going to the gate.</text>
<path d="M830 420 l10 0 l-5 8 Z" fill="#e8b060"/></svg>`;'''
    open('dialogue_portraits.html','w').write(page('Dialogue Portraits',body,script))
if which=='companions':
    body='''<div class="eyebrow">Draft · Workshop toon look · companions and romance</div>
<h1>Companion Portraits</h1>
<p class="lede">The five companions with seven more faces each, on the same rig as the dialogue portraits. Five are romance faces (tender, flustered, hurt, longing, devoted) for the spark, commit and strain talks. Two are field faces every companion needs (resolve and grief). Saiya gets both of her looks: hooded on the road, and revealed after the monastery is saved.</p>
<div class="legend"><span>Tender</span><span>Flustered</span><span>Hurt</span><span>Longing</span><span>Devoted</span><span>Resolve</span><span>Grief</span></div>
<div id="cast"></div>
<h2>As Remiris</h2>
<p class="lede">Remiris steps in at the end as a body of light shaped like the romanced character. These are the devoted faces turned to light, so the face the player learned to trust is the face that comes back. The default (no romance, or a romance with Rhen or Wade) is a woman of light with a medium build.</p>
<div class="row" id="remiris" style="grid-template-columns:repeat(4,minmax(0,1fr));max-width:760px"></div>
<h2>Rules I followed</h2>
<ul class="rules">
<li>Wade's romance is told in gestures, so his faces stay held back. His tender face is the eyes softening; his devoted face is the closest he comes to a smile.</li>
<li>Saiya's wings, circlet and loose white hair appear only on the revealed row, never before the monastery is saved.</li>
<li>Kaelin looks away when flustered and at you when devoted; her eyes otherwise never settle.</li>
<li>Romance faces never show a power colour on the face. Light belongs to Remiris only.</li>
</ul>'''
    script='''const COMP=[
 Object.assign({},CAST.find(c=>c.id==='saiya'),{n:'Saiya, on the road',role:'Romance · hooded until the monastery'}),
 {id:'saiya2',n:'Saiya, revealed',role:'Romance · after the monastery is saved',notes:'White hair down, thin silver circlet, the Aqua-blue healer\\'s dress, and wings that were never hinted at before.',
  cfg:Object.assign({},CAST.find(c=>c.id==='saiya').cfg,{hair:'long',hairC:'#eeece8',circlet:1,wings:'#dfe4ec',cloth:'#2f5a9a',costume:{pin:1,vneck:'#e9e4da'},browC:'#cfcac2',sky:['#2b3550','#4a5a7a','#c99a7a']})},
 Object.assign({},CAST.find(c=>c.id==='kaelin'),{role:'Romance · Whispering Groves'}),
 Object.assign({},CAST.find(c=>c.id==='lirael'),{role:'Romance · Verdant Veil'}),
 Object.assign({},CAST.find(c=>c.id==='rhen'),{role:'Romance · Windborne Clans'}),
 Object.assign({},CAST.find(c=>c.id==='wade'),{role:'Romance in gestures · Good branch only'}),
];
const SET=[['tender','Tender'],['flustered','Flustered'],['hurt','Hurt'],['longing','Longing'],['devoted','Devoted'],['resolve','Resolve'],['grief','Grief']];
let u=0;const host=document.getElementById('cast');
COMP.forEach(c=>{const d=document.createElement('section');d.className='char';
 d.innerHTML=`<div><h3>${c.n}</h3><div class="role">${c.role}</div><p>${c.notes}</p></div><div class="row r7">${SET.map(([e,l])=>`<figure>${portrait(c.cfg,e,'c'+(u++))}<figcaption>${l}</figcaption></figure>`).join('')}</div>`;host.appendChild(d)});
const lum=h=>{const n=parseInt(h.slice(1),16);return ((n>>16)*.3+((n>>8)&255)*.59+(n&255)*.11)/255};
const lt=(h)=>{const L=lum(h);const a=[0xd9,0xa8,0x4e],b=[0xff,0xf6,0xe2];const t=Math.min(1,.25+L*1.1);return '#'+a.map((v,i)=>Math.round(v+(b[i]-v)*t).toString(16).padStart(2,'0')).join('')};
const toLight=o=>{if(typeof o==='string'&&/^#[0-9a-f]{6}$/i.test(o))return lt(o);if(o&&typeof o==='object'){const r=Array.isArray(o)?[]:{};for(const k in o)r[k]=toLight(o[k]);return r}return o};
const def={skin:'#e2c4a8',hair:'long',hairC:'#d8c8a8',eyes:'#8a7a5a',cloth:'#cbb89a',fw:.92,jaw:.88,lashes:1,lip:'#b0806a',browT:4.6,costume:{}};
[['Remiris as Saiya',COMP[1].cfg],['Remiris as Kaelin',COMP[2].cfg],['Remiris as Lirael',COMP[3].cfg],['Default woman of light',def]].forEach(([l,cfg])=>{
 const c=toLight(Object.assign({},cfg,{wings:null,prop:null}));c.sky=['#14152a','#1b1c36','#24264a'];c.pupil='#e8a83a';c.eyes='#fff3cf';
 if(l.includes('Saiya'))c.costume=Object.assign({},c.costume,{pin:1});
 const f=document.createElement('figure');const svg=portrait(c,'devoted','r'+(u++));
 f.innerHTML=`<div style="border-radius:6px;overflow:hidden">${svg.replace('<svg ','<svg style="filter:drop-shadow(0 0 8px #ffd98a)" ')}</div><figcaption>${l}</figcaption>`;
 document.getElementById('remiris').appendChild(f)});'''
    open('companion_portraits.html','w').write(page('Companion Portraits',body,script))
