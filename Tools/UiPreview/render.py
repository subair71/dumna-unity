import json,glob,os,sys,math
from PIL import Image,ImageDraw,ImageFont
import numpy as np
W,H=1080,2340
LIL='../../Assets/Resources/UI/LilitaOne.ttf'; BOLD='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
tex={}
for f in glob.glob('out/tex*.raw'):
    n=os.path.basename(f)[3:-4]; i,wh=n.split('_'); w,h=map(int,wh.split('x'))
    a=np.fromfile(f,dtype=np.uint8).reshape(h,w,4)[::-1]  # Unity rows bottom-first
    tex[int(i)]=Image.fromarray(a.copy(),'RGBA')
bg=Image.open('../../Assets/Resources/Wild/dusk.jpg').convert('RGB')
r=max(W/bg.width,H/bg.height); bg=bg.resize((int(bg.width*r)+1,int(bg.height*r)+1)).crop((0,0,W,H))
shade=Image.new('RGB',(W,H),(20,48,34)); bg=Image.blend(bg,shade,.45)
fonts={}
def font(kind,size):
    k=(kind,int(size))
    if k not in fonts: fonts[k]=ImageFont.truetype(LIL if kind=='display' else BOLD,max(6,int(size)))
    return fonts[k]
def col(c,a=1): return tuple(int(max(0,min(1,v))*255) for v in c[:3])+(int(max(0,min(1,c[3]*a))*255),)
def paste(img,layer,c):
    if c['angle']:
        layer=layer.rotate(-c['angle'],center=(c['px'],c['py']),resample=Image.BICUBIC)
    img.alpha_composite(layer)
def render(name):
    calls=json.load(open(f'out/{name}.json'))
    img=bg.copy().convert('RGBA')
    for c in calls:
        x,y,w,h=c['x'],c['y'],c['w'],c['h']
        L=Image.new('RGBA',(W,H),(0,0,0,0)); d=ImageDraw.Draw(L)
        if c['kind']=='rect':
            if c['color'][3]<=0 or w<=0 or h<=0: continue
            d.rounded_rectangle([x,y,x+w,y+h],radius=min(c['radius'],w/2,h/2),fill=col(c['color']))
        elif c['kind']=='tex':
            t=tex.get(c['tex']);
            if t is None or w<1 or h<1: continue
            t=t.resize((max(1,int(w)),max(1,int(h))),Image.LANCZOS)
            arr=np.asarray(t).astype(float); cc=c['color']
            arr[...,0]*=cc[0];arr[...,1]*=cc[1];arr[...,2]*=cc[2];arr[...,3]*=cc[3]
            L.alpha_composite(Image.fromarray(arr.clip(0,255).astype(np.uint8),'RGBA'),(int(x),int(y)))
        elif c['kind']=='text':
            f=font(c['font'],c['size']); lines=c['text'].split('\n')
            lh=f.getbbox('Ag')[3]+4; total=lh*len(lines); ty=y+(h-total)/2
            for ln in lines:
                tw=d.textlength(ln,font=f)
                tx=x if c['align']=='MiddleLeft' else x+w-tw if c['align']=='MiddleRight' else x+(w-tw)/2
                d.text((tx,ty),ln,font=f,fill=col(c['color'])); ty+=lh
        elif c['kind']=='field':
            d.rounded_rectangle([x,y,x+w,y+h],radius=6,fill=(235,240,238,255)); d.text((x+10,y+h/2-14),c['text'],font=font('bold',26),fill=(20,20,20,255))
        paste(img,L,c)
    img.convert('RGB').resize((W//2,H//2),Image.LANCZOS).save(f'png/{name}.png')
os.makedirs('png',exist_ok=True)
for n in (sys.argv[1:] or [os.path.basename(p)[:-5] for p in glob.glob('out/*.json')]): render(n)
