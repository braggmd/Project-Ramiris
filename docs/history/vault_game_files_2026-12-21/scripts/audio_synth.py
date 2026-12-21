# Procedural placeholder SFX (2026-12-03). Small numpy synth: no samples, no recordings, nothing licensed.
# Every sound is built from noise, glides, inharmonic partials and envelopes. PLACEHOLDER quality: it gives the build
# sound with the right timing, weight and pitch so feel can be judged; the audio pass replaces each file one for one.
import numpy as np, wave, struct
SR=44100
_rng=np.random.default_rng(7)
def seed(s):
    global _rng; _rng=np.random.default_rng(s)
def n(d): return max(1,int(SR*d))
def t(d): return np.arange(n(d))/SR
def noise(d): return _rng.uniform(-1,1,n(d))
def band(x,lo,hi):
    """Brick-wall band-pass by FFT (fine for placeholders)."""
    X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR)
    X[(f<lo)|(f>hi)]=0; return np.fft.irfft(X,len(x))
def lp(x,hi): return band(x,0,hi)
def hp(x,lo): return band(x,lo,SR/2)
def sweep_band(x,lo0,hi0,lo1,hi1,chunks=24):
    """Time-varying band: filter in overlapping chunks with the band moving from (lo0,hi0) to (lo1,hi1)."""
    out=np.zeros_like(x); L=len(x); step=max(1,L//chunks); win=np.hanning(2*step) if 2*step<=L else np.ones(L)
    for i in range(0,L,step):
        a=max(0,i-step//2); b=min(L,a+2*step); k=i/L
        seg=band(x[a:b],lo0+(lo1-lo0)*k,hi0+(hi1-hi0)*k)
        out[a:b]+=seg*win[:b-a]
    return out
def env(d,a=0.003,decay=8.0,hold=0.0):
    tt=t(d); e=np.minimum(1,tt/max(a,1e-4))
    return e*np.where(tt<a+hold,1,np.exp(-decay*(tt-a-hold)))
def glide(f0,f1,d,wave="sine",vib=0.0,vibf=5.0):
    tt=t(d); f=f0*(f1/f0)**(tt/d) if f0>0 and f1>0 else np.full(len(tt),f0)
    if vib: f=f*(1+vib*np.sin(2*np.pi*vibf*tt))
    ph=2*np.pi*np.cumsum(f)/SR
    if wave=="sine": return np.sin(ph)
    if wave=="saw": return 2*((ph/(2*np.pi))%1)-1
    if wave=="square": return np.sign(np.sin(ph))
    if wave=="tri": return 2*np.abs(2*((ph/(2*np.pi))%1)-1)-1
def partials(f,ratios,decays,d,amps=None):
    tt=t(d); out=np.zeros(len(tt)); amps=amps or [1]*len(ratios)
    for r,k,a in zip(ratios,decays,amps): out+=a*np.sin(2*np.pi*f*r*tt+_rng.uniform(0,6))*np.exp(-k*tt)
    return out
def mix(*parts):
    L=max(len(p) for p in parts); o=np.zeros(L)
    for p in parts: o[:len(p)]+=p
    return o
def at(x,delay):
    return np.concatenate([np.zeros(n(delay)),x])
def crackle(d,rate=60,lo=1500,hi=9000,dec=300):
    x=np.zeros(n(d)); k=int(rate*d)
    for i in _rng.integers(0,len(x),k):
        L=min(len(x)-i,n(0.01)); x[i:i+L]+=_rng.uniform(-1,1)*np.exp(-dec*np.arange(L)/SR)
    return band(x,lo,hi)
def bubbles(d,count=12,f0=500,f1=1400):
    x=np.zeros(n(d))
    for _ in range(count):
        s=int(_rng.uniform(0,0.8)*len(x)); L=n(_rng.uniform(0.02,0.06)); L=min(L,len(x)-s)
        if L<10: continue
        f=_rng.uniform(f0,f1); g=glide(f,f*1.6,L/SR); L=min(L,len(g)); x[s:s+L]+=0.5*g[:L]*np.exp(-40*np.arange(L)/SR)
    return x
def norm(x,peak_db=-3.0):
    m=np.max(np.abs(x)) or 1; x=x/m*10**(peak_db/20)
    f=min(len(x),n(0.004)); x[-f:]*=np.linspace(1,0,f)   # click-free tail
    g=min(len(x),n(0.0015)); x[:g]*=np.linspace(0,1,g)   # click-free start
    return x
def write(path,x,peak_db=-3.0):
    x=norm(x,peak_db); d=(np.clip(x,-1,1)*32767).astype("<i2")
    with wave.open(path,"wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    return len(x)/SR

# ---------------- building blocks with a game meaning ----------------
def whoosh(d=0.22,lo=300,hi=1800,sweep_to=(900,4000)):
    return sweep_band(noise(d),lo,hi,*sweep_to)*np.sin(np.pi*np.linspace(0,1,n(d)))**2
def thud(f0=110,f1=45,d=0.25,dec=12):
    return glide(f0,f1,d)*env(d,0.002,dec)+0.4*lp(noise(d),400)*env(d,0.001,40)
def metal(f=900,d=0.6,dec=7,bright=1.0):
    return partials(f,[1,2.76,5.40,8.93,13.3],[dec,dec*1.4,dec*2,dec*3,dec*4],d,[1,0.6*bright,0.4*bright,0.25*bright,0.15*bright])
def click(d=0.02,lo=2000,hi=12000): return band(noise(d),lo,hi)*env(d,0.0005,250)
def body_hit(d=0.18): return lp(noise(d),900)*env(d,0.001,30)+0.6*glide(160,70,d)*env(d,0.001,25)
def zap(d=0.25,f=180):
    tt=t(d); jit=np.cumsum(_rng.normal(0,40,len(tt)))/SR*50
    return 0.6*np.sign(np.sin(2*np.pi*(f*tt+jit)))*env(d,0.001,10)+0.8*hp(noise(d),3000)*(_rng.uniform(0,1,len(tt))>0.7)*env(d,0.001,8)
def fire_whump(d=0.6): return lp(noise(d),700)*env(d,0.03,5)+0.5*crackle(d,40)*env(d,0.05,3)
def hiss(d=0.8,lo=3000,dec=3): return hp(noise(d),lo)*env(d,0.02,dec)
def ice_crack(d=0.4):
    return mix(mix(*[at(click(0.02,1500,10000)*_rng.uniform(0.4,1),_rng.uniform(0,d*0.4)) for _ in range(6)]),0.5*metal(2600,d,14,0.5))
def splash(d=0.5): return lp(noise(d),2500)*env(d,0.002,9)+bubbles(d,14)
def bell(f=440,d=1.4,dec=2.5): return partials(f,[0.5,1,1.19,1.56,2,2.74,3],[dec*0.6,dec,dec*1.3,dec*1.6,dec*2,dec*2.5,dec*3],d,[0.5,1,0.6,0.5,0.4,0.3,0.2])
def horn(f=110,d=0.9,bend=0.97):
    x=glide(f,f*bend,d,"saw",vib=0.01,vibf=5.5)+0.5*glide(f*1.5,f*1.5*bend,d,"saw")
    return lp(x,1800)*env(d,0.06,2.2,hold=d*0.35)
def chime(f0=660,f1=990,d=0.12): return mix(glide(f0,f0,d*0.5)*env(d*0.5,0.002,20),at(glide(f1,f1,d)*env(d,0.002,18),d*0.35))
def glass(d=0.5): return mix(mix(*[at(metal(_rng.uniform(2500,6000),0.3,20,0.8)*_rng.uniform(0.3,1),_rng.uniform(0,0.15)) for _ in range(8)]),0.4*hp(noise(d),4000)*env(d,0.001,15))
def stone_break(d=0.8): return mix(lp(noise(d),1200)*env(d,0.002,5),mix(*[at(lp(noise(0.08),2500)*env(0.08,0.001,40)*_rng.uniform(0.3,1),_rng.uniform(0.05,0.6)) for _ in range(10)]),0.7*thud(80,35,d,6))
def wood_break(d=0.6): return mix(mix(*[at(band(noise(0.05),300,3000)*env(0.05,0.001,60),_rng.uniform(0,0.15)) for _ in range(5)]),0.5*partials(220,[1,2.3,3.1],[25,35,45],d),0.4*thud(120,60,d,10))
