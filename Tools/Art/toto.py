import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from studio import *
from mathutils import Euler

# Bind in neutral pose. The rig faces Blender -Y. Group blends are evaluated in rest space.
rigdata=bpy.data.armatures.new('Toto_Skeleton')
rig=bpy.data.objects.new('Skeleton',rigdata)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.show_in_front=True
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,parent,x,z,to,dx=0):
    b=rigdata.edit_bones.new(name)
    b.head=(x,0,z);b.tail=(x+dx,0,to)
    if parent:b.parent=rigdata.edit_bones[parent]
bone('Hips',None,0,.401,.493)
bone('Spine','Hips',0,.493,.635)
bone('Chest','Spine',0,.635,.79)
bone('Neck','Chest',0,.79,.89)
bone('Head','Neck',0,.89,1.63)
sides=[(-1,'Right'),(1,'Left')]
for s,k in sides:
    bone(k+'Arm','Chest',s*.244,.718,.556,s*.064)
    bone(k+'Forearm',k+'Arm',s*.308,.556,.422,s*.014)
    bone(k+'Hand',k+'Forearm',s*.322,.422,.34)
    bone(k+'UpperLeg','Hips',s*.112,.392,.247)
    bone(k+'LowerLeg',k+'UpperLeg',s*.112,.247,.103)
    bone(k+'Foot',k+'LowerLeg',s*.112,.103,.044)
bpy.ops.object.mode_set(mode='OBJECT')
def bind(m,name):
    obj=m.finish(name,False)
    obj.parent=rig
    mod=obj.modifiers.new('TotoRig','ARMATURE');mod.object=rig
    return obj
def blend(b,a,z0,z1):
    def w(p):
        t=max(0,min(1,(p.z-z0)/(z1-z0)))
        return {a:t,b:1-t}
    return w

m=Mesh();m.bone='Head'
m.loft('Skin',[(.824,.12,.14,0,-.079),(.84,.22,.206,0,-.062),(.89,.301,.281,0,-.038),(.97,.373,.342,0,-.017),
 (1.065,.429,.386),(1.155,.476,.412),(1.29,.51,.43,0,.01),(1.442,.505,.435,0,.016),
 (1.545,.483,.411,0,.026),(1.645,.401,.364,0,.038),(1.712,.299,.269,0,.05),(1.749,.16,.155,0,.05),(1.756,.043,.061,0,.04)],40,.795)
# Raised bridge and nose tip
m.loft('Skin',[(1.083,.022,.021,0,-.407),(1.102,.059,.041,0,-.423),(1.132,.069,.063,0,-.433),
 (1.163,.049,.052,0,-.429),(1.26,.025,.029,0,-.416),(1.293,.013,.015,0,-.41)],18,.94)
for s,k in sides:
    m.bulb('Skin',(s*.506,-.012,1.157),(.128,.091,.137),20,12,.81)
    m.bulb('Ear',(s*.536,-.086,1.166),(.069,.024,.085),16,10)
    m.pipe('Skin',[(s*x,-.11,z) for x,z in [(.54,1.118),(.508,1.15),(.515,1.184),(.547,1.199),(.563,1.181)]],[.009,.019,.018,.015,.008])
    # Wrap frames around broad temples
    path=[]
    for i in range(40):
        a=2*pi*i/40
        x=.193+.157*power(cos(a),.42)
        z=1.303+.09*power(sin(a),.48)
        path.append((s*x,-.492+.59*x*x,z))
    m.pipe('Frames',path,.021,10,True)
    m.pipe('Frames',[(s*.34,-.427,1.35),(s*.401,-.362,1.34),(s*.479,-.244,1.328),(s*.518,-.083,1.283),(s*.523,.032,1.275),(s*.52,.082,1.23)],[.023,.025,.021,.018,.018,.012],10)
    m.bulb('Chrome',(s*.344,-.44,1.348),(.011,.009,.011))
    # Cheek marks follow the changing facial section
    m.pipe('Hair',[(s*.326,-.365,1.214),(s*.305,-.37,1.155),(s*.27,-.369,1.101),(s*.174,-.354,1.018)],[.01,.012,.012,.003])
    m.bulb('Blush',(s*.24,-.366,1.118),(.066,.012,.024),16,8)
    # Separated locks swept from the centre, short and sparse at the rear
    for j in range(4):
        y=-.195+.065*j
        m.pipe('Hair',[(s*.012,y,1.649),(s*.062,y,1.738),(s*.136,y-.013,1.755+.005*j),(s*(.193+.01*j),y-.021,1.765+.012*j),(s*(.247+.024*j),y-.034,1.773+.018*j)],
            [.018,.042,.042,.029,.003],12)
m.pipe('Frames',[(-.051,-.49,1.335),(0,-.5,1.346),(.051,-.49,1.335)],.023,12)
head=bind(m,'Portrait')

# Separate expression mesh with named relative shape keys
m=Mesh();m.bone='Head';parts=[]
def feature(s,tag,fn):
    start=len(m.v);fn();parts.append((s,tag,range(start,len(m.v))))
for s,_ in sides:
    feature(s,'eye',lambda:m.bulb('Cloud',(s*.177,-.41,1.299),(.093,.032,.062),20,10))
    feature(s,'eye',lambda:m.bulb('Iris',(s*.166,-.437,1.298),(.049,.016,.056),18,10))
    feature(s,'eye',lambda:m.bulb('Frames',(s*.166,-.448,1.304),(.032,.011,.042),16,8))
    feature(s,'eye',lambda:m.bulb('Pearl',(s*.148,-.458,1.322),(.014,.006,.015),10,6))
    feature(s,'brow',lambda:m.pipe('Hair',[(s*x,-.426+.55*x*x,z) for x,z in [(.069,1.445),(.123,1.477),(.192,1.505),(.246,1.502),(.27,1.482)]],[.012,.022,.025,.022,.009],10))
feature(0,'mouth',lambda:m.bulb('Mouth',(0,-.368,1.014),(.094,.018,.031),24,10,.78,lambda p,a,i:p+V((0,1.25*p.x**2,2.35*p.x**2))))
feature(0,'mouth',lambda:m.bulb('Tongue',(0,-.385,1.005),(.047,.006,.01)))
face=bind(m,'Expression')
basis=face.shape_key_add(name='Basis')
for name,ey,brow,tilt,w,h,curve in [('Happy',.68,.012,-.17,1.12,1.48,.035),('Surprise',1.18,.06,-.16,.56,1.76,-.011),('Tired',.28,-.018,-.42,.94,.56,-.025),('Hit',.1,-.016,.28,.8,1.27,-.045),('Celebrate',.18,.04,-.24,1.28,1.75,.046),('Blink',.06,0,0,1,1,0)]:
    key=face.shape_key_add(name=name)
    for s,tag,rows in parts:
        for i in rows:
            p=key.data[i].co
            if tag=='eye':p.z=1.30+(p.z-1.30)*ey+(.12 if ey<.2 else 0)*(.065-abs(p.x-s*.177))
            if tag=='brow':p.z+=brow+tilt*(abs(p.x)-.17)
            if tag=='mouth':
                p.z=1.014+(p.z-1.014)*h+curve*(p.x/.094)**2
                p.x*=w;p.y-=.32*(p.z-1.014)
m=Mesh();m.bone=blend('Spine','Chest',.53,.72)
m.loft('Shirt',[(.385,.25,.158),(.398,.272,.175),(.422,.278,.18),(.46,.266,.177),(.58,.249,.173),(.697,.257,.164),(.74,.244,.144),(.783,.176,.117),(.797,.103,.089)],28,.78)
m.bone='Neck';m.bulb('Skin',(0,0,.819),(.106,.103,.119))
m.bone='Chest'
m.loft('Trim',[(.773,.167,.126),(.79,.16,.116),(.809,.123,.106)])
m.star((0,-.183,.588),.163,.039)
m.bone='Hips'
m.loft('Shorts',[(.291,.183,.104),(.33,.227,.137),(.391,.243,.149),(.427,.229,.139)],24,.7)
m.loft('Trim',[(.397,.272,.176),(.408,.277,.18)],28,.78)
for s,k in sides:
    x=.112*s
    m.bone=blend(k+'UpperLeg','Hips',.29,.402)
    m.loft('Shorts',[(.257,.1,.109,x),(.268,.111,.123,x),(.33,.121,.134,x),(.39,.117,.136,x)],20,.79)
    m.bone=k+'UpperLeg'
    m.loft('Shoes',[(.257,.107,.119,x),(.273,.111,.125,x)],20,.82)
    m.bone=blend(k+'LowerLeg',k+'UpperLeg',.218,.28)
    m.loft('Skin',[(.083,.059,.058,x),(.165,.071,.074,x),(.213,.075,.073,x),(.246,.078,.079,x),(.272,.081,.083,x),(.336,.084,.087,x)],18)
    m.bone=k+'LowerLeg'
    m.loft('Cloud',[(.092,.073,.076,x),(.152,.079,.083,x),(.16,.074,.08,x)],16)
    m.bone=k+'Foot'
    m.loft('Cloud',[(.008,.089,.132,x,-.042),(.018,.103,.153,x,-.042),(.041,.105,.155,x,-.042),(.05,.103,.154,x,-.042)],24,.66)
    m.loft('Shoes',[(.047,.104,.155,x,-.042),(.073,.102,.154,x,-.042),(.093,.096,.142,x,-.036),(.129,.086,.093,x,.003),(.14,.079,.086,x,.006)],24,.72)
    for j in range(2):
        m.pipe('Mint',[(x+t*.05,-.098-.028*j,.124-.012*j-.006*abs(t)) for t in [-1,0,1]],.008)
    m.box('Mint',(x,.095,.091),(.037,.018,.063),.007)
    m.bone=blend(k+'Arm','Chest',.71,.79)
    m.loft('Shirt',[(.575,.096,.1,s*.308),(.604,.108,.111,s*.305),(.705,.107,.113,s*.26),(.742,.095,.097,s*.244),(.771,.067,.071,s*.224),(.78,.031,.043,s*.202)],20)
    m.bone=k+'Arm'
    m.loft('Trim',[(.568,.103,.105,s*.309),(.589,.11,.112,s*.305)],20)
    m.bone=blend(k+'Forearm',k+'Arm',.526,.58)
    m.loft('Skin',[(.399,.052,.051,s*.322),(.443,.061,.062,s*.322),(.49,.07,.071,s*.317),(.545,.07,.07,s*.31),(.57,.072,.073,s*.306),(.632,.079,.078,s*.29)],18)
    m.bone=k+'Hand'
    m.bulb('Skin',(s*.325,0,.38),(.064,.072,.079),14,8,.85)
    for j in range(4):m.bulb('Skin',(s*.336,-.048+j*.032,.338+.006*abs(j-1)),(.049,.024,.039),10,6)
    m.bulb('Skin',(s*.304,-.061,.387),(.037,.032,.051))
body=bind(m,'Uniform')
# Per-bone basis conversion allows angles to be authored around common, anatomical axes.
def pose(name,rx=0,ry=0,rz=0,dz=0,dx=0,dy=0):
    p=rig.pose.bones[name]
    q=p.bone.matrix_local.to_quaternion()
    p.rotation_quaternion=q.inverted()@Euler(tuple(map(radians,(rx,ry,rz)))).to_quaternion()@q
    p.location=q.inverted()@V((dx,dy,dz))
