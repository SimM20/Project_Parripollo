import sys, numpy as np, random
from PIL import Image, ImageDraw, ImageFont
D='Assets/Art/Sprites/Environment/DayCycle/'
F='Assets/Art/Fonts/ParripolloPixel.ttf'
OUT=sys.argv[1]
L=lambda f:np.array(Image.open(D+f).convert('RGBA'))
def epx(a):
    p=np.pad(a,((1,1),(1,1),(0,0)))
    u,d,l,r=p[:-2,1:-1],p[2:,1:-1],p[1:-1,:-2],p[1:-1,2:]
    eq=lambda x,y:(x==y).all(-1)
    h,w=a.shape[:2]; o=np.repeat(np.repeat(a,2,0),2,1)
    def s(oy,ox,c,v): o[oy::2,ox::2][c]=v[c]
    s(0,0,eq(u,l)&~eq(u,r)&~eq(l,d),u); s(0,1,eq(u,r)&~eq(u,l)&~eq(r,d),r)
    s(1,0,eq(l,d)&~eq(u,l)&~eq(d,r),l); s(1,1,eq(d,r)&~eq(l,d)&~eq(u,r),r)
    return o
def over(c,a,x,y):
    H,W=c.shape[:2];h,w=a.shape[:2]
    x0,y0,x1,y1=max(x,0),max(y,0),min(x+w,W),min(y+h,H)
    if x1<=x0 or y1<=y0:return
    s=a[y0-y:y1-y,x0-x:x1-x].astype(float);k=s[...,3:]/255
    c[y0:y1,x0:x1]=c[y0:y1,x0:x1]*(1-k)+s[...,:3]*k
def tint(a,t,add=(0,0,0)):
    o=a.astype(float).copy();o[...,:3]=np.clip(o[...,:3]*t+np.array(add),0,255);return o.astype(np.uint8)
def rim(a,col,k,n=1):
    """luz de contra: aclara los pixeles de color pegados al borde superior"""
    al=a[...,3]>0;o=a.astype(float).copy()
    dark=a[...,:3].sum(-1)<110
    up=np.pad(al,((1,0),(0,0)))[:-1]; edge=al&~up
    for i in range(n):
        o[...,:3][edge]=o[...,:3][edge]*(1-k)+np.array(col)*k
        edge=np.pad(edge,((1,0),(0,0)))[:-1]&al;k*=.55
    return o.astype(np.uint8)
