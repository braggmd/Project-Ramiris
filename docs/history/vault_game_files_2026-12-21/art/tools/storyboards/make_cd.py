from build_sb import *
from frames_b import EMB, SEAL, GATE7, CEL
NOTE = 'Storyboard v1, DRAFT. Frames follow the story thread\'s direction finals (vault <code>Claude/scripts/cutscene_direction/direction.json</code>) where they exist. Workshop toon look from the <a href="https://claude.ai/artifact/LFR9jDXsuZJ9C7ZqQEmVdM">Art Bible v3</a>: flat light and shadow bands, no outlines, dusk light. Figures are blocking stand-ins for camera, scale and light, not final character art.'
NOTE_MINE = NOTE + ' Frames marked "art direction" have no entry in the direction finals yet; their camera, light and sound notes are the art thread\'s proposal for the story thread to confirm.'
# Pyre
s=D['talk']['emb_first_surge']; a=D['talk']['emb_first_after']; fr=[]
for k in ['a','a_s2','a_s3','b','b_s2','c','c_p2']:
    f=talk('emb_first_surge',k); f['draw']=EMB[k]; fr.append(f)
for k,dk in [('a','af_a'),('b','af_b'),('b_s2','af_b2')]:
    f=talk('emb_first_after',k); f['draw']=EMB[dk]; fr.append(f)
page("Pyre's First Embodiment",'Act 1 · Cinder Warden cellar · storyboard · 10 frames', s['job']+' Then: '+a['job'],
     [('Light',s['light']),('Light after',a['light']),('Music',s['music']['plan']+' '+a['music']['plan'])],fr,NOTE,'sb_pyre_embodiment.html')
# Seal
cs=D['cutscenes']['cs_4_seal_break']; t=D['talk']['a4c_seal_break']; fr=[]
for n in [1,2,3,4]:
    f=shot('cs_4_seal_break',n); f['draw']=SEAL[n]; fr.append(f)
for k in ['a','b','c','d']:
    f=talk('a4c_seal_break',k); f['draw']=SEAL[k]; fr.append(f)
page('The Seal Break','Act 4 · Lucendra plaza · storyboard · 8 frames', cs['job']+' Then: '+t['job'],
     [('Light',cs['light']),('Music',cs['music']['plan']+' '+t['music']['plan'])],fr,NOTE,'sb_seal_break.html')
# Seventh life and Celestial, from direction finals (cf4645d)
def tnode(key,node,merge=(),draw=None):
    f=talk(key,node)
    for m in merge:
        g=talk(key,m); f['line']=(f['line'] or '')+' '+(g['line'] or ''); f['id']+=' + '+m
        for k in ('cam','block'):
            if g.get(k): f[k]=(f.get(k) or '')+' Then: '+g[k]
    f['draw']=draw; return f
def mine(id,who,line,cam,light,block,sfx,music,src,draw):
    return dict(id=id,who=who,line=line,cam=cam,light=light,block=block,sfx=sfx,music=music,src=src,draw=draw,secs=None)
T=D['talk']
fr=[tnode('rb_seventh_wake','l1',draw=GATE7['w1']),tnode('rb_seventh_wake','l2',('l2_s2',),GATE7['w2']),tnode('rb_seventh_wake','l3',draw=GATE7['w3']),
    tnode('rb_seventh_dais','a',('a_s2',),GATE7['d1']),tnode('rb_seventh_dais','hide',('hide_s2',),GATE7['hide']),tnode('rb_seventh_dais','walk',('walk_s2',),GATE7['d2']),
    tnode('rb_seventh_dais','w2',draw=GATE7['d3']),tnode('rb_seventh_dais','w3',draw=GATE7['dw3']),
    tnode('rb_seventh_gate','l1',draw=GATE7['g1']),tnode('rb_seventh_gate','l1_s2',draw=GATE7['g2']),tnode('rb_seventh_gate','l2',draw=GATE7['g3']),tnode('rb_seventh_gate','l2_s2',draw=GATE7['g4'])]
page('The Seventh Gate','Run 7 · the child-body opening · storyboard · 12 frames',
     T['rb_seventh_wake']['job']+' '+T['rb_seventh_dais']['job']+' '+T['rb_seventh_gate']['job'],
     [('Light: wake',T['rb_seventh_wake']['light']),('Light: Dais',T['rb_seventh_dais']['light']),('Light: gate',T['rb_seventh_gate']['light']),
      ('Music',T['rb_seventh_wake']['music']['plan']+' '+T['rb_seventh_gate']['music']['plan'])],fr,NOTE+' The hide and walk-out frames are the two branches of the same choice.','sb_seventh_gate.html')
p=D['cutscenes']['cs_5_celestial']; fr=[]
for n in [1,2,3]:
    f=shot('cs_5_celestial',n); f['draw']=CEL[n]; fr.append(f)
fr.append(mine('tier 1 (fight, no cutscene node)',None,None,'Gameplay camera, wide 70 deg; the giant window behind, the stair of seven in front','Window onto the dead planet: black sludge and one green zone. Light bands cross the room (the sweep game)','Tier 1, the puppet: it plays its games with nobody inside. No eyes. It is playing, not fighting','A rising hum before each band; it never speaks in tier 1','celestial_moon tone, low','celestial.json tier 1',CEL[4]))
fr+= [tnode('cel_notice','l1',draw=CEL[5]),tnode('cel_notice','l2',('l2_s2','l2_s3'),CEL[6]),tnode('cel_notice','l3',draw=CEL[7]),
      tnode('cel_tear','l1',draw=CEL['face']),tnode('cel_tear','l2',draw=CEL[8]),tnode('cel_tear','l2_s2',('l2_s3',),CEL['stopped'])]
page("The Celestial's Reveal",'Act 5 · moon prison · storyboard · 10 frames',
     p['job']+' '+T['cel_notice']['job']+' '+T['cel_tear']['job'],
     [('Light: prison',p['light']),('Light: the turn',T['cel_notice']['light']),('Light: the tear',T['cel_tear']['light']),('Music',p['music']['plan']+' '+T['cel_notice']['music']['plan']+' '+T['cel_tear']['music']['plan'])],fr,NOTE+' Frame 4 is gameplay from the fight data, shown for the hand-off into the turn.','sb_celestial_reveal.html')