rig.animation_data_create()
actions_cfg = dict(
    Idle=72, Run=18, Sprint=14, Jump=11, Fall=18, Land=6, Slide=18, Hit=10, Celebrate=28, Death=24,
    Walk=28, Jog=20, TurnLeft=16, TurnRight=16, Interact=30, LookAround=60, PhotoPose=36
)
for action,count in actions_cfg.items():
    act=bpy.data.actions.new(action);act.use_fake_user=True;rig.animation_data.action=act
    for frame in range(count+1):
        t=frame/count;a=2*pi*t;u=sin(a);v=cos(a)
        bob=lean=nod=twist=bank=0
        if action=='Idle':nod=u*2;twist=4*u;bob=.005*(1-v)
        if action in ['Run','Sprint']:
            fast=action=='Sprint';lean=18 if fast else 11;twist=u*9
            bob=.062*u*u-.009;nod=-lean*.82-3*cos(2*a);bank=3*u
        if action=='Walk':
            lean=3.5;twist=u*5.5;bob=.024*u*u-.004;nod=-2.5-1.5*cos(2*a);bank=1.6*u
        if action=='Jog':
            lean=7.5;twist=u*7.5;bob=.044*u*u-.006;nod=-5.5-2.2*cos(2*a);bank=2.3*u
        if action=='TurnLeft':
            twist=16*sin(t*pi);bank=-4*sin(t*pi);nod=-2*sin(t*pi);bob=.012*sin(t*pi)
        if action=='TurnRight':
            twist=-16*sin(t*pi);bank=4*sin(t*pi);nod=-2*sin(t*pi);bob=.012*sin(t*pi)
        if action=='Interact':
            lean=4*sin(t*pi);twist=-10*sin(t*pi);nod=-5*sin(t*pi)+3*sin(2*a);bob=.02*sin(t*pi)
        if action=='LookAround':
            twist=14*u;nod=-3+4*sin(2*a);bank=2*u;bob=.006*(1-v)
        if action=='PhotoPose':
            lean=-4;twist=10+4*u;bank=-5;nod=-4+2*v;bob=.015*(1-v)*.5
        if action=='Jump':lean=mix(19,0,t);nod=-15+6*t
        if action=='Fall':lean=8;nod=3+u*3
        if action=='Land':lean=24-14*t;nod=-lean*.62;bob=-.083*(1-t)
        if action=='Slide':lean=-87;nod=4+u;bob=-.181
        if action=='Hit':lean=-38*sin(t*pi*.6);bank=10*t;nod=-12;bob=-.061*t
        if action=='Death':lean=-28+49*t;bob=-.197*min(1,t*1.8);nod=30*t;bank=9*t
        if action=='Celebrate':bob=.15*(1-v)/2;twist=12*u;nod=-6+v*4
        pose('Hips',dz=bob);pose('Spine',lean*.66,bank,twist*.55)
        pose('Chest',lean*.34,0,twist*.45);pose('Neck',nod*.33);pose('Head',nod*.67,-bank*.5,-twist*.6)
        for s,k in sides:
            arm=-6;spread=3;elbow=-9;thigh=shin=foot=0
            if action=='Idle':arm+=u*4
            if action in ['Run','Sprint']:
                h=s*u;arm=h*(55 if fast else 44)+14;spread=14;elbow=-54-14*h
                thigh=-(59 if fast else 48)*h-15;shin=23+max(0,s*v)*49;foot=-thigh*.62-shin*.42
            if action=='Walk':
                h=s*u;arm=h*24+4;spread=6;elbow=-18-6*h
                thigh=-26*h-4;shin=10+max(0,s*v)*24;foot=-thigh*.55-shin*.35
            if action=='Jog':
                h=s*u;arm=h*36+10;spread=11;elbow=-42-10*h
                thigh=-38*h-10;shin=18+max(0,s*v)*38;foot=-thigh*.58-shin*.38
            if action=='TurnLeft':
                arm=s*10*sin(t*pi);spread=8;elbow=-14;thigh=(14 if s==1 else -8)*sin(t*pi);shin=max(0,thigh)*.9
            if action=='TurnRight':
                arm=-s*10*sin(t*pi);spread=8;elbow=-14;thigh=(14 if s==-1 else -8)*sin(t*pi);shin=max(0,thigh)*.9
            if action=='Interact':
                w=sin(t*pi)
                if k=='Right':arm=85*w+12*sin(3*a)*w;spread=24*w;elbow=-36*w
                else:arm=-8;spread=6;elbow=-14
            if action=='LookAround':
                arm=-6+u*5;spread=5;elbow=-12
            if action=='PhotoPose':
                if k=='Right':arm=110+6*u;spread=42;elbow=-52
                else:arm=-14;spread=22;elbow=-48
                thigh=(-10 if k=='Right' else 8);shin=(14 if k=='Right' else 4)
            if action=='Jump':arm=s*60-37*t;spread=33;elbow=-27;thigh=-32+s*43;shin=50;foot=-14
            if action=='Fall':arm=16;spread=68+5*u;elbow=-25;thigh=-23+s*18;shin=27+6*u
            if action=='Land':arm=25-25*t;spread=19;thigh=-44*(1-t);shin=-2*thigh;foot=thigh
            if action=='Slide':arm=132;spread=36;elbow=-11;thigh=-83+s*3;shin=9;foot=17
            if action=='Hit':arm=-53;spread=53;elbow=-20;thigh=-35;shin=24
            if action=='Death':arm=-22;spread=18;thigh=-90*t;shin=14*t;foot=12*t
            if action=='Celebrate':arm=2;spread=103+9*u;elbow=-65;thigh=-24*bob*5;shin=33*bob*5
            pose(k+'Arm',arm,-s*spread);pose(k+'Forearm',elbow);pose(k+'Hand',-4)
            pose(k+'UpperLeg',thigh);pose(k+'LowerLeg',shin);pose(k+'Foot',foot,0,s*5)
        for p in rig.pose.bones:
            for prop in ['rotation_quaternion','location']:p.keyframe_insert(data_path=prop,frame=frame,group=p.name)

# --- V2.1 Authentic Badminton (17) & Hong Quan / 洪拳 (15) Skeletal Actions (32 new, 49 total) ---
def _clamp01(x): return 0.0 if x < 0.0 else (1.0 if x > 1.0 else x)
def _smooth(x): x = _clamp01(x); return x * x * (3.0 - 2.0 * x)
def _seg(t, a, b): return _smooth((t - a) / max(1e-5, b - a))
def _keys(t, pts):
    """Piecewise smoothstep interpolation through [(time, value), ...]."""
    if t <= pts[0][0]: return pts[0][1]
    for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
        if t <= t1:
            return mix(v0, v1, _seg(t, t0, t1))
    return pts[-1][1]

v21_actions_cfg = dict(
    # 17 Badminton actions
    Badm_Idle=48, Badm_MoveFwd=18, Badm_MoveBack=20, Badm_MoveLeft=18, Badm_MoveRight=18,
    Badm_StartDash=12, Badm_Stop=12, Badm_Lunge=20, Badm_Serve=24, Badm_Forehand=20,
    Badm_Backhand=20, Badm_Clear=24, Badm_Lift=20, Badm_Drop=20, Badm_Smash=24,
    Badm_NetKill=16, Badm_Recover=16,
    # 15 Authentic Hong Quan (洪拳) actions
    HQ_Idle=48, HQ_Stance=36, HQ_StepFwd=18, HQ_StepBack=18,
    HQ_LightPunch1=16, HQ_LightPunch2=18, HQ_HeavyPunch=24, HQ_PalmStrike=24,
    HQ_Block=18, HQ_Dodge=18, HQ_ComboFinisher=30, HQ_Hit=14,
    HQ_Knockback=24, HQ_Recover=18, HQ_Victory=36,
)

