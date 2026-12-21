# Shared model for the pacing audits (Acts 3 to 5 and Acts 1 and 2). Everything here is a GUESS model for the game thread to replace with playtest data.
import json, re, glob, os, collections
from PIL import Image, ImageDraw, ImageFont
ROOT="/home/user/oriid-s-obsidian-library/Claude"; SC=ROOT+"/scripts/"; PF="/mnt/project-files/v9-plan"
def load(f):
    s=open(f).read(); s=re.sub(r"^\s*//.*$","",s,flags=re.M); return json.loads(s)
Q={}
for f in glob.glob(SC+"quests/*.json"):
    d=load(f); Q[d["id"]]=d
DLG={}
for f in glob.glob(SC+"*/*.json"):
    if any(x in f for x in ("/quests/","/routes/","/text/","/bosses/","/cutscene","/encounters/")) or f.endswith(("personal_steps.json","lore_texts.json")): continue
    try: d=load(f)
    except Exception: continue
    if isinstance(d,dict) and "nodes" in d: DLG[d["id"]]=d
R=load(SC+"routes/main.json")["quests"]

SEC_PER_NODE=12      # seconds per dialogue node, choices included
TALK_CAP=8           # minutes
SIZE={"S":6,"M":12,"L":30}      # side quests by reward size, minutes before talk time
DRY_LIMIT=45         # minutes without an intensity 4 or 5 beat
QUIET=2              # intensity at or below this is quiet

def talk_min(qid):
    n=sum(len(DLG.get(t,{}).get("nodes",[])) for t in Q[qid]["talk"])
    return min(TALK_CAP, round(n*SEC_PER_NODE/60,1))

def make_beats(S):
    out=[]
    for t in S:
        i,act,nm,kind,inten,qs,base,note=t[:8]; fix=t[8] if len(t)>8 else None
        tm=sum(talk_min(q) for q in qs if q in Q)
        out.append(dict(id=i,act=act,name=nm,kind=kind,intensity=inten,minutes=round(base+tm,1),talk=tm,quests=[q for q in qs if q in Q],note=note,fix=fix))
    return out

def ground_for(beats, acts_wanted):
    """Quests not on the spine, spread evenly over the acts they list; only the wanted acts are kept."""
    spine_q={q for bt in beats for q in bt["quests"]}
    g=collections.defaultdict(list)
    for q in R:
        if q in spine_q or q not in Q: continue
        d=Q[q]; al=d["acts"]; n=len(al)
        for x in al:
            if x in acts_wanted:
                sz=d.get("reward",{}).get("xp","S"); w=1.0/n
                m=(SIZE.get(sz if isinstance(sz,str) else "S",6)+talk_min(q))*w
                g[int(x)].append((q,d["kind"],d["title"],sz,round(m,1),d.get("major_choice"),w))
    return g

def runs(bs):
    dry=0; best=(0,None,None); start=None; qrun=0; qb=0; qs=None; bq=(0,0,None,None)
    for bt in bs:
        if bt["intensity"]>=4: dry=0; start=None
        else:
            if start is None: start=bt["id"]
            dry+=bt["minutes"]
            if dry>best[0]: best=(dry,start,bt["id"])
        if bt["intensity"]<=QUIET:
            if qrun==0: qs=bt["id"]; qb=0
            qrun+=bt["minutes"]; qb+=1
            if qrun>bq[0]: bq=(qrun,qb,qs,bt["id"])
        else: qrun=0
    return best,bq

def dry_stretches(bs):
    out=[]; dry=0; start=None; last=None
    for bt in bs:
        if bt["intensity"]>=4:
            if dry>DRY_LIMIT: out.append((start,last,round(dry)))
            dry=0; start=None
        else:
            if start is None: start=bt["id"]
            dry+=bt["minutes"]; last=bt["id"]
    if dry>DRY_LIMIT: out.append((start,last,round(dry)))
    return out

def minutes_to_first_heavy(bs,act):
    t=0
    for bt in bs:
        if bt["act"]!=act: continue
        if bt["intensity"]>=4 and bt["minutes"]>0: return round(t)
        t+=bt["minutes"]
    return None

def act_stats(beats, ground, acts):
    out={}
    for a in acts:
        bs=[x for x in beats if x["act"]==a]; g=ground.get(a,[])
        sm=sum(x["minutes"] for x in bs); gm=sum(x[4] for x in g)
        heavy=sum(x["minutes"] for x in bs if x["intensity"]>=4)
        qn=sum(len(x["quests"]) for x in bs)+sum(x[6] for x in g)
        mc=set()
        for q in [q for x in bs for q in x["quests"]]+[x[0] for x in g]:
            m=Q[q].get("major_choice")
            if isinstance(m,list): mc.update(m)
            elif m: mc.add(m)
        tot=sm+gm
        out[a]=dict(spine=round(sm),ground=round(gm),total=round(tot),heavy=round(heavy),quests=round(qn,1),
                    per_hour=round(qn/(tot/60),1) if tot else 0,spine_per_hour=round(sum(len(x["quests"]) for x in bs)/(sm/60),1) if sm else 0,
                    majors=len(mc),gq=len(g),bosses=len([x for x in bs if x["kind"]=="Boss" and x["minutes"]>0]))
    return out

