import json,glob,os,sys,math
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
W,H=1080,2340
LIL='../../Assets/Resources/UI/LilitaOne.ttf'; BODY='../../Assets/Resources/UI/Nunito.ttf'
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
    if k not in fonts: fonts[k]=ImageFont.truetype(LIL if kind=='display' else BODY,max(6,int(size)))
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
        if c['kind']=='blur':
            img=img.filter(ImageFilter.GaussianBlur(28)); continue
        if c['kind']=='shadow':
            if c['color'][3]<=0: continue
            b=c['blur']; pad=int(b*2)+2
            S=Image.new('RGBA',(int(w)+2*pad,int(h)+2*pad),(0,0,0,0))
            ImageDraw.Draw(S).rounded_rectangle([pad,pad,pad+w,pad+h],radius=min(c['radius'],w/2,h/2),fill=col(c['color']))
            S=S.filter(ImageFilter.GaussianBlur(b/2))
            L.paste(S,(int(x)-pad,int(y)-pad),S)
            paste(img,L,c); continue
        if c['kind']=='rect':
            if c['color'][3]<=0 or w<=0 or h<=0: continue
            rad=min(c['radius'],w/2,h/2)
            if c.get('border',0)>0: d.rounded_rectangle([x,y,x+w,y+h],radius=rad,outline=col(c['color']),width=max(1,round(c['border'])))
            else: d.rounded_rectangle([x,y,x+w,y+h],radius=rad,fill=col(c['color']))
        elif c['kind']=='tex':
            t=tex.get(c['tex']) if 'path' not in c else Image.open(c['path']).convert('RGBA')
            if t is None or w<1 or h<1: continue
            t=t.resize((max(1,int(w)),max(1,int(h))),Image.LANCZOS)
            if c.get('mirror'): t=t.transpose(Image.FLIP_LEFT_RIGHT)
            if c['radius']>0:
                m=Image.new('L',t.size,0); ImageDraw.Draw(m).rounded_rectangle([0,0,t.size[0]-1,t.size[1]-1],radius=min(c['radius'],w/2,h/2),fill=255)
                t.putalpha(Image.fromarray((np.asarray(t)[...,3].astype(float)*np.asarray(m)/255).astype(np.uint8)))
            arr=np.asarray(t).astype(float); cc=c['color']
            arr[...,0]*=cc[0];arr[...,1]*=cc[1];arr[...,2]*=cc[2];arr[...,3]*=cc[3]
            L.alpha_composite(Image.fromarray(arr.clip(0,255).astype(np.uint8),'RGBA'),(int(x),int(y)))
        elif c['kind']=='text':
            f=font(c['font'],c['size']); lines=c['text'].split('\n')
            lh=f.getbbox('Ag')[3]+4; total=lh*len(lines); ty=y+(h-total)/2
            for ln in lines:
                tw=d.textlength(ln,font=f)
                tx=x if c['align']=='MiddleLeft' else x+w-tw if c['align']=='MiddleRight' else x+(w-tw)/2
                sh=c.get('shade',[0,0,0,0])
                if sh[3]>0:
                    lift=c['lift']; S=Image.new('RGBA',(W,H),(0,0,0,0)); ImageDraw.Draw(S).text((tx+lift*.4,ty+lift),ln,font=f,fill=col(sh))
                    L.alpha_composite(S.filter(ImageFilter.GaussianBlur(max(1,lift*.8))))
                ew=c.get('edgeWidth',0)
                d.text((tx,ty),ln,font=f,fill=col(c['color']),stroke_width=int(round(ew)) if ew>0 else 0,stroke_fill=col(c.get('edge',[0,0,0,0]))); ty+=lh
        elif c['kind']=='field':
            f=font('body',c['size']); d.text((x+4,y+h/2-c['size']*.62),c['text'],font=f,fill=col(c['color']))
        paste(img,L,c)
    img.convert('RGB').resize((W//2,H//2),Image.LANCZOS).save(f'png/{name}.png')
os.makedirs('png',exist_ok=True)
for n in (sys.argv[1:] or [os.path.basename(p)[:-5] for p in glob.glob('out/*.json')]): render(n)
