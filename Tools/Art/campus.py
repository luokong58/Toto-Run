"""Haizhu building kit. Footprints retained verbatim. Only photographic elevations are detailed."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from studio import *
data=json.loads((ROOT/'Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json').read_text(encoding='utf8'))
library=[]
def place(name,m,center):
    ob=m.finish(name)
    ob.location=(*center,0)
    library.append(ob)
def mass(m,poly,bottom,top,wall):
    rings=[[m.vert((x,y,z)) for x,y in poly] for z in [bottom,top]]
    m.skin(wall,rings,False)
def elevation(m,width,h,level,kind):
    # Local exterior at negative Y, fitted between consecutive survey corners.
    floors=8 if kind=='admin' else max(2,round(h/3.65))
    span=h/floors
    bays=max(1,round(width/3.37))
    pitch=width/bays
    m.box('Stone',(0,-.12,h-.1),(width+.22,.42,.38))
    if level==2 or width<2.2:return
    for f in range(floors):
        z=f*span
        if kind=='teaching' and f==0:
            for i in range(bays):m.box('Stone',(-width/2+(i+.5)*pitch,.29,z+span/2),(.5,.65,span))
            continue
        if level==1:
            m.box('Glass',(0,-.032,z+span*.55),(width*.89,.081,span*.47))
            continue
        m.box('Cloud',(0,-.205,z+.12),(width+.08,.46,.18))
        for i in range(bays):
            x=-width/2+(i+.5)*pitch
            w=pitch*.76
            m.box('Stone',(x,-.067,z+span*.55),(w+.16,.17,span*.56))
            m.box('Glass' if (i+f*3)%7 else 'Sky',(x,-.17,z+span*.55),(w,.09,span*.5))
            m.box('Cloud',(x,-.245,z+span*.68),(w,.078,.08))
            for j in (-1,0,1):m.box('Pearl',(x+j*w*.32,-.229,z+span*.55),(.062,.085,span*.5))
            m.box('Wall',(x,-.22,z+span*.28),(w+.26,.54,.13))
            m.box('Wall',(x-pitch*.49,-.16,z+span*.5),(.18,.39,span))
            if f>0 and i%2==0 and kind=='admin':
                m.box('Concrete',(x+w*.44,-.4,z+span*.31),(.64,.39,.51))
                m.box('Slate',(x+w*.44,-.603,z+span*.31),(.38,.026,.31))
                for j in (-1,0,1):m.box('Stone',(x+w*.44,-.63,z+span*.31+.072*j),(.38,.022,.022))
def historic(m,w,h,level,kind,front):
    if w<2.85:return
    memorial=kind=='MEMORIAL_HALL'
    library=kind=='LIBRARY'
    floors=2 if memorial else 6
    span=h/floors
    bays=max(1,round(w/(4.2 if memorial else 3.9)))
    width=w/bays
    m.box('Steel' if memorial else 'Pearl',(0,-.25,h-.14),(w+.07,.76,.32))
    if level<2:
        for f in range(floors):
            z=span*(f+.53)
            if library and front and f<=1:continue
            if level==1 and not memorial:
                m.box('Glass',(0,-.06,z),(w*.92,.14,span*.43))
                continue
            for j in range(bays):
                x=width*(j+.5)-w/2
                if memorial and front and abs(x)<4.8 and f==0:continue
                a=width*(.42 if memorial else .748)
                m.box('Slate' if memorial else 'Glass',(x,-.063,z),(a,.174,span*.49))
                m.box('Stone' if memorial else 'Pearl',(x,-.17,z-span*.258),(a+.237,.41,.152))
                for i in [-1,0,1]:
                    m.box('Pearl',(x+i*a*.277,-.172,z),(.083,.07,span*.494))
                if memorial:
                    for i in range(8):m.box('Concrete',(x,-.186,z+span*(i-3.5)*.06),(a,.059,.173))
                    m.box('Concrete',(x,-.185,z+span*.27),(a+.36,.52,.185))
                elif library and front:
                    m.pipe('Pearl',[(x-a*.48,-.245,z-span*.24),(x+a*.48,-.245,z+span*.24)],.128,6)
                    m.box('Fern',(x,-.27,z-span*.264),(a*.75,.34,.23))
    if not front:return
    if kind=='YINGDONG':
        m.box('Wall',(0,-.51,h+.12),(11,1.17,2.75))
        m.seal('Pearl',[(-5.62,0),(0,2.5),(5.62,0)],-.57,1.25,.01,(0,h+1.41))
        m.pipe('Pine',[(-5.81,-1.24,h+1.41),(0,-1.24,h+4),(5.81,-1.24,h+1.41)],.211)
        for s in [-1,1]:
            m.box('Olive',(s*w*.291,-.23,h-.283),(w*.39,.47,.79))
            m.box('Pearl',(s*5.63,-.42,h*.51),(.61,.793,h*1.02))
        m.star((0,-1.25,h+1.48),.69,.17,'Bronze')
    if library:
        m.box('Pearl',(w*.354,-.55,h*.5),(w*.19,1.31,h))
        m.box('Wall',(w*.354,-1.221,h*.68),(1.71,.21,3.17))
        m.star((w*.354,-1.37,h*.695),.78,.21,'Bronze')
    reach=min(w*.31,4.62)
    for i in range(5):
        m.box('Concrete',(0,-1.6+i*.236,.076+i*.149),(reach*2+.44,3.61-i*.452,.155+i*.149))
    m.box('Wood' if memorial else 'Glass',(0,-.206,2.21),(reach*1.52,.444,3.05))
    for s in [-1,1]:
        m.box('Chrome',(s*.32,-.46,2.12),(.09,.091,1.08))
        for i in range(2):
            m.box('Stone' if memorial else 'Pearl',(s*reach*(.39+.59*i),-.87,2.31),(.39,.53,4.62))
    m.box('Slate' if memorial else 'Pearl',(0,-.91,4.62),(reach*2+.86,2.34,.29))
    if memorial:
        m.box('Steel',(0,-1.34,5.29),(reach*1.47,.32,1.12))
        m.box('Stone',(0,-1.37,5.91),(reach*1.75,.51,.21))
    if level==0:
        for s in [-1,1]:
            m.pipe('Steel',[(s*reach,-3.46,.88),(s*reach,-1.61,1.55),(s*reach,-.68,1.55)],.05)
            m.box('Stone',(s*(reach+.56),-1.89,.41),(.81,3.61,.82))
            for j in range(4):m.bulb('Fern',(s*(reach+.56),-.65-j*.77,1.07),(.49,.51,.61),9,5)
def building(b):
    poly=b['footprint'];kind=b['type'];name=b['id'];h=b['height']
    c=tuple(sum(row[i] for row in poly)/len(poly) for i in [0,1])
    pts=[(x-c[0],y-c[1]) for x,y in poly]
    if sum(a[0]*b[1]-a[1]*b[0] for a,b in zip(pts,pts[1:]+pts[:1]))<0:pts.reverse()
    # Unconfirmed elevations remain restrained survey volumes.
    admin=kind=='admin';teaching=name=='HZ_BUILDING_TEACHING_01'
    photo=name.split('HZ_BUILDING_')[-1]
    extra=photo in ['YINGDONG','LIBRARY','MEMORIAL_HALL']
    for level in ([0,1,2] if admin or extra else [0]):
        m=Mesh()
        base=h/6 if teaching else 0
        mass(m,pts,base,h,'Pearl' if extra else 'Wall' if admin else 'Concrete' if not b['verified'] else 'Stone')
        for p,q in zip(pts,pts[1:]+pts[:1]):
            dx,dy=q[0]-p[0],q[1]-p[1]
            w=math.hypot(dx,dy)
            m.at(((p[0]+q[0])/2,(p[1]+q[1])/2,0),math.atan2(dy,dx))
            if admin:elevation(m,w,h,level,kind)
            if extra:
                front=(photo=='LIBRARY' and dy<-11 and p[0]<0 and p[1]>14) or (photo=='YINGDONG' and dx>27) or (photo=='MEMORIAL_HALL' and dx<-24)
                historic(m,w,h,level,photo,front)
            if teaching:
                n=max(1,round(w/5))
                for j in range(n):m.box('Concrete',((j+.5)*w/n-w/2,.38,base/2),(.7,.7,base))
        if admin:
            # Rounded axis along surveyed front arc, distinct glazed observation drum
            m.at((10.4-c[0],9.7-c[1],0),radians(8))
            m.loft('Wall',[(0,8.36,8.36),(h,8.36,8.36),(h+.3,8.77,8.77),(h+.62,8.77,8.77),(h+.92,5.05,5.05),(h+3.1,5.05,5.05),(h+4.2,6.89,6.89),(h+6.7,7.21,7.21),(h+7.6,7.21,7.21)],48)
            for j in range(9):
                z=j*3.5+1.1 if j<8 else h+4.3
                r=8.41 if j<8 else 7.17
                m.loft('Pool' if j<8 else 'Glass',[(z,r,r),(z+1.74,r+.07,r+.07)],48)
                if level==0:
                    for i in range(44):
                        a=i*pi/22
                        m.box('Pearl',((r+.05)*cos(a),(r+.05)*sin(a),z+.87),(.22,.085,1.8),0,a)
                    m.loft('Cloud',[(z+1.28,r+.11,r+.11),(z+1.37,r+.11,r+.11)],48)
            for j in range(4):m.box('Concrete',(0,-9.4+j*.42,.09+.17*j),(14-j*.4,6.8-j*.62,.18+.34*j))
            m.loft('Brick',[(3.72,9,5,0,-7.2),(4.35,9,5,0,-7.2),(4.5,8.81,4.93,0,-7.2)],44)
            m.loft('Cloud',[(3.6,9.08,5.09,0,-7.2),(3.79,9.08,5.09,0,-7.2)],44)
            for side in [-1,1]:
                m.box('Cloud',(side*5.61,-9.3,1.93),(.62,.62,3.86),.05)
                m.box('Glass',(side*1.06,-8.46,2.1),(2.05,.41,3.06))
                m.box('Gold',(side*.21,-8.72,2.1),(.09,.1,1.03))
                for j in range(2):m.pipe('Steel',[(side*(6+j*.3),-12.8,.97),(side*(6+j*.3),-10,1.52),(side*(6+j*.3),-8,1.52)],.056)
            m.star((0,-12.28,4.07),.41,.13)
        place(name+('_L'+str(level) if admin or extra else ''),m,c)
for b in data['buildings']:building(b)
def roof(m,z,w,depth):
    # Hip roof with upswept perimeter, convex barrel tiles and stepped ridge
    rows=[]
    for h,dx,dy in [(0,0,0),(.16,0,0),(.72,.76,1.22),(1.04,1.25,depth/2-.18)]:
        rows.append([m.vert((s*(w/2-dx),t*(depth/2-dy),z+h)) for s,t in ((1,1),(-1,1),(-1,-1),(1,-1))])
    m.skin('Clay',rows,False)
    for s in [-1,1]:
        for j in range(int(w/.24)+1):
            x=(j/int(w/.24)-.5)*w
            m.pipe('Gold' if j%7==0 else 'Brick',[(x,s*depth*.5,z+.14),(x*.88,s*(depth*.5-1.22),z+.74),(x*.76,s*.18,z+1.04)],.071,6)
        m.pipe('Brick',[(t*w/2,s*depth*.51,z+.13+.27*abs(t)**8) for t in [j*.1 for j in range(-10,11)]],.12)
    m.pipe('Rust',[(t*(w/2-.84),0,z+1.1+.31*abs(t)**8) for t in [j*.1 for j in range(-10,11)]],.14)
def gate(g):
    m=Mesh()
    if g['id']=='HZ_GATE_SW':
        for s in (-1,1):
            for j in range(5):
                x=5+j*3.58;y=-.275*j*j
                m.at((s*x,y,0),-s*.141*j)
                h=7.85 if j in (0,4) else 5.86
                d=1.46 if j in (0,4) else .84
                for z,r,t,k in [(h*.5,d,h,'Brick'),(.24,d+.35,.48,'Rust'),(.56,d+.24,.14,'Stone'),(h-.43,d+.24,.24,'Stone'),(h-.21,d+.61,.26,'Wall'),(h+.07,d+.98,.26,'Cloud')]:
                    m.box(k,(0,0,z),(r,r,t),.045)
                if j in (0,4):
                    for a in range(10):m.box('Rust',(0,-d*.502,.98+a*.6),(d,.03,.027))
                    for a in range(4):m.box('Wall',((a-1.5)*.48,-.8,h-.66),(.17,.74,.46))
                    if j==4:
                        m.box('Brick',(0,0,h+.71),(1.84,1.84,1.06))
                        m.box('Stone',(0,0,h+1.29),(2,2,.21))
                        for a in range(5):m.box('Gold',((a-2)*.29,-.94,h+.67),(.12,.09,.65))
            for j in range(4):
                y1=-.275*j*j;y2=-.275*(j+1)**2
                width=math.hypot(3.58,y1-y2)+.075
                m.at((s*(5+(j+.5)*3.58),(y1+y2)/2,0),-s*math.atan2(y1-y2,3.58))
                for z,d,h,k in [(5.18,.74,.86,'Brick'),(5.65,1.29,.37,'Wall'),(5.94,1.71,.26,'Cloud'),(6.23,2.09,.34,'Clay')]:m.box(k,(0,0,z),(width,d,h))
                for i in range(15):m.pipe('Brick',[((i/15-.5)*width,-1.05,6.25),((i/15-.5)*width,0,6.64),((i/15-.5)*width,1.05,6.25)],.082,6)
            m.at((s*7.1,1.31,0))
            for z,d,h,k in [(.54,2.46,1.08,'Brick'),(1.91,2.38,1.68,'Glass'),(2.94,2.86,.35,'Wall')]:m.box(k,(0,0,z),(d,d,h),.044)
            for x in (-1.18,0,1.18):m.box('Cloud',(x,-1.19,1.93),(.105,.12,1.74))
        m.at()
        m.box('Wall',(0,0,7.21),(10.18,1.04,1.24),.084)
        m.box('Brick',(0,-.56,7.18),(8.4,.13,.82),.042)
        m.star((0,-.686,7.18),.38,.17)
        for s in [-1,1]:
            for j in range(3):m.box('Gold',(2.22*s,-.649,7.18+(j-1)*.13),(2.7-abs(j-1)*.44,.021,.037))
        m.box('Stone',(0,0,8.08),(13.1,3.24,.33))
        roof(m,8.23,13.4,4.26)
        m.box('Cloud',(0,0,9.35),(9.6,1.41,.4))
        roof(m,9.54,10.16,3.01)
    else:
        # Entrance location and width are known, north/southern silhouettes unverified.
        for s in (-1,1):
            m.box('Concrete',(s*g['width']*.5,0,2.55),(1.07,1.3,5.1),.09)
            m.box('Stone',(s*(g['width']*.5+2),0,1.45),(2.94,2.6,2.9),.06)
            m.box('Concrete',(s*(g['width']*.5+2),0,3.01),(3.47,3.02,.32))
    place(g['id'],m,g['position'])
    library[-1].rotation_euler.z=radians(180-g['facingDeg'])
for g in data['gates']:gate(g)
m=Mesh()
for z,w,h,k in [(.13,5.4,.26,'Concrete'),(.44,4.7,.42,'Stone'),(.9,3.86,.68,'Wall'),(1.55,2.78,1.04,'Brick'),(2.16,3.054,.17,'Stone'),(2.31,2.84,.2,'Wall')]:
    m.box(k,(0,0,z),(w,w,h),.052)
m.loft('Stone',[(2.41,1.84,1.84),(2.64,1.69,1.69),(8.21,1.09,1.09),(8.65,.31,.31)],4)
for j in range(12):
    a=pi*j/6
    m.bulb('Olive',(2.11*cos(a),2.11*sin(a),.581),(.61,.61,.61))
    m.bulb('Bloom',(2.11*cos(a),2.11*sin(a),1.097),(.41,.41,.21))
place('HZ_LM_MONUMENT',m,(-125.64,318.79))
# Static bronze silhouette in the plaza. No facial likeness or animation.
m=Mesh()
for z,w,h,k in [(.11,4.8,.22,'Concrete'),(.34,3.84,.24,'Stone'),(.55,2.42,.23,'Cloud'),(1.7,1.86,2.14,'Stone'),(2.87,2,.21,'Wall'),(3.04,1.83,.15,'Bronze')]:
    m.box(k,(0,0,z),(w,w,h),.046)
m.box('Concrete',(0,-.936,1.78),(1.29,.092,1.64),.038)
for s in [-1,1]:
    m.bulb('Bronze',(s*.228,-.07,3.241),(.168,.31,.129))
    m.pipe('Bronze',[(s*.228,0,3.24),(s*.206,0,4.03),(s*.194,0,4.81)],[.132,.161,.214],12)
m.loft('Bronze',[(3.62,.507,.282),(4.13,.421,.268),(4.74,.403,.253),(5.031,.357,.221),(5.583,.496,.29),(5.737,.408,.237),(5.811,.164,.141)],24,.77,
    warp=lambda p,a,i:p+V((.018*cos(8*a),.032*sin(9*a)*(1-i/6),.026*cos(4*a)*(1-i/6))))
m.pipe('Bronze',[(0,0,5.717),(0,0,6.024)],.152)
m.bulb('Bronze',(0,-.059,6.189),(.237,.235,.312),18,12,.803)
m.bulb('Bronze',(0,-.276,6.156),(.047,.065,.089))
for s in [-1,1]:
    m.pipe('Bronze',[(s*.426,0,5.564),(s*.573,-.013,5.193),(s*.503,-.201,4.828)],[.154,.152,.112],12)
    m.bulb('Bronze',(s*.492,-.215,4.731),(.099,.107,.163))
    m.pipe('Bronze',[(s*.192,-.187,5.731),(s*.074,-.285,5.532),(0,-.242,5.19)],.044)
place('HZ_LM_STATUE',m,(13.45,-17.27))
save('Haizhu')
# Mesh local coordinates need no transform bake in the campus FBX.
for o in library:o.rotation_euler.z=0;o.location=(0,0,0)
export('Haizhu',library)