for action, count in v21_actions_cfg.items():
    act = bpy.data.actions.new(action)
    act.use_fake_user = True
    rig.animation_data.action = act
    for frame in range(count + 1):
        t = frame / count
        a = 2 * pi * t
        u = sin(a)
        v = cos(a)
        # Defaults per frame
        dx = dy = bob = 0.0
        hips_rx = hips_ry = hips_rz = 0.0
        lean = bank = twist = nod = head_rz_extra = 0.0
        # Per-side dictionaries: Right (-1), Left (+1)
        arm = {'Right': -40.0, 'Left': -32.0}
        spread = {'Right': 20.0, 'Left': 22.0}
        arm_rz = {'Right': 0.0, 'Left': 0.0}
        elbow = {'Right': -60.0, 'Left': -48.0}
        fore_rz = {'Right': 0.0, 'Left': 0.0}
        hand_rx = {'Right': -10.0, 'Left': -8.0}
        hand_ry = {'Right': 0.0, 'Left': 0.0}
        thigh = {'Right': -26.0, 'Left': -26.0}
        leg_sp = {'Right': 12.0, 'Left': 12.0}
        leg_turn = {'Right': 8.0, 'Left': 8.0}
        shin = {'Right': 52.0, 'Left': 52.0}
        foot_rx = {'Right': -26.0, 'Left': -26.0}
        auto_flat = True

        # ===================== BADMINTON (17 ACTIONS) =====================
        if action == 'Badm_Idle':
            # Athletic split-step ready knees, racket poised center-front
            bnc = 0.5 * (1.0 - cos(2 * a))
            bob = -0.048 - 0.012 * bnc
            lean = 13.0 + 1.8 * bnc
            twist = -8.0 + 4.0 * u
            nod = -lean * 0.72 + 1.5 * u
            arm['Right'] = -52.0 - 4.0 * bnc; spread['Right'] = 18.0 + 3.0 * u; elbow['Right'] = -68.0; hand_rx['Right'] = -16.0
            arm['Left'] = -38.0 - 3.0 * bnc; spread['Left'] = 28.0; elbow['Left'] = -50.0; hand_rx['Left'] = -8.0
            for k in ('Right', 'Left'):
                thigh[k] = -30.0 - 5.0 * bnc; shin[k] = 60.0 + 10.0 * bnc; leg_sp[k] = 14.0; leg_turn[k] = 10.0

        elif action == 'Badm_MoveFwd':
            # Brisk forward athletic badminton stride, racket held ready ahead
            lean = 17.0; twist = -10.0 + 7.0 * u; bank = 2.5 * u
            bob = -0.025 + 0.045 * u * u; nod = -13.0 - 2.0 * cos(2 * a)
            arm['Right'] = -58.0 + 10.0 * u; spread['Right'] = 22.0; elbow['Right'] = -62.0; hand_rx['Right'] = -14.0
            arm['Left'] = -28.0 - 32.0 * u; spread['Left'] = 24.0; elbow['Left'] = -55.0 - 12.0 * u
            for s, k in sides:
                h = s * u
                thigh[k] = -44.0 * h - 18.0; shin[k] = 28.0 + max(0.0, s * v) * 46.0
                foot_rx[k] = -thigh[k] * 0.58 - shin[k] * 0.42; leg_sp[k] = 8.0
            auto_flat = False

        elif action == 'Badm_MoveBack':
            # Side-turned quick retreat to backcourt, racket raised high outside head ready overhead
            lean = 6.0; twist = -26.0 + 6.0 * u; bank = -4.0 + 3.0 * u
            bob = -0.032 + 0.038 * u * u; nod = -10.0; head_rz_extra = 22.0
            arm['Right'] = -36.0 + 8.0 * u; spread['Right'] = 122.0; elbow['Right'] = -32.0; hand_rx['Right'] = -12.0
            arm['Left'] = -52.0 - 18.0 * u; spread['Left'] = 38.0; elbow['Left'] = -42.0
            for s, k in sides:
                h = -s * u  # reverse footwork cadence
                thigh[k] = -36.0 * h - 14.0; shin[k] = 26.0 + max(0.0, -s * v) * 42.0
                foot_rx[k] = -thigh[k] * 0.56 - shin[k] * 0.44; leg_sp[k] = 14.0
            auto_flat = False

        elif action == 'Badm_MoveLeft':
            # Crisp lateral chasse shuffle toward Toto's LEFT (+X)
            hop = 0.5 * (1.0 - cos(2 * a))
            bob = -0.055 + 0.048 * hop; bank = 9.0 + 4.0 * u; lean = 14.0; twist = -6.0; nod = -10.0
            arm['Right'] = -54.0; spread['Right'] = 24.0 + 6.0 * u; elbow['Right'] = -64.0; hand_rx['Right'] = -16.0
            arm['Left'] = -44.0; spread['Left'] = 38.0 + 10.0 * hop; elbow['Left'] = -46.0
            leg_sp['Left'] = 24.0 + 16.0 * hop; leg_sp['Right'] = 12.0 + 14.0 * (1.0 - hop)
            thigh['Left'] = -34.0 - 8.0 * hop; shin['Left'] = 64.0 + 10.0 * hop
            thigh['Right'] = -28.0 - 6.0 * (1.0 - hop); shin['Right'] = 58.0 + 8.0 * (1.0 - hop)

        elif action == 'Badm_MoveRight':
            # Crisp lateral chasse shuffle toward Toto's RIGHT (-X)
            hop = 0.5 * (1.0 - cos(2 * a))
            bob = -0.055 + 0.048 * hop; bank = -9.0 - 4.0 * u; lean = 14.0; twist = -12.0; nod = -10.0
            arm['Right'] = -56.0; spread['Right'] = 38.0 + 12.0 * hop; elbow['Right'] = -54.0; hand_rx['Right'] = -14.0
            arm['Left'] = -42.0; spread['Left'] = 32.0 + 8.0 * u; elbow['Left'] = -50.0
            leg_sp['Right'] = 24.0 + 16.0 * hop; leg_sp['Left'] = 12.0 + 14.0 * (1.0 - hop)
            thigh['Right'] = -34.0 - 8.0 * hop; shin['Right'] = 64.0 + 10.0 * hop
            thigh['Left'] = -28.0 - 6.0 * (1.0 - hop); shin['Left'] = 58.0 + 8.0 * (1.0 - hop)

        elif action == 'Badm_StartDash':
            # Explosive split-step gather into sprint burst
            bob = _keys(t, [(0, -0.04), (0.28, -0.092), (0.68, -0.015), (1.0, -0.025)])
            lean = _keys(t, [(0, 12), (0.28, 22), (0.72, 28), (1.0, 20)])
            twist = _keys(t, [(0, -8), (0.3, -16), (0.75, 14), (1.0, 6)])
            nod = -lean * 0.72
            arm['Right'] = _keys(t, [(0, -50), (0.28, -32), (0.75, -72), (1.0, -58)])
            spread['Right'] = _keys(t, [(0, 20), (0.28, 34), (0.75, 18), (1.0, 22)])
            elbow['Right'] = _keys(t, [(0, -68), (0.28, -78), (0.75, -48), (1.0, -60)])
            arm['Left'] = _keys(t, [(0, -38), (0.28, -62), (0.75, 36), (1.0, 16)])
            elbow['Left'] = -58.0; spread['Left'] = 24.0
            thigh['Right'] = _keys(t, [(0, -30), (0.28, -50), (0.72, -58), (1.0, -38)])
            shin['Right'] = _keys(t, [(0, 60), (0.28, 96), (0.72, 54), (1.0, 46)])
            thigh['Left'] = _keys(t, [(0, -30), (0.28, -48), (0.72, 34), (1.0, 18)])
            shin['Left'] = _keys(t, [(0, 60), (0.28, 92), (0.72, 24), (1.0, 32)])
            leg_sp['Right'] = 14.0; leg_sp['Left'] = 14.0

        elif action == 'Badm_Stop':
            # Hard athletic braking plant
            bob = _keys(t, [(0, -0.03), (0.35, -0.088), (0.75, -0.055), (1.0, -0.048)])
            lean = _keys(t, [(0, 20), (0.35, -6), (0.75, 8), (1.0, 12)])
            twist = _keys(t, [(0, 10), (0.35, -18), (1.0, -8)])
            nod = -lean * 0.65
            arm['Right'] = _keys(t, [(0, -64), (0.35, -44), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 20), (0.35, 42), (1.0, 20)])
            elbow['Right'] = -58.0
            arm['Left'] = _keys(t, [(0, 12), (0.35, -24), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 22), (0.35, 48), (1.0, 28)])
            elbow['Left'] = -44.0
            thigh['Right'] = _keys(t, [(0, -48), (0.35, -56), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 48), (0.35, 76), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, 18), (0.35, -22), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 34), (0.35, 68), (1.0, 60)])
            leg_sp['Right'] = 16.0; leg_sp['Left'] = 16.0

        elif action == 'Badm_Lunge':
            # Deep iconic badminton net lunge with fully outstretched right arm
            p = _keys(t, [(0, 0), (0.28, 0.92), (0.58, 1.0), (1.0, 0)])
            bob = -0.045 - 0.078 * p; dy = -0.10 * p
            lean = 12.0 + 22.0 * p; twist = -8.0 + 28.0 * p; bank = -8.0 * p; nod = -lean * 0.78
            arm['Right'] = mix(-50.0, -82.0, p); spread['Right'] = mix(18.0, 10.0, p)
            elbow['Right'] = mix(-66.0, -8.0, p); hand_rx['Right'] = _keys(t, [(0, -14), (0.35, 16), (0.56, -24), (1.0, -14)])
            arm['Left'] = mix(-36.0, 52.0, p); spread['Left'] = mix(26.0, 46.0, p); elbow['Left'] = mix(-50.0, -18.0, p)
            thigh['Right'] = mix(-28.0, -68.0, p); shin['Right'] = mix(56.0, 74.0, p); leg_sp['Right'] = mix(12.0, 16.0, p)
            thigh['Left'] = mix(-28.0, 42.0, p); shin['Left'] = mix(56.0, 26.0, p); leg_sp['Left'] = mix(12.0, 18.0, p)

        elif action == 'Badm_Serve':
            # Authentic underarm badminton serve: left hand holds & releases shuttle, right hand sweeps cleanly
            bob = _keys(t, [(0, -0.042), (0.34, -0.062), (0.62, -0.028), (1.0, -0.045)])
            lean = _keys(t, [(0, 10), (0.34, 16), (0.62, 8), (1.0, 12)])
            twist = _keys(t, [(0, -16), (0.34, -26), (0.62, 16), (1.0, -8)])
            nod = _keys(t, [(0, 8), (0.34, 14), (0.62, -10), (1.0, -8)])
            # Left hand holds shuttlecock in front then drops it at t=0.35
            arm['Left'] = _keys(t, [(0, -56), (0.32, -62), (0.55, -24), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, -8), (0.32, -10), (0.55, 26), (1.0, 28)])
            elbow['Left'] = _keys(t, [(0, -34), (0.32, -26), (0.55, -48), (1.0, -50)])
            # Right arm draws smoothly back low then sweeps upward-forward through contact at t=0.55
            arm['Right'] = _keys(t, [(0, -24), (0.32, 36), (0.56, -74), (0.76, -88), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 18), (0.32, 22), (0.56, 8), (0.76, -8), (1.0, 18)])
            elbow['Right'] = _keys(t, [(0, -42), (0.32, -28), (0.56, -14), (0.76, -34), (1.0, -66)])
            hand_rx['Right'] = _keys(t, [(0, 8), (0.34, 28), (0.56, -28), (0.76, -18), (1.0, -14)])
            # Staggered service stance (left foot forward, right foot back)
            thigh['Left'] = _keys(t, [(0, -34), (0.34, -38), (0.62, -42), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 56), (0.34, 66), (0.62, 58), (1.0, 60)])
            thigh['Right'] = _keys(t, [(0, 14), (0.34, 20), (0.62, -10), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 32), (0.34, 38), (0.62, 46), (1.0, 60)])

        elif action == 'Badm_Forehand':
            # Full waist coil + right shoulder whip forehand drive!
            bob = _keys(t, [(0, -0.045), (0.30, -0.072), (0.54, -0.032), (1.0, -0.045)])
            lean = _keys(t, [(0, 12), (0.30, 8), (0.54, 18), (1.0, 12)])
            twist = _keys(t, [(0, -10), (0.30, -46), (0.56, 38), (0.78, 28), (1.0, -8)])
            bank = _keys(t, [(0, 0), (0.30, -10), (0.56, 8), (1.0, 0)])
            nod = -lean * 0.65; head_rz_extra = -twist * 0.55
            arm['Right'] = _keys(t, [(0, -50), (0.30, 26), (0.52, -84), (0.72, -76), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 20), (0.30, 74), (0.52, 26), (0.72, -24), (1.0, 18)])
            elbow['Right'] = _keys(t, [(0, -64), (0.30, -52), (0.52, -12), (0.72, -48), (1.0, -68)])
            fore_rz['Right'] = _keys(t, [(0, 0), (0.30, -35), (0.52, 40), (1.0, 0)])
            hand_rx['Right'] = _keys(t, [(0, -12), (0.30, 28), (0.54, -34), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.30, -68), (0.56, 22), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 26), (0.30, 18), (0.56, 44), (1.0, 28)])
            elbow['Left'] = _keys(t, [(0, -50), (0.30, -24), (0.56, -54), (1.0, -50)])
            thigh['Right'] = _keys(t, [(0, -30), (0.30, -44), (0.56, -22), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.30, 82), (0.56, 54), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -30), (0.30, -24), (0.56, -46), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 60), (0.30, 56), (0.56, 70), (1.0, 60)])
            leg_sp['Right'] = 18.0; leg_sp['Left'] = 18.0

        elif action == 'Badm_Backhand':
            # Cross-body backhand stroke: right shoulder turns toward net, whips open!
            bob = _keys(t, [(0, -0.045), (0.32, -0.078), (0.58, -0.025), (1.0, -0.045)])
            lean = _keys(t, [(0, 12), (0.32, 22), (0.58, 10), (1.0, 12)])
            twist = _keys(t, [(0, -8), (0.32, 48), (0.60, -36), (0.80, -24), (1.0, -8)])
            bank = _keys(t, [(0, 0), (0.32, 10), (0.60, -10), (1.0, 0)])
            nod = -lean * 0.65; head_rz_extra = -twist * 0.62
            arm['Right'] = _keys(t, [(0, -52), (0.32, -56), (0.56, -86), (0.76, -68), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 18), (0.32, -40), (0.56, 62), (0.76, 52), (1.0, 18)])
            elbow['Right'] = _keys(t, [(0, -68), (0.32, -88), (0.56, -12), (0.76, -34), (1.0, -68)])
            fore_rz['Right'] = _keys(t, [(0, 0), (0.32, 45), (0.56, -42), (1.0, 0)])
            hand_rx['Right'] = _keys(t, [(0, -16), (0.32, -26), (0.56, 26), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.32, 24), (0.58, -28), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 28), (0.32, 44), (0.58, 48), (1.0, 28)])
            elbow['Left'] = -46.0
            thigh['Right'] = _keys(t, [(0, -30), (0.32, -52), (0.58, -42), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.32, 84), (0.58, 62), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -30), (0.32, -16), (0.58, -28), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 60), (0.32, 54), (0.58, 56), (1.0, 60)])
            leg_sp['Right'] = 18.0; leg_sp['Left'] = 16.0

        elif action == 'Badm_Clear':
            # High overhead clear: wide trophy arc clearing chibi head + soaring upward strike!
            bob = _keys(t, [(0, -0.045), (0.28, -0.072), (0.52, 0.055), (0.78, -0.055), (1.0, -0.045)])
            lean = _keys(t, [(0, 12), (0.30, -14), (0.54, 14), (0.78, 16), (1.0, 12)])
            twist = _keys(t, [(0, -8), (0.30, -44), (0.54, 32), (1.0, -8)])
            bank = _keys(t, [(0, 0), (0.30, -10), (0.54, 10), (1.0, 0)])
            nod = _keys(t, [(0, -8), (0.30, -22), (0.54, -14), (1.0, -8)])
            # High abducted spread (135°->145°) keeps arm/racket completely clear of Toto's head!
            arm['Right'] = _keys(t, [(0, -52), (0.30, -18), (0.50, -56), (0.72, -78), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 22), (0.30, 134), (0.50, 142), (0.72, 24), (1.0, 22)])
            elbow['Right'] = _keys(t, [(0, -64), (0.30, -34), (0.50, -8), (0.72, -32), (1.0, -64)])
            hand_rx['Right'] = _keys(t, [(0, -14), (0.30, 24), (0.52, -36), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.30, -58), (0.54, 24), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 28), (0.30, 106), (0.54, 42), (1.0, 28)])
            elbow['Left'] = _keys(t, [(0, -50), (0.30, -14), (0.54, -50), (1.0, -50)])
            thigh['Right'] = _keys(t, [(0, -30), (0.30, -40), (0.52, -14), (0.78, -42), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.30, 76), (0.52, 24), (0.78, 72), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -30), (0.30, -18), (0.52, 16), (0.78, -22), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 60), (0.30, 48), (0.52, 30), (0.78, 54), (1.0, 60)])

        elif action == 'Badm_Lift':
            # Low defensive net lift: scoops shuttle high from knee level!
            bob = _keys(t, [(0, -0.045), (0.32, -0.098), (0.60, -0.032), (1.0, -0.045)])
            dy = _keys(t, [(0, 0), (0.36, -0.07), (0.70, -0.04), (1.0, 0)])
            lean = _keys(t, [(0, 12), (0.32, 26), (0.62, 10), (1.0, 12)])
            twist = _keys(t, [(0, -8), (0.32, -18), (0.62, 22), (1.0, -8)])
            nod = -lean * 0.72
            arm['Right'] = _keys(t, [(0, -50), (0.30, -14), (0.58, -108), (0.78, -92), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 18), (0.30, 32), (0.58, 12), (1.0, 18)])
            elbow['Right'] = _keys(t, [(0, -68), (0.30, -24), (0.58, -16), (1.0, -68)])
            hand_rx['Right'] = _keys(t, [(0, -14), (0.30, 34), (0.58, -34), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.32, 34), (0.62, 12), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 28), (0.32, 44), (1.0, 28)])
            elbow['Left'] = -34.0
            thigh['Right'] = _keys(t, [(0, -30), (0.34, -62), (0.65, -42), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.34, 80), (0.65, 62), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -30), (0.34, 24), (0.65, -14), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 60), (0.34, 34), (0.65, 48), (1.0, 60)])

        elif action == 'Badm_Drop':
            # Disguised overhead soft drop: high abducted prep -> delicate checked wrist tap!
            bob = _keys(t, [(0, -0.045), (0.32, -0.062), (0.52, 0.015), (1.0, -0.045)])
            lean = _keys(t, [(0, 12), (0.32, -8), (0.56, 10), (1.0, 12)])
            twist = _keys(t, [(0, -8), (0.32, -34), (0.58, 12), (1.0, -8)])
            nod = _keys(t, [(0, -8), (0.32, -18), (0.58, -6), (1.0, -8)])
            arm['Right'] = _keys(t, [(0, -52), (0.32, -24), (0.54, -64), (0.76, -68), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 22), (0.32, 134), (0.54, 108), (0.76, 52), (1.0, 22)])
            elbow['Right'] = _keys(t, [(0, -64), (0.32, -28), (0.54, -14), (0.76, -34), (1.0, -64)])
            fore_rz['Right'] = _keys(t, [(0, 0), (0.32, -18), (0.56, 26), (1.0, 0)])
            hand_rx['Right'] = _keys(t, [(0, -14), (0.32, 16), (0.56, -24), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.32, -52), (0.58, -22), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 28), (0.32, 92), (0.58, 36), (1.0, 28)])
            elbow['Left'] = -28.0
            thigh['Right'] = _keys(t, [(0, -30), (0.32, -36), (0.54, -20), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.32, 68), (0.54, 42), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -30), (0.32, -22), (0.54, -24), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 60), (0.32, 52), (0.54, 44), (1.0, 60)])

        elif action == 'Badm_Smash':
            # Explosive airborne jump smash! Wide high sky-reach clearing chibi head -> jackknife downward whip!
            bob = _keys(t, [(0, -0.045), (0.20, -0.098), (0.44, 0.255), (0.60, 0.145), (0.78, -0.072), (1.0, -0.045)])
            lean = _keys(t, [(0, 12), (0.20, 20), (0.42, -22), (0.60, 30), (0.80, 18), (1.0, 12)])
            twist = _keys(t, [(0, -8), (0.20, -24), (0.42, -50), (0.60, 44), (0.82, 18), (1.0, -8)])
            bank = _keys(t, [(0, 0), (0.42, -14), (0.60, 14), (1.0, 0)])
            nod = _keys(t, [(0, -8), (0.42, -18), (0.60, -12), (1.0, -8)])
            # High wide abduction (spread=146° at peak!) throws racket arm dramatically HIGH & CLEAR of head!
            arm['Right'] = _keys(t, [(0, -52), (0.20, -28), (0.42, -16), (0.54, -72), (0.66, -86), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 22), (0.20, 38), (0.42, 146), (0.54, 126), (0.66, 20), (1.0, 22)])
            elbow['Right'] = _keys(t, [(0, -64), (0.20, -58), (0.42, -28), (0.54, -6), (0.66, -24), (1.0, -64)])
            fore_rz['Right'] = _keys(t, [(0, 0), (0.42, -35), (0.56, 48), (1.0, 0)])
            hand_rx['Right'] = _keys(t, [(0, -14), (0.42, 30), (0.56, -44), (0.72, -22), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.20, -22), (0.42, -48), (0.60, 44), (1.0, -38)])
            spread['Left'] = _keys(t, [(0, 28), (0.42, 112), (0.60, 48), (1.0, 28)])
            elbow['Left'] = _keys(t, [(0, -50), (0.42, -14), (0.60, -52), (1.0, -50)])
            # Scissor kick tuck in midair then cushioned two-foot landing
            thigh['Right'] = _keys(t, [(0, -30), (0.20, -56), (0.44, 24), (0.60, -48), (0.78, -50), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.20, 102), (0.44, 88), (0.60, 56), (0.78, 86), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -30), (0.20, -54), (0.44, -36), (0.60, 22), (0.78, -42), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 60), (0.20, 100), (0.44, 72), (0.60, 74), (0.78, 80), (1.0, 60)])
            auto_flat = t < 0.22 or t > 0.75
            if not auto_flat:
                foot_rx['Right'] = 24.0; foot_rx['Left'] = 20.0

        elif action == 'Badm_NetKill':
            # Lightning-fast compact net-tape downward tap!
            bob = _keys(t, [(0, -0.025), (0.25, 0.055), (0.50, -0.052), (1.0, -0.045)])
            lean = _keys(t, [(0, 14), (0.25, 16), (0.50, 26), (1.0, 12)])
            twist = _keys(t, [(0, -16), (0.25, -24), (0.50, 20), (1.0, -8)])
            nod = -lean * 0.72
            arm['Right'] = _keys(t, [(0, -72), (0.24, -76), (0.48, -82), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 68), (0.24, 118), (0.48, 32), (1.0, 22)])
            elbow['Right'] = _keys(t, [(0, -36), (0.24, -22), (0.48, -8), (1.0, -64)])
            hand_rx['Right'] = _keys(t, [(0, 10), (0.24, 30), (0.48, -48), (1.0, -16)])
            arm['Left'] = _keys(t, [(0, -38), (0.24, 18), (0.48, 36), (1.0, -38)])
            spread['Left'] = 38.0; elbow['Left'] = -42.0
            thigh['Right'] = _keys(t, [(0, -32), (0.25, -24), (0.50, -52), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 60), (0.25, 34), (0.50, 74), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, -28), (0.25, -14), (0.50, 12), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 56), (0.25, 26), (0.50, 44), (1.0, 60)])

        elif action == 'Badm_Recover':
            # Smooth athletic hop-step recentering back into split-step ready stance
            bob = _keys(t, [(0, -0.092), (0.42, 0.028), (0.78, -0.062), (1.0, -0.048)])
            lean = _keys(t, [(0, 24), (0.45, 10), (1.0, 13)])
            twist = _keys(t, [(0, 22), (0.50, -4), (1.0, -8)])
            nod = -lean * 0.72
            arm['Right'] = _keys(t, [(0, -76), (0.50, -56), (1.0, -52)])
            spread['Right'] = _keys(t, [(0, 10), (0.50, 26), (1.0, 18)])
            elbow['Right'] = _keys(t, [(0, -20), (0.50, -58), (1.0, -68)])
            arm['Left'] = _keys(t, [(0, 32), (0.50, -16), (1.0, -38)])
            spread['Left'] = 28.0; elbow['Left'] = -48.0
            thigh['Right'] = _keys(t, [(0, -58), (0.42, -20), (0.78, -36), (1.0, -30)])
            shin['Right'] = _keys(t, [(0, 74), (0.42, 42), (0.78, 70), (1.0, 60)])
            thigh['Left'] = _keys(t, [(0, 24), (0.42, -22), (0.78, -36), (1.0, -30)])
            shin['Left'] = _keys(t, [(0, 36), (0.42, 44), (0.78, 70), (1.0, 60)])
            leg_sp['Right'] = 14.0; leg_sp['Left'] = 14.0

        # ===================== HONG QUAN / 洪拳 (15 ACTIONS) =====================
        elif action == 'HQ_Idle':
            # Rooted southern kung fu guard: left bridge hand extended, right fist chambered visibly at ribs!
            br = 0.5 * (1.0 - v)
            bob = -0.072 - 0.010 * br
            lean = 7.0 + 1.2 * br; twist = -18.0 + 3.0 * u; nod = -5.0 + 1.5 * u; head_rz_extra = 16.0
            # Left lead bridge palm probing forward-center
            arm['Left'] = -72.0 - 3.0 * br; spread['Left'] = 14.0; elbow['Left'] = -34.0
            fore_rz['Left'] = -55.0; hand_ry['Left'] = -42.0
            # Right fist tightly chambered clearly outside right ribs (抱拳于腰)
            arm['Right'] = 24.0 + 2.0 * br; spread['Right'] = 36.0; elbow['Right'] = -98.0; fore_rz['Right'] = 70.0
            # Solid medium-wide southern stance (left forward slightly, right braced)
            thigh['Left'] = -40.0 - 3.0 * br; shin['Left'] = 76.0 + 6.0 * br; leg_sp['Left'] = 18.0; leg_turn['Left'] = 14.0
            thigh['Right'] = -36.0 - 3.0 * br; shin['Right'] = 72.0 + 6.0 * br; leg_sp['Right'] = 20.0; leg_turn['Right'] = 18.0

        elif action == 'HQ_Stance':
            # Iconic 四平马步 (Four-Level Horse Stance): deep wide rooted stance, dz=-0.11, both fists visibly chambered!
            br = 0.5 * (1.0 - v)
            bob = -0.110 - 0.008 * br
            lean = 4.0 + 1.0 * br; twist = 0.0; nod = -4.0 + 1.0 * u
            for s, k in sides:
                arm[k] = 22.0 + 2.0 * br; spread[k] = 38.0; elbow[k] = -102.0
                fore_rz[k] = -s * 80.0; hand_rx[k] = 4.0
                thigh[k] = -52.0 - 2.0 * br; shin[k] = 96.0 + 4.0 * br
                leg_sp[k] = 28.0; leg_turn[k] = 16.0

        elif action == 'HQ_StepFwd':
            # Rooted 弓步 (Bow Stance) forward drive
            p = _keys(t, [(0, 0), (0.35, 1.0), (0.72, 1.0), (1.0, 0.2)])
            bob = mix(-0.072, -0.098, p); dy = -0.08 * p
            lean = mix(7.0, 14.0, p); twist = mix(-18.0, -24.0, p); nod = -lean * 0.68; head_rz_extra = -twist * 0.75
            arm['Left'] = mix(-68.0, -82.0, p); spread['Left'] = 8.0; elbow['Left'] = mix(-44.0, -24.0, p); fore_rz['Left'] = -60.0; hand_ry['Left'] = -46.0
            arm['Right'] = mix(42.0, 50.0, p); spread['Right'] = 16.0; elbow['Right'] = -114.0; fore_rz['Right'] = 75.0
            thigh['Left'] = mix(-40.0, -56.0, p); shin['Left'] = mix(76.0, 68.0, p); leg_sp['Left'] = 16.0; leg_turn['Left'] = 10.0
            thigh['Right'] = mix(-36.0, 34.0, p); shin['Right'] = mix(72.0, 16.0, p); leg_sp['Right'] = 18.0; leg_turn['Right'] = 22.0

        elif action == 'HQ_StepBack':
            # Agile 虚步 / 吊马 (Cat / Empty Stance) tactical retreat with double bridging guard
            p = _keys(t, [(0, 0), (0.36, 1.0), (0.74, 1.0), (1.0, 0.15)])
            bob = mix(-0.072, -0.088, p); dy = 0.08 * p
            lean = mix(7.0, 4.0, p); twist = mix(-18.0, -28.0, p); nod = -4.0; head_rz_extra = -twist * 0.75
            arm['Left'] = mix(-68.0, -78.0, p); spread['Left'] = mix(10.0, 4.0, p); elbow['Left'] = mix(-44.0, -68.0, p); fore_rz['Left'] = -40.0
            arm['Right'] = mix(42.0, -54.0, p); spread['Right'] = mix(16.0, 10.0, p); elbow['Right'] = mix(-110.0, -86.0, p); fore_rz['Right'] = 40.0
            # Weight sits heavily on rear right leg; front left leg touches light
            thigh['Right'] = mix(-36.0, -48.0, p); shin['Right'] = mix(72.0, 90.0, p); leg_sp['Right'] = 20.0
            thigh['Left'] = mix(-40.0, -24.0, p); shin['Left'] = mix(76.0, 38.0, p); leg_sp['Left'] = 10.0
            foot_rx['Left'] = mix(-36.0, 10.0, p); foot_rx['Right'] = -(thigh['Right'] + shin['Right'])
            auto_flat = False

        elif action == 'HQ_LightPunch1':
            # Crisp lead-hand 直冲拳 (Left thrust punch, opposite right fist pulled hard to waist!)
            bob = _keys(t, [(0, -0.072), (0.20, -0.095), (0.46, -0.084), (1.0, -0.072)])
            lean = _keys(t, [(0, 7), (0.20, 6), (0.46, 15), (1.0, 7)])
            twist = _keys(t, [(0, -16), (0.20, 14), (0.46, -34), (0.68, -28), (1.0, -18)])
            nod = -lean * 0.68; head_rz_extra = -twist * 0.78
            arm['Left'] = _keys(t, [(0, -64), (0.20, 26), (0.46, -90), (0.68, -86), (1.0, -68)])
            spread['Left'] = _keys(t, [(0, 10), (0.20, 14), (0.46, 2), (1.0, 10)])
            elbow['Left'] = _keys(t, [(0, -48), (0.20, -104), (0.46, -4), (0.68, -8), (1.0, -44)])
            fore_rz['Left'] = _keys(t, [(0, -35), (0.20, 70), (0.46, -85), (1.0, -45)])
            arm['Right'] = _keys(t, [(0, 36), (0.20, 18), (0.46, 52), (1.0, 42)])
            spread['Right'] = 16.0; elbow['Right'] = -114.0; fore_rz['Right'] = 80.0
            thigh['Left'] = _keys(t, [(0, -40), (0.46, -52), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 76), (0.46, 72), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -36), (0.46, 18), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 72), (0.46, 32), (1.0, 72)])
            leg_sp['Left'] = 18.0; leg_sp['Right'] = 20.0

        elif action == 'HQ_LightPunch2':
            # Powerful rear-hand reverse 冲拳 (Right straight punch, left fist snaps back to hip chamber!)
            bob = _keys(t, [(0, -0.076), (0.22, -0.100), (0.48, -0.088), (1.0, -0.072)])
            dy = _keys(t, [(0, 0), (0.48, -0.06), (1.0, 0)])
            lean = _keys(t, [(0, 10), (0.22, 8), (0.48, 17), (1.0, 7)])
            twist = _keys(t, [(0, -24), (0.22, -36), (0.48, 36), (0.70, 30), (1.0, -18)])
            nod = -lean * 0.68; head_rz_extra = -twist * 0.78
            arm['Right'] = _keys(t, [(0, 44), (0.22, 54), (0.48, -92), (0.70, -88), (1.0, 42)])
            spread['Right'] = _keys(t, [(0, 16), (0.22, 18), (0.48, 0), (1.0, 16)])
            elbow['Right'] = _keys(t, [(0, -112), (0.22, -116), (0.48, -4), (0.70, -8), (1.0, -110)])
            fore_rz['Right'] = _keys(t, [(0, 75), (0.22, 80), (0.48, 90), (1.0, 70)])
            arm['Left'] = _keys(t, [(0, -78), (0.22, -70), (0.48, 48), (0.70, 46), (1.0, -68)])
            spread['Left'] = _keys(t, [(0, 8), (0.48, 16), (1.0, 10)])
            elbow['Left'] = _keys(t, [(0, -26), (0.48, -114), (1.0, -44)])
            fore_rz['Left'] = _keys(t, [(0, -50), (0.48, -80), (1.0, -45)])
            thigh['Left'] = _keys(t, [(0, -44), (0.48, -56), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 74), (0.48, 68), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -20), (0.48, 32), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 62), (0.48, 22), (1.0, 72)])
            leg_sp['Left'] = 18.0; leg_sp['Right'] = 20.0

        elif action == 'HQ_HeavyPunch':
            # Deep rooted 弓步重炮拳: massive coil in low stance -> earth-shaking bow-stance right blast!
            bob = _keys(t, [(0, -0.072), (0.34, -0.116), (0.58, -0.095), (0.78, -0.095), (1.0, -0.072)])
            dy = _keys(t, [(0, 0), (0.34, 0.03), (0.58, -0.10), (0.78, -0.09), (1.0, 0)])
            lean = _keys(t, [(0, 7), (0.34, 12), (0.58, 22), (0.78, 20), (1.0, 7)])
            twist = _keys(t, [(0, -18), (0.34, -48), (0.58, 44), (0.78, 40), (1.0, -18)])
            nod = -lean * 0.72; head_rz_extra = -twist * 0.78
            arm['Right'] = _keys(t, [(0, 42), (0.34, 62), (0.56, -94), (0.78, -92), (1.0, 42)])
            spread['Right'] = _keys(t, [(0, 16), (0.34, 24), (0.56, -4), (0.78, -2), (1.0, 16)])
            elbow['Right'] = _keys(t, [(0, -110), (0.34, -118), (0.56, -3), (0.78, -6), (1.0, -110)])
            fore_rz['Right'] = _keys(t, [(0, 70), (0.34, 85), (0.56, 95), (1.0, 70)])
            arm['Left'] = _keys(t, [(0, -68), (0.34, -84), (0.56, 52), (0.78, 50), (1.0, -68)])
            spread['Left'] = _keys(t, [(0, 10), (0.34, 6), (0.56, 18), (1.0, 10)])
            elbow['Left'] = _keys(t, [(0, -44), (0.34, -18), (0.56, -116), (1.0, -44)])
            fore_rz['Left'] = _keys(t, [(0, -45), (0.56, -85), (1.0, -45)])
            thigh['Left'] = _keys(t, [(0, -40), (0.34, -52), (0.58, -64), (0.78, -62), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 76), (0.34, 96), (0.58, 72), (0.78, 72), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -36), (0.34, -46), (0.58, 42), (0.78, 40), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 72), (0.34, 92), (0.58, 12), (0.78, 14), (1.0, 72)])
            leg_sp['Left'] = 22.0; leg_sp['Right'] = 22.0; leg_turn['Left'] = 14.0; leg_turn['Right'] = 22.0

        elif action == 'HQ_PalmStrike':
            # Iconic 铁桥双推掌 (Iron-Bridge Dual Palm Thrust): both upright palms blast straight forward!
            bob = _keys(t, [(0, -0.072), (0.32, -0.116), (0.58, -0.090), (0.78, -0.090), (1.0, -0.072)])
            dy = _keys(t, [(0, 0), (0.32, 0.04), (0.58, -0.09), (0.78, -0.08), (1.0, 0)])
            lean = _keys(t, [(0, 7), (0.32, 4), (0.58, 18), (0.78, 16), (1.0, 7)])
            twist = _keys(t, [(0, -14), (0.32, 0), (0.58, 0), (1.0, -18)])
            nod = -lean * 0.72
            for s, k in sides:
                arm[k] = _keys(t, [(0, -20), (0.32, 36), (0.56, -88), (0.78, -86), (1.0, -68 if k == 'Left' else 42)])
                spread[k] = _keys(t, [(0, 14), (0.32, 22), (0.56, 10), (0.78, 10), (1.0, 10 if k == 'Left' else 16)])
                elbow[k] = _keys(t, [(0, -70), (0.32, -120), (0.56, -8), (0.78, -10), (1.0, -44 if k == 'Left' else -110)])
                # Exact matrix-verified upright pushing palms: Forearm rz = -s*90, Hand ry = -s*72!
                palm_w = _keys(t, [(0, 0), (0.28, 0.85), (0.56, 1.0), (0.78, 1.0), (1.0, 0)])
                fore_rz[k] = -s * 90.0 * palm_w
                hand_ry[k] = -s * 72.0 * palm_w
            thigh['Left'] = _keys(t, [(0, -40), (0.32, -54), (0.58, -60), (0.78, -58), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 76), (0.32, 98), (0.58, 70), (0.78, 70), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -36), (0.32, -52), (0.58, 36), (0.78, 34), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 72), (0.32, 96), (0.58, 16), (0.78, 18), (1.0, 72)])
            leg_sp['Left'] = 24.0; leg_sp['Right'] = 24.0

        elif action == 'HQ_Block':
            # Sturdy 沉桥格挡 (Crossed-Forearm Sinking Iron-Bridge Guard)
            p = _keys(t, [(0, 0), (0.22, 1.0), (0.48, 1.08), (0.75, 0.96), (1.0, 0)])
            bob = -0.072 - 0.038 * min(1.0, p)
            dy = 0.04 * max(0.0, p - 0.6)
            lean = 7.0 + 6.0 * p; twist = -18.0 - 8.0 * p; nod = 6.0 * p; head_rz_extra = 22.0 * min(1.0, p)
            # Both forearms cross tightly in front of face/chest like steel beams
            arm['Left'] = mix(-68.0, -78.0, min(1.0, p)); spread['Left'] = mix(10.0, -20.0, min(1.0, p))
            elbow['Left'] = mix(-44.0, -88.0, min(1.0, p)); fore_rz['Left'] = -35.0 * min(1.0, p)
            arm['Right'] = mix(42.0, -74.0, min(1.0, p)); spread['Right'] = mix(16.0, -18.0, min(1.0, p))
            elbow['Right'] = mix(-110.0, -92.0, min(1.0, p)); fore_rz['Right'] = 35.0 * min(1.0, p)
            for k in ('Right', 'Left'):
                thigh[k] = mix(-38.0, -52.0, min(1.0, p)); shin[k] = mix(74.0, 96.0, min(1.0, p))
                leg_sp[k] = mix(18.0, 26.0, min(1.0, p)); leg_turn[k] = 16.0

        elif action == 'HQ_Dodge':
            # Agile 梅花步闪避 (Plum-Blossom low evasive side-step)
            p = _keys(t, [(0, 0), (0.30, 1.0), (0.62, 0.95), (1.0, 0)])
            bob = -0.072 - 0.042 * p; dx = 0.12 * p
            lean = 7.0 + 18.0 * p; bank = 22.0 * p; twist = -18.0 - 20.0 * p; nod = -14.0 * p; head_rz_extra = 28.0 * p
            arm['Left'] = mix(-68.0, -52.0, p); spread['Left'] = mix(10.0, -10.0, p); elbow['Left'] = mix(-44.0, -96.0, p)
            arm['Right'] = mix(42.0, -34.0, p); spread['Right'] = mix(16.0, 26.0, p); elbow['Right'] = mix(-110.0, -82.0, p)
            thigh['Left'] = mix(-40.0, -56.0, p); shin['Left'] = mix(76.0, 98.0, p); leg_sp['Left'] = mix(18.0, 32.0, p)
            thigh['Right'] = mix(-36.0, -44.0, p); shin['Right'] = mix(72.0, 82.0, p); leg_sp['Right'] = mix(20.0, 14.0, p)

        elif action == 'HQ_ComboFinisher':
            # Dramatic 旋身虎爪重掌 (Spinning Tiger-Palm Heavy Finisher!)
            bob = _keys(t, [(0, -0.072), (0.26, -0.112), (0.44, 0.085), (0.60, -0.112), (0.80, -0.108), (1.0, -0.072)])
            dy = _keys(t, [(0, 0), (0.26, 0.05), (0.60, -0.11), (0.80, -0.10), (1.0, 0)])
            lean = _keys(t, [(0, 7), (0.26, 16), (0.44, 6), (0.60, 24), (0.80, 22), (1.0, 7)])
            twist = _keys(t, [(0, -18), (0.26, -68), (0.44, 0), (0.60, 52), (0.80, 46), (1.0, -18)])
            bank = _keys(t, [(0, 0), (0.26, -14), (0.60, 12), (0.80, 10), (1.0, 0)])
            nod = -lean * 0.72; head_rz_extra = -twist * 0.72
            # Right arm sweeps wide overhead into crushing forward-down tiger palm!
            arm['Right'] = _keys(t, [(0, 42), (0.26, 52), (0.44, -138), (0.60, -84), (0.80, -82), (1.0, 42)])
            spread['Right'] = _keys(t, [(0, 16), (0.26, 54), (0.44, 72), (0.60, 4), (0.80, 6), (1.0, 16)])
            elbow['Right'] = _keys(t, [(0, -110), (0.26, -64), (0.44, -22), (0.60, -8), (0.80, -10), (1.0, -110)])
            palm_w = _keys(t, [(0, 0), (0.42, 0.6), (0.60, 1.0), (0.80, 1.0), (1.0, 0)])
            fore_rz['Right'] = 90.0 * palm_w; hand_ry['Right'] = 74.0 * palm_w
            # Left arm flares dramatically behind-high for classic southern kung-fu hero silhouette!
            arm['Left'] = _keys(t, [(0, -68), (0.26, -72), (0.44, -30), (0.60, 62), (0.80, 56), (1.0, -68)])
            spread['Left'] = _keys(t, [(0, 10), (0.26, -12), (0.60, 52), (0.80, 48), (1.0, 10)])
            elbow['Left'] = _keys(t, [(0, -44), (0.60, -24), (1.0, -44)])
            # Explosive hop into deep low bow stance freeze
            thigh['Left'] = _keys(t, [(0, -40), (0.26, -54), (0.44, -26), (0.60, -68), (0.80, -64), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 76), (0.26, 98), (0.44, 58), (0.60, 76), (0.80, 74), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -36), (0.26, -48), (0.44, 18), (0.60, 44), (0.80, 40), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 72), (0.26, 92), (0.44, 54), (0.60, 14), (0.80, 16), (1.0, 72)])
            leg_sp['Left'] = 22.0; leg_sp['Right'] = 22.0

        elif action == 'HQ_Hit':
            # Crisp martial recoil stagger
            p = _keys(t, [(0, 0), (0.28, 1.0), (0.62, 0.55), (1.0, 0)])
            bob = -0.072 - 0.020 * p; dy = 0.06 * p
            lean = 7.0 - 38.0 * p; twist = -18.0 + 36.0 * p; bank = -10.0 * p; nod = -16.0 * p
            arm['Left'] = mix(-68.0, -38.0, p); spread['Left'] = mix(10.0, 52.0, p); elbow['Left'] = mix(-44.0, -24.0, p)
            arm['Right'] = mix(42.0, -30.0, p); spread['Right'] = mix(16.0, 56.0, p); elbow['Right'] = mix(-110.0, -28.0, p)
            thigh['Left'] = mix(-40.0, -24.0, p); shin['Left'] = mix(76.0, 56.0, p)
            thigh['Right'] = mix(-36.0, -42.0, p); shin['Right'] = mix(72.0, 82.0, p)

        elif action == 'HQ_Knockback':
            # Heavy boss impact knockback skid, boots digging into stone!
            bob = _keys(t, [(0, -0.06), (0.25, -0.03), (0.62, -0.112), (1.0, -0.078)])
            dy = _keys(t, [(0, 0), (0.30, 0.13), (0.72, 0.09), (1.0, 0.02)])
            lean = _keys(t, [(0, 6), (0.28, -54), (0.66, -20), (1.0, 10)])
            twist = _keys(t, [(0, -14), (0.30, 26), (0.70, 10), (1.0, -16)])
            bank = _keys(t, [(0, 0), (0.30, -14), (1.0, 0)])
            nod = _keys(t, [(0, -4), (0.30, -18), (0.70, 14), (1.0, -6)])
            for k in ('Right', 'Left'):
                arm[k] = _keys(t, [(0, -30), (0.30, -48), (0.66, -34), (1.0, -68 if k == 'Left' else 42)])
                spread[k] = _keys(t, [(0, 20), (0.30, 68), (0.66, 52), (1.0, 14)])
                elbow[k] = _keys(t, [(0, -50), (0.30, -18), (0.66, -42), (1.0, -44 if k == 'Left' else -110)])
            thigh['Left'] = _keys(t, [(0, -38), (0.30, -64), (0.66, -56), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 72), (0.30, 64), (0.66, 78), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -36), (0.30, -52), (0.66, -48), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 70), (0.30, 56), (0.66, 86), (1.0, 72)])
            leg_sp['Left'] = 22.0; leg_sp['Right'] = 22.0

        elif action == 'HQ_Recover':
            # Crisp martial spring back from low stance into HQ_Idle bridge guard
            bob = _keys(t, [(0, -0.115), (0.45, -0.025), (1.0, -0.072)])
            lean = _keys(t, [(0, 24), (0.45, 4), (1.0, 7)])
            twist = _keys(t, [(0, 18), (0.50, -8), (1.0, -18)])
            nod = -lean * 0.65; head_rz_extra = -twist * 0.72
            arm['Left'] = _keys(t, [(0, -28), (0.50, -58), (1.0, -68)])
            spread['Left'] = _keys(t, [(0, 42), (0.50, 20), (1.0, 10)])
            elbow['Left'] = _keys(t, [(0, -32), (1.0, -44)])
            arm['Right'] = _keys(t, [(0, -20), (0.50, 26), (1.0, 42)])
            spread['Right'] = _keys(t, [(0, 44), (1.0, 16)])
            elbow['Right'] = _keys(t, [(0, -40), (1.0, -110)])
            thigh['Left'] = _keys(t, [(0, -56), (0.45, -24), (1.0, -40)])
            shin['Left'] = _keys(t, [(0, 92), (0.45, 48), (1.0, 76)])
            thigh['Right'] = _keys(t, [(0, -54), (0.45, -24), (1.0, -36)])
            shin['Right'] = _keys(t, [(0, 90), (0.45, 48), (1.0, 72)])
            leg_sp['Left'] = 20.0; leg_sp['Right'] = 20.0

        elif action == 'HQ_Victory':
            # Proud traditional martial salute 抱拳礼 (Right fist meets Left open palm cleanly before chest star!)
            br = 0.5 * (1.0 - cos(2 * a))
            bob = _keys(t, [(0, -0.068), (0.28, 0.008), (0.56, 0.0), (1.0, 0.004 * br)])
            lean = _keys(t, [(0, 8), (0.28, -2), (0.56, 4), (0.76, 0), (1.0, 0)])
            twist = _keys(t, [(0, -14), (0.28, 0), (1.0, 0)])
            nod = _keys(t, [(0, -4), (0.34, -4), (0.58, 12), (0.82, 0), (1.0, 0)])
            # Sweep arms gracefully wide then crisply clasp fist-to-palm right in front of golden chest star!
            for s, k in sides:
                arm[k] = _keys(t, [(0, -36 if k == 'Left' else 24), (0.24, -42), (0.50, -76), (1.0, -76 - 2.0 * br)])
                spread[k] = _keys(t, [(0, 22), (0.24, 72), (0.50, 26), (1.0, 26)])
                # Rotate arms axially inward (arm_rz = -58) so elbow flexion brings hands horizontally together in center!
                arm_rz[k] = _keys(t, [(0, 0), (0.24, 0), (0.50, -72), (1.0, -72)])
                elbow[k] = _keys(t, [(0, -54), (0.24, -18), (0.50, -78), (1.0, -78)])
                fore_rz[k] = _keys(t, [(0, 0), (0.50, -s * 40.0), (1.0, -s * 40.0)])
                if k == 'Left':
                    hand_ry[k] = _keys(t, [(0, 0), (0.50, -36.0), (1.0, -36.0)])
                thigh[k] = _keys(t, [(0, -34), (0.30, -4), (1.0, -4)])
                shin[k] = _keys(t, [(0, 68), (0.30, 8), (1.0, 8)])
                leg_sp[k] = _keys(t, [(0, 18), (0.30, 4), (1.0, 4)])
                leg_turn[k] = 6.0

        # Apply full body pose cleanly
        pose('Hips', hips_rx, hips_ry, hips_rz, dz=bob, dx=dx, dy=dy)
        pose('Spine', lean * 0.62, bank, twist * 0.54)
        pose('Chest', lean * 0.38, 0, twist * 0.46)
        pose('Neck', nod * 0.35, 0, head_rz_extra * 0.35)
        pose('Head', nod * 0.65, -bank * 0.45, -twist * 0.25 + head_rz_extra * 0.65)
        for s, k in sides:
            pose(k + 'Arm', arm[k], -s * spread[k], s * arm_rz[k])
            pose(k + 'Forearm', elbow[k], 0, fore_rz[k])
            pose(k + 'Hand', hand_rx[k], hand_ry[k], 0)
            pose(k + 'UpperLeg', thigh[k], -s * leg_sp[k], s * leg_turn[k])
            pose(k + 'LowerLeg', shin[k], s * leg_sp[k] * 0.65, 0)
            frx = -(thigh[k] + shin[k]) if auto_flat else foot_rx[k]
            pose(k + 'Foot', frx, s * leg_sp[k] * 0.35, s * 5)
        for p in rig.pose.bones:
            for prop in ['rotation_quaternion', 'location']:
                p.keyframe_insert(data_path=prop, frame=frame, group=p.name)

