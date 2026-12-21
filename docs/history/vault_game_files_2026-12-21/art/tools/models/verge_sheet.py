"""Verge v1 sheet: the assembled places and road-event scenes, then the pieces.
Usage: python3 verge_sheet.py <pieces_dir> <out.jpg>"""
import sys, math
from PIL import Image, ImageDraw
from render_glb import font
import arena_sheet
from arena_sheet import tile
arena_sheet.MAINOFF.update({'burnt': 'whole', 'fixed': 'set', 'grown': 'bare', 'raised': 'bar', 'open': 'leaf'})

PLACES = [('VG_verge_trade_post', (), 'A trade post outside the wall (toll bar, shanties)'), ('VG_rabbit_warren', (), 'A Rabbit Folk warren: dug in, staked, watched, short'),
          ('VG_farm_settlement', (), 'A Reach farm settlement (thriving)'), ('VG_farm_settlement', ('burnt', 'smoke'), 'The same settlement, burned'),
          ('VG_refugee_camp', (), 'Refugee camp (after a burning)'), ('VG_caravan_ambush', (), 'caravan_hollowhorns: the wrecked caravan'),
          ('VG_cult_checkpoint', (), 'caravan_tithe: the Cult roadblock'), ('VG_caravan_camp', (), 'caravan_thrall_night: wagons in a ring'),
          ('VG_storm_hay', ('fire',), 'storm_fire: lightning in the hay'), ('VG_drovers_camp', (), 'dry_grassfire: the drovers\' camp'),
          ('VG_herders_camp', (), 'migration_rimebacks / snow: herders'), ('VG_ford_crossing', ('flood',), 'flooded_ford: high water'),
          ('VG_refugee_column', (), 'refugees_hunted: the column'), ('VG_woodcutters', (), 'migration_bear_wake: woodcutters'), ('VG_towpath', (), 'caravan_towpath: the barge')]
PIECES = [('VG_outer_wall', (), 'outer wall'), ('VG_trade_post', (), 'trade post (shut)'), ('VG_trade_post', ('open',), 'trade post (open)'), ('VG_trade_scales', (), 'weighing table'),
          ('VG_cargo_stack', (), 'cargo'), ('VG_hitch_rail', (), 'hitch rail'), ('VG_toll_bar', (), 'toll bar'), ('VG_wall_shanty', (), 'wall shanty'), ('VG_notice_post', (), 'notice post'),
          ('VG_rf_burrow', (), 'burrow'), ('VG_rf_lean_to', (), 'salvage lean-to'), ('VG_rf_stake_ring', (), 'stake ring'), ('VG_rf_watch_pole', ('rings',), 'watch pole (alarm)'),
          ('VG_rf_roots_rack', (), 'near-empty rack'), ('VG_rf_garden', (), 'garden (bare)'), ('VG_rf_garden', ('grown',), 'garden (gift grown)'), ('VG_rf_ration_pot', (), 'the one pot'),
          ('VG_rf_cairns', (), 'cairns'), ('VG_rf_scrap_heap', (), 'scrap heap'), ('VG_wagon', (), 'wagon'), ('VG_wagon', ('fire',), 'wagon burning'), ('VG_wagon', ('burnt',), 'wagon burnt'),
          ('VG_wagon_wreck', (), 'wreck'), ('VG_cart_axle', (), 'snapped axle'), ('VG_cart_axle', ('fixed',), 'cart mended'), ('VG_spilled_cargo', (), 'spilled cargo'),
          ('VG_hay_wagon', (), 'hay wagon'), ('VG_wood_cart', (), 'wood cart'), ('VG_tow_barge', (), 'tow barge'), ('VG_sledge_over', (), 'sledge over'),
          ('VG_farmhouse', (), 'farmhouse'), ('VG_farmhouse', ('fire', 'smoke'), 'farmhouse burning'), ('VG_farmhouse', ('burnt',), 'burnt'), ('VG_farmhouse', ('burnt', 'scaffold'), 'rebuilding'),
          ('VG_farm_fence', (), 'farm fence'), ('VG_well', (), 'well'), ('VG_ruin_heap', ('smoke',), 'ruin heap'), ('VG_refugee_tent', (), 'refugee shelter'), ('VG_handcart', (), 'handcart'),
          ('VG_bedrolls', (), 'bedrolls'), ('VG_cult_banner', (), 'Cult banner'), ('VG_prisoner_cart', (), 'prisoner cart'), ('VG_prisoner_cart', ('open',), 'freed'), ('VG_cult_roadblock', (), 'roadblock'),
          ('VG_tithe_chest', (), 'tithe chest'), ('VG_herald_bell', ('rings',), 'herald bell'), ('VG_patrol_gear', (), 'patrol gear'), ('VG_milestone', (), 'milestone'), ('VG_ford', (), 'ford'), ('VG_herder_yurt', (), 'herders\' tent')]

def sheet(pd, out):
    W, H, n, Hp = 400, 280, 10, 150; Wp = 3 * W // n
    pr = math.ceil(len(PLACES) / 3); rows = math.ceil(len(PIECES) / n)
    C = Image.new('RGB', (3 * W, 90 + pr * (H + 30) + rows * (Hp + 24) + 20), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'The Verge v1 (DRAFT): trade posts, the Rabbit Folk warren, road-event scenes, burnt farms', fill=(232, 184, 80), font=font(22))
    d.text((14, 50), 'Outside Lucendra\'s wall: worn timber, dug earth, salvage; the Cult\'s pale gold disc on dark violet. Road along X.', fill=(200, 196, 186), font=font(13))
    for i, (a, show, lab) in enumerate(PLACES):
        x, y = (i % 3) * W, 90 + (i // 3) * (H + 30)
        C.paste(tile(f'{pd}/{a}.glb', W, H, 25, 36, show=show, fill=.95), (x, y)); d.text((x + 6, y + H + 4), lab[:62], fill=(236, 230, 218), font=font(12))
    y0 = 90 + pr * (H + 30)
    for i, (pid, show, lab) in enumerate(PIECES):
        x, y = (i % n) * Wp, y0 + (i // n) * (Hp + 24)
        C.paste(tile(f'{pd}/{pid}.glb', Wp, Hp, 215, show=show), (x, y)); d.text((x + 4, y + Hp + 3), lab, fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