KC={"Talk":"#257de0","Hub":"#00b894","Play":"#6a4ce2","Lab":"#6a4ce2","Boss":"#f47230","Cut":"#f2a600","Trial":"#f47230"}
KL=[("Talk","#257de0"),("Hub","#00b894"),("Play, labyrinth","#6a4ce2"),("Boss, hunt, trial","#f47230"),("Cutscene","#f2a600")]
INK="#191919"; INK2="#666666"; GRID="#efefef"; BG="#ffffff"
def font(sz,bold=False):
    for p in ["/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf"%("-Bold" if bold else ""),"/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf"%("Bold" if bold else "Regular")]:
        if os.path.exists(p): return ImageFont.truetype(p,sz)
    return ImageFont.load_default()

def draw_spine(beats, acts, path, title, sub2, bracket=None, px=3.1, hide_label_prefix=()):
    """One panel per act. Bar width is minutes, height is intensity. Amber band: a dry stretch. bracket=(act, first_id, text, id_prefix_set)"""
    os.makedirs(os.path.dirname(path),exist_ok=True)
    LEFT=110; PH=210; GAP=70; TOP=130
    sp={a:sum(x["minutes"] for x in beats if x["act"]==a) for a in acts}
    W=max(1300,int(LEFT+max(sp.values())*px+120)); H=TOP+len(acts)*(PH+GAP)+20
    im=Image.new("RGB",(W,H),BG); d=ImageDraw.Draw(im)
    d.text((LEFT,24),title,font=font(22,True),fill=INK)
    d.text((LEFT,52),"Bar width is estimated minutes, bar height is intensity 1 to 5. Every number is a GUESS from the minutes model.",font=font(13),fill=INK2)
    d.text((LEFT,70),sub2,font=font(13),fill=INK2)
    lx=LEFT
    for nm,c in KL:
        d.rectangle([lx,92,lx+14,106],fill=c); d.text((lx+20,91),nm,font=font(13),fill=INK2); lx+=20+d.textlength(nm,font=font(13))+26
    for k,a in enumerate(acts):
        y0=TOP+k*(PH+GAP); base=y0+PH
        d.text((10,y0+PH//2-10),("Prologue" if a==0 else "Act %d"%a),font=font(16 if a else 14,True),fill=INK)
        for lv in range(1,6):
            yy=base-lv*(PH-10)/5
            d.line([LEFT,yy,W-30,yy],fill=GRID,width=1); d.text((LEFT-22,yy-8),str(lv),font=font(11),fill=INK2)
        bs=[bt for bt in beats if bt["act"]==a]
        x=LEFT; dry=0; dstart=None; spans=[]
        for bt in bs:
            w=bt["minutes"]*px
            if bt["minutes"]>0 and bt["intensity"]>=4:
                if dry>DRY_LIMIT: spans.append((dstart,x,dry))
                dry=0; dstart=None
            elif bt["minutes"]>0:
                if dstart is None: dstart=x
                dry+=bt["minutes"]
            x+=w
        if dry>DRY_LIMIT: spans.append((dstart,x,dry))
        for (x1,x2,m) in spans:
            d.rectangle([x1,y0-8,x2,base],fill="#fdf1d6"); d.text((x1+4,y0-6),"dry %d min"%round(m),font=font(12,True),fill="#8a5a00")
        x=LEFT
        for bt in bs:
            w=bt["minutes"]*px
            if w>0:
                h=bt["intensity"]*(PH-10)/5
                d.rectangle([x+1,base-h,x+w-1,base],fill=KC[bt["kind"]])
                if bt.get("fix"): d.rectangle([x+1,base-h,x+w-1,base-h+5],fill=INK)
                if w>=26 and not bt["id"].startswith(hide_label_prefix): d.text((x+3,base+4),bt["id"],font=font(10),fill=INK2)
            x+=w
        if bracket and bracket[0]==a:
            xx=LEFT; x6=None; pm=0
            for bt in bs:
                if x6 is None and bt["id"]==bracket[1]: x6=xx
                if x6 is not None: pm+=bt["minutes"]
                xx+=bt["minutes"]*px
            d.line([x6,base+26,xx,base+26],fill=INK,width=2); d.line([x6,base+20,x6,base+32],fill=INK,width=2); d.line([xx,base+20,xx,base+32],fill=INK,width=2)
            d.text((x6+6,base+32),bracket[2]%round(pm),font=font(12,True),fill=INK)
        d.line([LEFT,base,x,base],fill=INK,width=1)
        d.text((x+8,base-18),"%d min"%round(sp[a]),font=font(12),fill=INK2)
    im.save(path)

def ascii_act(beats,a,skip_prefix=()):
    out=[]
    for bt in [x for x in beats if x["act"]==a]:
        if bt["id"].startswith(skip_prefix): continue
        out.append(f"{bt['id']:<7}{'#'*bt['intensity']:<6}{bt['minutes']:>5.0f} min  {bt['kind']:<5} {bt['name']}")
    return "\n".join(out)
