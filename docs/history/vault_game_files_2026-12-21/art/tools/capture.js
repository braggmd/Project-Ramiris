// node capture.js out_dir page1.html page2.html ... : screenshot every view tab of the three.js viewer pages
const {chromium}=require('playwright');const fs=require('fs');
const T='/home/user/oriid-s-obsidian-library/Claude/art/tools/';
const [out,...pages]=process.argv.slice(2);fs.mkdirSync(out,{recursive:true});
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const index={};
for(const f of pages){const p=await b.newPage({viewport:{width:1280,height:720}});const errs=[];const PK='/tmp/claude-0/-home-user/dad599d1-2504-5ae1-af98-7f63ae62b122/scratchpad/npm3/package/';
 await p.route(/three/,r=>{const u=r.request().url();let m=u.match(/examples\/js\/.*$/);const fp=m?PK+m[0]:PK+'build/three.min.js';if(fs.existsSync(fp))r.fulfill({path:fp,contentType:'application/javascript'});else{errs.push('missing '+u);r.abort()}});
 await p.route(/fonts\.(googleapis|gstatic)/,r=>r.abort());p.on('pageerror',e=>errs.push(String(e)));
 await p.goto('file://'+T+f,{waitUntil:'networkidle'}).catch(e=>errs.push(String(e)));
 await p.waitForFunction(()=>window.__ready,{timeout:20000}).catch(()=>errs.push('no __ready'));
 const keys=await p.evaluate(()=>[...document.querySelectorAll('#tabs button,nav button')].map((x,i)=>x.dataset.k||('v'+i)));
 const name=f.replace('.html','');index[name]={errs,views:[]};
 for(const k of keys){await p.evaluate(([k,i])=>{const bs=[...document.querySelectorAll('#tabs button,nav button')];bs[i].click()},[k,keys.indexOf(k)]);await p.waitForTimeout(900);
  const info=await p.evaluate(()=>{const d=document.getElementById('desc')||document.getElementById('ui')||document.body;return {t:((d.querySelector('h2,h3')||{}).textContent||'').trim(),d:((d.querySelector('p')||{}).textContent||'').trim()}});
  await p.evaluate(()=>{window.__hid=[...document.querySelectorAll('body *')].filter(e=>{const c=getComputedStyle(e);return (c.position==='fixed'||c.position==='absolute')&&e.querySelector('button')});window.__hid.forEach(e=>e.style.visibility='hidden');[...document.querySelectorAll('body *')].filter(e=>/drag to orbit/i.test(e.textContent)&&e.children.length===0).forEach(e=>{e.style.visibility='hidden'})});
  const fn=`${name}__${k}.jpg`;await p.screenshot({path:out+'/'+fn,type:'jpeg',quality:82});
  await p.evaluate(()=>{(window.__hid||[]).forEach(e=>e.style.visibility='visible')});
  index[name].views.push({k,fn,...info})}
 await p.close()}
fs.writeFileSync(out+'/index.json',JSON.stringify(index,null,1));await b.close()})();
