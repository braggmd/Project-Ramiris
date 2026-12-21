import json, html, os, sys, importlib
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
VAULT = '/home/user/oriid-s-obsidian-library'
D = json.load(open(f'{VAULT}/Claude/scripts/cutscene_direction/direction.json'))
PAINT = open(f'{HERE}/sb_paint.js').read()

def talk(key, node):
    for b in D['talk'][key]['beats']:
        if b['node'] == node:
            return dict(id=node, who=b.get('who'), line=b.get('line'), cam=b.get('cam'), light=b.get('light'),
                        block=b.get('block'), sfx=b.get('sfx'), music=b.get('music'), secs=None, src=key)
    raise KeyError(node)

def shot(key, n):
    for s in D['cutscenes'][key]['shots']:
        if s['n'] == n:
            return dict(id=f'shot {n}', who=s.get('who'), line=s.get('caption'), cam=s.get('camera'), light=s.get('light'),
                        block=s.get('block'), sfx=s.get('sfx'), music=s.get('music'), secs=s.get('seconds'), src=key)
    raise KeyError(n)

def esc(s):
    return html.escape(s or '')

CSS = """
:root{--bg:#17182a;--panel:#212338;--line:#34364f;--fg:#ede4d4;--muted:#a59fb2;--brass:#d2a862;
--display:"Bricolage Grotesque",system-ui,sans-serif;--body:"Source Sans 3",system-ui,sans-serif;--mono:"JetBrains Mono",ui-monospace,monospace;color-scheme:dark}
body{background:var(--bg);color:var(--fg);font:15px/1.55 var(--body)}
.wrap{max-width:1180px;margin:0 auto;padding-block:36px 72px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px));display:flex;flex-direction:column;gap:28px}
header{display:flex;flex-direction:column;gap:10px;max-width:780px}
.eyebrow{font:600 12px/1.3 var(--mono);letter-spacing:.12em;text-transform:uppercase;color:var(--brass)}
h1{font:700 clamp(32px,5vw,52px)/1.04 var(--display);margin:0;text-wrap:balance}
.job{font-size:18px;color:var(--fg);margin:0}
.meta{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:12px 24px;font-size:14px;color:var(--muted)}
.meta b{display:block;font:600 11px var(--mono);letter-spacing:.1em;text-transform:uppercase;color:var(--brass);margin-bottom:2px}
.meta p{margin:0}
.board{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(100%,520px),1fr));gap:22px}
.f{display:flex;flex-direction:column;gap:10px;min-width:0}
.f canvas{width:100%;aspect-ratio:16/9;max-width:100%;border-radius:4px;display:block;background:#0b0a12}
.tag{display:flex;gap:10px;align-items:baseline;flex-wrap:wrap;font:600 12px var(--mono);color:var(--muted);letter-spacing:.04em}
.tag .n{color:var(--brass);font-size:14px}
.line{font:500 18px/1.35 var(--display);margin:0;text-wrap:pretty}
.line .who{display:block;font:600 11px var(--mono);letter-spacing:.1em;text-transform:uppercase;color:var(--muted);margin-bottom:2px}
.line.silent{color:var(--muted);font-style:italic;font-size:15px}
dl{display:grid;grid-template-columns:70px 1fr;gap:4px 12px;margin:0;font-size:13.5px}
dt{font:600 11px/1.9 var(--mono);letter-spacing:.06em;text-transform:uppercase;color:var(--muted)}
dd{margin:0;min-width:0}
.note{border-top:1px solid var(--line);padding-top:18px;color:var(--muted);font-size:14px;max-width:780px}
.note a{color:var(--brass)}
"""

def page(title, eyebrow, job, metas, frames, note, fname):
    cards = []
    js = []
    for i, f in enumerate(frames, 1):
        who = f.get('who')
        line = f.get('line')
        if line:
            lh = f'<p class="line">{"<span class=who>"+esc(who)+"</span>" if who else ""}{esc(line)}</p>'
        else:
            lh = '<p class="line silent">No line. The picture carries it.</p>'
        rows = ''.join(f'<dt>{k}</dt><dd>{esc(f.get(v))}</dd>' for k, v in
                       [('Camera', 'cam'), ('Light', 'light'), ('Blocking', 'block'), ('Sound', 'sfx'), ('Music', 'music')] if f.get(v))
        secs = f' · {f["secs"]} s' if f.get('secs') else ''
        cards.append(f'<article class="f"><canvas id="cv{i}" width="1280" height="720" role="img" aria-label="Frame {i}: {esc(f.get("alt") or line or f.get("block"))}"></canvas>'
                     f'<div class="tag"><span class="n">F{i:02d}</span><span>{esc(f["id"])}{secs}</span><span>{esc(f.get("src",""))}</span></div>{lh}<dl>{rows}</dl></article>')
        js.append(f'(c)=>{{{f["draw"]}}}')
    metah = ''.join(f'<div><b>{esc(k)}</b><p>{esc(v)}</p></div>' for k, v in metas if v)
    out = f"""<title>{esc(title)}</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Bricolage+Grotesque:opsz,wght@12..96,500;12..96,700&family=Source+Sans+3:wght@400;600&family=JetBrains+Mono:wght@400;600&display=swap">
<style>{CSS}</style>
<div class="wrap"><header><div class="eyebrow">{esc(eyebrow)}</div><h1>{esc(title)}</h1><p class="job">{esc(job)}</p></header>
<div class="meta">{metah}</div>
<section class="board">{''.join(cards)}</section>
<p class="note">{note}</p></div>
<script>
{PAINT}
const FRAMES=[{','.join(js)}];
FRAMES.forEach((fn,i)=>{{const cv=document.getElementById('cv'+(i+1));const c=cv.getContext('2d');c.scale(2,2);c.save();try{{fn(c)}}catch(e){{console.error('frame',i+1,e)}}c.restore();}});
</script>
"""
    open(f'{HERE}/{fname}', 'w').write(out)
    return fname
