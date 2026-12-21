// Renders a list of SVG snippets to transparent PNGs with the pre-installed Playwright Chromium.
// Usage: node svg_render.js <jobs.json> <out_dir>   jobs: [{file, w, h, svg}]
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
(async () => {
  const jobs = JSON.parse(fs.readFileSync(process.argv[2], 'utf8')); const out = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage({ deviceScaleFactor: 1 });
  for (const j of jobs) {
    await p.setViewportSize({ width: j.w, height: j.h });
    await p.setContent(`<html><body style="margin:0;background:transparent">${j.svg}</body></html>`);
    const f = path.join(out, j.file); fs.mkdirSync(path.dirname(f), { recursive: true });
    await p.screenshot({ path: f, omitBackground: true, clip: { x: 0, y: 0, width: j.w, height: j.h } });
  }
  await b.close(); console.log(jobs.length, 'rendered');
})();
