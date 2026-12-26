"""Dibuja la cabecera (paisaje en pixeles) y el icono del programa."""
from PIL import Image, ImageDraw
import random, math
W,H=214,52; r=random.Random(7); im=Image.new('RGB',(W,H)); p=im.load()
cielo=[(38,28,74),(58,38,98),(92,52,118),(142,72,124),(198,104,112),(236,150,104)]
for y in range(H):
    t=y/(H*.8)*(len(cielo)-1); i=min(int(t),len(cielo)-2); f=min(1,t-i)
    for x in range(W): q=f>(.25+.5*((x+y)&1)); p[x,y]=cielo[i+1] if q else cielo[i]
for _ in range(70): x,y=r.randrange(W),r.randrange(22); p[x,y]=r.choice([(255,250,220),(200,190,230)])
d=ImageDraw.Draw(im); d.rectangle((168,8,179,19),fill=(255,236,190)); d.rectangle((170,6,177,21),fill=(255,236,190)); d.rectangle((166,10,181,17),fill=(255,236,190)); d.rectangle((171,11,173,13),fill=(238,206,160)); d.rectangle((176,15,177,16),fill=(238,206,160))
def monte(base,amp,c,luz,s,paso):
    q=random.Random(s); h=base
    for x in range(0,W,paso):
        h+=q.choice([-1,0,0,1])*q.randint(0,amp); h=max(base-9,min(base+7,h)); d.rectangle((x,h,x+paso-1,H),fill=c); d.rectangle((x,h,x+paso-1,h),fill=luz)
monte(33,4,(74,48,104),(104,66,128),3,4); monte(39,3,(48,40,84),(70,56,108),5,3)
for x,y,w,h in((120,22,5,18),(127,17,7,23),(136,24,5,16),(118,32,25,9)): d.rectangle((x,y,x+w,y+h),fill=(30,26,56)); [d.point((k,y-1),fill=(30,26,56)) for k in range(x,x+w+1,2)]
for x,y in((122,27),(130,22),(131,29),(138,29),(125,35),(134,35)): d.rectangle((x,y,x+1,y+1),fill=(255,204,96))
monte(45,2,(38,74,52),(92,160,72),9,3)
for x in(8,17,40,63,92,152,165,190,203):
    y=next(k for k in range(H) if p[x,k]==(92,160,72)); d.rectangle((x,y-4,x,y),fill=(52,34,40))
    for k,w in((3,3),(5,2),(7,1),(9,0)): d.rectangle((x-w,y-k-1,x+w,y-k),fill=(28,58,50))
im.save('arte.png')
ic=Image.new('RGBA',(16,16)); D=ImageDraw.Draw(ic); v=[(92,160,72),(112,184,84),(74,136,60)]; t=[(121,85,58),(104,72,48),(138,98,66)]; r=random.Random(2)
for y in range(1,15):
    for x in range(1,15): ic.putpixel((x,y),(*r.choice(v if y<5+(x*7%3>0) else t),255))
M=["1000001","1100011","1010101","1001001","1000001","1000001"]
for y,l in enumerate(M):
    for x,c in enumerate(l):
        if c=='1': ic.putpixel((x+5,y+8),(40,26,20,255))
for y,l in enumerate(M):
    for x,c in enumerate(l):
        if c=='1': ic.putpixel((x+4,y+7),(255,255,255,255))
g=ic.resize((256,256),0); g.save('icono.ico',sizes=[(16,16),(32,32),(48,48),(64,64),(128,128),(256,256)]); g.save('icono.png')
