"""Toto Run V2.4 • Original Stylized Cartoon Suspect / Civilian NPC Builder (Blender 4.5.9 LTS).
Height: ~1.72m, facing Blender -Y (maps to Unity +Z).
Rig: 17 named bones (exact humanoid names matching Toto: Hips, Spine, Chest, Neck, Head,
     Left/Right + Arm, Forearm, Hand, UpperLeg, LowerLeg, Foot).
Skinned Meshes (3, atlas=False Swatches materials so Unity can tint Phantom/Trickster/Civilian cleanly!):
  NPC_Body    (hoodie/striped jacket, joggers, sneakers, hands)
  NPC_Head    (expressive friendly cartoon head + hair — clean civilian look when NPC_MaskHat is hidden!)
  NPC_MaskHat (removable bandit knit beanie + domino eye mask — enabled for suspects, hidden for civilians!)
Actions (8):
  NPC_Idle, NPC_Patrol, NPC_Alert, NPC_Escape, NPC_Stagger, NPC_Surrender, NPC_Arrested, NPC_CivilianWave
Exports:
  ArtSource/SuspectNPC.blend
  Assets/_Toto/Art/Police/SuspectNPC.fbx
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from studio import *
from mathutils import Euler

# ==============================================================================
# 1. Armature Construction (17 Named Humanoid Bones, Facing Blender -Y)
# ==============================================================================
rigdata = bpy.data.armatures.new('SuspectNPC_Skeleton')
rig = bpy.data.objects.new('Skeleton', rigdata)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.show_in_front = True
bpy.ops.object.mode_set(mode='EDIT')

def bone(name, parent, x, z, to, dx=0):
    b = rigdata.edit_bones.new(name)
    b.head = (x, 0.0, z)
    b.tail = (x + dx, 0.0, to)
    if parent:
        b.parent = rigdata.edit_bones[parent]

bone('Hips',  None,    0.0, 0.78, 0.90)
bone('Spine', 'Hips',  0.0, 0.90, 1.08)
bone('Chest', 'Spine', 0.0, 1.08, 1.28)
bone('Neck',  'Chest', 0.0, 1.28, 1.36)
bone('Head',  'Neck',  0.0, 1.36, 1.70)

sides = [(-1, 'Right'), (1, 'Left')]
for s, k in sides:
    bone(k + 'Arm',      'Chest',        s * 0.225, 1.23, 0.98, s * 0.055)
    bone(k + 'Forearm',  k + 'Arm',      s * 0.280, 0.98, 0.75, s * 0.015)
    bone(k + 'Hand',     k + 'Forearm',  s * 0.295, 0.75, 0.62)
    bone(k + 'UpperLeg', 'Hips',         s * 0.115, 0.78, 0.43)
    bone(k + 'LowerLeg', k + 'UpperLeg', s * 0.115, 0.43, 0.11)
    bone(k + 'Foot',     k + 'LowerLeg', s * 0.115, 0.11, 0.03)

bpy.ops.object.mode_set(mode='OBJECT')

def bind(m, name):
    obj = m.finish(name, atlas=False)
    obj.parent = rig
    mod = obj.modifiers.new('NPCRig', 'ARMATURE')
    mod.object = rig
    return obj

def blend_z(b, a, z0, z1):
    def w(p):
        t = max(0.0, min(1.0, (p.z - z0) / (z1 - z0)))
        if t <= 0.001: return {b: 1.0}
        if t >= 0.999: return {a: 1.0}
        return {a: t, b: 1.0 - t}
    return w

# ==============================================================================
# 2. NPC_Body: Stylized Cartoon Hoodie Jacket, Striped Accent, Joggers & Sneakers
# ==============================================================================
m = Mesh()

# Hoodie torso (Shirt main + Trim accent stripe + Blue hood collar)
m.bone = blend_z('Spine', 'Chest', 0.96, 1.18)
m.loft('Shirt', [
    (0.80, 0.205, 0.145),
    (0.86, 0.220, 0.155),
    (1.02, 0.218, 0.152),
    (1.16, 0.235, 0.156),
    (1.24, 0.215, 0.138),
    (1.29, 0.130, 0.100),
], 24, 0.78)
# Playful horizontal chest stripes (gives instant bandit/sporty cartoon vibe!)
m.loft('Trim', [(1.04, 0.226, 0.160), (1.10, 0.234, 0.162)], 24, 0.78)
m.loft('LineWhite', [(0.94, 0.222, 0.158), (0.98, 0.224, 0.158)], 24, 0.78)

# Hoodie front kangaroo pocket & folded hood resting behind neck
m.bone = 'Spine'
m.box('Trim', (0, -0.148, 0.90), (0.24, 0.048, 0.12), 0.018)
m.bone = 'Chest'
m.loft('Trim', [(1.25, 0.155, 0.125, 0, 0.01), (1.30, 0.142, 0.118, 0, 0.02)], 20, 0.80)
m.bulb('Shirt', (0, 0.115, 1.24), (0.175, 0.110, 0.095), 16, 8, 0.82)
# Hoodie drawstrings
for s, _ in sides:
    m.pipe('LineWhite', [(s * 0.042, -0.120, 1.26), (s * 0.048, -0.160, 1.16), (s * 0.045, -0.162, 1.09)], 0.008, 6)

# Neck column
m.bone = 'Neck'
m.bulb('Skin', (0, 0, 1.32), (0.072, 0.072, 0.088), 16, 8)

# Pelvis / jogger waist
m.bone = 'Hips'
m.loft('Shorts', [
    (0.68, 0.180, 0.125),
    (0.76, 0.212, 0.146),
    (0.83, 0.215, 0.148),
], 22, 0.76)
m.loft('ScoreboardDark', [(0.80, 0.222, 0.154), (0.83, 0.222, 0.154)], 22, 0.78)

# Limbs (Right s=-1, Left s=+1)
for s, k in sides:
    # Arms & Sleeves
    m.bone = blend_z(k + 'Arm', 'Chest', 1.18, 1.26)
    m.loft('Shirt', [
        (0.98, 0.072, 0.076, s * 0.278),
        (1.10, 0.082, 0.084, s * 0.258),
        (1.22, 0.086, 0.088, s * 0.228),
        (1.26, 0.056, 0.062, s * 0.205),
    ], 16)
    m.bone = blend_z(k + 'Forearm', k + 'Arm', 0.94, 1.02)
    m.loft('Shirt', [
        (0.78, 0.058, 0.060, s * 0.294),
        (0.88, 0.066, 0.068, s * 0.288),
        (0.99, 0.072, 0.074, s * 0.278),
    ], 16)
    m.bone = k + 'Forearm'
    m.loft('Trim', [(0.75, 0.060, 0.062, s * 0.295), (0.80, 0.063, 0.065, s * 0.294)], 14)
    # Stylized cartoon hand
    m.bone = k + 'Hand'
    m.bulb('Skin', (s * 0.296, 0, 0.70), (0.048, 0.056, 0.066), 12, 8, 0.84)
    for j in range(4):
        m.bulb('Skin', (s * 0.304, -0.034 + j * 0.022, 0.642 + 0.004 * abs(j - 1)), (0.032, 0.017, 0.032), 8, 6)
    m.bulb('Skin', (s * 0.278, -0.046, 0.695), (0.026, 0.024, 0.038), 8, 6)

    # Jogger Pants Legs (UpperLeg -> LowerLeg)
    lx = s * 0.115
    m.bone = blend_z(k + 'UpperLeg', 'Hips', 0.66, 0.79)
    m.loft('Shorts', [
        (0.43, 0.076, 0.080, lx),
        (0.58, 0.094, 0.100, lx),
        (0.74, 0.104, 0.108, lx),
    ], 18, 0.84)
    m.bone = blend_z(k + 'LowerLeg', k + 'UpperLeg', 0.39, 0.48)
    m.loft('Shorts', [
        (0.14, 0.058, 0.062, lx),
        (0.28, 0.068, 0.074, lx),
        (0.44, 0.078, 0.082, lx),
    ], 16, 0.85)
    m.bone = k + 'LowerLeg'
    m.loft('LineWhite', [(0.11, 0.056, 0.058, lx), (0.16, 0.062, 0.064, lx)], 14)

    # Chunky Cartoon Sneakers planted cleanly at Z=0!
    m.bone = k + 'Foot'
    m.loft('LineWhite', [
        (0.002, 0.068, 0.115, lx, -0.038),
        (0.032, 0.074, 0.124, lx, -0.038),
    ], 18, 0.68)
    m.loft('Shoes', [
        (0.030, 0.074, 0.122, lx, -0.036),
        (0.068, 0.068, 0.110, lx, -0.026),
        (0.112, 0.058, 0.068, lx,  0.004),
    ], 18, 0.74)
    m.pipe('LineWhite', [(lx - 0.038, -0.096, 0.072), (lx, -0.106, 0.078), (lx + 0.038, -0.096, 0.072)], 0.007, 6)

body_ob = bind(m, 'NPC_Body')

# ==============================================================================
# 3. NPC_Head: Friendly Expressive Cartoon Head + Hair (looks 100% civilian when mask hidden!)
# ==============================================================================
m = Mesh()
m.bone = 'Head'

# Rounded expressive cartoon head (Z = 1.35 .. 1.71, radius ~0.185m)
m.loft('Skin', [
    (1.345, 0.078, 0.086, 0, -0.020),
    (1.375, 0.128, 0.132, 0, -0.016),
    (1.435, 0.168, 0.164, 0, -0.006),
    (1.515, 0.188, 0.182, 0,  0.000),
    (1.595, 0.182, 0.178, 0,  0.006),
    (1.660, 0.145, 0.144, 0,  0.012),
    (1.698, 0.082, 0.082, 0,  0.014),
    (1.712, 0.024, 0.026, 0,  0.012),
], 28, 0.84)

# Cute cartoon nose & ears
m.bulb('Skin', (0, -0.186, 1.495), (0.028, 0.026, 0.026), 12, 8)
for s, _ in sides:
    m.bulb('Skin', (s * 0.188, 0.002, 1.505), (0.038, 0.028, 0.046), 12, 8)
    m.bulb('Ear',  (s * 0.194, -0.016, 1.505), (0.018, 0.012, 0.026), 10, 6)

# Friendly expressive eyes, brows, blush & cheerful mouth
for s, _ in sides:
    m.bulb('Cloud',  (s * 0.068, -0.162, 1.535), (0.036, 0.018, 0.034), 14, 8)
    m.bulb('Iris',   (s * 0.066, -0.174, 1.534), (0.022, 0.012, 0.026), 12, 8)
    m.bulb('Frames', (s * 0.066, -0.182, 1.536), (0.013, 0.008, 0.017), 10, 6)
    m.bulb('Pearl',  (s * 0.058, -0.188, 1.545), (0.006, 0.004, 0.007), 8, 6)
    m.pipe('Hair', [
        (s * 0.032, -0.168, 1.584),
        (s * 0.068, -0.170, 1.594),
        (s * 0.104, -0.150, 1.584),
    ], [0.008, 0.011, 0.007], 6)
    m.bulb('Blush', (s * 0.095, -0.155, 1.475), (0.028, 0.008, 0.013), 10, 6)

m.bulb('Mouth', (0, -0.162, 1.430), (0.044, 0.012, 0.015), 14, 6)

# Neat sculpted cartoon student hair cap & friendly front bangs (tucked cleanly inside beanie radius!)
m.loft('Hair', [
    (1.500, 0.188, 0.184, 0,  0.036),
    (1.585, 0.194, 0.188, 0,  0.018),
    (1.660, 0.160, 0.158, 0,  0.014),
    (1.706, 0.095, 0.095, 0,  0.014),
    (1.722, 0.028, 0.028, 0,  0.012),
], 22, 0.85)
# Cute side bangs framing forehead
for j in range(5):
    bx = (j - 2) * 0.045
    m.pipe('Hair', [
        (bx, -0.06, 1.67),
        (bx * 1.05, -0.145, 1.645),
        (bx * 1.10, -0.175, 1.595),
    ], [0.028, 0.024, 0.010], 8)

head_ob = bind(m, 'NPC_Head')

# ==============================================================================
# 4. NPC_MaskHat: Removable Bandit Knit Beanie + Cartoon Domino Eye Mask!
#    Enabled for Suspects; disabled cleanly for innocent Campus Civilians!
# ==============================================================================
m = Mesh()
m.bone = 'Head'

# Cozy knit bandit beanie cap sitting cleanly over NPC_Head hair (with zero z-fighting!)
m.loft('ScoreboardDark', [
    (1.575, 0.210, 0.205, 0, 0.008),
    (1.615, 0.214, 0.208, 0, 0.008),
], 24, 0.84)
m.loft('Trim', [
    (1.608, 0.216, 0.210, 0, 0.008),
    (1.630, 0.214, 0.208, 0, 0.008),
], 24, 0.84)
m.loft('ScoreboardDark', [
    (1.625, 0.206, 0.200, 0, 0.012),
    (1.690, 0.182, 0.178, 0, 0.018),
    (1.745, 0.120, 0.118, 0, 0.026),
    (1.775, 0.036, 0.036, 0, 0.032),
], 24, 0.84)
# Playful bandit beanie pom-pom on top!
m.bulb('Trim', (0, 0.034, 1.792), (0.044, 0.044, 0.040), 12, 8)

# Classic cartoon Domino Eye Mask wrapping snugly around eyes (leaving eyes visibly peeking out!)
# Upper & lower mask contour bands + side wing tips + rear knotted tie ribbons!
mask_top = [
    (-0.145, -0.130, 1.552),
    (-0.088, -0.172, 1.572),
    ( 0.000, -0.186, 1.556),
    ( 0.088, -0.172, 1.572),
    ( 0.145, -0.130, 1.552),
]
mask_bot = [
    (-0.142, -0.132, 1.514),
    (-0.086, -0.176, 1.498),
    ( 0.000, -0.188, 1.512),
    ( 0.086, -0.176, 1.498),
    ( 0.142, -0.132, 1.514),
]
m.pipe('Frames', mask_top, [0.014, 0.018, 0.017, 0.018, 0.014], 8)
m.pipe('Frames', mask_bot, [0.013, 0.016, 0.015, 0.016, 0.013], 8)
# Nose bridge & outer side wings of domino mask
m.bulb('Frames', (0, -0.186, 1.535), (0.024, 0.015, 0.028), 10, 6)
for s, _ in sides:
    m.bulb('Frames', (s * 0.132, -0.144, 1.534), (0.028, 0.018, 0.034), 10, 6)
    # Mask strap wrapping cleanly around head to knot at back
    m.pipe('Frames', [
        (s * 0.142, -0.132, 1.534),
        (s * 0.194, -0.020, 1.536),
        (s * 0.174,  0.115, 1.536),
        (s * 0.055,  0.192, 1.534),
        (0.0,        0.200, 1.534),
    ], 0.011, 6)
    # Playful fluttering mask tie tails behind head!
    m.pipe('Frames', [
        (0.0, 0.200, 1.534),
        (s * 0.048, 0.245, 1.500),
        (s * 0.085, 0.285, 1.455),
    ], [0.012, 0.011, 0.005], 6)
m.bulb('Frames', (0, 0.202, 1.534), (0.022, 0.018, 0.020), 8, 6)

mask_ob = bind(m, 'NPC_MaskHat')

# ==============================================================================
# 5. 8 Expressive Skeletal Animations
# ==============================================================================
def pose(name, rx=0, ry=0, rz=0, dz=0, dx=0, dy=0):
    p = rig.pose.bones[name]
    q = p.bone.matrix_local.to_quaternion()
    p.rotation_quaternion = q.inverted() @ Euler(tuple(map(radians, (rx, ry, rz)))).to_quaternion() @ q
    p.location = q.inverted() @ V((dx, dy, dz))

def _clamp01(x): return 0.0 if x < 0.0 else (1.0 if x > 1.0 else x)
def _smooth(x): x = _clamp01(x); return x * x * (3.0 - 2.0 * x)
def _seg(t, a, b): return _smooth((t - a) / max(1e-5, b - a))
def _keys(t, pts):
    if t <= pts[0][0]: return pts[0][1]
    for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
        if t <= t1:
            return mix(v0, v1, _seg(t, t0, t1))
    return pts[-1][1]

rig.animation_data_create()

npc_actions_cfg = dict(
    NPC_Idle=48, NPC_Patrol=28, NPC_Alert=22, NPC_Escape=16,
    NPC_Stagger=20, NPC_Surrender=32, NPC_Arrested=36, NPC_CivilianWave=36,
)

for action, count in npc_actions_cfg.items():
    act = bpy.data.actions.new(action)
    act.use_fake_user = True
    rig.animation_data.action = act
    for frame in range(count + 1):
        t = frame / count
        a = 2 * pi * t
        u = sin(a)
        v = cos(a)
        dx = dy = bob = 0.0
        lean = bank = twist = nod = head_ry = head_rz = 0.0
        arm = {'Right': -6.0, 'Left': -6.0}
        spread = {'Right': 6.0, 'Left': 6.0}
        arm_rz = {'Right': 0.0, 'Left': 0.0}
        elbow = {'Right': -14.0, 'Left': -14.0}
        hand_rx = {'Right': -4.0, 'Left': -4.0}
        thigh = {'Right': -4.0, 'Left': -4.0}
        leg_sp = {'Right': 4.0, 'Left': 4.0}
        shin = {'Right': 8.0, 'Left': 8.0}
        foot_rx = {'Right': -4.0, 'Left': -4.0}
        auto_flat = True

        if action == 'NPC_Idle':
            # Natural casual idle with breathing & subtle look-around
            br = 0.5 * (1.0 - v)
            bob = -0.008 - 0.008 * br
            lean = 1.5 + 1.2 * br; twist = 5.0 * u; nod = -1.5 + 2.0 * sin(2 * a); head_rz = 10.0 * u
            for k in ('Right', 'Left'):
                arm[k] = -6.0 + 3.0 * u; spread[k] = 7.0; elbow[k] = -16.0
                thigh[k] = -6.0 - 2.0 * br; shin[k] = 12.0 + 4.0 * br; leg_sp[k] = 6.0

        elif action == 'NPC_Patrol':
            # Natural brisk campus walk / sneaky patrol stride
            lean = 5.0; twist = 7.0 * u; bank = 2.4 * u
            bob = -0.010 + 0.032 * u * u; nod = -3.5 - 2.0 * cos(2 * a)
            for s, k in sides:
                h = s * u
                arm[k] = 28.0 * h - 4.0; spread[k] = 8.0; elbow[k] = -22.0 - 8.0 * h
                thigh[k] = -32.0 * h - 6.0; shin[k] = 14.0 + max(0.0, s * v) * 32.0
                foot_rx[k] = -thigh[k] * 0.56 - shin[k] * 0.42; leg_sp[k] = 5.0
            auto_flat = False

        elif action == 'NPC_Alert':
            # Comical startled double-take hop!
            bob = _keys(t, [(0, -0.01), (0.24, 0.11), (0.55, -0.08), (1.0, -0.05)])
            dy = _keys(t, [(0, 0), (0.35, 0.08), (1.0, 0.04)])
            lean = _keys(t, [(0, 2), (0.24, -14), (0.60, 14), (1.0, 12)])
            twist = _keys(t, [(0, 0), (0.28, -18), (0.65, 14), (1.0, 0)])
            nod = _keys(t, [(0, 0), (0.24, -14), (0.65, 4), (1.0, -4)])
            for k in ('Right', 'Left'):
                arm[k] = _keys(t, [(0, -6), (0.24, -68), (0.65, -36), (1.0, -28)])
                spread[k] = _keys(t, [(0, 6), (0.24, 58), (0.65, 24), (1.0, 20)])
                elbow[k] = _keys(t, [(0, -14), (0.24, -68), (0.65, -52), (1.0, -46)])
                thigh[k] = _keys(t, [(0, -6), (0.24, -22), (0.60, -34), (1.0, -24)])
                shin[k] = _keys(t, [(0, 12), (0.24, 44), (0.60, 64), (1.0, 46)])
                leg_sp[k] = 12.0

        elif action == 'NPC_Escape':
            # High-energy frantic cartoon getaway sprint!
            lean = 22.0; twist = 13.0 * u; bank = 4.5 * u
            bob = -0.020 + 0.075 * u * u; nod = -16.0 - 3.5 * cos(2 * a); head_rz = 14.0 * sin(a * 0.5)
            for s, k in sides:
                h = s * u
                arm[k] = 62.0 * h - 12.0; spread[k] = 18.0; elbow[k] = -68.0 - 16.0 * h
                thigh[k] = -58.0 * h - 16.0; shin[k] = 28.0 + max(0.0, s * v) * 62.0
                foot_rx[k] = -thigh[k] * 0.58 - shin[k] * 0.44; leg_sp[k] = 8.0
            auto_flat = False

        elif action == 'NPC_Stagger':
            # Crisp stun-blaster hit stagger & dizzy wobble
            p = _keys(t, [(0, 0), (0.26, 1.0), (0.62, 0.72), (1.0, 0.15)])
            wob = sin(t * 6 * pi) * p
            bob = -0.01 - 0.08 * p; dy = 0.12 * p
            lean = -32.0 * p + 6.0 * wob; bank = 14.0 * wob; twist = 26.0 * p; nod = -20.0 * p; head_rz = 18.0 * wob
            for s, k in sides:
                arm[k] = mix(-6.0, -48.0, p) + s * 16.0 * wob
                spread[k] = mix(6.0, 66.0, p)
                elbow[k] = mix(-14.0, -30.0, p)
                thigh[k] = mix(-6.0, -34.0, p); shin[k] = mix(12.0, 64.0, p); leg_sp[k] = 14.0

        elif action == 'NPC_Surrender':
            # Classic hands-up surrender loop! Both arms clearly wide & high outside head, nervous knees & side glances!
            shrug = 0.5 * (1.0 - v)
            bob = -0.055 - 0.012 * shrug
            lean = -4.0 + 2.0 * shrug; twist = 4.0 * u; nod = 4.0 + 3.0 * u; head_rz = 18.0 * u
            for k in ('Right', 'Left'):
                arm[k] = -32.0 - 4.0 * shrug
                spread[k] = 138.0 + 6.0 * shrug
                elbow[k] = -34.0 - 6.0 * shrug
                hand_rx[k] = 16.0
                thigh[k] = -24.0 - 4.0 * shrug; shin[k] = 48.0 + 8.0 * shrug; leg_sp[k] = 10.0

        elif action == 'NPC_Arrested':
            # Hands cuffed closely behind lower back, sheepish slumped head & gentle sway!
            br = 0.5 * (1.0 - v)
            bob = -0.020 - 0.008 * br
            lean = 10.0 + 2.0 * br; twist = 4.0 * u; nod = 16.0 + 3.0 * u; head_rz = 8.0 * u
            for s, k in sides:
                arm[k] = 36.0; spread[k] = -14.0; arm_rz[k] = -42.0
                elbow[k] = -52.0
                thigh[k] = -12.0 - 2.0 * br; shin[k] = 24.0 + 4.0 * br; leg_sp[k] = 8.0

        elif action == 'NPC_CivilianWave':
            # Warm friendly campus student waving hello clearly outside & above right shoulder!
            hop = 0.5 * (1.0 - cos(2 * a))
            wave = sin(3 * a)
            bob = 0.015 * hop
            lean = -3.0 + 1.5 * hop; twist = -6.0 + 4.0 * u; bank = 4.0 * u; nod = -4.0 + 3.0 * u; head_ry = 8.0 * u
            # Right arm raised high & wide waving happily side-to-side with zero head overlap!
            arm['Right'] = -22.0; spread['Right'] = 134.0 + 14.0 * wave; elbow['Right'] = -28.0 - 22.0 * wave; hand_rx['Right'] = 10.0 * wave
            # Left hand relaxed at side
            arm['Left'] = -8.0 + 4.0 * u; spread['Left'] = 10.0; elbow['Left'] = -18.0
            for k in ('Right', 'Left'):
                thigh[k] = -6.0 - 4.0 * hop; shin[k] = 12.0 + 8.0 * hop; leg_sp[k] = 7.0

        pose('Hips', 0, 0, 0, dz=bob, dx=dx, dy=dy)
        pose('Spine', lean * 0.58, bank * 0.65, twist * 0.52)
        pose('Chest', lean * 0.42, bank * 0.35, twist * 0.48)
        pose('Neck', nod * 0.35, head_ry * 0.35, head_rz * 0.35)
        pose('Head', nod * 0.65, head_ry * 0.65, head_rz * 0.65)
        for s, k in sides:
            pose(k + 'Arm', arm[k], -s * spread[k], s * arm_rz[k])
            pose(k + 'Forearm', elbow[k], 0, 0)
            pose(k + 'Hand', hand_rx[k], 0, 0)
            pose(k + 'UpperLeg', thigh[k], -s * leg_sp[k], s * 6)
            pose(k + 'LowerLeg', shin[k], s * leg_sp[k] * 0.6, 0)
            frx = -(thigh[k] + shin[k]) if auto_flat else foot_rx[k]
            pose(k + 'Foot', frx, s * leg_sp[k] * 0.4, s * 5)
        for p in rig.pose.bones:
            for prop in ['rotation_quaternion', 'location']:
                p.keyframe_insert(data_path=prop, frame=frame, group=p.name)

rig.animation_data.action = bpy.data.actions['NPC_Idle']
scene.frame_start = 0
scene.frame_end = 48
scene.frame_set(0)

save('SuspectNPC')
export('Police/SuspectNPC', [rig, body_ob, head_ob, mask_ob], animated=True, atlas=False)
print(f'[SuspectNPC] Exported rig ({len(rig.data.bones)} bones), 3 skinned meshes, {len(npc_actions_cfg)} actions -> Assets/_Toto/Art/Police/SuspectNPC.fbx')
