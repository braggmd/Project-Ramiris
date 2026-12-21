"""Azure Expanse coast v1 sheet: the three assembled places, then the pieces.
Usage: python3 coast_sheet.py <pieces_dir> <out.jpg>"""
import sys, math
from PIL import Image, ImageDraw
from render_glb import font
import coast_models
from arena_sheet import tile

NAMES = {'AZ_saltmouth': 'Saltmouth: the river-mouth port (quays, cog, piers, warehouses, the light)', 'AZ_reefborn_village': 'The Reefborn stilt village over the Shallows',
         'AZ_cliff_cove': 'A cliff cove: beach, sea cave, cliff stair, a wreck', 'AZ_drowned_fleet': 'The drowned fleet: four hulls in a ring'}
PIECES = [('AZ_beach', (), 'beach'), ('AZ_shingle', (), 'shingle bank'), ('AZ_tide_pool', (), 'tide pool'), ('AZ_wreck', (), 'wreck'), ('AZ_net_rack', (), 'net rack'),
          ('AZ_reef_shelf', (), 'reef flat'), ('AZ_coral_head', ('glow',), 'Focusing Blooms (dusk)'), ('AZ_surf_break', (), 'surf break'), ('AZ_reef_arch', (), 'reef arch'), ('AZ_koi_buoy', ('glow',), 'Koi channel marker lit'),
          ('AZ_cliff_face', (), 'cliff face'), ('AZ_cliff_corner', (), 'cliff corner'), ('AZ_sea_cave', (), 'sea cave'), ('AZ_cliff_stair', (), 'cliff stair'), ('AZ_cliff_top', (), 'cliff top'),
          ('AZ_quay', (), 'quay'), ('AZ_harbour_wall', (), 'harbour wall'), ('AZ_waystone', ('glow',), 'Saltmouth waystone'), ('AZ_pier', (), 'pier'), ('AZ_warehouse', (), 'warehouse'),
          ('AZ_boathouse', (), 'boathouse'), ('AZ_market_stall', (), 'fish stall'), ('AZ_crane', (), 'treadwheel crane'), ('AZ_lighthouse', ('flame',), 'Saltmouth light'), ('AZ_cog', (), 'trading cog'),
          ('AZ_skiff', (), 'Maren\'s skiff'), ('AZ_cargo', (), 'cargo'), ('AZ_stilt_hut', (), 'Reefborn stilt hut'), ('AZ_stilt_walk', (), 'stilt boardwalk'), ('AZ_dive_platform', (), 'dive platform'),
          ('AZ_reef_break', ('slick',), 'reef break, slicked'), ('AZ_dumper_boat', (), 'sludge-dumpers\' boat'), ('AZ_drowned_hull', ('glow',), 'drowned hull, singing'), ('AZ_trench_ledge', ('glow',), 'trench ledge, lures'), ('AZ_windwatch_post', (), 'windwatchers\' post')]

def sheet(pd, out):
    W, H, n, Hp = 400, 300, 10, 150; Wp = 3 * W // n
    rows = math.ceil(len(PIECES) / n)
    C = Image.new('RGB', (3 * W, 90 + 2 * (H + 30) + rows * (Hp + 24) + 20), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'Azure Expanse coast v1 (DRAFT): shore, reef, cliffs, sea-trade towns', fill=(232, 184, 80), font=font(22))
    d.text((14, 50), 'Salt-stained timber and stone, grey-gold sand, the reef\'s Focusing Blooms at dusk. Sea at +Z (water is painted, no mesh).', fill=(200, 196, 186), font=font(13))
    for i, a in enumerate(coast_models.PLACES):
        C.paste(tile(f'{pd}/{a}.glb', W, H, 210, 34, fill=.95), ((i % 3) * W, 90 + (i // 3) * (H + 30))); d.text(((i % 3) * W + 6, 90 + (i // 3) * (H + 30) + H + 4), NAMES[a][:60], fill=(236, 230, 218), font=font(12))
    y0 = 90 + 2 * (H + 30)
    for i, (pid, show, lab) in enumerate(PIECES):
        x, y = (i % n) * Wp, y0 + (i // n) * (Hp + 24)
        C.paste(tile(f'{pd}/{pid}.glb', Wp, Hp, 215, show=show), (x, y)); d.text((x + 4, y + Hp + 3), lab, fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
