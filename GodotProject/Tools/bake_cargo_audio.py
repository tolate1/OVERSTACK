"""Bake original cargo467 oscillator recipes into deterministic native WAVs."""
from pathlib import Path
import math, json, re, wave, struct
ROOT=Path(__file__).resolve().parents[2]
src=(ROOT/'source-parts/cargo467.patch.part').read_text(encoding='utf-8')
out=ROOT/'GodotProject/Assets/Audio'
out.mkdir(parents=True,exist_ok=True)
voices=src.split('cargoVoices467=',1)[1].split('};',1)[0]+'}'
voices=re.sub(r'//[^\n]*','',voices)
voices=re.sub(r'([A-Za-z][A-Za-z0-9]*):',r'"\1":',voices)
def decode(s):
    return json.loads(re.sub(r'(?<![\d\w])\.(\d+)',r'0.\1',s).replace("'",'"'))
recipes=decode(voices)
tiers=decode(src.split('const revealVoices478=',1)[1].split('];',1)[0]+']')
assert len(tiers)==4
rate=32000
def bake(name,recipe):
    size=math.ceil(max(offset+duration+.006 for offset,duration,*_ in recipe)*rate)
    samples=[0.0]*size
    for offset,duration,start,end,amp,kind in recipe:
        phase=0.0;attack=min(.008,duration*.22)
        for i in range(math.ceil((duration+.006)*rate)):
            t=i/rate;target=int(round(offset*rate))+i
            if target>=size:break
            frequency=start*(end/start)**min(1,t/duration)
            if t<attack:gain=.0001+(amp-.0001)*t/attack
            elif t<duration:gain=amp*(.0001/amp)**((t-attack)/(duration-attack))
            else:gain=.0001*max(0,1-(t-duration)/.004)
            signal=math.sin(phase) if kind=='sine' else 2/math.pi*math.asin(math.sin(phase))
            samples[target]+=signal*gain*.78
            phase+=2*math.pi*frequency/rate
    with wave.open(str(out/('overstack-'+name+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE','not compressed'))
        w.writeframes(b''.join(struct.pack('<h',round(max(-1,min(1,s))*32767)) for s in samples))
for key in ('grab','slot','place','blocked','rotate','discard','latch486','hinge486','seat486'):
    bake('cargo-'+key,recipes[key])
for i,recipe in enumerate(tiers):bake('cargo-reveal-'+str(i),recipe)
print('G1_R_ORIGINAL_CARGO_AUDIO_OK: 13 authored source recipes')
