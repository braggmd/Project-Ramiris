// node capture2d.js out_dir page.html selector [filterRegex] : screenshot each matching element with its caption
const {chromium}=require('playwright');const fs=require('fs');const path=require('path');
const [out,page,sel,flt]=process.argv.slice(2);fs.mkdirSync(out,{recursive:true});
(async()=>{const b=await chromium.launch();const p=await b.newPage({viewport:{width:1240,height:900},deviceScaleFactor:1.5});
await p.route(/fonts\.(googleapis|gstatic)/,r=>r.abort());
await p.goto('file://'+path.resolve(page));await p.waitForTimeout(1500);
const els=await p.$$(sel);const idx=[];const re=flt?new RegExp(flt,'i'):null;let n=0;
for(const e of els){const cap=(await e.evaluate(x=>{const c=x.querySelector('figcaption,h3,b');return c?c.textContent.trim():''})).slice(0,90);
 if(re&&!re.test(cap))continue;const fn=path.basename(page,'.html')+'__'+(n++)+'.jpg';
 await e.screenshot({path:out+'/'+fn,type:'jpeg',quality:85});idx.push({fn,cap})}
fs.writeFileSync(out+'/index.json',JSON.stringify(idx,null,1));await b.close()})();
