from build_sb import *
from frames_a import DAIS, CASCADE, STAIR
NOTE = 'Storyboard v1, DRAFT. Frames follow the story thread\'s direction finals (vault <code>Claude/scripts/cutscene_direction/direction.json</code>). Workshop toon look from the <a href="https://claude.ai/artifact/LFR9jDXsuZJ9C7ZqQEmVdM">Art Bible v3</a>: flat light and shadow bands, no outlines, dusk light. Figures are blocking stand-ins for camera, scale and light, not final character art.'
t = D['talk']['pro_speech']
fr = []
for k in ['a','a_s2','b','c','d','e','f','g','h','i','i_s2']:
    f = talk('pro_speech', k); f['draw'] = DAIS[k]; fr.append(f)
page('The Dais Speech', 'Prologue · storyboard · 11 frames', t['job'], [('Light', t['light']), ('Music', t['music']['plan'])], fr, NOTE, 'sb_dais_speech.html')
c1 = D['cutscenes']['cs_p_cascade']; c2 = D['cutscenes']['cs_p_citadel_stair']
fr = []
for n in [1,2,3,4,6,7]:
    f = shot('cs_p_cascade', n); f['draw'] = CASCADE[n]; fr.append(f)
fr[3]['block'] += ' (shot 5, Guard B, repeats this beat half a beat faster.)'
for n in [1,2,3,5,6,7]:
    f = shot('cs_p_citadel_stair', n); f['draw'] = STAIR[n]; fr.append(f)
page('The Festival Escape', 'Prologue · storyboard · 12 frames', 'The Cascade and the Citadel stair. ' + c1['job'] + ' Then: ' + c2['job'],
     [('Light: the Cascade', c1['light']), ('Light: the stair', c2['light']), ('Music', c1['music']['plan'] + ' ' + c2['music']['plan'])], fr, NOTE, 'sb_festival_escape.html')
