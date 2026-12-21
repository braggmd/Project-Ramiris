"""City works v1 sheet: each work ruined, building, first stage, last stage. Usage: python3 works_sheet.py <pieces_dir> <out.jpg>"""
import sys
from PIL import Image, ImageDraw
from render_glb import font
import arena_sheet
from arena_sheet import tile
import works_models as W
arena_sheet.MAINOFF.update({'s1': 'ruined'})
NAMES = {'lamps': 'The Lamp Rows (Lumen Ring)', 'wells': 'Wells and Cisterns (Veinworks)', 'market': 'The Market Hall (Civic Heart)', 'harbour': 'The Harbour Works (Crown Terraces)',
         'roads': 'Roads and Wayhouses (Lumen Ring)', 'mending': 'The House of Mending (Parkside)', 'walls': 'The Walls and Bells (Citadel Spine)', 'archive': 'The Open Archive (Inkward)'}
def sheet(pd, out):
    Wd, H = 300, 220; C = Image.new('RGB', (4 * Wd + 220, 70 + len(W.WORKS) * (H + 8)), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'City works v1 (DRAFT): what your gold builds. Ruined, building, first stage, finished', fill=(232, 184, 80), font=font(22))
    for r, w in enumerate(W.WORKS):
        y = 60 + r * (H + 8); last = 2 if w == 'archive' else 3
        cols = [((), 'ruined (unfunded)'), (('scaffold',), 'building'), (('s1',), 'stage 1'), (tuple(f's{k}' for k in range(1, last + 1)), f'stage {last} (done)')]
        nm, dist = NAMES[w].split(' (')
        d.text((10, y + 8), nm, fill=(236, 230, 218), font=font(13)); d.text((10, y + 28), dist.rstrip(')'), fill=(170, 166, 156), font=font(12))
        for c, (show, lab) in enumerate(cols):
            x = 220 + c * Wd; C.paste(tile(f'{pd}/CW_{w}.glb', Wd, H, 28, 26, show=show, fill=.9), (x, y)); d.text((x + 4, y + H - 16), lab, fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out
if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
