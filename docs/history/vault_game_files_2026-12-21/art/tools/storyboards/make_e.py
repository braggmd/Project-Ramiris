from build_sb import *
from frames_c import END, WADEF, CROOF, CLAST
import re
NOTE = 'Storyboard v1, DRAFT. Frames follow the story thread\'s direction finals (vault <code>Claude/scripts/cutscene_direction/direction.json</code>) where they exist. Workshop toon look from the <a href="https://claude.ai/artifact/LFR9jDXsuZJ9C7ZqQEmVdM">Art Bible v3</a>. Figures are blocking stand-ins for camera, scale and light, not final character art.'
NOTE_MINE = NOTE + ' Frames marked "art direction" have no entry in the direction finals; their camera, light and sound notes are the art thread\'s proposal for the story thread to confirm.'
ENDS=[('cs_end_unmaking','unm','The Unmaking','sb_end_unmaking.html'),('cs_end_final_king','fk','The Final King','sb_end_final_king.html'),
 ('cs_end_ascension','asc','Ascension','sb_end_ascension.html'),('cs_end_damnation','dam','Damnation','sb_end_damnation.html'),
 ('cs_end_iron','iron','The Iron Seal','sb_end_iron_seal.html'),('cs_end_parting','par','The Parting','sb_end_parting.html'),
 ('cs_end_redemption','red','Redemption','sb_end_redemption.html'),('cs_end_saiya','sai',"Saiya's Ascension",'sb_end_saiya.html'),
 ('cs_end_watch','wat','The Watch','sb_end_watch.html')]
for key,pre,title,fn in ENDS:
    c=D['cutscenes'][key]; fr=[]
    for s in c['shots']:
        f=shot(key,s['n']); f['draw']=END[f'{pre}{s["n"]}']; fr.append(f)
    mus=c.get('music') or {}
    page(title,f'Ending · storyboard · {len(fr)} frames',c['job'],[('Light',c['light']),('Music',mus.get('plan') if isinstance(mus,dict) else mus)],fr,NOTE,fn)
from frames_d import WD, CR, CL
T=D['talk']
def tn(key,node,draw):
    f=talk(key,node); f['draw']=draw; return f
fr=[tn('bs_army_wade_pre','l',WD['pre']),tn('bs_army_wade_pre_good','l',WD['good']),tn('bs_army_wade_pre_evil','l',WD['evil']),
    tn('bs_army_wade_formation_call','l',WD['form']),tn('bs_army_wade_ward','l',WD['ward']),tn('bs_army_wade_defeat','l',WD['def'])]
for f,k in zip(fr,['pre','pre_good','pre_evil','formation_call','ward','defeat']): f['id']='bs_army_wade_'+k; f['src']='boss_talk'
page("Wade's Fight Intro","Choke 4 · the plaza door · storyboard · 6 cards",T['bs_army_wade_pre']['job']+' Wade never speaks: every beat is a gesture card, and the camera holds long enough for it to read.',
     [('Light',T['bs_army_wade_pre']['light']),('Music',T['bs_army_wade_pre']['music']['plan']+' '+T['bs_army_wade_defeat']['music']['plan']),('Branches','pre, pre_good and pre_evil are alternatives chosen by the Heart band; only one plays.')],fr,NOTE,'sb_wade_intro.html')
fr=[tn('a4c_rooftop',k,CR[k]) for k in ['a','b','b_s2','c','c_s2','d','e','f']]+[tn('a5m_cassius_last',k,CL[k]) for k in ['a','a_s2','b','b_s2','c','d','e','e_s2']]
page('Cassius: Roof and Last Words','Act 4 roof · Act 5 prison door · storyboard · 16 frames',T['a4c_rooftop']['job']+' Then: '+T['a5m_cassius_last']['job'],
     [('Light: roof',T['a4c_rooftop']['light']),('Light: door',T['a5m_cassius_last']['light']),('Music',T['a4c_rooftop']['music']['plan']+' '+T['a5m_cassius_last']['music']['plan']),('Branches','Roof d answers either reply to b_s2. At the door, c follows "I\'ll remember." and d follows "Nobody will know."')],fr,NOTE,'sb_cassius_roof_last.html')