BAY=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16.
SKY=['#2b2350','#43295f','#642f6c','#8b3a70','#b54a69','#d9625a','#ee8150','#f9a552','#fdc866','#ffe394']
rgb=lambda h:np.array([int(h[i:i+2],16) for i in(1,3,5)],float)
def sky(W,hor,sx,sy,SKY=SKY):
    """bandas planas con borde tramado, curvadas hacia el sol"""
    pal=np.array([rgb(h) for h in SKY]);yy,xx=np.mgrid[0:hor,0:W].astype(float)
    t=yy/hor
    d=np.hypot((xx-sx)/(W*.55),(yy-sy)/(hor*1.0))
    v=(t**1.15)*.86+np.clip(1-d,0,1)*.24
    f=np.clip(v,0,.999)*(len(pal)-1)
    i=f.astype(int);fr=f-i
    b=np.tile(BAY,(hor//4+1,W//4+1))[:hor,:W]
    i=i+((fr-.80)/.20>b)
    return pal[np.clip(i,0,len(pal)-1)]
def disc(c,x,y,r,col,k,hor):
    yy,xx=np.mgrid[0:c.shape[0],0:c.shape[1]];m=((xx-x)**2+(yy-y)**2<=r*r+r*.5)&(yy<hor)
    c[m]=c[m]*(1-k)+rgb(col)*k
def cloud(c,src,box,x,y,sc=1,flip=False,k=1,top='#b5597d',bot='#f58f62'):
    a=L(src)[box[1]:box[3],box[0]:box[2]]
    if sc==2:a=epx(a)
    if flip:a=a[:,::-1]
    lum=a[...,:3].astype(float).mean(-1);o=a.copy()
    h=a.shape[0];g=np.arange(h)[:,None]/h
    # cuerpo violeta rosado, panza encendida por el sol bajo
    top=rgb(top);bot=rgb(bot);
    f=np.repeat((g>.45)*.45+(g>.72)*.55,a.shape[1],1)[...,None]
    o[...,:3]=np.clip((top*(1-f)+bot*f)*((lum/255)**1.3)[...,None],0,255)
    o[...,3]=(a[...,3]*k).astype(np.uint8)
    over(c,o,x,y)
BR=dict(h=0,here=1,ang=2,col=3,jer=4,pam=5)
VS=L('Vaca/Vaca_Sheet.png')
LIGHT=(255,196,120);SHADE=(.50,.42,.52);CAR=(1.,.84,.84);SIGN=(.97,.84,.84)
def cow(c,br,fr,x,feet,sc=1,flip=False,shadow=True):
    a=VS[BR[br]*32:BR[br]*32+32,fr*46:fr*46+46]
    if sc>=2:a=epx(a)
    if sc>=4:a=epx(a)
    if sc==3:
        a=VS[BR[br]*32:BR[br]*32+32,fr*46:fr*46+46];a=epx(epx(a)) ;a=np.array(Image.fromarray(a).resize((138,96),0))
    if flip:a=a[:,::-1]
    ys=np.where(a[...,3].any(1))[0];base=ys.max()+1
    if shadow:shade(c,a,x,feet)
    a=tint(a,(.98,.83,.79));a=rim(a,LIGHT,.75,sc)
    over(c,a,x,feet-base)
def shade(c,a,x,feet,ln=.42):
    """sombra proyectada hacia el que mira (sol detras)"""
    al=a[...,3]>0;ys=np.where(al.any(1))[0];b=ys.max()
    n=int((b-ys.min())*ln)
    for i in range(-1,n):
        row=al[int(b-max(i,0)/ln)];y=feet+i
        if 0<=y<c.shape[0]:
            xs=np.where(row)[0]+x;xs=xs[(xs>=0)&(xs<c.shape[1])]
            c[y,xs]=c[y,xs]*np.array(SHADE)
def car(c,f,x,wheel,sc=2,flip=False,lights=None):
    a=L('Vehicles/'+f+'.png');li=L('Vehicles/'+lights+'.png') if lights else None
    if sc==2:a=epx(a); li=epx(li) if li is not None else None
    if flip:a=a[:,::-1];li=li[:,::-1] if li is not None else None
    ys=np.where(a[...,3].any(1))[0];y=wheel-ys.max()-1
    al=a[...,3]>0;xs=np.where(al.any(0))[0]+x
    for j in range(-2,3):
        q=xs[abs(j):len(xs)-abs(j)] if j else xs;q=q[(q>=0)&(q<c.shape[1])];c[wheel+j,q]*=.5
    over(c,rim(tint(a,CAR),LIGHT,.6,sc),x,y)
    if li is not None:over(c,li,x,y)
def land(c,hor_row,y0,x0,W,ground_x=None):
    """PaisajeRuta desde la fila 0 en y0; tile horizontal"""
    a=L('PaisajeRuta.png');idx=(np.arange(W)+x0)%480
    a=a[:,idx];H=c.shape[0]
    h=min(270,H-y0);a=a[:h]
    o=a.astype(float)
    r=np.arange(h)
    t=np.ones((h,1,3))*np.array([.86,.66,.62])
    t[:80]=np.array([.80,.58,.50]);           # pasto a contraluz
    t[80:122]=np.array([.92,.72,.86])         # asfalto violeta
    g=np.clip((r[122:]-122)/90.,0,1)[:,None]
    t[122:,0]=np.array([1.06,.80,.66])*(1-g)+np.array([.62,.42,.50])*g
    o[...,:3]=np.clip(o[...,:3]*t,0,255)
    o=o.astype(np.uint8)
    tr=o.copy();tr[49:]=0
    o[:49]=rim(o,(255,150,70),.55,2)[:49]
    over(c,o,0,y0)
def title(c,txt,cx,top,px,sh=None,col='#ffd95a'):
    f=ImageFont.truetype(F,FS);l,t,r,b=f.getbbox(txt)
    im=Image.new('L',(r-l+4,b-t+4));ImageDraw.Draw(im).text((2-l,2-t),txt,font=f,fill=255)
    m=np.array(im)>127;ys,xs=np.where(m);m=m[ys.min():ys.max()+1,xs.min():xs.max()+1]
    M=np.repeat(np.repeat(m,px,0),px,1);h,w=M.shape;x=cx-w//2;sh=sh or px
    P=sh+3;B=np.zeros((h+2*P,w+2*P),bool);B[P:P+h,P:P+w]=M
    O=np.zeros_like(B)
    for dy in range(-2,sh+2):
        for dx in range(-2,3):O|=np.roll(np.roll(B,dy,0),dx,1)
    o=np.zeros(B.shape+(4,),np.uint8);o[O]=[43,20,32,255]
    S=np.zeros_like(B)
    for dy in range(1,sh):S|=np.roll(B,dy,0)
    o[S]=[176,62,44,255]
    o[B]=list(rgb(col).astype(int))+[255]
    yy=np.arange(B.shape[0])[:,None]
    lo=B&(yy>=P+h*.58);o[lo]=[255,176,62,255]
    hi=B&~np.roll(B,1,0);o[hi]=[255,244,190,255]
    over(c,o,x-P,top-P);return w,h
FS=8
def sign(c,x,base,sc=1):
    a=L('Cartel Ruta 40.png')
    if sc==2:a=epx(a)
    shade(c,a,x,base,.3);over(c,rim(tint(a,SIGN),LIGHT,.5,sc),x,base-a.shape[0])
def bird(c,f,x,y,flip=False):
    a=L('Pajaro_Sheet.png')[:,f*12:f*12+12]
    if flip:a=a[:,::-1]
    a=a.copy();a[...,:3]=[43,28,60];over(c,a,x,y)
def save(c,k,size,name):
    im=Image.fromarray(np.clip(c,0,255).astype(np.uint8)).resize((c.shape[1]*k,c.shape[0]*k),0)
    dx,dy=(im.width-size[0])//2,(im.height-size[1])//2
    im.crop((dx,dy,dx+size[0],dy+size[1])).save(OUT+'/'+name)
NC,NL='NubesCercanas.png','NubesLejanas.png'
def vertical(t=True,name='Poster_Vertical_600x900.png'):
    W,H=200,300;c=np.zeros((H,W,3));y0=98;hor=y0+52;sx,sy=118,hor-22
    c[:hor]=sky(W,hor,sx,sy)
    disc(c,sx,sy,44,'#ffd070',.22,hor);disc(c,sx,sy,35,'#ffdc80',.35,hor)
    cloud(c,NL,(174,28,316,57),-30,92);cloud(c,NC,(285,5,375,32),128,70)
    cloud(c,NL,(0,22,80,52),140,108)
    disc(c,sx,sy,26,'#fff3c4',1,hor)
    cloud(c,NC,(54,8,162,42),-48,66)
    for f,x,y in[(0,30,112),(3,44,106),(5,56,111),(1,160,56+50)]:bird(c,f,x,y)
    land(c,0,y0,118,W)
    car(c,'Camioneta_Bordo',-14,y0+97,2,True)
    car(c,'Auto_Rojo',84,y0+117,2,False,'Auto_Luces')
    sign(c,172,y0+132)
    cow(c,'jer',16,-8,y0+143,1);cow(c,'ang',2,70,y0+140,1,True)
    cow(c,'here',0,110,y0+182,2,True);cow(c,'h',0,-2,y0+192,2)
    if t:
        title(c,'PARRILLA',100,14,3,3);title(c,'40',100,44,5,5)
    save(c,3,(600,900),name)
def horizontal(t=True,name='Poster_Horizontal_3840x1240.png'):
    W,H=640,207;c=np.zeros((H,W,3));y0=37;hor=y0+52;sx,sy=320,hor-13
    c[:hor]=sky(W,hor,sx,sy)
    disc(c,sx,sy,52,'#ffd070',.22,hor);disc(c,sx,sy,40,'#ffdc80',.35,hor)
    cloud(c,NL,(174,28,316,57),196,44);cloud(c,NL,(0,22,80,52),352,40,1);cloud(c,NL,(385,20,456,52),470,50)
    disc(c,sx,sy,27,'#fff3c4',1,hor)
    cloud(c,NC,(54,8,162,42),36,22);cloud(c,NC,(285,5,375,32),524,18)
    cloud(c,NL,(174,28,316,57),-50,56);cloud(c,NL,(174,28,316,57),556,60);cloud(c,NC,(285,5,375,32),-50,12)
    for f,x,y in[(0,166,60),(3,180,53),(5,193,59),(2,206,50),(1,470,34),(4,486,40)]:bird(c,f,x,y)
    land(c,0,y0,OFF,W)
    car(c,'Camioneta_Bordo',496,y0+97,2,True);car(c,'AutoChico_Celeste',168,y0+97,2,True)
    car(c,'Auto_Rojo',282,y0+117,2,False,'Auto_Luces')
    sign(c,452,y0+131)
    cow(c,'jer',16,196,y0+141,1);cow(c,'ang',2,388,y0+141,1,True);cow(c,'col',8,246,y0+147,1)
    cow(c,'pam',8,61,y0+137,1)
    cow(c,'h',0,100,y0+162,2);cow(c,'jer',0,-16,y0+166,2)
    cow(c,'here',0,492,y0+162,2,True);cow(c,'pam',16,572,y0+167,2,True)
    if t:title(c,'PARRILLA 40',320,9,TP,4)
    save(c,6,(3840,1240),name)
OFF,TP=80,4

# ---------- Bariloche (amanecer) y Rio Gallegos (dia) ----------
def mood(light,shade_,car_,sign_):
    global LIGHT,SHADE,CAR,SIGN
    LIGHT,SHADE,CAR,SIGN=light,shade_,car_,sign_
def animal(c,a,x,feet,sc,flip=False,t=(1,1,1),k=.5,shadow=True):
    """a: cuadro suelto; se recorta a su contenido y se agranda con EPX (1, 2 o 4)"""
    ys,xs=np.where(a[...,3]>0);a=a[ys.min():ys.max()+1,xs.min():xs.max()+1]
    for _ in range({1:0,2:1,4:2}[sc]):a=epx(a)
    if flip:a=a[:,::-1]
    if shadow:shade(c,a,x,feet,.3)
    over(c,rim(tint(a,t),LIGHT,k,sc),x,feet-a.shape[0])
def road(c,y,x0,src,tr,tg,add=(0,0,0)):
    """filas 85+ del paisaje (ruta y suelo) a 1x"""
    a=L(src)[85:270,(np.arange(c.shape[1])+x0)%480];a=a[:c.shape[0]-y]
    a=np.concatenate([tint(a[:36],tr,add),tint(a[36:],tg,add)]);over(c,a,0,y)
DAWN=['#1f2f66','#34448a','#5560a6','#8079b8','#ad8fbd','#d7a3b4','#f3b8a2','#fdd0a0','#fee6b8']
def duck(c,f,x,feet,sc,flip=False,water=False):
    a=L('Pato/Pato_Sheet.png')[f//12*26:f//12*26+26,f%12*28:f%12*28+28]
    animal(c,a,x,feet,sc,flip,(1.,.92,.92),.35,not water)
def lago(W,parts,mx,treex,mtop,hills=(),pines=()):
    """fondo de Bariloche a 1x (se agranda con EPX). Devuelve capa de 85 filas"""
    b=np.zeros((85,W,4),np.uint8);P=L('PaisajeBariloche_PinosLago_Sheet.png')[:85];Fr=L('PaisajeBariloche_Frente.png')[:85]
    def put(a,x,y=0):
        im=Image.fromarray(b);t=Image.new('RGBA',im.size);t.paste(Image.fromarray(a),(x,y));im.alpha_composite(t);b[:]=np.array(im)
    M=L('PaisajeBariloche_Montanas.png')[:,(np.arange(W)+mx)%480]
    g=np.linspace(1,0,66)[:,None]                     # cumbres encendidas, base en sombra
    M=tint(M,np.stack([.90+.14*g,.80+.10*g,.96-.06*g],-1));put(rim(M,LIGHT,.5,1),0,mtop)
    put(P[:,268:392],treex)
    lake=P[74:85,175:325];put(np.concatenate([lake,lake[:,::-1]]*3,1)[:,:W],0,74)
    for c0,c1,x,keep in parts:
        q=P[:,c0:c1].copy()
        if not keep:q[(q[...,2].astype(int)-q[...,0]>70)&(q[...,2]>110)]=0
        put(q,x);put(Fr[:,c0:c1],x)
    for c0,c1,x,y in pines:
        q=P[:74,c0:c1].copy();q[(q[...,1]>90)]=0;put(q,x,y)
    for c0,c1,x in hills:put(Fr[:,c0:c1],x)
    return b
def bariloche(W,H,k,size,name,t=True):
    mood((255,205,170),(.45,.42,.60),(1.,.90,.92),(1.,.90,.92))
    V=W==200;c=np.zeros((H,W,3));ry=212 if V else 156;L0=ry-170
    hor=ry-20;sx,sy=(142,L0+70) if V else (236,L0+84)
    c[:hor]=sky(W,hor,sx,sy,DAWN)
    disc(c,sx,sy,40,'#ffe2b0',.25,hor);disc(c,sx,sy,30,'#ffeac0',.4,hor);disc(c,sx,sy,20,'#fff8dc',1,hor)
    kw=dict(top='#a883b8',bot='#f4b3a4')
    if V:
        cloud(c,NL,(174,28,316,57),-70,90,**kw)
        b=lago(100,[],262,-20,14,[(112,172,-22),(335,390,56)],[(66,99,-6,8),(388,421,74,6)])
        for f,x,y in[(0,160,92),(3,174,86),(5,184,93)]:bird(c,f,x,y)
    else:
        cloud(c,NC,(54,8,162,42),30,16,**kw);cloud(c,NC,(285,5,375,32),520,14,**kw);cloud(c,NL,(174,28,316,57),-60,44,**kw)
        b=lago(320,[(40,172,0,False),(340,480,180,False)],45,130,22)
        for f,x,y in[(0,150,18),(3,160,10),(1,490,40),(4,478,32)]:bird(c,f,x,y)
    b=epx(b);over(c,b,0,L0)
    road(c,ry,40,'PaisajeBariloche.png',(1.2,1.1,1.3),(1.9,1.6,1.5),(26,20,34))
    if V:
        duck(c,0,62,ry-13,1,water=True);duck(c,53,96,ry-12,1,True,True)
        car(c,'Micro_Naranja',36,ry+31,2,False,'Micro_Luces')
        sign(c,176,ry+50)
        duck(c,18,14,H-12,4);duck(c,69,116,H-6,4,True);duck(c,46,86,H-22,2)
    else:
        duck(c,0,288,ry-5,2,water=True);duck(c,53,352,ry-4,2,True,True);duck(c,26,330,ry-12,1,water=True)
        car(c,'AutoChico_Celeste',346,ry+14,2,True);car(c,'Micro_Naranja',156,ry+31,2,False,'Micro_Luces')
        sign(c,440,ry+45)
        duck(c,18,60,H-5,4);duck(c,46,132,H-8,2);duck(c,69,520,H-4,4,True);duck(c,46,596,H-9,2,True)
    if t:
        if V:title(c,'PARRILLA',100,14,3,3);title(c,'40',100,44,5,5)
        else:title(c,'PARRILLA 40',320,9,TP,4)
    save(c,k,size,name)
DAY=['#2f6fb8','#3f86cb','#559cd9','#72b2e4','#93c7ec','#b5daf2','#d3eaf5','#eaf5f7']
def penguin(c,f,x,feet,sc,flip=False,fall=False):
    a=L('Pinguino/Pinguino_Caida_Sheet.png' if fall else 'Pinguino/Pinguino.png');w=24 if fall else 12
    animal(c,a[:,f*w:f*w+w],x,feet,sc,flip,(1,1,1),0)
def gallegos(W,H,k,size,name,t=True):
    mood((255,250,225),(.62,.68,.82),(1.05,1.05,1.05),(1.,1.,1.))
    V=W==200;c=np.zeros((H,W,3));ry=204 if V else 138;L0=ry-170;hor=ry-60
    sx,sy=(168,100) if V else (520,34)
    c[:hor]=sky(W,hor,sx,sy,DAY)
    disc(c,sx,sy,24,'#f4fbf4',.3,hor);disc(c,sx,sy,18,'#fbfdf0',.5,hor);disc(c,sx,sy,12,'#fffdf0',1,hor)
    kw=dict(top='#ffffff',bot='#dfeaf6')
    if V:
        cloud(c,NC,(54,8,162,42),-52,84,**kw);cloud(c,NC,(285,5,375,32),142,104,**kw)
    else:
        cloud(c,NC,(54,8,162,42),196,50,**kw);cloud(c,NC,(285,5,375,32),540,30,**kw);cloud(c,NL,(174,28,316,57),380,44,**kw);cloud(c,NL,(0,22,80,52),-20,46,**kw)
    n=W//2;ix=(np.arange(n)+130)%480
    over(c,epx(L('PaisajeRioGallegos_Agua_Sheet.png')[:40][:,ix]),0,ry-80)
    b=rim(epx(L('PaisajeRioGallegos_Barco.png')),LIGHT,.5,2)
    over(c,b,14 if V else 8,ry-118)
    over(c,epx(L('PaisajeRioGallegos_SinAgua.png')[45:85][:,ix]),0,ry-80)
    road(c,ry,40,'PaisajeRioGallegos.png',(1.5,1.5,1.7),(1.0,1.02,1.06),(22,22,34))
    if V:
        car(c,'AutoChico_Celeste',84,ry+14,2,True);car(c,'Auto_Rojo',16,ry+31,2)
        sign(c,172,ry+49)
        penguin(c,0,20,H-10,4);penguin(c,1,128,H-6,4,True);penguin(c,5,86,H-33,2);penguin(c,0,78,H-4,2,False,True);penguin(c,2,2,H-38,2)
    else:
        car(c,'Camioneta_Blanca',496,ry+14,2,True);car(c,'Auto_Rojo',262,ry+31,2)
        sign(c,448,ry+46)
        for f,x,y,q,fl in[(2,20,10,2,0),(0,52,4,4,0),(5,112,14,2,0),(3,150,6,2,1),(1,212,10,2,0),(6,372,12,2,1),(4,420,5,2,0),(1,520,4,4,1),(0,584,12,2,1),(7,608,5,2,1)]:penguin(c,f,x,H-y,q,bool(fl))
        penguin(c,0,316,H-5,2,False,True)
    if t:
        if V:title(c,'PARRILLA',100,14,3,3);title(c,'40',100,44,5,5)
        else:title(c,'PARRILLA 40',320,9,TP,4)
    save(c,k,size,name)
if __name__=='__main__':
    vertical();horizontal();horizontal(False,'Poster_Horizontal_3840x1240_SinTitulo.png')
    for fn,n in((bariloche,'Bariloche'),(gallegos,'RioGallegos')):
        fn(200,300,3,(600,900),'Poster_%s_Vertical_600x900.png'%n)
        fn(640,207,6,(3840,1240),'Poster_%s_Horizontal_3840x1240.png'%n)
        fn(640,207,6,(3840,1240),'Poster_%s_Horizontal_3840x1240_SinTitulo.png'%n,False)
