"""Interior bays in Blender. Coordinates x across facade, y inward, z up. Only game plans, never surveys."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from workshop import *
from references import schools,ids
import studio
studio.OUT=OUT23
plan=ROOT/'Assets/_Toto/Resources/Interiors'
# Deliberately restrict entry to the featured public bay. Unverified upper floors stay closed.
F=4.05
styles=[('Orange','JadeStone','MapleFloor'),('Brick','Palm','Wood'),('Blue','Clay','MapleFloor'),('Sky','Steel','MapleFloor'),('Palm','Glass','Wood'),('Clay','JadeStone','Wood'),('Berry','Gold','MapleFloor')]
names={'school':[['普通教室','智慧课室'],['研讨教室','多媒体室']],
'library':[['借阅书库','静音阅览'],['电子检索','研修阅览']],
'gallery':[['科学展示','成果交流'],['学科展陈','公共休息']],
'lounge':[['公共客厅','阅报角'],['活动空间','共享自习']],
'club':[['校园展览','公共沙龙'],['收藏展厅','开放阅览']],
'dining':[['取餐窗口','用餐大厅'],['风味窗口','二楼餐厅']],
'gym':[['观赛看台','羽球场']]}
def bay(site):
    w,d=site['width'],site['depth'];h=w*.5;kind=site['kind']
    style=site['school'];accent,deep,oak=styles[style]
    if site['variant']%3==2:accent,deep=deep,accent
    if site['id']=='BY_BLDG_CANTEEN_OLD':accent,deep,oak='Clay','Palm','Wood'
    if site['id']=='BY_BLDG_LIBRARY':accent,deep='Orange','Glass'
    gym=kind=='gym';lib=kind=='library';floating=site['edge']<0
    if kind=='lounge':
        accent,deep=[('MapleFloor','JadeStone'),('Sky','Glass'),('Mint','Pine'),('Orange','Brick'),('Bloom','Berry')][(site['variant']+style)%5]
    theme=site.get('theme',site['variant']+style)
    if kind=='school' and 'theme' in site:
        accent,deep=[('Lime','Palm'),('Orange','JadeStone'),('Sky','Glass'),('Gold','Brick'),('Mint','Pine'),('Bloom','Berry')][theme%6]
    atrium=site['id']=='BY_BLDG_LIBRARY'
    sx=-h+1.51;z1=min(9.69,d-1.58);z0=min(3.07,z1-5.42);cw=2.38
    corridor=min(5.57,d-4.68)
    site.update(ascentStart=z0,ascentEnd=z1,corridor=corridor)
    slots=[];fixtures=[];lights=[];doors=[];signs=[];objects=[];vents=[]
    site.update(stair=sx,rooms=[],boxes=slots,lights=lights,doors=doors,signs=signs)
    def hit(x,y,z,a,b,c,pitch=0):
        slots.append(dict(x=round(x,4),y=round(z,4),z=round(y,4),w=round(a,4),h=round(c,4),d=round(b,4),pitch=round(pitch,4)))
    def solid(key,x,y,z,a,b,c,bevel=0,collision=False):
        if min(a,b,c)<=.0001:return
        shell.box(key,(x,y,z),(a,b,c),bevel)
        if collision:hit(x,y,z,a,b,c)
    def prop(key,x,y,z=0,angle=0,box=None):
        item=geometry[key]
        m=decor
        start=len(m.v);rotmat=rot(angle)
        m.v.extend(V((x,y,z))+rotmat@v for v in item.v)
        m.f.extend([[a+start for a in f] for f in item.f]);m.mi.extend(item.mi);m.uv.extend(item.uv);m.smooth.extend(item.smooth)
        if box:
            a,b,c=box
            if abs(sin(angle))>.5:a,b=b,a
            hit(x,y,z+c/2,a,b,c)
    def sign(txt,x,y,z,size=.232,turn=0):
        signs.append(dict(text=txt,x=x,y=z,z=y,size=size,yaw=turn))
    def rail(a,b,z):
        ax,ay=a;bx,by=b;length=hypot(bx-ax,by-ay)
        if length<.1:return
        for i in range(1+math.ceil(length/.92)):
            t=i/math.ceil(length/.92);x=mix(ax,bx,t);y=mix(ay,by,t)
            shell.pipe('Steel',[(x,y,z),(x,y,z+1.12)],.031,6)
        for i in (.19,.62,1.12):shell.pipe(oak if i>1 else 'Chrome',[(ax,ay,z+i),(bx,by,z+i)],.047 if i>1 else .019,8)
        hit((ax+bx)/2,(ay+by)/2,z+1.1,abs(bx-ax)+.11,abs(by-ay)+.11,2.2)
    def lamp(x,y,z):
        lights.append(dict(x=x,y=z-.16,z=y))
        solid('Steel',x,y,z-.045,1.753,.471,.088,.034)
        solid('LEDLight',x,y,z-.099,1.65,.387,.032,.012)
    def portal(x,y,z,size,txt):
        doors.append(dict(x=x,y=z,z=y,width=size))
        for s in [-1,1]:
            solid(deep,x+s*(size/2+.064),y,z+1.34,.128,.33,2.68,.025,True)
            solid(accent,x+s*(size/2+.064),y-.18,z+1.38,.071,.025,2.55)
        solid(deep,x,y,z+2.84,size+.389,.383,.462,.037)
        solid(accent,x,y-.19,z+2.647,size+.226,.039,.043)
        sign(txt,x,y-.204,z+2.874,.211)
    def finish(label,m):
        if not m.f:return
        o=m.finish(label);objects.append(o)
        mesh=o.data
        # Static irradiance + corner/contact occlusion baked into UV channel 2 for the URP shader.
        layer=mesh.uv_layers.new(name='BakedLight')
        sampled=[]
        for p in m.v:
            x,y,z=p
            shade=1
            if label!='Porch':
                floor=F if z>F-.01 and not gym else 0
                shade=.52+.19*max(0,1-abs(y-d)/5)+.115*max(0,1-abs(x)/h)
                shade+=sum(.26/(1+((x-l['x'])**2+(y-l['z'])**2)*.23+(z-l['y'])**2*.095) for l in lights if abs(z-l['y'])<4.3)
                edge=min(h-abs(x),y,d-y)
                shade*=.76+.24*min(1,max(0,edge)*1.5)
                if 0<=z-floor<.27:shade*=.90+.10*min(1,(z-floor)*4)
            sampled.append(min(1.22,shade))
        for f in mesh.polygons:
            light=mesh.materials[f.material_index].name=='LEDLight'
            for li in f.loop_indices:layer.data[li].uv=(sampled[mesh.loops[li].vertex_index],1.0 if light else 0.0)
        mesh.uv_layers.active_index=0
    shell=Mesh();decor=Mesh()
    prop('Crown',0,-.057)
    for i in [-1,1]:
        prop('FernPot',i*2.27,-1.52,0,0,(.58,.58,1.41))
        hit(i*2.764,-1.778,1.45,.43,.43,2.9)
    # Fine paving, a canopy crest and a distinct per-school fret pattern.
    for j in range(6):
        solid('Stone',0,-.28-j*.701,-.075,5.9,.694,.20,0,True)
        for s in (-1,1):solid(deep,1.81*s,-.28-j*.701,.035,.097,.692,.014)
    solid(deep,0,-2.218,3.227,5.338,.192,.669,.089)
    solid(accent,0,-2.32,2.941,4.997,.029,.053)
    sign(site['title'],0,-2.331,3.274,.288)
    for j in (-1,1):
        for i in range(style%4+1):solid(accent,j*(2.308-i*.122),-2.322,3.267,.066,.022,.306-.041*i)
    for s in (-1,1):
        if style==1:
            for j in range(3):
                shell.pipe('Brick',[(s*(1.46+j*.27),-2.327,3.022),(s*(1.585+j*.27),-2.327,3.474),(s*(1.71+j*.27),-2.327,3.022)],.029,6)
        if style in [2,5]:
            for j in range(4):solid(oak,2.49*s,-.455-j*.414,3.781,.826,.195,.108,.039)
        if style in [3,4,6]:
            shell.pipe(accent,[(s*3.05,-1.763,.035),(s*2.754,-1.763,2.421),(s*1.654,-1.763,3.46)],.117,8)
    # shell and trim are authored separately so doors can animate.
    for s in [-1,1]:
        solid('Pearl',s*1.518,-.085,1.393,.812,.27,2.788,.04)
    portal(0,-.114,0,2.25,'公共入口')
    for geo in [decor]:
        n=len(shell.v);shell.v+=geo.v;shell.uv+=geo.uv;shell.mi+=geo.mi;shell.smooth+=geo.smooth;shell.f.extend([[a+n for a in f] for f in geo.f])
    finish('Porch',shell)
    if kind=='foodhall':
        # Original single-level school dining hall, with a continuous service aisle.
        shell=Mesh();decor=Mesh();glass=Mesh()
        site.update(corridor=11.6)
        solid('Wall',0,d*.5,-.092,w,d,.184,0,True)
        solid('Stone',0,d*.5,4.569,w,d,.189,0,True)
        solid('Pearl',0,d-.109,2.25,w,.218,4.5,0,True)
        solid('Pearl',0,.114,3.571,2.25,.228,1.858,0,True)
        for s in [-1,1]:
            solid('Pearl',s*(h+1.125)/2,.114,2.25,h-1.125,.228,4.5,0,True)
            solid('Pearl',s*(h-.09),d*.5,2.25,.18,d,4.5,0,True)
            solid('JadeStone',s*(h-.197),d*.5,.502,.043,d,1.01)
            solid('Orange',s*1.27,d*.5,.014,.078,d-.4,.023)
            prop('Cafeteria',s*1.844,d-1.151,0,0,(3.28,1.06,2.57))
            sign('本地风味' if s<0 else '当季小炒',s*1.844,d-1.704,3.037,.255)
            for j in range(3):prop('Dining',s*2.91,4.26+j*2.894,0,0,(2,1.911,.89))
            for j in range(5):
                yy=2.11+j*2.84
                solid('Bark',s*(h-.224),yy,2.241,.107,2.34,2.336)
                solid('Sky',s*(h-.291),yy,2.241,.04,2.21,2.21)
                glass.box('Ice',(s*(h-.324),yy,2.241),(.021,2.16,2.16))
                solid('Pearl',s*(h-.37),yy,2.241,.105,.061,2.24)
                solid('MapleFloor',s*(h-.37),yy,2.864,.105,2.2,.114)
            for j in range(6):lamp(s*2.84,1.679+2.849*j,4.402)
            prop('FernPot',s*3.191,.909,0,0,(.78,.78,1.57))
        prop('Return',4.892,13.18,0,-pi/2,(1.901,.788,1.12))
        sign('餐具回收',4.389,13.18,1.624,.175,-90)
        for j in range(5):
            y=2.866+2.84*j
            solid('MapleFloor',0,y,4.271,w-.42,.166,.309)
            for x in [-1.031,0,1.031]:
                shell.pipe('Steel',[(x,y,4.16),(x,y,3.33)],.016)
                shell.loft('Clay',[(3.251,.242,.242,x,y),(3.287,.25,.25,x,y),(3.472,.074,.074,x,y)],18)
                shell.bulb('LEDLight',(x,y,3.243),(.19,.19,.059),14,6)
        site['rooms']=[dict(label=name,x=0,z=y,floor=1) for name,y in [('就餐区',7.18),('取餐与回收',13.81)]]
        finish('Floor0',shell);finish('Detail0',decor);finish('Glazing0',glass)
        return objects
    if kind=='promenade':
        # A narrow vaulted public gallery. Keep the centreline continuous for both zones.
        porcelain=site['id']=='HZ_BUILDING_CERAMICS'
        shell=Mesh();decor=Mesh();glass=Mesh()
        site.update(corridor=d*.525)
        accent,deep=('Mint','JadeStone') if porcelain else ('Clay','Brick')
        solid('Stone',0,d/2,-.091,w,d,.182,0,True)
        solid('Wall',0,d/2,5.08,w,d,.18,0,True)
        solid('Pearl',0,d-.105,2.5,w,.21,5,0,True)
        solid('Pearl',0,.105,3.826,2.25,.21,2.348,0,True)
        for s in (-1,1):
            solid('Pearl',s*(h+1.125)/2,.105,2.5,h-1.125,.21,5,0,True)
            solid('Wall',s*(h-.086),d/2,2.5,.172,d,5,0,True)
            solid(deep,s*(h-.196),d/2,.46,.058,d-.41,.92)
            solid(oak,s*(h-.227),d/2,.93,.105,d-.41,.083)
            solid(accent,s*1.18,d/2,.007,.124,d-.42,.014)
            for j in range(6):
                y=1.76+(d-3.52)*j/5
                xx=s*(h-.214)
                solid('Bark',xx,y,2.11,.09,2.13,2.05)
                glass.box('Ice',(xx-s*.057,y,2.11),(.038,1.986,1.908))
                solid('Sky',xx-s*.046,y,2.11,.019,1.983,1.904)
                for k in range(5):solid(oak,xx-s*.097,y+(k-2)*.491,2.11,.061,.047,1.93)
                for k in (-1,1):solid(oak,xx-s*.097,y,2.11+k*.679,.073,1.99,.044)
        for j in range(7):
            y=.394+(d-.788)*j/6
            for t in [-1,1]:
                solid(deep,t*(h-.316),y,1.706,.24,.243,3.41,.029)
                solid('Gold',t*(h-.316),y,3.314,.348,.351,.104,.023)
            shell.pipe(oak,[((h-.316)*cos(pi*k/32),y,3.389+1.401*sin(pi*k/32)) for k in range(33)],.129,9)
            if j in [1,3,5]:
                shell.pipe('Steel',[(0,y,4.77),(0,y,3.76)],.022,6)
                shell.loft('LEDLight',[(3.366,.231,.231,0,y),(3.434,.323,.323,0,y),(3.641,.323,.323,0,y),(3.825,.088,.088,0,y)],20)
                lights.append(dict(x=0,y=3.44,z=y))
            for s in [-1,1]:
                if j in (0,6):continue
                x=s*(h-1.077)
                if porcelain:
                    prop('Celadon' if (j+(s>0))%2 else 'ClayJar',x,y,0,s*pi/2,(1.02,1.02,1.85))
                elif j%2:
                    prop('Sofa',x,y,0,-s*pi/2,(2.35,.96,1.04))
                else:
                    prop('TeaSet',x,y,0,0,(1.171,1.171,.87))
            solid('Wood',0,y,.006,w-.414,.035,.012)
        for s in [-1,1]:prop('FernPot',s*(h-.947),d-1.37,0,0,(.74,.74,1.47))
        solid(deep,0,d-.302,2.376,4.16,.22,2.96,.08)
        solid('Gold',0,d-.434,2.376,3.95,.048,2.756,.04)
        solid('Pearl',0,d-.471,2.376,3.86,.051,2.66,.04)
        for j in range(7):
            x=(j-3)*.463
            shell.bulb(['JadeStone','Sky','Mint'][j%3],(x,d-.526,2.188),(.213,.048,.341+.196*(1+cos(j*1.25))),16,10)
        sign('釉色    /    器物' if porcelain else '雅集    /    茶叙',0,d-.538,3.361,.242)
        roomnames=['青瓷展区','陶器展区'] if porcelain else ['会客前厅','品茶休息区']
        site['rooms']=[dict(label=name,x=0,z=d*t,floor=1) for name,t in zip(roomnames,(.31,.762))]
        finish('Floor0',shell);finish('Detail0',decor);finish('Glazing0',glass)
        return objects
    if kind=='theatre':
        # Narrow throat fits a short segment of the rounded exterior, opening onto a wider fan of seating.
        shell=Mesh();decor=Mesh();glass=Mesh()
        site.update(corridor=4.33)
        solid('Stone',0,2.17,-.093,3.4,4.34,.186,0,True)
        solid('Wood',0,(d+4.33)/2,-.093,w,d-4.33,.186,0,True)
        solid('Pearl',0,2.17,3.564,3.4,4.34,.18,0,True)
        solid('Steel',0,(d+4.33)/2,7.51,w,d-4.33,.18,0,True)
        solid('Wall',0,.11,3.053,2.26,.21,.758,0,True)
        for side in (-1,1):
            solid('Pearl',side*1.63,2.17,1.79,.14,4.34,3.58,0,True)
            solid('Brick',side*1.375,.105,1.79,.5,.21,3.58,0,True)
            solid('Wall',side*(h+1.56)/2,4.429,3.71,h-1.56,.2,7.42,0,True)
            solid('Pearl',side*(h-.1),(d+4.33)/2,3.71,.2,d-4.33,7.42,0,True)
            solid('Gold',side*1.53,2.17,1.17,.09,4.34,.067)
            solid('Steel',side*1.53,2.17,2.04,.07,1.04,1.48)
            glass.box('Ice',(side*1.49,2.17,2.04),(.02,1,1.44))
            for j in range(int((d-4.5)/.565)):
                y=4.6+j*.565
                solid(deep,side*(h-.226),y,3.22,.092,.388,5.55,.034)
                if j%4==0:solid('LEDLight',side*(h-.277),y,3.858,.045,.11,2.13)
            for j in range(9):
                x=side*(w*.23+j*.293)
                shell.loft('CrimsonVelvet',[(.48,.27,.322,x,d-2.29),(3,.18,.285,x,d-2.51),(6.6,.29,.38,x,d-2.43)],14)
            for row in range(int((d-10.65)/1.242)):
                for col in range(int((h-2.52)/.875)):
                    xx=1.522+.875*col;yy=6.39+1.242*row+.76*(xx/h)**2
                    prop('Seat',side*xx,yy,.001,side*.216*(xx/h),(.73,.561,.9))
        solid('Pearl',0,4.429,5.444,3.12,.2,3.95,0,True)
        solid('Brick',0,d-.09,3.71,w,.18,7.42,0,True)
        solid('MapleFloor',0,d-2.24,.326,w-.425,4.015,.65,.06,True)
        for j in range(3):solid('Gold',0,d-5.14+j*.354,.108*(j+1),3.831,.356,.216*(j+1),.025,True)
        solid('Steel',0,d-1.72,3.516,w*.532,.23,3.685,.092)
        solid('Glass',0,d-1.851,3.516,w*.51,.061,3.415)
        sign('T O T O     /     '+('白云之夜' if style==0 else '青春剧场'),0,d-1.897,3.57,.501)
        prop('Lecture',-w*.177,d-3.41,.654,0,(1.4,.681,1.137))
        lamp(0,2.27,3.41)
        for j in range(4):
            y=6+(d-9)*j/3
            shell.pipe('Gold',[(h*.948*cos(pi*k/24),y,5.89+1.398*sin(pi*k/24)) for k in range(25)],.127,8)
            for x in (-h*.5,0,h*.5):lamp(x,y,6.84)
        site['rooms']=[dict(label='观众席',x=0,z=d*.45,floor=1),dict(label='舞台',x=0,z=d-3,floor=1)]
        finish('Floor0',shell);finish('Detail0',decor);finish('Glazing0',glass)
        return objects
    for level in range(site['floors']):
        shell=Mesh();decor=Mesh();glass=Mesh()
        z=level*F;ceiling=z+(7.83 if gym else F)
        floorcol='Wall' if kind in ('dining','club') else 'Stone'
        def slab(x1,x2,y1,y2,zz,colour=floorcol):
            solid(colour,(x1+x2)/2,(y1+y2)/2,zz-.093,x2-x1,y2-y1,.186,0,True)
        if level==0:slab(-h,h,0,d,z)
        else:
            # Continuous upper landing with true void over the stair and library atrium.
            slab(-h,sx+cw/2,0,z0,z);slab(-h,sx+cw/2,z1,d,z)
            left=sx+cw/2
            if atrium:
                slab(left,-2.551,0,d,z);slab(2.551,h,0,d,z)
                slab(-2.551,2.551,0,2.153,z);slab(-2.551,2.551,5.28,d,z)
                for a,b in [((-2.55,2.16),(-2.55,5.27)),((2.55,2.16),(2.55,5.27)),((-2.55,2.16),(2.55,2.16)),((-2.55,5.27),(2.55,5.27))]:rail(a,b,z)
                # School photo BY07 shows pale galleries, fine horizontal bands and a warm rounded central feature.
                for t in (-1,1):
                    for j,key in enumerate(['Pearl','Steel','MapleFloor','Cloud']):
                        solid(key,t*2.59,3.71,z-.081-j*.077,.17,3.141,.075)
                    for j in range(4):
                        solid('Pearl',t*2.55,3.71,z+.28+.209*j,.039,3.1,.042)
                for j,key in enumerate(['Pearl','Glass','MapleFloor','Cloud']):
                    solid(key,0,2.16,z-.074-j*.081,5.18,.091,.078)
                shell.loft('MapleFloor',[(6.68,.17,.12,0,3.68),(6.797,.79,.53,0,3.68),(7.19,1.5,.94,0,3.68),(7.69,1.695,1.22,0,3.68)],48)
                for j in range(32):
                    t=pi*j/16
                    shell.pipe('Gold',[(1.68*cos(t),3.68+1.18*sin(t),7.61),(1.82*cos(t),3.68+1.33*sin(t),8.028)],.044,6)
                shell.pipe('LEDLight',[(1.69*cos(j*pi/24),3.68+1.22*sin(j*pi/24),7.708) for j in range(48)],.05,8,True)
            else:slab(left,h,0,d,z)
            rail((sx+cw/2,z0),(sx+cw/2,z1-.22),z)
            rail((-h+.09,z0),(sx+cw/2,z0),z)
        if level==site['floors']-1:slab(-h-.22,h+.22,-.19,d+.19,ceiling+.185,'Pearl')
        for side in [-1,1]:
            solid('Pearl',side*(h-.09),d/2,(z+ceiling)/2,.18,d,ceiling-z,0,True)
            solid(deep,side*(h-.199),d/2,z+.133,.049,d,.266)
            solid(oak,side*(h-.216),d/2,z+.996,.066,d,.108)
        solid('Pearl',0,d-.11,(z+ceiling)/2,w,.22,ceiling-z,0,True)
        if level==0:
            for s in [-1,1]:
                solid('Pearl',s*(h+1.125)/2,.111,(z+ceiling)/2,h-1.125,.222,ceiling-z,0,True)
            solid('Pearl',0,.108,(ceiling+2.661)/2,2.25,.21,ceiling-2.661,0,True)
        else:solid('Pearl',0,.112,z+F/2,w,.224,F,0,True)
        # Deep sills, split transoms, inset glass, blinds and pilasters.
        for y,side in [(.246,1),(d-.247,-1)]:
            count=int(w/3.5)
            for j in range(count):
                x=w*((j+.5)/count-.5)
                if y<1 and (abs(x)<3.18 or x<-h+2.95):continue
                bw=w/count-.533
                solid(deep,x,y,z+2.157,bw,.149,2.505)
                solid('Sky',x,y+side*.08,z+2.168,bw-.162,.037,2.27)
                glass.box('Ice',(x,y+side*.114,z+2.166),(bw-.191,.021,2.281))
                solid('Pearl',x,y+side*.152,z+2.825,bw,.108,.078)
                solid('Cloud',x,y+side*.137,z+2.157,.089,.101,2.402)
                solid(oak,x,y+side*.176,z+.91,bw+.17,.363,.102,.02)
                for k in range(3):solid(accent,x,y+side*.19,z+3.28-k*.119,bw,.18,.051)
                if floating:
                    solid('Glass',x,y-side*.28,z+2.114,bw,.17,2.38)
                    solid(accent,x,y-side*.4,z+3.37,bw+.33,.42,.155)
        for s in [-1,1]:
            solid(accent,s*(h-.237),d/2,z+3.281,.136,d,.422)
        if not gym:
            # Lobby with an open central aisle on both floors.
            for s in (-1,1):
                if level and atrium:continue
                solid(deep,1.86*s,2.532,z+.012,.087,4.90,.019)
                solid(accent,1.68*s,2.532,z+.013,.132,4.90,.019)
            for j in range(1,int(d/1.66)):
                y=j*1.66
                if level and y<5.32 and atrium:continue
                if level and z0<y<z1:continue
                solid('Concrete',0,y,z+.004,w-.42,.018,.008)
            for x in range(-int(h)+2,int(h),4):
                for y in range(2,int(d),4):
                    if (x<-h+3.58 and y<10) or atrium and abs(x)<3 and y<6:continue
                    lamp(x,y,ceiling-(.235 if level==0 else .02))
            for j in range(1,int(d/2)):
                y=j*2
                if level==0 and (3<=y<=10):continue
                solid('Cloud',0,y,ceiling-(.299 if level==0 else .121),w-.34,.133,.205)
        if not level and not gym:
            n=23;rise=F/n;run=(z1-z0)/n
            for j in range(n):
                y=z0+(j+.5)*run
                solid(oak,sx,y,(j+.5)*rise,cw,run+.005,rise+.01)
                solid(accent,sx,y-run/2+.017,(j+1)*rise+.006,cw,.037,.016)
            length=hypot(F,z1-z0)
            hit(sx,(z0+z1)/2,F*.5-.088,cw,length+.087,.15,-math.degrees(math.atan2(F,z1-z0)))
            for s in [-1,1]:
                x=sx+s*(cw/2-.07)
                for j in range(0,n+1,2):
                    y=z0+j*run
                    shell.pipe('Steel',[(x,y,j*rise),(x,y,j*rise+1.072)],.033,6)
                for dist in [.42,1.07]:shell.pipe(oak,[(x,z0,dist),(x,z1,F+dist)],.052,8)
                # Pull the inclined collider ends flush with the vertical posts at both landings.
                hit(x,(z1+z0)/2,F/2+.746,.092,length-1.42*F/(z1-z0),1.42,-math.degrees(math.atan2(F,z1-z0)))
            solid(deep,sx+cw/2+.017,(z1+z0)/2,F/2,.154,z1-z0,F,0,True)
            solid(deep,sx,z1-.10,(F-.42)/2,cw,.193,F-.42,0,True)
            sign('2F  ↑',sx,z0-.06,3.383,.303)
        if not gym:
            # Public corridor is separated from the two rooms by paired pocket doors.
            # Landing can be reached from the upper hall along the left return passage.
            roomLeft=-h+4.59;roomRight=h-.23;mid=[1.966,2.55,1.31,2.78,1.21,2.25,1.56][style] if w>=22 else 1.966
            site['divider']=mid
            for idx,(a,b) in enumerate([(roomLeft,mid),(mid,roomRight)]):
                rx=(a+b)/2;rw=b-a; label=names[kind][level][idx]
                if kind=='lounge' and level and not idx:label='棋艺交流'
                if site['school']==6 and kind=='school' and level==1 and idx==1:label='多媒体报告厅'
                site['rooms'].append(dict(label=label,x=rx,z=corridor+1.59,floor=level+1))
                portal(rx,corridor,z,1.733,label)
                for s in (-1,1):
                    sw=rw*.5-.8665
                    xx=rx+s*(.8665+sw*.5)
                    solid('Pearl',xx,corridor,z+1.966,sw,.194,3.932,0,True)
                    solid(oak,xx,corridor-.112,z+.52,sw,.041,1.04)
                    solid(deep,xx,corridor-.121,z+1.903,sw-.25,.078,1.321)
                    solid('Sky',xx,corridor-.168,z+1.903,sw-.368,.03,1.18)
                    for q in range(1,int(sw/1.1)+1):
                        solid('Cloud',xx-sw/2+q*sw/(1+int(sw/1.1)),corridor-.197,z+1.882,.064,.072,1.23)
                solid('Pearl',rx,corridor,z+3.27,1.734,.196,1.291,0,True)
                solid('Pearl',a,(d+corridor)/2,z+1.939,.166,d-corridor,3.879,0,True)
                solid(deep,a+.089,(d+corridor)/2,z+.118,.05,d-corridor,.236)
                rdepth=d-corridor
                if kind=='school':
                    solid('Steel',rx,d-.626,z+2.04,rw*.756,.147,1.79,.06)
                    solid('Palm' if idx==0 else 'Glass',rx,d-.711,z+2.04,rw*.724,.061,1.65)
                    solid('Chrome',rx,d-.783,z+1.148,rw*.758,.202,.083)
                    if not idx:
                        lesson=['L E A F','O R A N G E','O R B I T','F L I G H T','G R O W','R A I N'][theme%6]
                        sign(lesson+'   /   0'+str(level+1),rx,d-.779,z+2.527,.186)
                        # Chalk diagram with orbital ellipses or a branch with paired leaflets.
                        if theme%3==2:
                            for r in (.421,.736,1.085):
                                shell.pipe('Cloud',[(rx+r*cos(t*pi/20),d-.761,z+1.927+.334*r*sin(t*pi/20)) for t in range(40)],.008,5,True)
                            for t in range(4):
                                shell.bulb('Gold' if t==0 else 'Cloud',(rx+.31*t*cos(2.21*t),d-.773,z+1.927+.103*t*sin(2.21*t)),(.069,.012,.067),9,5)
                        else:
                            for s in (-1,1):
                                shell.pipe('Cloud',[(rx,d-.77,z+1.491),(rx+s*.464,d-.77,z+1.882),(rx+s*.873,d-.77,z+2.221)],.013,6)
                                for j in range(3):
                                    x=rx+s*(.123+j*.241);zz=z+1.621+.21*j
                                    shell.pipe('Mint',[(x+s*.161*(1+cos(t*pi/10)),d-.763,zz+.089*sin(t*pi/10)) for t in range(20)],.012,5,True)
                                    if theme%3==1:shell.bulb('Orange',(x,d-.786,zz-.108),(.072,.023,.072),9,6)
                    else:
                        prop('Projector',rx,d-3.011,ceiling-(.199 if not level else .04))
                        for s in (-1,1):
                            xx=rx+rw*.424*s
                            solid('Rubber',xx,d-.698,z+2.51,.257,.179,.591,.026)
                            for j in range(2):shell.pipe('Chrome',[(xx+.079*cos(t*pi/10),d-.794,z+2.383+j*.257+.079*sin(t*pi/10)) for t in range(20)],.01,5,True)
                        solid('Sky',rx,d-.755,z+2.023,rw*.67,.018,1.41)
                        sign('T O T O   /   '+('智慧课室' if not level else '多媒体室'),rx,d-.781,z+2.423,.141)
                        for j in range(7):
                            bar=.158+.293*(.5+.5*sin(j*1.61+theme))
                            solid(['Cloud','Mint','Gold'][j%3],rx+(j-3)*rw*.069,d-.769,z+1.576+bar/2,rw*.041,.011,bar)
                        solid('Glass',rx-1.28,corridor-.131,z+1.683,.516,.089,.738,.031)
                        for j in range(4):solid('Pearl',rx-1.28,corridor-.182,z+1.868-j*.112,.377-.041*j,.01,.041)
                    prop('Lecture',rx,d-1.61,z,0,(1.4,.681,1.137))
                    spacing=[1.581,1.726,1.655,1.7,1.6,1.775,1.846][style]
                    for j in range(max(1,int((rdepth-4.087)/spacing))):
                        for n in range(int((rw/2-.81)/1.125)):
                            for side in [-1,1]:
                                prop('Pupil',rx+side*(1.173+n*1.125),corridor+2.04+j*spacing,z,0,(.929,1.292,.846))
                elif kind=='library' and not idx:
                    for j in range(max(1,int((rdepth-1.48)/2.374))):
                        for s in (-1,1):
                            for i in range(max(1,int((rw*.5-.971)/2.105))):
                                xx=rx+s*(1.735+i*2.105)
                                if abs(xx-rx)+1.022<rw/2:prop('Stack',xx,corridor+1.836+j*2.374,z,0,(2.01,.58,2.18))
                    if level:prop('Kiosk',rx,d-1.53,z,0,(.937,.71,1.7))
                    else:prop('Librarian',rx,d-1.71,z,0,(3.174,1.391,1.22))
                elif kind=='dining':
                    if not idx:
                        for j in range(max(1,int((rw-1)/3.44))):
                            prop('Cafeteria',a+2.111+j*3.44,d-1.044,z,0,(3.288,1.082,1.188))
                        prop('Return',a+.862,corridor+1.573,z,pi/2,(1.901,.788,1.12))
                    for j in range(max(1,int((rdepth-(3.82 if not idx else 1.722))/3.243))):
                        for s in (-1,1):
                            for i in range(int((rw/2-.824)/2.824)):prop('Dining',rx+s*(1.936+i*2.824),corridor+2.305+j*3.243,z,0,(2,1.887,.901))
                elif (kind in ['gallery','club'] and not idx):
                    for j in range(int((rdepth-1.42)/2.88)):
                        for s in [-1,1]:prop('Exhibit',rx+s*rw*.267,corridor+2.16+j*2.88,z,0,(1.106,1.106,1.947))
                    if kind=='gallery':
                        solid(deep,rx,d-.631,z+1.314,2.611,.25,2.64,0,True)
                        sign('教学实验室  ·  展示外观',rx,d-.77,z+1.846,.141)
                elif kind=='lounge' and not idx and level:
                    for j in range(max(1,int((rdepth-3.96)/2.419)+1)):
                        for s in ([-1,1] if rw>8 else [0]):
                            prop('GoTable',rx+s*rw*.235,corridor+min(3.2,rdepth-1.14)+j*2.419,z,0,(2.471,.968,1.034))
                elif kind=='lounge' and not idx or kind=='gallery':
                    for j in range(max(1,int((rdepth-1.1)/3.22))):
                        for s in (-1,1):prop('Sofa',rx+s*(rw/2-.818),corridor+2.341+j*3.22,z,s*pi/2,(2.31,.946,1.0))
                else:
                    for j in range(max(1,int((rdepth-1.85)/3.527))):
                        if rw>8.31:
                            for s in [-1,1]:prop('Study',rx+s*2.35,corridor+2.478+j*3.527,z,0,(2.875,2.022,1.29))
                        else:prop('Study',rx,corridor+min(3.41,rdepth-1.413)+j*3.527,z,0,(2.87,2.018,1.29))
            prop('FernPot',h-.861,corridor-.866,z,0,(.71,.71,1.65))
            prop('Sofa',h-2.048,1.148,z,pi,(2.325,.921,.972))
            if kind=='library' and not level:prop('Kiosk',h-4.183,1.139,z,pi,(.96,.683,1.7))
            if atrium:
                # Stepped timber display and a four-sided finding aid. All dimensions are game design.
                for j in range(3):
                    solid('Wood',0,5.229+j*.077,z+.515+j*.932,4.81,.156,.95)
                    for idx in range(11):solid('MapleFloor',(idx-5)*.423,5.11+j*.077,z+.502+j*.932,.044,.183,.914)
                    for k in range(2):solid('MapleFloor',0,5.11+j*.077,z+.387+k*.46+j*.932,4.71,.182,.041)
                    # Alternating open bays and book groups, with foil bands on the spines.
                    for row in range(2):
                        for cell in range(10):
                            seed=37*level+17*j+13*row+cell
                            if seed%5==0 or (j==2 and row==0 and 0<cell<9):continue
                            for spine in range(2+seed%3):
                                px=(cell-4.5)*.423-.127+spine*.083
                                py=5.066+j*.077
                                pz=z+.408+row*.46+j*.932
                                bh=.224+.028*((seed+3*spine)%6)
                                color=['Palm','Brick','Glass','Mint','Pearl','Sky','Orange','JadeStone'][(seed+spine*3)%8]
                                solid(color,px,py,pz+bh/2,.076,.168,bh)
                                solid('Gold',px,py-.085,pz+.066,.065,.007,.019)
                solid('Glass',0,5.192,z+2.119,3.34,.237,.514,.055)
                sign('白云书廊    /    '+str(level+1)+' F',0,5.059,z+2.12,.214)
                if not level:
                    xx=5.27
                    shell.loft('Wall',[(.01,.591,.591,xx,1.189),(.119,.609,.609,xx,1.189),(3.752,.49,.49,xx,1.189)],32,.41)
                    hit(xx,1.189,1.777,1.171,1.171,3.55)
                    for j in range(4):
                        angle=j*pi*.5
                        shell.at((xx,1.189,0),angle)
                        solid('Steel',0,-.553,1.724,.885,.079,1.667,.039)
                        solid('Sky',0,-.598,1.724,.798,.027,1.52)
                        for k in range(4):solid('Pearl',-.039,-.617,2.22-k*.204,.547-k*.065,.028,.068)
                        solid('Orange',0,-.62,1.266,.491,.026,.141,.027)
                        shell.at()
            if kind=='lounge':
                motif=site['variant']%4
                for j in range(7):
                    x=-1.59+j*.53
                    solid(accent,x,.311,z+1.926+.142*sin(j+motif),.44,.072,.788+.38*cos(j+motif),.023)
                if w>18:prop('FernPot',-3.699,1.117,z,0,(.66,.66,1.38))
            if kind=='school':
                if d<11.2:
                    solid(deep,-h+4.474,corridor+1.49,z+1.33,.108,1.836,2.66,0,True)
                    sign('卫生间  ·  入口',-h+4.403,corridor+1.49,z+1.92,.16,90)
                else:
                    solid(deep,-h+3.655,d-.616,z+1.33,1.851,.22,2.66,0,True)
                    sign('卫生间  ·  入口',-h+3.655,d-.746,z+1.92,.16)
        else:
            # Competition floor with singles & doubles markings, arched trusses, stands and rest areas.
            cy=d/2+.65
            multi=site['id']=='PNCS_BUILDING_TBD_03'
            stand=10.61 if multi else h
            solid('MapleFloor',0,cy,.012,w-.71,d-1.885,.024)
            solid('CourtGreen',0,cy,.031,7.28,14.824,.021)
            for x in [-3.05,-2.59,2.59,3.05]:solid('Pearl',x,cy,.052,.045,13.4,.015)
            for y in [-6.7,-5.94,-1.98,1.98,5.94,6.7]:solid('Pearl',0,cy+y,.052,6.10,.045,.015)
            for s in [-1,1]:
                solid('Pearl',0,cy+s*4.34,.052,.046,4.72,.015)
                shell.pipe('Blue',[(s*3.05,cy,.044),(s*3.05,cy,1.58)],.056,8)
            for j in range(8):solid('Steel',0,cy,.798+j*.102,6.1,.013,.012)
            for j in range(51):solid('Steel',-3+j*.12,cy,1.155,.01,.018,.747)
            solid('Pearl',0,cy,1.577,6.21,.039,.082)
            hit(0,cy,.8,6.28,.12,1.6)
            for i in range(5):
                yy=2.018+i*(d-4)/4
                shell.pipe('Steel',[(-h+.208,yy,5.6),(-h*.57,yy,7.09),(0,yy,7.592),(h*.57,yy,7.09),(h-.208,yy,5.6)],.132,8)
                for xx in [-h*.6,0,h*.6]:lamp(xx,yy,6.565)
            for s in (-1,1):
                for j in range(3):
                    xx=s*(stand-2.481+j*.815)
                    solid(deep,xx,cy,(j+1)*.181,.826,13.84,(j+1)*.362,0,True)
                    for n in range(16):prop('Seat',xx,cy-6+n*.803,(j+1)*.362,s*pi/2)
                hit(s*(stand-1.61),cy,1.116,2.547,13.83,2.25)
                prop('Sofa',s*5,1.163,0,pi,(2.365,.957,1.02))
            if site['id']=='HZ_BUILDING_GYM':
                prop('Hoop',0,d-.751,0,0,(.48,.48,3.53))
                for s in (-1,1):
                    solid('Gold',s*2.41,d-3.771,.061,.06,5.778,.013)
                    solid('Gold',s*4.58,d-2.164,.061,.06,2.48,.013)
                solid('Gold',0,d-6.623,.061,4.88,.06,.013)
                shell.pipe('Gold',[(1.764*cos(j*pi/24),d-6.623-1.764*sin(j*pi/24),.068) for j in range(25)],.028,6)
                shell.pipe('Gold',[(4.58*cos(j*pi/32),d-3.401-4.58*sin(j*pi/32),.068) for j in range(33)],.029,6)
            solid(deep,-stand+3,d-.635,1.404,3.324,.161,2.798,0,True)
            sign('更衣区  ·  公共前厅',-stand+3,d-.737,2,.2)
            site['rooms']=[dict(label='羽球场',x=0,z=cy-3.1,floor=1),dict(label='看台',x=stand-3.813,z=cy,floor=1)]
            if multi:
                # The public sources identify a shared sports / assembly / dining building.
                # The two wings, door positions, loft and stage are designed for the game.
                site['corridor']=5.1
                for s in (-1,1):
                    xx=s*16.83
                    title='风味餐厅' if s<0 else '活动礼堂'
                    portal(xx,5.1,0,2.112,title)
                    solid('Pearl',s*10.801,16.99,3.881,.236,23.981,7.762,0,True)
                    solid('Pearl',xx,5.1,5.234,2.12,.225,5.19,0,True)
                    for a,b in [(10.82,15.774),(17.886,22.831)]:
                        solid('Wall',s*(a+b)/2,5.1,3.88,b-a,.225,7.76,0,True)
                        solid('Brick',s*(a+b)/2,4.954,1.471,b-a,.093,2.942)
                        for k in range(7):
                            solid('MapleFloor',s*(a+.37+k*.657),4.874,1.438,.127,.137,2.642)
                    solid('JadeStone',xx,4.931,3.997,11.953,.161,1.389)
                    sign(('01   /   餐 厅' if s<0 else '03   /   礼 堂'),xx,4.802,3.964,.416)
                    solid('Wood',xx,17.091,.056,11.738,23.402,.08,0,True)
                    solid('Pearl',xx,17.088,5.467,11.78,23.481,.213,0,True)
                    for j in range(6):
                        for x in [-3.34,0,3.34]:lamp(xx+x,7.4+3.642*j,5.31)
                    for a in [-1,1]:
                        prop('FernPot',xx+a*1.86,4.287,0,0,(.664,.664,1.37))
                        if s<0:
                            prop('Cafeteria',xx+a*1.85,27.547,.098,0,(3.296,1.055,2.54))
                            for j in range(5):prop('Dining',xx+a*2.84,9.24+3.141*j,.096,0,(2,1.91,.89))
                        else:
                            for j in range(9):
                                for k in range(4):prop('Seat',xx+a*(1.364+.955*k),9.136+j*1.421,.096,-a*.126,(.635,.574,.916))
                    if s<0:
                        prop('Return',xx-4.59,24.229,.096,pi/2,(1.91,.78,1.11))
                        sign('餐具回收',xx-4.13,24.229,1.546,.19,90)
                    else:
                        solid('MapleFloor',xx,26.606,.432,11.658,4.239,.681,.041,True)
                        for k in range(3):solid('Gold',xx,23.61+k*.353,.204+.114*k,3.91,.364,.223*(k+1),.017,True)
                        solid('Glass',xx,28.443,2.873,8.33,.119,3.418,.06)
                        sign('青 春 剧 场',xx,28.342,2.941,.437)
                        prop('Lecture',xx+2.76,25.678,.773,0,(1.414,.68,1.11))
                        for a in [-1,1]:
                            for k in range(6):
                                x=xx+a*(4.03+.217*k)
                                shell.loft('CrimsonVelvet',[(.774,.166,.225,x,27.996),(3.452,.164,.134,x,28.146),(5.32,.241,.217,x,28.011)],12)
                    site['rooms'].append(dict(label=title,x=xx,z=8.02,floor=1))
        finish('Floor'+str(level),shell);finish('Detail'+str(level),decor);finish('Glazing'+str(level),glass)
    return objects
def generate(stage):
    key=ids[stage]
    file=plan/(key+'.json')
    data=json.loads(file.read_text(encoding='utf8'))
    for i,s in enumerate(data['sites']):
        objects=bay(s)
        original=[o.data for o in objects]
        for o in objects:o.data=o.data.copy()
        export(s['id'],objects)
        for o,src in zip(objects,original):
            tmp=o.data;o.data=src;bpy.data.meshes.remove(tmp)
        for o in objects:
            o.location=(i%3*42,i//3*36,0)
            o.name=s['id']+'_'+o.name
            o.data.name=o.name
        print('BAY',s['id'],len(s['boxes']),len(s['lights']),sum(len(o.data.vertices) for o in objects))
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC23/(schools[stage]+'.blend')),compress=True)
    file.write_text(json.dumps(data,ensure_ascii=False,separators=(',',':')),encoding='utf8')
if __name__=='__main__':
    from math import hypot
    generate(int(sys.argv[-1]))
