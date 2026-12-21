import sys
src,out=sys.argv[1],sys.argv[2]
h=open(src).read()
for ph,f in [('FIG','fig2.js'),('MKT','market.js'),('DRESS','dress.js'),('COMBAT','combat.js'),('ENEMY','enemies.js'),('KEEP','keepers_fight.js'),('HOAR','hoarfrost_kit.js'),('HUD','combat_hud.js'),('VOLT','volt_kit.js'),('AQUA','aqua_kit.js'),('THRUM','thrum_kit.js'),('DRAW','draw_kit.js'),('DAWN','dawn_kit.js'),('BOSS','bosses_fight.js'),('OW','openworld_kit.js'),('COMP','companions_fight.js'),('UIM','ui_menus.js'),('CIT','citadel.js'),('MOON','moon_halls.js'),('SHF','shadow_flame.js'),('TAND','tandem.js'),('POWER','power_arts.js')]:
    if '/*%s*/'%ph in h: h=h.replace('/*%s*/'%ph,open(f).read())
open(out,'w').write(h)
