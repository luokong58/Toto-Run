"""Original campus street furniture, planting, pickups and track equipment."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from studio import *
rng=random.Random(41)
library=[]
def item(name):
    global m,B,P,L,H,S
    m=Mesh();B=m.box;P=m.pipe;L=m.loft;H=m.bulb;S=m.star
    library.append((name,m))
def ring(k,c,r,w,up=True,n=24):
    x,y,z=c
    P(k,[(x+r*cos(i*2*pi/n),y+r*sin(i*2*pi/n)*up,z+r*sin(i*2*pi/n)*(not up)) for i in range(n)],w,7,True)
def wheel(x,y,z,r):
    ring('Rubber',(x,y,z),r*.87,r*.135,False)
    ring('Chrome',(x,y,z),r*.72,r*.052,False)
    P('Steel',[(x,y-.06,z),(x,y+.06,z)],r*.21)
    for i in range(6):
        a=i*pi/6;P('Chrome',[(x+s*r*.74*cos(a),y,z+s*r*.74*sin(a)) for s in [-1,1]],min(.011,.05*r),5)
def hazard(w,z,down=False):
    B('Steel',(0,0,z),(w,.16,.32),.046)
    B('Blue' if down else 'Orange',(0,-.074,z),(w-.055,.05,.269),.022)
    for i in range(-2,3):
        x=w*i*.18
        m.seal('Pearl',[(a*.117,b*(.089 if down else -.089)) for a,b in [(-1,1),(0,0),(1,1),(1,0),(0,-1),(-1,0)]],-.109,.022,.05,(x,z))
item('Obstacle_Cone')
B('Rubber',(0,0,.047),(.68,.54,.094),.042)
for j in range(5):
    h=[.086,.247,.353,.463,.568,.743]
    L('Cloud' if j%2 else 'Orange',[(v,.265-.282*v,.265-.282*v) for v in h[j:j+2]])
ring('Orange',(0,0,.74),.046,.014)
L('Rust',[(.735,.033,.033),(.741,.033,.033)])
for name in ('Barricade','Bar','Hurdle','Fence'):
    item('Obstacle_'+name)
    bar=name=='Bar';fence=name=='Fence';high=1.23 if bar else 1.1 if fence else .79
    w=2.2 if bar else 1.65 if fence else 1.88
    for s in [-1,1]:
        x=s*(w/2-.114)
        B('Rubber',(x,0,.06),(.24,.35 if not fence else 1.16,.12),.03)
        P('Blue' if bar else 'Orange',[(x,0,.09),(x,0,high)],.069,10)
        for z in [.19,.41]:P('Cloud',[(x,0,z),(x,0,z+.104)],.073)
        if name=='Barricade':
            H('Star',(x,0,.94),(.079,.079,.083))
            P('Steel',[(x,-.18,.09),(x,0,.63),(x,.18,.09)],.036)
    if fence:
        for i in range(-4,5):B('Chrome',(i*.15,0,.55),(.052,.09,.81),.018)
        B('Steel',(0,0,.2),(w,.14,.12),.02)
        B('Cherry',(0,-.08,.71),(.57,.11,.57),.05)
        B('Cloud',(0,-.14,.71),(.41,.034,.092))
        B('Star',(0,0,1.17),(w,.22,.15),.042)
    else:hazard(w,high,bar)
item('Obstacle_Bike')
# Frame plane angled so the handlebars and spokes read in the approach camera.
m.at(angle=.99)
for x in (-.54,.54):wheel(x,0,.328,.325)
P('Sea',[(-.54,0,.328),(-.18,0,.76),(.36,0,.742),(-.04,0,.302),(-.54,0,.328)],.035)
P('Blue',[(-.042,0,.3),(-.196,0,.862)],.037)
P('Sea',[(.54,0,.328),(.39,0,.69),(.326,0,.926)],.037)
P('Chrome',[(.26,-.267,.95),(.34,-.139,.943),(.34,.139,.943),(.26,.267,.95)],.025)
for s in [-1,1]:P('Rubber',[(.32,s*.19,.95),(.212,s*.324,.94)],.041)
B('Rubber',(-.22,0,.867),(.26,.174,.085),.039)
ring('Steel',(-.04,0,.302),.092,.025,False)
for s in [-1,1]:B('Gold',(-.04,s*.125,.302+s*.11),(.14,.13,.031))
B('Wood',(.53,0,.76),(.28,.42,.23),.049)
for name in ['CleaningCart','Cart','Suitcase']:
    item('Obstacle_'+name)
    for x in [-.416,.416]:
        for y in [-.29,.29]:wheel(x,y,.13,.128)
    B('Steel',(0,0,.265),(1.03,.73,.12),.05)
    if name=='Suitcase':
        B('Berry',(0,0,.726),(.98,.63,.928),.134)
        for i in range(-3,4):B('Blue',(i*.113,-.324,.718),(.051,.046,.65),.02)
        for x in [-.32,.32]:B('Gold',(x,0,.726),(.067,.697,.95),.029)
        P('Steel',[(-.182,0,1.15),(-.18,0,1.31),(.18,0,1.31),(.182,0,1.15)],.036)
    elif name=='Cart':
        for j in range(2):
            B('Wood' if j else 'Clay',(0,0,.555+j*.462),(.983,.704,.455),.038)
            for x in [-.345,.345]:B('Wall',(x,0,.56+j*.462),(.089,.711,.463))
            B('Pearl',(0,-.357,.555+j*.462),(.268,.016,.179))
            S((0,-.377,.555+j*.462),.075,.017,'Cherry')
        P('Steel',[(-.464,.345,.25),(-.465,.54,1.278),(.465,.54,1.278),(.465,.345,.25)],.042)
    else:
        B('Blue',(0,0,.691),(.963,.671,.793),.08)
        B('Star',(0,0,1.052),(1.04,.742,.145),.037)
        B('Cloud',(0,-.34,.688),(.653,.04,.189),.02)
        for x in [-.344,.344]:
            P('Steel',[(x,.39,.27),(x,.56,1.28)],.042)
            H('Sea',(x,0,1.19),(.137,.157,.141))
        P('Rubber',[(-.4,.55,1.27),(.4,.55,1.27)],.059)
item('Obstacle_Dummy')
L('Rubber',[(0,.36,.34),(.093,.38,.35),(.24,.294,.28),(.287,.14,.14)])
P('Chrome',[(0,0,.22),(0,0,.94)],.079)
L('Orange',[(.58,.129,.115),(.642,.237,.183),(1.14,.272,.221),(1.336,.376,.241),(1.414,.255,.198),(1.457,.123,.105)],20,.81)
H('Gold',(0,0,1.604),(.208,.182,.242),16,10,.8)
B('Steel',(0,-.178,1.643),(.303,.058,.103),.024)
for s in [-1,1]:P('Orange',[(s*.276,0,1.277),(s*.436,0,1.11),(s*.434,-.107,.906)],[.121,.098,.081])
for r,k,y in [(.169,'Cherry',-.213),(.119,'Cloud',-.234),(.058,'Cherry',-.25)]:H(k,(0,y,1.164),(r,.026,r))
item('Obstacle_Tire')
for i in range(3):
    z=.226+i*.438
    ring('Rubber',(0,0,z),.439,.202,True,32)
    ring('Slate',(0,0,z+.17),.45,.026)
    for j in range(20):B('Steel',(.623*cos(j*pi/10),.623*sin(j*pi/10),z),(.051,.092,.237),.016,j*pi/10)
for name,k in [('Cherry','Cherry'),('GoldCherry','Gold')]:
    item('Pickup_'+name)
    for s in [-1,1]:
        x=s*.145
        H(k,(x,0,-.061),(.172,.168,.178),18,12,.89,lambda p,a,i:p+V((0,0,-.033*max(0,(i-10)/2))))
        H('Pearl',(x-.069,-.141,.015),(.038,.016,.034))
        P('Pine',[(x,0,.051),(s*.112,0,.169),(.021,0,.309),(.045,0,.356)],[.019,.014,.015,.02])
    P('Leaf',[(.034,0,.304),(.126,0,.328),(.217,0,.303),(.293,0,.255)],[.012,.062,.051,.002])
    if name=='GoldCherry':S((0,-.177,-.032),.133,.042)
for name in ['Star','CherryBoost']:
    item('Pickup_'+name)
    S((0,0,0),.416,.157,'Gold')
    for s in [-1,1]:S((0,s*.079,0),.352,.047,'Star')
    if name=='CherryBoost':
        ring('Sea',(0,0,0),.414,.026,False,36)
        for s in [-1,1]:H('Cherry',(s*.061,-.125,0),(.072,.042,.073))
for name in ['Shield','Badge']:
    item('Pickup_'+name)
    pts=[(0,.392),(.324,.271),(.308,-.051),(.227,-.228),(0,-.39),(-.227,-.228),(-.308,-.051),(-.324,.271)]
    for i,k in enumerate(['Gold','Blue','Glass'] if name=='Badge' else ['Ice','Sea','Blue']):
        m.seal(k,[(x*(1-i*.142),z*(1-i*.142)) for x,z in pts],0,.119+.051*i)
    for s in [-1,1]:
        if name=='Badge':
            S((0,s*.113,.036),.174,.06)
            for j in range(4):H('Star',(s*(.128+.037*j),-.113,-.171+.053*j),(.023,.019,.053))
        else:
            for j in range(2):m.seal('Ice',[(x,z-j*.148) for x,z in [(-.16,0),(0,.147),(.16,0),(.16,.092),(0,.239),(-.16,.092)]],s*.132,.042)
item('Pickup_Magnet')
P('Cherry',[(.234*cos(j*pi/20),0,.056+.234*sin(j*pi/20)) for j in range(21)],.099,12)
for s in [-1,1]:
    B('Cherry',(s*.234,0,-.039),(.198,.192,.23),.019)
    B('Chrome',(s*.234,0,-.223),(.197,.198,.151),.016)
    B('Ice',(s*.234,0,-.299),(.203,.204,.031))
item('Pickup_HiddenEgg')
L('Berry',[(-.35,.028,.028),(-.287,.178,.178),(-.19,.247,.247),(-.064,.261,.261),(.104,.23,.23),(.246,.169,.169),(.335,.087,.087),(.353,.025,.025)])
ring('Gold',(0,0,-.063),.26,.021);S((0,-.263,-.031),.116,.047)
item('Pickup_Special')
for s in [-1,1]:
    for j in range(5):
        P('Star' if j%2 else 'Gold',[(0,0,j*.102-.187),(s*.097,0,j*.102-.126),(s*.151,0,j*.102-.037)],[.035,.063,.003])
P('Wood',[(0,0,-.39),(0,0,.34)],.021)
for name,k in [('Shield','Ice'),('Magnet','Cherry'),('Boost','Star')]:
    item('Aura_'+name)
    for i in range(3):
        a=i*2*pi/3
        P(k,[(.893*cos(t),.893*sin(t),.175*sin(t*2)) for t in [a+j*.077 for j in range(21)]],[.022*(1-j*.047) for j in range(21)],6)
        if name=='Boost':S((.89*cos(a),.89*sin(a),.175*sin(a*2)),.112,.05)
        else:H(k,(.89*cos(a),.89*sin(a),.175*sin(a*2)),(.052,.052,.052))
item('Aura_Bubble');H('Ice',(0,0,0),(.886,1,1.053),32,22)
# Planting kit. Each tree has a distinct silhouette and a simplified distant crown.
for n in range(4):
    for lod in (0,1):
        item(f'Campus_Tree{n}_L{lod}')
        r=random.Random(n+888);h=[5.49,4.66,3.17,5.24][n]
        P('Bark',[(0,0,-.12),(.075,0,.45),(.026,-.12,h*.44),(-.155,0,h*.83),(0,0,h)],[.36,.247,.211,.133,.036],9)
        for j in range(9):
            a=j*2.4;rr=r.uniform(1.15,1.81) if j<6 else r.uniform(.12,.85)
            v=V((rr*cos(a),rr*sin(a),h+r.uniform(-.65,.64)+(1.21 if j>=6 else 0)))
            col=(['Bloom','Petal','Cherry'] if n==3 else ['Fern','Lime','Palm'] if n==0 else ['Lime','Sun','Olive'])[j%3]
            if not lod:
                P('Bark',[(0,0,h*.4),(v.x*.36,v.y*.4,h*.64),v],[.139,.092,.043],6)
                for i in range(5):
                    q=v+V((.96*cos(i*2.4),.96*sin(i*2.4),.49*sin(i)))
                    H(col,q,(.86,.81,.86),7,4,.87)
            H(col,v,(1.52,1.52,1.52 if n!=2 else 1.25),8,5,.86)
def flowers(pot=False):
    for j in range(16):
        x,y=rng.uniform(-.82,.82),rng.uniform(-.213,.213)
        if pot:x*=.29
        z=rng.uniform(.36,.6)+(.26 if pot else 0)
        P('Fern' if j%2 else 'Lime',[(x,y,.239),(x,y,z),(x+.124,y,z+.126)],[.021,.138,.003],6)
        if j%2:H('Bloom' if j%3 else 'Star',(x,y,z+.132),(.116,.122,.094),7,4)
item('Campus_Bed');B('Wall',(0,0,.124),(2.14,.875,.351),.072);B('Bark',(0,0,.281),(1.93,.714,.103),.032);flowers()
item('Campus_Pot');L('Clay',[(0,.252,.252),(.52,.36,.36),(.54,.412,.412),(.622,.411,.411)]);flowers(True)
item('Campus_Bush')
for i in range(11):H('Fern' if i%2 else 'Lime',(rng.uniform(-.86,.86),rng.uniform(-.25,.25),rng.uniform(.22,.47)),(.45,.39,.425),8,5,.86)
item('Campus_Grass')
for j in range(36):
    x,y=rng.uniform(-1.66,1.66),rng.uniform(-.44,.44)
    P('Olive' if j%2 else 'Lime',[(x,y,-.09),(x,y,.11),(x+.048,y,rng.uniform(.15,.34))],[.041,.036,.002],4)
item('Campus_Leaves')
for i in range(7):
    m.at((rng.uniform(-.73,.73),rng.uniform(-.26,.26),0),i*2.4)
    P(['Gold','Wood','Lime'][i%3],[(-.125,0,0),(0,0,.009),(.093,0,0)],[.003,.046,.002],5)
item('Campus_Lamp')
L('Steel',[(0,.213,.213),(.13,.223,.223),(.26,.141,.141),(1.01,.122,.122),(1.13,.081,.081),(4.73,.055,.055)],12)
P('Steel',[(0,0,4.46),(0,-.26,4.72),(0,-.62,4.84),(0,-1.16,4.82),(0,-1.28,4.69)],.057)
B('Blue',(.37,0,3.524),(.603,.077,1.29),.024)
S((.37,-.048,3.752),.204,.035);S((.37,.048,3.752),.204,.035)
H('Cloud',(0,-1.28,4.477),(.214,.214,.232))
L('Steel',[(4.562,.291,.291,0,-1.28),(4.631,.302,.302,0,-1.28),(4.793,.082,.082,0,-1.28)])
item('Campus_Bench')
for j in range(4):B('Wood',(0,.143*j-.264,.47),(2.14,.128,.078),.019)
for j in range(3):B('Wood',(0,.267+j*.025,.625+.148*j),(2.14,.072,.131),.019)
for x in [-.853,.853]:
    P('Steel',[(x,-.216,0),(x,-.216,.397),(x,.29,.397),(x,.29,0)],.057)
    P('Steel',[(x,.243,.268),(x,.389,.98)],.046)
item('Campus_Bin')
for s in [-1,1]:
    B('Pine' if s==-1 else 'Blue',(s*.258,0,.463),(.493,.496,.926),.056)
    B('Rubber',(s*.258,-.24,.738),(.356,.05,.15),.022)
    B('Pearl',(s*.258,-.253,.491),(.27,.012,.103))
B('Steel',(0,0,.94),(1.126,.6,.117),.033)
item('Campus_Rack')
for j in range(5):
    x=-1+j*.48
    P('Chrome',[(x,-.323,0),(x,-.323,.594),(x,-.201,.732),(x,.201,.732),(x,.323,.594),(x,.323,0)],.039)
for s in [-1,1]:B('Steel',(0,s*.323,.057),(2.5,.114,.103))
item('Campus_Rail')
for j in range(9):P('Pine',[(-1.4+j*.35,0,0),(-1.4+j*.35,0,1.05)],.031)
for z in [.24,1.042]:B('Steel',(0,0,z),(3.016,.095,.095),.022)
item('Campus_Board')
for x in [-1.306,1.306]:B('Steel',(x,0,1.237),(.099,.133,2.476))
B('Pine',(0,0,1.632),(2.614,.153,1.415),.032)
B('Clay',(0,0,2.373),(3.02,.694,.115),.046)
for i in range(5):
    B('Wall',(i*.467-.934,-.085,1.63),(.395,.023,.902))
    B(['Sea','Cherry','Lime'][i%3],(i*.467-.934,-.101,1.831),(.352,.024,.366))
    for j in range(3):B('Steel',(i*.467-.934,-.116,1.34+.089*j),(.267,.017,.025))
for sign in ['Sign','Traffic']:
    item('Campus_'+sign)
    P('Steel',[(0,0,0),(0,0,2.759)],.062)
    if sign=='Sign':
        for j in range(2):
            s=j*2-1
            m.seal('Pine' if j else 'Blue',[(s*x,z) for x,z in [(-.77,-.197),(.55,-.197),(.838,0),(.55,.197),(-.77,.197)]],-.115,.123,.042,(0,2.11+j*.46))
            B('Pearl',(0,-.184,2.11+j*.46),(.731,.029,.062))
    else:
        m.seal('Orange',[(-.569,-.324),(.569,-.324),(0,.627)],-.039,.126,.12,(0,2.428))
        B('Cloud',(0,-.111,2.526),(.084,.054,.307));B('Cloud',(0,-.112,2.252),(.082,.05,.074))
item('Campus_Drain')
B('Rubber',(0,0,0),(.441,.724,.026))
for i in range(8):B('Steel',(0,i*.088-.308,.017),(.427,.038,.019))
item('Campus_Podium')
for k,z,r,d in [('Steel',-.08,1.257,.163),('Gold',.015,1.277,.045),('Blue',.065,1.235,.07),('Cloud',.112,1.169,.02)]:
    L(k,[(z-d/2,r,r),(z+d/2,r,r)],48)
ring('Sea',(0,0,.12),1.028,.019,True,48)
obs=[]
for i,(name,m) in enumerate(library):
    ob=m.finish(name);ob.location=(i%7*6,i//7*6,0);obs.append(ob)
save('CampusKit')
for ob in obs:ob.location=(0,0,0)
export('CampusKit',obs)