# --- V2.4 Pilot (7) & Police (6) Career Skeletal Actions (13 new, 62 total; clips 0..48 untouched!) ---
v24_actions_cfg = dict(
    # 7 Pilot actions (49..55)
    Pilot_WalkToPlane=28, Pilot_Board=30, Pilot_SeatedIdle=48,
    Pilot_OperateInstruments=36, Pilot_ControlYoke=40, Pilot_Celebrate=32, Pilot_Disembark=30,
    # 6 Police actions (56..61)
    Police_PatrolIdle=48, Police_Salute=30, Police_Investigate=36,
    Police_AimFire=24, Police_TackleArrest=28, Police_Victory=36,
)

for action, count in v24_actions_cfg.items():
    act = bpy.data.actions.new(action)
    act.use_fake_user = True
    rig.animation_data.action = act
    for frame in range(count + 1):
        t = frame / count
        a = 2 * pi * t
        u = sin(a)
        v = cos(a)
        dx = dy = bob = 0.0
        hips_rx = hips_ry = hips_rz = 0.0
        lean = bank = twist = nod = head_ry = head_rz_extra = 0.0
        arm = {'Right': -8.0, 'Left': -8.0}
        spread = {'Right': 8.0, 'Left': 8.0}
        arm_rz = {'Right': 0.0, 'Left': 0.0}
        elbow = {'Right': -16.0, 'Left': -16.0}
        fore_rz = {'Right': 0.0, 'Left': 0.0}
        hand_rx = {'Right': -4.0, 'Left': -4.0}
        hand_ry = {'Right': 0.0, 'Left': 0.0}
        thigh = {'Right': 0.0, 'Left': 0.0}
        leg_sp = {'Right': 4.0, 'Left': 4.0}
        leg_turn = {'Right': 5.0, 'Left': 5.0}
        shin = {'Right': 0.0, 'Left': 0.0}
        foot_rx = {'Right': 0.0, 'Left': 0.0}
        auto_flat = True

        # ===================== PILOT (7 ACTIONS: 49..55) =====================
        if action == 'Pilot_WalkToPlane':
            # Confident heroic ace-pilot tarmac walk: proud upright chest, cool swagger!
            lean = -1.5 + 1.2 * cos(2 * a)
            twist = 6.5 * u
            bank = 2.8 * u
            bob = 0.028 * u * u - 0.004
            nod = -2.0 - 1.5 * cos(2 * a)
            for s, k in sides:
                h = s * u
                arm[k] = 26.0 * h - 4.0
                spread[k] = 10.0
                elbow[k] = -20.0 - 8.0 * h
                thigh[k] = -28.0 * h - 4.0
                shin[k] = 12.0 + max(0.0, s * v) * 26.0
                foot_rx[k] = -thigh[k] * 0.55 - shin[k] * 0.35
                leg_sp[k] = 5.0
            auto_flat = False

        elif action == 'Pilot_Board':
            # Athletic cockpit boarding: step up -> grip sill -> swing leg over -> settle into pilot seat!
            bob = _keys(t, [(0, 0.0), (0.25, 0.09), (0.55, 0.06), (0.82, -0.14), (1.0, -0.14)])
            dy = _keys(t, [(0, 0.0), (0.30, -0.06), (0.65, -0.04), (1.0, 0.0)])
            lean = _keys(t, [(0, 6), (0.28, 22), (0.58, 16), (0.85, -3), (1.0, -4)])
            twist = _keys(t, [(0, 0), (0.28, -14), (0.58, 18), (0.85, 0), (1.0, 0)])
            bank = _keys(t, [(0, 0), (0.30, -10), (0.60, 10), (1.0, 0)])
            nod = _keys(t, [(0, 4), (0.30, 10), (0.65, -4), (1.0, -3)])
            # Both hands grip cockpit rim while climbing, then settle neatly onto yoke & throttle
            arm['Left'] = _keys(t, [(0, -24), (0.28, -74), (0.60, -56), (1.0, -68)])
            spread['Left'] = _keys(t, [(0, 12), (0.28, 32), (0.60, 26), (1.0, 8)])
            elbow['Left'] = _keys(t, [(0, -22), (0.28, -42), (0.60, -54), (1.0, -34)])
            arm['Right'] = _keys(t, [(0, -20), (0.28, -68), (0.60, -62), (1.0, -72)])
            spread['Right'] = _keys(t, [(0, 12), (0.28, 30), (0.60, 24), (1.0, 6)])
            elbow['Right'] = _keys(t, [(0, -20), (0.28, -46), (0.60, -48), (1.0, -30)])
            # Left leg steps up first, then right leg swings over cockpit rim into seated bend!
            thigh['Left'] = _keys(t, [(0, -10), (0.26, -78), (0.58, -58), (0.85, -84), (1.0, -84)])
            shin['Left'] = _keys(t, [(0, 14), (0.26, 86), (0.58, 64), (0.85, 74), (1.0, 74)])
            leg_sp['Left'] = _keys(t, [(0, 6), (0.26, 18), (0.85, 11), (1.0, 11)])
            thigh['Right'] = _keys(t, [(0, 8), (0.26, -12), (0.56, -86), (0.85, -84), (1.0, -84)])
            shin['Right'] = _keys(t, [(0, 10), (0.26, 22), (0.56, 88), (0.85, 74), (1.0, 74)])
            leg_sp['Right'] = _keys(t, [(0, 6), (0.56, 24), (0.85, 11), (1.0, 11)])
            foot_rx['Left'] = _keys(t, [(0, 0), (0.26, 12), (0.85, 14), (1.0, 14)])
            foot_rx['Right'] = _keys(t, [(0, 0), (0.56, 18), (0.85, 14), (1.0, 14)])
            auto_flat = False

        elif action == 'Pilot_SeatedIdle':
            # Alert seated ace-pilot idle in cockpit: seated bend, smooth breathing, scanning gauges & horizon!
            br = 0.5 * (1.0 - v)
            bob = -0.14 + 0.005 * br
            lean = -4.0 + 1.5 * br
            twist = 3.0 * u
            bank = 1.5 * u
            nod = -3.0 + 3.5 * sin(2 * a)
            head_rz_extra = 12.0 * u
            # Hands poised cleanly on twin-horn yoke handles!
            arm['Right'] = -82.0 - 2.0 * br; spread['Right'] = -6.0; arm_rz['Right'] = -6.0; elbow['Right'] = -14.0; hand_rx['Right'] = -6.0
            arm['Left'] = -80.0 - 2.0 * br; spread['Left'] = -6.0; arm_rz['Left'] = -6.0; elbow['Left'] = -16.0; hand_rx['Left'] = -6.0
            for k in ('Right', 'Left'):
                thigh[k] = -84.0; shin[k] = 74.0; foot_rx[k] = 14.0; leg_sp[k] = 11.0; leg_turn[k] = 8.0
            auto_flat = False

        elif action == 'Pilot_OperateInstruments':
            # Seated pre-flight checklist: left hand steadies yoke, right hand flips 3 cockpit toggles & throttles!
            bob = -0.14 + 0.004 * sin(2 * a)
            lean = _keys(t, [(0, -4), (0.22, 8), (0.52, 10), (0.78, 6), (1.0, -4)])
            twist = _keys(t, [(0, 0), (0.24, 12), (0.52, -8), (0.78, 10), (1.0, 0)])
            nod = _keys(t, [(0, -2), (0.24, 8), (0.52, 4), (0.78, -6), (1.0, -2)])
            head_rz_extra = _keys(t, [(0, 0), (0.24, 14), (0.52, -10), (0.78, 12), (1.0, 0)])
            # Left hand stays steady on throttle/yoke
            arm['Left'] = _keys(t, [(0, -68), (0.45, -76), (0.75, -62), (1.0, -68)])
            spread['Left'] = 14.0; elbow['Left'] = -34.0
            # Right hand taps instrument dials & switches sequentially (t=0.22, 0.50, 0.76)
            arm['Right'] = _keys(t, [(0, -72), (0.22, -96), (0.36, -80), (0.52, -104), (0.65, -84), (0.78, -92), (1.0, -72)])
            spread['Right'] = _keys(t, [(0, 6), (0.22, -10), (0.52, 14), (0.78, -6), (1.0, 6)])
            elbow['Right'] = _keys(t, [(0, -30), (0.22, -12), (0.36, -34), (0.52, -10), (0.65, -30), (0.78, -14), (1.0, -30)])
            hand_rx['Right'] = _keys(t, [(0, -10), (0.22, 18), (0.52, 22), (0.78, 16), (1.0, -10)])
            for k in ('Right', 'Left'):
                thigh[k] = -84.0; shin[k] = 74.0; foot_rx[k] = 14.0; leg_sp[k] = 11.0
            auto_flat = False

        elif action == 'Pilot_ControlYoke':
            # Active seated flying: both hands gripping yoke, banking left/right & pitching cleanly with rudder work!
            roll = u
            pitch = sin(2 * a)
            bob = -0.14 + 0.006 * pitch
            lean = -3.0 + 6.5 * pitch
            bank = 9.0 * roll
            twist = 6.0 * roll
            nod = -4.0 - 4.0 * pitch
            head_ry = -6.0 * roll
            head_rz_extra = 8.0 * roll
            # Twin hands grip yoke horns directly (±0.21, 0.94, 0.54 in aircraft coords) while steering roll & pitch!
            arm['Right'] = -82.0 - 8.0 * pitch - 10.0 * roll
            spread['Right'] = -6.0 + 4.0 * roll
            arm_rz['Right'] = -6.0
            elbow['Right'] = -14.0 + 8.0 * pitch - 6.0 * roll
            hand_rx['Right'] = -8.0 + 8.0 * roll

            arm['Left'] = -82.0 - 8.0 * pitch + 10.0 * roll
            spread['Left'] = -6.0 - 4.0 * roll
            arm_rz['Left'] = -6.0
            elbow['Left'] = -14.0 + 8.0 * pitch + 6.0 * roll
            hand_rx['Left'] = -8.0 - 8.0 * roll

            # Coordinated rudder pedal leg presses!
            thigh['Right'] = -84.0 + 5.0 * roll; shin['Right'] = 74.0 - 8.0 * roll; foot_rx['Right'] = 14.0 + 10.0 * roll
            thigh['Left'] = -84.0 - 5.0 * roll; shin['Left'] = 74.0 + 8.0 * roll; foot_rx['Left'] = 14.0 - 10.0 * roll
            leg_sp['Right'] = 11.0; leg_sp['Left'] = 11.0
            auto_flat = False

        elif action == 'Pilot_Celebrate':
            # Triumphant ace-pilot celebration! High energy fist-pump & joyful bounce!
            hop = 0.5 * (1.0 - v)
            bob = 0.09 * hop
            lean = -5.0 + 3.0 * u
            twist = 14.0 * u
            bank = -5.0 * u
            nod = -8.0 + 5.0 * v
            # Right arm pumps skyward WIDE & CLEAR of chibi head, left arm flares out heroically!
            arm['Right'] = -22.0 - 8.0 * hop; spread['Right'] = 136.0 + 12.0 * hop; elbow['Right'] = -28.0 - 18.0 * hop
            arm['Left'] = -26.0 + 10.0 * u; spread['Left'] = 104.0 + 10.0 * hop; elbow['Left'] = -36.0
            thigh['Right'] = -22.0 * hop; shin['Right'] = 36.0 * hop; leg_sp['Right'] = 10.0
            thigh['Left'] = -18.0 * hop; shin['Left'] = 30.0 * hop; leg_sp['Left'] = 10.0

        elif action == 'Pilot_Disembark':
            # Crisp climb-out from cockpit back onto tarmac!
            bob = _keys(t, [(0, -0.14), (0.25, -0.02), (0.55, 0.08), (0.82, -0.03), (1.0, 0.0)])
            dy = _keys(t, [(0, 0.0), (0.45, -0.05), (0.85, -0.02), (1.0, 0.0)])
            lean = _keys(t, [(0, -4), (0.28, 16), (0.58, 18), (0.85, 8), (1.0, 0)])
            twist = _keys(t, [(0, 0), (0.35, -16), (0.65, 12), (1.0, 0)])
            bank = _keys(t, [(0, 0), (0.40, 10), (0.72, -6), (1.0, 0)])
            nod = -lean * 0.55
            arm['Right'] = _keys(t, [(0, -72), (0.28, -42), (0.58, -56), (1.0, -8)])
            spread['Right'] = _keys(t, [(0, 6), (0.28, 28), (0.58, 34), (1.0, 8)])
            elbow['Right'] = _keys(t, [(0, -30), (0.28, -52), (0.58, -32), (1.0, -14)])
            arm['Left'] = _keys(t, [(0, -68), (0.28, -44), (0.58, -58), (1.0, -8)])
            spread['Left'] = _keys(t, [(0, 10), (0.28, 30), (0.58, 32), (1.0, 8)])
            elbow['Left'] = _keys(t, [(0, -34), (0.28, -52), (0.58, -30), (1.0, -14)])
            thigh['Right'] = _keys(t, [(0, -84), (0.35, -86), (0.65, -24), (0.84, -18), (1.0, 0)])
            shin['Right'] = _keys(t, [(0, 74), (0.35, 88), (0.65, 34), (0.84, 34), (1.0, 0)])
            leg_sp['Right'] = _keys(t, [(0, 11), (0.35, 24), (0.84, 8), (1.0, 4)])
            thigh['Left'] = _keys(t, [(0, -84), (0.35, -62), (0.65, -66), (0.84, -18), (1.0, 0)])
            shin['Left'] = _keys(t, [(0, 74), (0.35, 68), (0.65, 72), (0.84, 34), (1.0, 0)])
            leg_sp['Left'] = _keys(t, [(0, 11), (0.65, 18), (0.84, 8), (1.0, 4)])
            foot_rx['Right'] = _keys(t, [(0, 14), (0.35, 16), (0.82, 0), (1.0, 0)])
            foot_rx['Left'] = _keys(t, [(0, 14), (0.65, 12), (0.82, 0), (1.0, 0)])
            auto_flat = t > 0.78

        # ===================== POLICE (6 ACTIONS: 56..61) =====================
        elif action == 'Police_PatrolIdle':
            # Sharp vigilant officer patrol idle: proud shoulders, left hand near belt, attentive scan!
            br = 0.5 * (1.0 - v)
            bob = -0.008 - 0.006 * br
            lean = -1.5 + 1.0 * br
            twist = 4.0 * u
            nod = -2.0 + 1.5 * sin(2 * a)
            head_rz_extra = 14.0 * u
            # Left hand rests coolly near tactical belt, right hand poised ready by hip/blaster
            arm['Left'] = 10.0 + 2.0 * br; spread['Left'] = 24.0; arm_rz['Left'] = -28.0; elbow['Left'] = -58.0
            arm['Right'] = -10.0 - 3.0 * br; spread['Right'] = 14.0; elbow['Right'] = -26.0
            for k in ('Right', 'Left'):
                thigh[k] = -8.0 - 2.0 * br; shin[k] = 16.0 + 4.0 * br; leg_sp[k] = 10.0; leg_turn[k] = 8.0

        elif action == 'Police_Salute':
            # Crisp heroic cartoon officer salute! Right arm abducts high-wide clear of chibi head to temple!
            p = _keys(t, [(0, 0), (0.24, 1.0), (0.76, 1.0), (1.0, 0)])
            bob = 0.010 * p
            lean = -3.0 * p
            nod = -4.0 * p
            # High-abducted wide salute arc (spread=118°, arm=-24°, elbow=-68°): hand stops crisply beside right cheek/temple with ZERO head clipping!
            arm['Right'] = mix(-8.0, -24.0, p)
            spread['Right'] = mix(10.0, 118.0, p)
            arm_rz['Right'] = mix(0.0, 18.0, p)
            elbow['Right'] = mix(-16.0, -68.0, p)
            fore_rz['Right'] = -20.0 * p
            hand_rx['Right'] = -10.0 * p
            # Left arm snaps sharply to side at attention
            arm['Left'] = mix(-8.0, 2.0, p); spread['Left'] = mix(10.0, 6.0, p); elbow['Left'] = mix(-16.0, -8.0, p)
            for k in ('Right', 'Left'):
                thigh[k] = mix(-8.0, -2.0, p); shin[k] = mix(16.0, 4.0, p); leg_sp[k] = mix(10.0, 3.0, p)

        elif action == 'Police_Investigate':
            # Keen cartoon detective clue inspection: leaning forward low, sweeping right hand & scanning!
            scan = u
            bob = -0.068 - 0.008 * cos(2 * a)
            lean = 24.0 + 3.0 * cos(2 * a)
            twist = -10.0 + 12.0 * scan
            bank = 4.0 * scan
            nod = -8.0 + 6.0 * sin(2 * a)
            head_ry = 8.0 * scan
            head_rz_extra = 10.0 * scan
            # Right hand extends forward-down inspecting clue/magnifying glass, left braced on hip
            arm['Right'] = -68.0 - 8.0 * sin(2 * a); spread['Right'] = 14.0 + 12.0 * scan; elbow['Right'] = -28.0
            hand_rx['Right'] = 14.0
            arm['Left'] = 24.0; spread['Left'] = 28.0; arm_rz['Left'] = -25.0; elbow['Left'] = -64.0
            thigh['Left'] = -44.0; shin['Left'] = 76.0; leg_sp['Left'] = 14.0
            thigh['Right'] = -28.0; shin['Right'] = 60.0; leg_sp['Right'] = 16.0

        elif action == 'Police_AimFire':
            # Dynamic cartoon tactical stun-blaster aim & fire! Crisp recoil kick at t=0.44 -> rapid re-aim!
            rec = _keys(t, [(0, 0), (0.34, 0), (0.44, 1.0), (0.64, 0.15), (1.0, 0)])
            aim_in = _keys(t, [(0, 0.35), (0.18, 1.0), (0.85, 1.0), (1.0, 0.65)])
            bob = -0.056 + 0.012 * rec
            dy = 0.035 * rec
            lean = 12.0 * aim_in - 10.0 * rec
            twist = 14.0 * aim_in - 6.0 * rec
            nod = -lean * 0.72
            head_rz_extra = -twist * 0.78
            # Right arm extends straight ahead aiming Gear_PoliceBlaster, kicking sharply up on discharge!
            arm['Right'] = mix(-48.0, -88.0, aim_in) - 18.0 * rec
            spread['Right'] = mix(12.0, -14.0, aim_in) + 4.0 * rec
            elbow['Right'] = mix(-42.0, -6.0, aim_in) - 10.0 * rec
            hand_rx['Right'] = -6.0 - 12.0 * rec
            # Left support hand braces cleanly toward right wrist
            arm['Left'] = mix(-38.0, -86.0, aim_in) - 14.0 * rec
            spread['Left'] = mix(14.0, -24.0, aim_in)
            arm_rz['Left'] = -12.0 * aim_in
            elbow['Left'] = mix(-44.0, -16.0, aim_in) - 10.0 * rec
            # Solid athletic shooting stance (left foot forward, right braced back)
            thigh['Left'] = -46.0; shin['Left'] = 68.0; leg_sp['Left'] = 14.0
            thigh['Right'] = 14.0; shin['Right'] = 34.0; leg_sp['Right'] = 18.0

        elif action == 'Police_TackleArrest':
            # Heroic cartoon capture lunge + snap-cuff finish!
            bob = _keys(t, [(0, -0.03), (0.22, -0.09), (0.44, -0.10), (0.68, -0.06), (1.0, -0.01)])
            dy = _keys(t, [(0, 0), (0.38, -0.14), (0.68, -0.10), (1.0, 0)])
            lean = _keys(t, [(0, 8), (0.36, 32), (0.66, 18), (1.0, 2)])
            twist = _keys(t, [(0, -10), (0.36, 14), (0.66, -8), (1.0, 0)])
            nod = -lean * 0.68
            # Both arms reach forward wide to grab suspect -> snap sharply together center-front to cuff!
            for s, k in sides:
                arm[k] = _keys(t, [(0, -34), (0.32, -88), (0.58, -76), (1.0, -14)])
                spread[k] = _keys(t, [(0, 24), (0.32, 34), (0.58, -16), (1.0, 12)])
                arm_rz[k] = _keys(t, [(0, 0), (0.58, -42), (1.0, 0)])
                elbow[k] = _keys(t, [(0, -44), (0.32, -12), (0.58, -68), (1.0, -24)])
            thigh['Right'] = _keys(t, [(0, -22), (0.36, -64), (0.68, -48), (1.0, -8)])
            shin['Right'] = _keys(t, [(0, 42), (0.36, 78), (0.68, 66), (1.0, 16)])
            thigh['Left'] = _keys(t, [(0, -18), (0.36, 32), (0.68, 12), (1.0, -8)])
            shin['Left'] = _keys(t, [(0, 36), (0.36, 22), (0.68, 32), (1.0, 16)])
            leg_sp['Right'] = 16.0; leg_sp['Left'] = 16.0

        elif action == 'Police_Victory':
            # Justice-served heroic officer victory pose: left hand on hip, right arm triumphantly raised!
            hop = 0.5 * (1.0 - v)
            bob = 0.045 * hop
            lean = -4.0 + 2.0 * u
            twist = 8.0 + 6.0 * u
            bank = -4.0
            nod = -5.0 + 3.5 * v
            # Right hand raised triumphantly WIDE & CLEAR of chibi head presenting badge/blaster, left hand proudly on hip!
            arm['Right'] = -24.0 - 6.0 * hop; spread['Right'] = 132.0 + 8.0 * hop; elbow['Right'] = -24.0 - 10.0 * hop
            arm['Left'] = 16.0; spread['Left'] = 34.0; arm_rz['Left'] = -32.0; elbow['Left'] = -72.0
            thigh['Right'] = -14.0 - 8.0 * hop; shin['Right'] = 24.0 + 12.0 * hop; leg_sp['Right'] = 12.0
            thigh['Left'] = -10.0 - 6.0 * hop; shin['Left'] = 18.0 + 10.0 * hop; leg_sp['Left'] = 12.0

        pose('Hips', hips_rx, hips_ry, hips_rz, dz=bob, dx=dx, dy=dy)
        pose('Spine', lean * 0.62, bank, twist * 0.54)
        pose('Chest', lean * 0.38, 0, twist * 0.46)
        pose('Neck', nod * 0.35, head_ry * 0.35, head_rz_extra * 0.35)
        pose('Head', nod * 0.65, -bank * 0.45 + head_ry * 0.65, -twist * 0.25 + head_rz_extra * 0.65)
        for s, k in sides:
            pose(k + 'Arm', arm[k], -s * spread[k], s * arm_rz[k])
            pose(k + 'Forearm', elbow[k], 0, fore_rz[k])
            pose(k + 'Hand', hand_rx[k], hand_ry[k], 0)
            pose(k + 'UpperLeg', thigh[k], -s * leg_sp[k], s * leg_turn[k])
            pose(k + 'LowerLeg', shin[k], s * leg_sp[k] * 0.65, 0)
            frx = -(thigh[k] + shin[k]) if auto_flat else foot_rx[k]
            pose(k + 'Foot', frx, s * leg_sp[k] * 0.35, s * 5)
        for p in rig.pose.bones:
            for prop in ['rotation_quaternion', 'location']:
                p.keyframe_insert(data_path=prop, frame=frame, group=p.name)

rig.animation_data.action=bpy.data.actions['Idle'];scene.frame_start=0;scene.frame_end=72;scene.frame_set(0)
save('Toto')
export('Toto',[rig,head,face,body],True,False)
