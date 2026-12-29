"""Toto indoor furniture workshop. Each assembly has a single origin and palette UV."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Art'))
from studio import *
OUT23=OUT/'Interiors'
OUT23.mkdir(exist_ok=True)
SRC23=SRC/'Interiors'
SRC23.mkdir(exist_ok=True)
geometry={}
def item(name):
    global m,B,L,P,U
    m=Mesh(); geometry[name]=m;B=m.box;L=m.loft;P=m.pipe;U=m.bulb
def ring(x,y,z,r,thick,key='LEDLight'):
    P(key,[(x+r*cos(i*pi/16),y+r*sin(i*pi/16),z) for i in range(32)],thick,6,True)
def book(x,y,z,i):
    size=.22+(i*19%9)*.011
    k=['Palm','Orange','Glass','Star','Brick','Mint','Bark','Sky','JadeStone','Bloom','Clay'][i%11]
    B(k,(x,y,z+size/2),(.062,.19,size))
    B('Wall',(x,y-.096,z+size*.28),(.049,.006,.03))
    if i%4==0:B('Cloud',(x,y-.097,z+size*.81),(.047,.005,.01))
def chair(x,y,angle=0,k='JadeStone'):
    m.at((x,y,0),angle)
    for s in (-1,1):
        P('Steel',[(s*.211,-.204,.024),(s*.18,-.175,.441),(s*.18,.149,.441),(s*.207,.19,.023)],.019,6)
        P('Steel',[(s*.18,-.146,.431),(s*.19,-.204,.8)],.018,6)
    B(k,(0,0,.453),(.461,.45,.061),.023)
    # Concave backrest with wooden top edge
    for z,h,c in [(.753,.231,k),(.875,.024,'MapleFloor')]:
        rows=[]
        for j in range(8):
            t=j/7-.5
            rows.append([m.vert((t*.99,-.23+.192*t*t+d,z+u*h)) for d,u in [(-.02,-.5),(.02,-.5),(.02,.5),(-.02,.5)]])
        m.skin(c,rows,False)
    m.at()
def table(w,d):
    B('Bark',(0,0,.711),(w-.06,d-.04,.058))
    B('MapleFloor',(0,0,.763),(w,d,.068),.028)
    for s in (-1,1):
        xx=s*(w/2-.102)
        P('Steel',[(xx,-d*.39,.706),(xx,-d*.39,.049),(xx,d*.39,.049),(xx,d*.39,.709)],.032,6)
def tablet(x,y,h):
    B('Steel',(x,y,h+.024),(.376,.271,.048),.02)
    P('Slate',[(x,y,h),(x,y,h+.252)],.051)
    B('Rubber',(x,y,h+.405),(.544,.064,.369),.025)
    B('Sky',(x,y-.035,h+.405),(.499,.008,.321))
    for i in range(3):B('Pearl',(x-.05,y-.041,h+.441-i*.057),(.342-.063*i,.004,.026))
    B('Chrome',(x,y-.196,h+.023),(.42,.152,.036),.012)
def foliage(x,y,z,s):
    L('Pearl',[(z,.212*s,.212*s,x,y),(z+.047*s,.247*s,.247*s,x,y),(z+.46*s,.301*s,.301*s,x,y),(z+.48*s,.295*s,.295*s,x,y)],18,.8)
    for i in range(12):
        a=i*2.4;r=s*(.13+(i%4)*.071);h=s*(1.73-i*.077)
        p=(x+cos(a)*r,y+sin(a)*r,z+h)
        P('Palm',[(x,y,z+.46*s),p],.011*s,5)
        U(['JadeStone','Leaf','Lime'][i%3],p,(s*.105,s*.096,s*.261),8,5,warp=lambda p,t,j:p+V((cos(a),sin(a),0))*s*(j-2)*.049)
item('FernPot');foliage(0,0,0,1)
item('Stack')
for s in (-1,1):
    B('Wood',(s*.929,0,1.097),(.071,.555,2.196),.023)
    B('Wall',(s*.966,0,1.158),(.019,.379,1.795))
B('Bark',(0,.064,1.11),(1.86,.077,2.151))
for j in range(6):
    z=.115+.382*j
    B('MapleFloor',(0,0,z),(1.9,.528,.049))
    for i in range(26):
        if j>=5 or (i+j*3)%21==0:continue
        book(-.85+i*.067,-.137,z+.025,i+j*27)
B('JadeStone',(0,0,2.128),(2.014,.573,.14),.024)
B('Star',(-.627,-.29,2.129),(.527,.016,.086))
item('Study')
table(2.85,1.08)
for i in (-1,1):
    for j in (-1,1):
        chair(i*.749,j*.769,pi if j==1 else 0)
        B('Cloud',(i*.723,j*.268,.812),(.425,.286,.032),.012,.19*i*j)
        B('Clay',(i*.723,j*.268,.831),(.434,.298,.011),0,.19*i*j)
    P('Chrome',[(i*1.066,0,.8),(i*1.066,0,1.289)],.018,6)
    B('Steel',(i*.86,0,.849),(.198,.079,.102),.021)
B('JadeStone',(0,0,1.335),(2.305,.173,.099),.038)
B('LEDLight',(0,0,1.279),(2.244,.152,.022))
item('Pupil')
table(.918,.564);chair(0,-.481,0,'Glass')
B('Sea',(0,.019,.813),(.271,.356,.035),.013,-.152)
B('Wall',(0,.019,.834),(.249,.33,.015),0,-.152)
B('Steel',(.251,0,.81),(.025,.265,.02),0,.13)
item('Lecture')
B('Wood',(0,0,.553),(1.327,.599,1.085),.083)
B('Pearl',(0,-.30,.59),(1.108,.038,.785),.015)
B('MapleFloor',(0,0,1.109),(1.492,.712,.104),.044)
P('Rubber',[(.48,0,1.144),(.52,0,1.396),(.456,.159,1.48)],.018)
U('Rubber',(.455,.16,1.48),(.039,.069,.043))
item('Kiosk')
L('Pearl',[(0,.456,.356),(.06,.485,.38),(.25,.34,.197),(1.06,.286,.163),(1.123,.332,.188)],16,.38)
B('JadeStone',(0,-.186,.638),(.395,.058,.629),.024)
tablet(0,-.044,1.12);B('Orange',(0,-.307,1.002),(.416,.21,.065),.026)
item('Librarian')
for z,h,r,k in [(.065,.13,1.5,'Glass'),(.52,.85,1.556,'Wall'),(.955,.089,1.63,'MapleFloor')]:
    L(k,[(z-h/2,r,.694),(z+h/2,r,.694)],28,.61)
for i in range(17):
    x=(i-8)*.144
    y=-.694*(1-(abs(x)/1.556)**(2/.61))**(.61/2)
    B('Wood',(x,y,.508),(.043,.054,.756))
tablet(.58,-.04,1.0)
for i,k in enumerate(['Blue','Palm','Clay']): B(k,(-.74,.03,1.033+i*.072),(.53,.372,.066),.014,.09*i)
item('Dining')
table(2,.912)
for i in (-1,1):
    for j in (-1,1):
        chair(.494*i,.689*j,pi if j>0 else 0,'Orange')
        if i!=j:
            L('Cloud',[(.795,.13,.13,i*.516,j*.22),(.902,.157,.157,i*.516,j*.22)],12)
            U('Sun',(i*.516,j*.22,.919),(.138,.138,.033))
item('Cafeteria')
B('Glass',(0,0,.491),(3.2,.996,.966),.06)
B('Chrome',(0,0,1.011),(3.292,1.042,.087),.034)
for i in (-1,1):P('Steel',[(1.53*i,-.372,1.04),(1.53*i,-.372,2.638)],.042)
B('Clay',(0,-.37,2.259),(3.224,.24,.595),.05)
for i in range(4):
    x=(i-1.5)*.739
    B('Wall',(x,-.496,2.262),(.65,.036,.456))
    U(['Star','Leaf','Bloom','Orange'][i],(x-.16,-.526,2.254),(.117,.026,.119))
    for j in range(3):B('Bark',(x+.107,-.523,2.331-j*.096),(.255-.034*j,.02,.038))
    B('Steel',(x,0,1.097),(.68,.739,.105),.047)
    for j in range(6):U(['Gold','Leaf','Sun','Brick'][i],(x+(j%3-1)*.16,.159*(j//3-.5),1.169),(.104,.127,.083),8,4)
item('Return')
B('Slate',(0,0,.546),(1.87,.752,1.065),.062)
B('Steel',(0,-.362,.747),(1.624,.041,.42))
for i in [-1,0,1]:
    B('JadeStone',(i*.554,-.394,.73),(.493,.049,.294),.019)
    for l in range(4):B('Wall',(i*.554,0,1.12+l*.042),(.421,.482,.037),.012)
item('Sofa')
for i in (-1,1):
    for j in (-1,1):B('Bark',(i*.935,j*.293,.116),(.111,.111,.219))
B('Palm',(0,0,.285),(2.352,.949,.276),.104)
B('JadeStone',(0,.33,.649),(2.237,.331,.691),.14)
for i in [-1,0,1]:B('Mint',(i*.686,-.125,.467),(.684,.722,.216),.099)
for i in [-1,1]:B('JadeStone',(i*1.106,0,.52),(.19,.948,.475),.087)
item('Exhibit')
L('Steel',[(0,.533,.533),(.093,.571,.571),(.739,.396,.396),(.817,.541,.541)],24,.46)
for j in range(4):
    a=j*pi/4
    P(['Star','Orange','Mint','Sky'][j],[(.435*cos(i*pi/16)*cos(a),.435*cos(i*pi/16)*sin(a),1.427+.435*sin(i*pi/16)) for i in range(32)],.024,6,True)
U('Orange',(0,0,1.427),(.157,.157,.157))
item('Pendant')
for i in range(3):
    r=1.55-i*.36;z=-.38-i*.378
    ring(0,0,z,r,.076,'Gold');ring(0,0,z-.055,r,.042)
    for j in range(3):
        a=j*pi*2/3+i*.7;P('Steel',[(r*cos(a),r*sin(a),z),(r*cos(a),r*sin(a),0)],.009,5)
item('Crown')
for i in range(3):
    H=2.875+.076*i;w=3.235+.16*i
    B(['JadeStone','Wood','Pearl'][i],(0,-.937,H),(w*2,2.494,.113),.04)
for i in [-1,1]:
    for r,z0,z1,c in [(.258,0,.242,'Slate'),(.174,.242,2.72,'Pearl'),(.219,2.72,2.841,'Gold')]:
        L(c,[(z0,r,r,i*2.764,-1.721),(z1,r,r,i*2.764,-1.721)],16)
    for j in range(6):B('Wood',(i*(1.94+j*.114),-.16,1.389),(.058,.276,2.777))
for j in range(22):B('Wood',((j-10.5)*.251,-1.055,2.802),(.09,2.076,.084))
item('Hoop')
P('Steel',[(0,0,0),(0,0,3.335),(0,-1,3.335)],.091)
B('Pearl',(0,-1,3.39),(1.81,.097,1.091),.044)
ring(0,-1.298,3.056,.237,.026,'Orange')
for j in range(12):
    a=j*pi/6
    P('Cloud',[(cos(a)*.234,-1.298+sin(a)*.234,3.046),(cos(a+.2)*.193,-1.298+sin(a+.2)*.193,2.715)],.009,4)
item('Projector')
P('Steel',[(0,0,0),(0,0,-.31)],.036,8)
B('Cloud',(0,0,-.361),(.581,.412,.145),.045)
B('Slate',(0,.207,-.36),(.507,.018,.076))
for t in range(7):B('Rubber',(-.22+t*.036,.219,-.36),(.015,.009,.057))
P('Chrome',[(.129,.193,-.356),(.129,.264,-.356)],.079,14)
P('LEDLight',[(.129,.222,-.356),(.129,.267,-.356)],.056,14)
item('GoTable')
table(1.36,.918)
for i in [-1,1]:chair(i*.952,0,i*pi/2,'Palm')
B('Wood',(0,0,.819),(.772,.772,.055),.018)
for k in range(13):
    a=(k-6)*.054
    B('Bark',(a,0,.848),(.003,.65,.003))
    B('Bark',(0,a,.848),(.65,.003,.003))
for k,(x,y) in enumerate([(-3,3),(3,-3),(-3,-3),(3,3),(2,-3),(-4,2),(1,-3),(-3,2),(-4,3),(3,2),(4,2),(3,1)]):
    U('Rubber' if k%2 else 'Pearl',(x*.054,y*.054,.86),(.025,.025,.012),10,4)
for s in [-1,1]:
    L('Bark',[(.797,.066,.066,s*.521,s*.262),(.886,.105,.105,s*.521,s*.262),(.91,.095,.095,s*.521,s*.262)],16)
    U('Rubber' if s>0 else 'Pearl',(s*.521,s*.262,.915),(.086,.086,.019),10,4)
item('TeaSet')
L('Wood',[(0,.4,.4),(.067,.444,.444),(.459,.246,.246),(.512,.52,.52)],24,.54)
L('MapleFloor',[(.502,.576,.576),(.551,.59,.59),(.572,.576,.576)],24,.58)
B('Brick',(0,0,.58),(.891,.492,.021),.012)
U('JadeStone',(.01,.032,.684),(.182,.146,.143),22,10)
P('JadeStone',[(.105,.024,.64),(.224,.024,.669),(.291,.024,.751),(.334,.024,.751)],.038)
P('JadeStone',[(-.11-.152*cos(j*pi/12),.039,.71+.093*sin(j*pi/12)) for j in range(-6,7)],.022)
L('Gold',[(.789,.127,.127),(.827,.105,.105),(.836,.049,.049)],20)
U('Palm',(0,0,.852),(.034,.034,.034))
for s in (-1,1):
    x=s*.292;y=-.128
    L('Pearl',[(.591,.053,.053,x,y),(.676,.078,.078,x,y)],14)
    L('Bark',[(.671,.069,.069,x,y),(.677,.069,.069,x,y)],14)
item('Celadon')
L('Slate',[(0,.476,.476),(.086,.482,.482),(.095,.427,.427)],24,.42)
L('Wall',[(.088,.423,.423),(.881,.423,.423),(.93,.46,.46)],24,.42)
ring(0,0,.941,.374,.018,'Gold')
# Rolled lip, hollow neck, foot and inlaid bands.
L('Mint',[(.93,.149,.149),(.954,.155,.155),(1.08,.216,.216),(1.26,.269,.269),(1.41,.257,.257),(1.52,.191,.191),(1.63,.118,.118),(1.75,.104,.104),(1.807,.144,.144),(1.826,.14,.14),(1.817,.117,.117),(1.726,.085,.085),(1.63,.096,.096)],32)
L('Palm',[(1.625,.093,.093),(1.634,.093,.093)],32)
for j,(h,r) in enumerate([(1.07,.213),(1.43,.248),(1.54,.18),(1.814,.146)]):ring(0,0,h,r,.013,'Palm' if j%2==0 else 'Gold')
P('JadeStone',[(.269*cos(a*pi/32),.269*sin(a*pi/32),1.311+.042*sin(a*pi/4)) for a in range(64)],.011,5,True)
item('ClayJar')
L('Bark',[(.004,.492,.492),(.092,.505,.505),(.843,.432,.432),(.891,.473,.473)],24,.46)
L('MapleFloor',[(.887,.501,.501),(.959,.501,.501)],24,.46)
L('Clay',[(.961,.2,.2),(1.011,.212,.212),(1.141,.298,.298),(1.26,.348,.348),(1.347,.352,.352),(1.458,.291,.291),(1.518,.184,.184),(1.603,.199,.199),(1.619,.185,.185),(1.603,.155,.155),(1.549,.152,.152)],32)
L('Bark',[(1.546,.153,.153),(1.55,.153,.153)],24)
for h,r in [(1.186,.323),(1.415,.319),(1.601,.199)]:ring(0,0,h,r,.014,'Gold')
for j in range(12):
    a=j*pi/6
    U('Cloud',(.35*cos(a),.35*sin(a),1.303),(.028,.028,.055),8,4)
for s in [-1,1]:
    P('Clay',[(s*(.251+.162*cos(a*pi/16)),0,1.367+.124*sin(a*pi/16)) for a in range(-6,10)],.034,7)
item('Seat')
chair(0,0,0,'Blue')
def generate():
    objects=[]
    for i,(name,geo) in enumerate(geometry.items()):
        o=geo.finish('Inside_'+name);o.location=((i%5)*7,(i//5)*6,0);objects.append(o)
        assert all(math.isfinite(x) for p in o.data.vertices for x in p.co)
        assert all(len(set(f.vertices))==len(f.vertices) for f in o.data.polygons)
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC23/'PublicFurniture.blend'),compress=True)
    for o in objects:o.location=(0,0,0)
    import studio
    studio.OUT=OUT23
    export('PublicFurniture',objects)
    print('INDOOR WORKSHOP',len(objects),'meshes')
if __name__=='__main__':generate()
