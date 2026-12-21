"""Regional pieces v2 sheet (Crowns, Groves, Veil, farms). Usage: python3 region2_sheet.py <pieces_dir> <out.jpg>"""
import sys, math
from PIL import Image, ImageDraw
from render_glb import font
from arena_sheet import tile
import region_models2 as R
ROWS = [('The Verdant Crowns: hill beech, bracken, quarries, the survey line, the wrong lamp', [p for p, *_ in R.ZONE_ITEMS['Crowns'] if p.startswith('RG_crowns')]),
        ('The Whispering Groves: pale bark, chimes, the grey ring', [p for p, *_ in R.ZONE_ITEMS['Groves']]),
        ('The Verdant Veil: giants, a walking tree, root arches, glowcaps, a sick spring', [p for p, *_ in R.ZONE_ITEMS['Canopy']]),
        ('The First King\'s tomb: the temple grounds (yews, hand stones, votive lamps, old columns, the pilgrim road)', [p for p, *_ in R.ZONE_ITEMS['Tomb'] if p.startswith('RG_tomb')]),
        ('The farms outside the gate: orchards, rows, walls, the aqueduct, ditches', [p for p, *_ in R.ZONE_ITEMS['Farms'] if p.startswith('RG_farms')])]
def sheet(pd, out):
    W, H = 200, 220; C = Image.new('RGB', (7 * W, 70 + len(ROWS) * (H + 50)), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'Regional dress v2 (DRAFT): the Crowns, the Groves, the Veil, the farms', fill=(232, 184, 80), font=font(22))
    for r, (lab, ids) in enumerate(ROWS):
        y = 60 + r * (H + 50); d.text((10, y), lab, fill=(236, 230, 218), font=font(13))
        for i, pid in enumerate(ids):
            C.paste(tile(f'{pd}/{pid}.glb', W, H, 215, 18), (i * W, y + 22)); d.text((i * W + 4, y + 24 + H), pid[3:], fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out
if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
