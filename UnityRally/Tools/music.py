"""Render the Rally Club loop and effects, then pack offline web audio (numpy, ffmpeg)."""
from pathlib import Path
import base64, subprocess, wave, json
import numpy as np

root=Path(__file__).resolve().parents[1]
folder=root/'Assets/Resources/Audio'
folder.mkdir(exist_ok=True)
rng=np.random.default_rng(72)
sr=24000
beat=60/128
loop=np.zeros(int(sr*beat*64))
assets={}
def time(seconds): return np.arange(round(sr*seconds))/sr
def strike(t,f): return np.sin(2*np.pi*f*t)
def noise(t): return rng.standard_normal(len(t))
def write(name,x,level):
    x=x*level/max(abs(x))
    path=folder/(name+'.wav')
    with wave.open(str(path),'wb') as w:
        w.setparams((1,2,sr,0,'NONE','NONE'))
        w.writeframes((x*32767).astype('<i2').tobytes())
    data=path.read_bytes()
    if name=='Club':
        data=subprocess.check_output(['ffmpeg','-loglevel','error','-i',str(path),'-b:a','96k','-f','mp3','-'])
    assets[name]=base64.b64encode(data).decode()

def add(pos,x):
    loop[(round(pos*beat*sr)+np.arange(len(x)))%len(loop)]+=x
def note(pos,midi,dur,amp,kind):
    t=time(dur*beat)
    f=440*2**((midi-69)/12)
    phase=f*t
    if kind=='lead': phase+=.06*np.sin(32*t)
    y=strike(phase,1)+(.38 if kind=='keys' else .24)*strike(phase,2)+.14*strike(phase,3)
    y*=np.minimum(1,t*160)*np.minimum(1,(t[-1]-t)*45)*np.exp(-t*(6 if kind=='keys' else 3))
    add(pos,amp*y)
    if kind=='lead':add(pos+.75,amp*.13*y)
# Four-bar call and response, middle eight and turnaround in F.
chords=[(41,57,60,64,67),(38,57,60,65,69),(43,58,62,65,69),(36,58,62,64,67)]
hook=[[72,74,77,81,79],[77,74,72,69,72],[70,74,77,79,81],[79,76,72,74,76],
      [81,84,81,79,77],[74,77,81,84,81],[82,81,79,77,74],[76,79,76,72,67]]
for bar in range(16):
    p=bar*4
    rootnote,*keys=chords[bar%4]
    for j in range(4):
        t=time(.28)
        if j%2==0 or bar%4==3 and j==3:
            add(p+j,.62*np.sin(2*np.pi*(52*t+1.9*(1-np.exp(-48*t))))*np.exp(-17*t))
        if j%2:add(p+j,(.15*noise(t)+.2*strike(t,185))*np.exp(-23*t))
        for off in [0,.56]:
            add(p+j+off,np.diff(noise(t),prepend=0)*.05*np.exp(-t*(85 if off==0 else 42)))
        note(p+j,rootnote+[0,7,12,7][j],.86,.35,'bass')
        for key in keys:note(p+j+.56,key,.36,.097,'keys')
    for off,n in zip([0,.56,1.56,2,3.12] if bar%2==0 else [0,1,1.56,2.56,3],hook[(bar+(4 if bar>=8 else 0))%8]):
        note(p+off,n,.43 if off!=3 else .95,.28,'lead')
write('Club',np.tanh(loop),.86)
t=time(.45)
for name,f in [('Strings',187),('Paddle',515),('Bounce',115)]:
    y=(strike(t,f)+.52*strike(t,f*1.63)+.35*strike(t,f*2.3))*np.exp(-t*29)
    y+=.58*noise(t)*np.exp(-t*91)+.4*strike(t,95)*np.exp(-45*t)
    write(name,y,.52 if name=='Bounce' else .97)
write('Swing',np.convolve(noise(t),np.ones(6),'same')*np.exp(-((t-.068)/.042)**2),.42)
for name,notes in [('Perfect',[1050,1575]),('Point',[523,659,784]),('Lost',[440,330])]:
    y=np.zeros_like(t)
    for j,f in enumerate(notes):
        u=np.maximum(0,t-j*.082)
        y+=strike(u,f)*np.exp(-17*u)*np.minimum(1,u*400)
    write(name,y,.47)
page=root.parent/'rally/index.html'
s=page.read_text().split('<!-- sound bank -->')[0].removesuffix('</html>\n')
page.write_text(s+'<!-- sound bank --><script id="bank" type="application/json">'+json.dumps(assets)+'</script></html>\n')
