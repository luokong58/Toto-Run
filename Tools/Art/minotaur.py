"""Toto Run V2.1 • Original Stylized Cartoon Minotaur Boss Builder (Blender 4.5.9 LTS).
Height: ~2.65m (2.74m at horn tips), facing Blender -Y (maps to Unity +Z).
Rig: 22 named bones (Skeleton: Hips, Spine, Chest, Neck, Head, Jaw, Tail1, Tail2,
     Left/Right + Shoulder, Arm, Forearm, Hand, UpperLeg, LowerLeg, Foot).
Skinned Meshes (3, atlas=False Swatches materials):
  Minotaur_Body, Minotaur_Head, Minotaur_Armor
Actions (17):
  Boss_Idle, Boss_Patrol, Boss_Detect, Boss_Approach,
  Boss_WarnSwipe, Boss_Swipe, Boss_WarnHeavy, Boss_HeavySlam,
  Boss_WarnCharge, Boss_Charge, Boss_WarnStomp, Boss_Stomp,
  Boss_Combo, Boss_Block, Boss_Stun, Boss_Hit, Boss_Defeated
Exports:
  ArtSource/Minotaur.blend
  Assets/_Toto/Art/HongQuan/Minotaur.fbx
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from studio import *
from mathutils import Euler

# ==============================================================================
# 1. Armature Construction (22 Named Bones, Facing Blender -Y)
# ==============================================================================
rigdata = bpy.data.armatures.new('Minotaur_Skeleton')
rig = bpy.data.objects.new('Skeleton', rigdata)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.show_in_front = True
bpy.ops.object.mode_set(mode='EDIT')

def bone(name, parent, head_xyz, tail_xyz):
    b = rigdata.edit_bones.new(name)
    b.head = head_xyz
    b.tail = tail_xyz
    if parent:
        b.parent = rigdata.edit_bones[parent]
    return b

# Axial chain (8 bones)
bone('Hips',  None,    (0.0,  0.00, 1.06), (0.0,  0.00, 1.30))
bone('Spine', 'Hips',  (0.0,  0.00, 1.30), (0.0, -0.02, 1.56))
bone('Chest', 'Spine', (0.0, -0.02, 1.56), (0.0, -0.05, 2.02))
bone('Neck',  'Chest', (0.0, -0.05, 2.02), (0.0, -0.14, 2.24))
bone('Head',  'Neck',  (0.0, -0.14, 2.24), (0.0, -0.22, 2.64))
bone('Jaw',   'Head',  (0.0, -0.26, 2.18), (0.0, -0.52, 2.08))
bone('Tail1', 'Hips',  (0.0,  0.28, 1.12), (0.0,  0.56, 0.88))
bone('Tail2', 'Tail1', (0.0,  0.56, 0.88), (0.0,  0.78, 0.62))

# Bilateral limb chains (2 x 7 = 14 bones; s=-1 Right, s=+1 Left, matching Toto!)
sides = [(-1, 'Right'), (1, 'Left')]
for s, k in sides:
    bone(k + 'Shoulder', 'Chest',       (s * 0.26, -0.04, 1.90), (s * 0.58, -0.04, 1.88))
    bone(k + 'Arm',      k + 'Shoulder',(s * 0.58, -0.04, 1.88), (s * 0.64, -0.04, 1.44))
    bone(k + 'Forearm',  k + 'Arm',     (s * 0.64, -0.04, 1.44), (s * 0.66, -0.06, 1.00))
    bone(k + 'Hand',     k + 'Forearm', (s * 0.66, -0.06, 1.00), (s * 0.66, -0.06, 0.76))
    bone(k + 'UpperLeg', 'Hips',        (s * 0.28,  0.00, 1.06), (s * 0.30, -0.03, 0.58))
    bone(k + 'LowerLeg', k + 'UpperLeg',(s * 0.30, -0.03, 0.58), (s * 0.30,  0.02, 0.16))
    bone(k + 'Foot',     k + 'LowerLeg',(s * 0.30,  0.02, 0.16), (s * 0.30, -0.14, 0.04))

bpy.ops.object.mode_set(mode='OBJECT')

def bind(m, name):
    obj = m.finish(name, atlas=False)
    obj.parent = rig
    mod = obj.modifiers.new('MinotaurRig', 'ARMATURE')
    mod.object = rig
    return obj

def blend_z(b, a, z0, z1):
    def w(p):
        t = max(0.0, min(1.0, (p.z - z0) / (z1 - z0)))
        if t <= 0.001: return {b: 1.0}
        if t >= 0.999: return {a: 1.0}
        return {a: t, b: 1.0 - t}
    return w

def blend_x(b, a, x0, x1):
    def w(p):
        t = max(0.0, min(1.0, (abs(p.x) - x0) / (x1 - x0)))
        if t <= 0.001: return {b: 1.0}
        if t >= 0.999: return {a: 1.0}
        return {a: t, b: 1.0 - t}
    return w

def blend_y(b, a, y0, y1):
    def w(p):
        t = max(0.0, min(1.0, (p.y - y0) / (y1 - y0)))
        if t <= 0.001: return {b: 1.0}
        if t >= 0.999: return {a: 1.0}
        return {a: t, b: 1.0 - t}
    return w

# ==============================================================================
# 2. Minotaur_Body: Hulking Muscular V-Taper Torso, Limbs, Cloven Hooves & Tail
# ==============================================================================
m = Mesh()

# Broad muscular pelvis & waist -> V-taper chest -> thick bull trapezius hump
m.bone = blend_z('Hips', 'Spine', 1.18, 1.38)
m.loft('BullHide', [
    (0.96, 0.36, 0.25, 0,  0.02),
    (1.08, 0.43, 0.29, 0,  0.01),
    (1.22, 0.41, 0.28, 0,  0.00),
    (1.36, 0.39, 0.27, 0, -0.01),
], 24, 0.80)

m.bone = blend_z('Spine', 'Chest', 1.40, 1.66)
m.loft('BullHide', [
    (1.34, 0.39, 0.27, 0, -0.01),
    (1.48, 0.44, 0.30, 0, -0.02),
    (1.62, 0.54, 0.35, 0, -0.03),
    (1.78, 0.62, 0.39, 0, -0.04),
    (1.94, 0.58, 0.37, 0, -0.03),
    (2.06, 0.42, 0.31, 0, -0.02),
    (2.14, 0.28, 0.25, 0, -0.06),
], 28, 0.78)

# Sculpted barrel-chest pectorals & upper back muscular hump
m.bone = 'Chest'
for s, k in sides:
    m.bulb('BullHide', (s * 0.22, -0.29, 1.76), (0.24, 0.16, 0.19), 16, 10, 0.82)
    m.bulb('BullHideDark', (s * 0.13, -0.27, 1.50), (0.12, 0.08, 0.10), 12, 8, 0.85)
# Massive bull shoulder hump behind neck
m.bone = blend_z('Chest', 'Neck', 1.98, 2.18)
m.bulb('BullHideDark', (0, 0.14, 2.04), (0.38, 0.26, 0.25), 18, 10, 0.84)
# Thick bull neck column
m.bone = blend_z('Neck', 'Head', 2.16, 2.30)
m.loft('BullHide', [
    (1.96, 0.28, 0.26, 0, -0.04),
    (2.10, 0.26, 0.25, 0, -0.09),
    (2.26, 0.24, 0.24, 0, -0.15),
], 18, 0.86)

# Muscular Arms, Forearms, Massive Clenched Fists & Hooved Legs
for s, k in sides:
    # Deltoid shoulder cap
    m.bone = blend_x(k + 'Shoulder', k + 'Arm', 0.44, 0.60)
    m.bulb('BullHide', (s * 0.55, -0.04, 1.86), (0.22, 0.21, 0.22), 16, 10, 0.84)
    # Bulging upper arm (bicep / tricep)
    m.bone = blend_z(k + 'Forearm', k + 'Arm', 1.40, 1.54)
    m.loft('BullHide', [
        (1.38, 0.145, 0.155, s * 0.64, -0.04),
        (1.54, 0.175, 0.185, s * 0.63, -0.04),
        (1.70, 0.185, 0.190, s * 0.61, -0.04),
        (1.86, 0.165, 0.170, s * 0.58, -0.04),
    ], 18, 0.85)
    # Thick powerful forearm
    m.bone = blend_z(k + 'Hand', k + 'Forearm', 0.98, 1.12)
    m.loft('BullHide', [
        (0.98, 0.125, 0.130, s * 0.66, -0.06),
        (1.14, 0.155, 0.160, s * 0.65, -0.055),
        (1.32, 0.165, 0.165, s * 0.64, -0.05),
        (1.46, 0.145, 0.145, s * 0.64, -0.04),
    ], 18, 0.84)
    # Massive clenched heroic fist (palm + 4 heavy knuckles + curled thumb!)
    m.bone = k + 'Hand'
    m.bulb('BullHide', (s * 0.66, -0.06, 0.90), (0.145, 0.155, 0.145), 14, 8, 0.78)
    for j in range(4):
        fy = -0.14 + j * 0.060
        m.bulb('BullHideDark', (s * 0.68, fy, 0.80), (0.082, 0.042, 0.072), 10, 6, 0.80)
    m.bulb('BullHideDark', (s * 0.59, -0.17, 0.88), (0.062, 0.068, 0.088), 10, 6, 0.82)

    # Powerful muscular thigh
    lx = s * 0.29
    m.bone = blend_z(k + 'UpperLeg', 'Hips', 0.92, 1.08)
    m.loft('BullHide', [
        (0.56, 0.165, 0.175, s * 0.30, -0.02),
        (0.74, 0.215, 0.225, lx, -0.02),
        (0.92, 0.230, 0.235, s * 0.27, 0.00),
        (1.06, 0.200, 0.210, s * 0.25, 0.01),
    ], 20, 0.84)
    # Muscular calf tapering cleanly to fetlock ankle
    m.bone = blend_z(k + 'LowerLeg', k + 'UpperLeg', 0.52, 0.66)
    m.loft('BullHide', [
        (0.16, 0.115, 0.125, s * 0.30, 0.01),
        (0.32, 0.145, 0.160, s * 0.30, 0.02),
        (0.48, 0.170, 0.180, s * 0.30, 0.00),
        (0.60, 0.160, 0.165, s * 0.30, -0.02),
    ], 18, 0.85)
    # Fetlock shaggy hair cuff & Heavy Cloven Bull Hooves planted firmly at Z=0!
    m.bone = k + 'LowerLeg'
    m.loft('BullHideDark', [
        (0.15, 0.135, 0.145, s * 0.30, 0.00),
        (0.24, 0.128, 0.138, s * 0.30, 0.01),
    ], 14, 0.85)
    m.bone = k + 'Foot'
    # Rear heel pad + twin cloven dark hoof toes!
    m.loft('ScoreboardDark', [
        (0.004, 0.135, 0.155, s * 0.30, -0.045),
        (0.065, 0.142, 0.160, s * 0.30, -0.040),
        (0.145, 0.122, 0.130, s * 0.30,  0.000),
        (0.175, 0.115, 0.120, s * 0.30,  0.010),
    ], 18, 0.72)
    for toe in (-1, 1):
        m.bulb('BullHideDark', (s * 0.30 + toe * 0.062, -0.155, 0.055), (0.058, 0.088, 0.054), 10, 6, 0.74)

# Swishing Bull Tail (Tail1 -> Tail2) + Shaggy Dark Tuft
m.bone = blend_y('Tail1', 'Tail2', 0.46, 0.64)
m.pipe('BullHide', [
    (0, 0.25, 1.14),
    (0, 0.42, 1.00),
    (0, 0.56, 0.88),
    (0, 0.68, 0.74),
    (0, 0.78, 0.62),
], [0.062, 0.046, 0.036, 0.030, 0.024], 10)
m.bone = 'Tail2'
m.bulb('BullHideDark', (0, 0.82, 0.56), (0.075, 0.095, 0.115), 12, 8, 0.80)

body_ob = bind(m, 'Minotaur_Body')

# ==============================================================================
# 3. Minotaur_Head: Expressive Bull Head, Sweeping Ivory Horns, Nose Ring & Jaw
# ==============================================================================
m = Mesh()

# Sculpted heroic bull cranium & snout bridge
m.bone = 'Head'
m.loft('BullHide', [
    (2.16, 0.22, 0.24, 0, -0.18),
    (2.26, 0.27, 0.29, 0, -0.20),
    (2.40, 0.29, 0.30, 0, -0.19),
    (2.54, 0.26, 0.27, 0, -0.16),
    (2.64, 0.18, 0.19, 0, -0.14),
    (2.68, 0.08, 0.09, 0, -0.14),
], 24, 0.78)

# Strong forward-jutting bull muzzle & broad flared dark snout
m.loft('BullHide', [
    (2.19, 0.18, 0.14, 0, -0.34),
    (2.28, 0.20, 0.18, 0, -0.39),
    (2.38, 0.17, 0.16, 0, -0.34),
], 18, 0.78)
m.bulb('BullHideDark', (0, -0.49, 2.26), (0.185, 0.105, 0.110), 18, 10, 0.76)
# Flared nostrils
for s, _ in sides:
    m.bulb('ScoreboardDark', (s * 0.085, -0.575, 2.27), (0.042, 0.025, 0.034), 10, 6)

# Gleaming Brass/Gold Nose Ring hanging from nasal septum!
ring_n = 24
nr_pts = [(0.072 * cos(i * 2 * pi / ring_n), -0.565, 2.155 + 0.072 * sin(i * 2 * pi / ring_n)) for i in range(ring_n)]
m.pipe('BrightGold', nr_pts, 0.018, 8, True)
m.bulb('BronzeArmor', (0, -0.565, 2.085), (0.026, 0.024, 0.026), 8, 6)

# Fierce furrowed brow ridges, Glowing Amber Eyes & Ears
for s, _ in sides:
    # Deep brow ridge angled heroically inward
    m.pipe('BullHideDark', [
        (s * 0.03, -0.45, 2.41),
        (s * 0.14, -0.44, 2.45),
        (s * 0.24, -0.36, 2.47),
    ], [0.040, 0.052, 0.038], 10)
    # Glowing AmberEye + dark pupil + specular highlight!
    m.bulb('AmberEye', (s * 0.145, -0.435, 2.385), (0.055, 0.036, 0.042), 14, 8)
    m.bulb('Frames',   (s * 0.148, -0.464, 2.385), (0.025, 0.018, 0.030), 10, 6)
    m.bulb('Pearl',    (s * 0.132, -0.474, 2.400), (0.011, 0.008, 0.011), 8, 6)
    # Muscular flared bull ears jutting under horns
    m.pipe('BullHide', [
        (s * 0.25, -0.18, 2.42),
        (s * 0.40, -0.17, 2.40),
        (s * 0.50, -0.15, 2.34),
    ], [0.068, 0.076, 0.024], 10)
    m.bulb('Ear', (s * 0.39, -0.21, 2.39), (0.075, 0.022, 0.036), 10, 6)

    # Sweeping Curved Sculpted Ivory Horns with Golden Decorative Bands!
    horn_pts = [
        (s * 0.20, -0.18, 2.55),
        (s * 0.36, -0.20, 2.57),
        (s * 0.52, -0.28, 2.54),
        (s * 0.64, -0.40, 2.58),
        (s * 0.68, -0.48, 2.70),
        (s * 0.63, -0.52, 2.86),
    ]
    horn_r = [0.095, 0.088, 0.074, 0.058, 0.036, 0.010]
    m.pipe('HornIvory', horn_pts, horn_r, 12)
    # Ornate BrightGold & BronzeArmor horn collars wrapped around base & mid-horn!
    m.pipe('BrightGold', [horn_pts[0], horn_pts[1]], [0.102, 0.096], 12)
    m.pipe('BronzeArmor', [
        (s * 0.46, -0.25, 2.55),
        (s * 0.54, -0.30, 2.545),
    ], [0.083, 0.079], 12)

# Shaggy dark bull mane cascading from forehead tuft across crown and down neck!
m.bulb('BullHideDark', (0, -0.26, 2.63), (0.21, 0.16, 0.11), 14, 8, 0.80)
for j in range(5):
    ang = (j - 2) * 0.32
    m.pipe('BullHideDark', [
        (0.10 * sin(ang), -0.24, 2.64),
        (0.14 * sin(ang), -0.34, 2.62),
        (0.15 * sin(ang), -0.42, 2.53),
    ], [0.052, 0.044, 0.012], 8)
m.bone = blend_z('Neck', 'Head', 2.15, 2.38)
for j in range(5):
    x_m = (j - 2) * 0.10
    m.pipe('BullHideDark', [
        (x_m, 0.02, 2.54),
        (x_m * 1.15, 0.14, 2.32),
        (x_m * 1.25, 0.24, 2.04),
    ], [0.082, 0.090, 0.045], 8)

# Articulated Lower Jaw + Mouth + Blunt Ivory Warrior Tusks (weighted to Jaw!)
m.bone = 'Jaw'
m.bulb('BullHideDark', (0, -0.38, 2.11), (0.165, 0.165, 0.075), 16, 8, 0.78)
m.bulb('Mouth',        (0, -0.37, 2.165), (0.135, 0.130, 0.036), 12, 6)
m.bulb('Tongue',       (0, -0.41, 2.172), (0.075, 0.070, 0.020), 10, 6)
# Twin charming stylized upward blunt tusks
for s, _ in sides:
    m.pipe('HornIvory', [
        (s * 0.105, -0.48, 2.13),
        (s * 0.120, -0.52, 2.19),
        (s * 0.115, -0.53, 2.24),
    ], [0.024, 0.019, 0.007], 8)

head_ob = bind(m, 'Minotaur_Head')

# ==============================================================================
# 4. Minotaur_Armor: Heroic Tribal/Fantasy Bronze & Crimson Warrior Gear
# ==============================================================================
m = Mesh()

# Chest Cross-Harness & Heroic Bull-Crest Medallion
m.bone = 'Chest'
for s, _ in sides:
    m.pipe('CrimsonVelvet', [
        (s * 0.34, -0.18, 2.04),
        (s * 0.16, -0.38, 1.82),
        (0.0,      -0.41, 1.72),
        (-s * 0.24, -0.34, 1.48),
    ], 0.048, 8)
    m.pipe('CrimsonVelvet', [
        (s * 0.32,  0.14, 2.04),
        (0.0,       0.38, 1.76),
        (-s * 0.24, 0.32, 1.48),
    ], 0.048, 8)
# Central golden sternum war medallion
m.bulb('BronzeArmor', (0, -0.42, 1.72), (0.14, 0.045, 0.14), 16, 8)
m.star((0, -0.455, 1.72), 0.095, 0.025, 'BrightGold')

# Sweeping Layered Bronze & Crimson Shoulder Pauldrons
for s, k in sides:
    m.bone = blend_x(k + 'Shoulder', k + 'Arm', 0.42, 0.58)
    # Crimson cloth under-mantle neatly tucked below the bronze pauldron dome (zero poke-through!)
    m.loft('CrimsonVelvet', [
        (1.66, 0.275, 0.265, s * 0.62, -0.04),
        (1.75, 0.285, 0.275, s * 0.61, -0.04),
    ], 18, 0.80)
    # Main sculpted curved bronze pauldron dome
    m.loft('BronzeArmor', [
        (1.76, 0.30, 0.29, s * 0.62, -0.04),
        (1.90, 0.31, 0.29, s * 0.58, -0.04),
        (2.04, 0.24, 0.23, s * 0.50, -0.04),
        (2.12, 0.12, 0.12, s * 0.44, -0.04),
    ], 18, 0.80)
    # Gleaming BrightGold lower & upper rim bands + decorative bronze rivets!
    m.loft('BrightGold', [
        (1.73, 0.315, 0.305, s * 0.63, -0.04),
        (1.78, 0.315, 0.305, s * 0.62, -0.04),
    ], 18, 0.80)
    for r_i in range(4):
        ra = -0.9 + r_i * 0.6
        m.bulb('BrightGold', (s * (0.58 + 0.24 * cos(ra)), -0.04 + 0.25 * sin(ra), 1.92), (0.030, 0.030, 0.030), 8, 6)
    # Heroic blunt ornamental bronze shoulder crest ridge (cartoon stylized, zero gore!)
    m.pipe('BrightGold', [
        (s * 0.46, -0.04, 2.08),
        (s * 0.62, -0.04, 2.15),
        (s * 0.78, -0.04, 2.12),
    ], [0.045, 0.052, 0.025], 8)

    # Heavy Forearm War Bracers (weighted to Forearm!)
    m.bone = k + 'Forearm'
    m.loft('CrimsonVelvet', [
        (1.01, 0.145, 0.150, s * 0.66, -0.06),
        (1.34, 0.175, 0.178, s * 0.64, -0.05),
    ], 16, 0.82)
    m.loft('BronzeArmor', [
        (1.04, 0.158, 0.162, s * 0.66, -0.06),
        (1.30, 0.184, 0.188, s * 0.64, -0.05),
    ], 16, 0.78)
    for zb, rb, xb in [(1.04, 0.165, s * 0.66), (1.30, 0.190, s * 0.64)]:
        m.loft('BrightGold', [(zb - 0.02, rb, rb, xb, -0.055), (zb + 0.02, rb, rb, xb, -0.055)], 16, 0.78)
    for j in range(3):
        m.bulb('BrightGold', (s * 0.83, -0.055, 1.09 + j * 0.085), (0.028, 0.028, 0.028), 8, 6)

    # Armored Shin Greaves & Golden Knee Guards (weighted to LowerLeg!)
    m.bone = k + 'LowerLeg'
    m.loft('BronzeArmor', [
        (0.22, 0.148, 0.160, s * 0.30,  0.00),
        (0.50, 0.185, 0.196, s * 0.30, -0.01),
    ], 16, 0.80)
    m.bulb('BrightGold', (s * 0.30, -0.195, 0.54), (0.115, 0.068, 0.115), 12, 8, 0.78)

# Wide Bull-Crest Championship Warrior Belt & Segmented Armored Tassets
m.bone = 'Hips'
m.loft('CrimsonVelvet', [
    (1.02, 0.46, 0.32, 0, 0.01),
    (1.26, 0.45, 0.31, 0, 0.00),
], 24, 0.78)
m.loft('BronzeArmor', [
    (1.06, 0.475, 0.335, 0, 0.01),
    (1.22, 0.470, 0.330, 0, 0.00),
], 24, 0.78)
m.loft('BrightGold', [(1.21, 0.48, 0.34, 0, 0), (1.24, 0.48, 0.34, 0, 0)], 24, 0.78)
m.loft('BrightGold', [(1.04, 0.485, 0.345, 0, 0.01), (1.07, 0.485, 0.345, 0, 0.01)], 24, 0.78)
# Heroic Bull-Crest Front Buckle Plate
m.box('BronzeArmor', (0, -0.355, 1.14), (0.34, 0.09, 0.28), 0.03)
m.box('BrightGold',  (0, -0.388, 1.14), (0.26, 0.05, 0.20), 0.02)
# Miniature stylized golden bull horns emblem on belt buckle!
for s, _ in sides:
    m.pipe('BrightGold', [(s * 0.04, -0.415, 1.13), (s * 0.12, -0.420, 1.16), (s * 0.14, -0.420, 1.22)], [0.022, 0.018, 0.008], 6)

# 4 Segmented Armored Tasset Plates hanging cleanly around Hips (front, back, left, right)
# Front & back loincloth crimson banners + bronze plates (Hips weighted)
m.box('CrimsonVelvet', (0, -0.32, 0.84), (0.28, 0.07, 0.44), 0.025)
m.box('BronzeArmor',   (0, -0.345, 0.90), (0.24, 0.045, 0.18), 0.015)
m.box('BrightGold',    (0, -0.355, 0.67), (0.26, 0.05, 0.08), 0.015)
m.box('CrimsonVelvet', (0,  0.32, 0.86), (0.32, 0.07, 0.40), 0.025)
m.box('BronzeArmor',   (0,  0.345, 0.90), (0.26, 0.045, 0.20), 0.015)
# Side hip tassets blended cleanly between Hips and UpperLeg!
for s, k in sides:
    m.bone = blend_z(k + 'UpperLeg', 'Hips', 0.82, 1.04)
    m.box('BronzeArmor', (s * 0.48, -0.02, 0.92), (0.10, 0.34, 0.34), 0.025)
    m.box('BrightGold',  (s * 0.51, -0.02, 0.78), (0.06, 0.32, 0.07), 0.015)
    m.box('CrimsonVelvet', (s * 0.46, -0.02, 0.88), (0.08, 0.38, 0.36), 0.02)

armor_ob = bind(m, 'Minotaur_Armor')

# ==============================================================================
# 5. 17 Full Skeletal Animations (Strong Weight, Clear Telegraphs & Silhouettes)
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

boss_actions_cfg = dict(
    Boss_Idle=48, Boss_Patrol=36, Boss_Detect=28, Boss_Approach=22,
    Boss_WarnSwipe=22, Boss_Swipe=20, Boss_WarnHeavy=26, Boss_HeavySlam=24,
    Boss_WarnCharge=28, Boss_Charge=16, Boss_WarnStomp=22, Boss_Stomp=20,
    Boss_Combo=36, Boss_Block=20, Boss_Stun=36, Boss_Hit=14, Boss_Defeated=44,
)

for action, count in boss_actions_cfg.items():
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
        lean = bank = twist = nod = head_ry = head_rz = 0.0
        jaw_open = 4.0
        tail1_rx = 0.0; tail1_rz = 14.0 * u
        tail2_rx = 0.0; tail2_rz = 18.0 * sin(a - 0.8)
        sh_ry = {'Right': 0.0, 'Left': 0.0}
        sh_rz = {'Right': 0.0, 'Left': 0.0}
        arm = {'Right': -14.0, 'Left': -14.0}
        spread = {'Right': 14.0, 'Left': 14.0}
        elbow = {'Right': -32.0, 'Left': -32.0}
        hand = {'Right': -8.0, 'Left': -8.0}
        thigh = {'Right': -22.0, 'Left': -22.0}
        leg_sp = {'Right': 10.0, 'Left': 10.0}
        shin = {'Right': 44.0, 'Left': 44.0}
        foot_rx = {'Right': -22.0, 'Left': -22.0}
        auto_flat = True

        if action == 'Boss_Idle':
            # Heavy powerful intimidating breath cycle, subtle glare & lazy tail swish
            br = 0.5 * (1.0 - v)
            bob = -0.075 - 0.032 * br
            lean = 8.0 + 3.5 * br; twist = 6.0 * u; nod = -6.0 + 3.0 * u; head_rz = -8.0 * u
            jaw_open = 4.0 + 4.0 * br
            for k in ('Right', 'Left'):
                sh_ry[k] = 6.0 * br
                arm[k] = -18.0 - 6.0 * br; spread[k] = 16.0 + 4.0 * br; elbow[k] = -38.0 - 6.0 * br
                thigh[k] = -26.0 - 5.0 * br; shin[k] = 52.0 + 10.0 * br; leg_sp[k] = 12.0

        elif action == 'Boss_Patrol':
            # Heavy deliberate lumbering patrol stride with broad shoulder sway
            lean = 9.0; twist = 10.0 * u; bank = 5.5 * u
            bob = -0.065 + 0.055 * u * u; nod = -7.0 - 3.0 * cos(2 * a)
            tail1_rz = 20.0 * u; tail2_rz = 24.0 * sin(a - 0.7)
            for s, k in sides:
                h = s * u
                sh_rz[k] = -8.0 * h
                arm[k] = 28.0 * h - 8.0; spread[k] = 16.0; elbow[k] = -28.0 - 10.0 * h
                thigh[k] = -34.0 * h - 14.0; shin[k] = 24.0 + max(0.0, s * v) * 44.0
                foot_rx[k] = -thigh[k] * 0.56 - shin[k] * 0.44; leg_sp[k] = 10.0
            auto_flat = False

        elif action == 'Boss_Detect':
            # Heroic boss aggro roar: crouch -> rear chest skyward -> arms flung wide -> huge jaw roar!
            bob = _keys(t, [(0, -0.08), (0.24, -0.18), (0.50, 0.04), (0.78, 0.02), (1.0, -0.08)])
            lean = _keys(t, [(0, 8), (0.24, 22), (0.50, -20), (0.78, -16), (1.0, 10)])
            nod = _keys(t, [(0, -4), (0.24, 18), (0.50, -30), (0.78, -24), (1.0, -6)])
            head_rz = 6.0 * sin(t * 10 * pi) * _keys(t, [(0.38, 0), (0.52, 1), (0.76, 1), (0.88, 0)])
            jaw_open = _keys(t, [(0, 4), (0.28, 6), (0.48, 38), (0.76, 34), (1.0, 6)])
            tail1_rx = _keys(t, [(0, 0), (0.50, -35), (1.0, 0)])
            for k in ('Right', 'Left'):
                sh_ry[k] = _keys(t, [(0, 0), (0.24, -8), (0.50, 18), (1.0, 0)])
                arm[k] = _keys(t, [(0, -18), (0.24, -44), (0.50, 26), (0.78, 22), (1.0, -18)])
                spread[k] = _keys(t, [(0, 16), (0.24, 24), (0.50, 84), (0.78, 78), (1.0, 16)])
                elbow[k] = _keys(t, [(0, -38), (0.24, -76), (0.50, -62), (1.0, -38)])
                thigh[k] = _keys(t, [(0, -26), (0.24, -46), (0.50, -14), (1.0, -26)])
                shin[k] = _keys(t, [(0, 52), (0.24, 88), (0.50, 28), (1.0, 52)])
                leg_sp[k] = 14.0

        elif action == 'Boss_Approach':
            # Aggressive purposeful stomping pursuit!
            lean = 18.0; twist = 14.0 * u; bank = 6.5 * u
            bob = -0.055 + 0.080 * u * u; nod = -14.0 - 4.0 * cos(2 * a); jaw_open = 14.0
            tail1_rx = -18.0; tail1_rz = 26.0 * u
            for s, k in sides:
                h = s * u
                arm[k] = 44.0 * h - 18.0; spread[k] = 22.0; elbow[k] = -58.0 - 14.0 * h
                thigh[k] = -46.0 * h - 18.0; shin[k] = 28.0 + max(0.0, s * v) * 56.0
                foot_rx[k] = -thigh[k] * 0.56 - shin[k] * 0.44; leg_sp[k] = 12.0
            auto_flat = False

        elif action == 'Boss_WarnSwipe':
            # Huge unmistakable horizontal cleave telegraph! Deep right coil + quivering paw!
            quiv = sin(t * 14 * pi) * _seg(t, 0.45, 0.70)
            p = _keys(t, [(0, 0), (0.55, 1.0), (1.0, 1.0)])
            bob = -0.08 - 0.11 * p
            lean = 8.0 + 10.0 * p; twist = -56.0 * p + 2.5 * quiv; bank = -10.0 * p
            nod = -8.0; head_rz = 42.0 * p; jaw_open = 6.0 + 20.0 * p
            arm['Right'] = mix(-18.0, 34.0, p) + 3.0 * quiv; spread['Right'] = mix(16.0, 82.0, p); elbow['Right'] = mix(-38.0, -48.0, p)
            arm['Left'] = mix(-18.0, -68.0, p); spread['Left'] = mix(16.0, 18.0, p); elbow['Left'] = mix(-38.0, -64.0, p)
            thigh['Right'] = mix(-26.0, -44.0, p); shin['Right'] = mix(52.0, 82.0, p); leg_sp['Right'] = 18.0
            thigh['Left'] = mix(-26.0, -32.0, p); shin['Left'] = mix(52.0, 66.0, p); leg_sp['Left'] = 18.0

        elif action == 'Boss_Swipe':
            # Massive 180-degree sweeping horizontal arm cleave!
            bob = _keys(t, [(0, -0.18), (0.36, -0.11), (0.66, -0.14), (1.0, -0.08)])
            dy = _keys(t, [(0, 0), (0.38, -0.18), (0.72, -0.12), (1.0, 0)])
            lean = _keys(t, [(0, 18), (0.36, 26), (0.68, 18), (1.0, 8)])
            twist = _keys(t, [(0, -56), (0.38, 62), (0.68, 52), (1.0, 0)])
            bank = _keys(t, [(0, -10), (0.38, 14), (1.0, 0)])
            nod = -lean * 0.6; head_rz = -twist * 0.55; jaw_open = _keys(t, [(0, 24), (0.38, 32), (1.0, 6)])
            arm['Right'] = _keys(t, [(0, 34), (0.36, -92), (0.66, -74), (1.0, -18)])
            spread['Right'] = _keys(t, [(0, 82), (0.36, -42), (0.66, -34), (1.0, 16)])
            elbow['Right'] = _keys(t, [(0, -48), (0.36, -12), (0.66, -24), (1.0, -38)])
            arm['Left'] = _keys(t, [(0, -68), (0.36, 38), (1.0, -18)])
            spread['Left'] = _keys(t, [(0, 18), (0.36, 52), (1.0, 16)])
            elbow['Left'] = -44.0
            thigh['Left'] = _keys(t, [(0, -32), (0.38, -52), (1.0, -26)])
            shin['Left'] = _keys(t, [(0, 66), (0.38, 72), (1.0, 52)])
            thigh['Right'] = _keys(t, [(0, -44), (0.38, 22), (1.0, -26)])
            shin['Right'] = _keys(t, [(0, 82), (0.38, 30), (1.0, 52)])
            leg_sp['Left'] = 18.0; leg_sp['Right'] = 18.0

        elif action == 'Boss_WarnHeavy':
            # Titanic overhead two-handed slam telegraph! Arms raised high above horns!
            quiv = sin(t * 14 * pi) * _seg(t, 0.50, 0.72)
            p = _keys(t, [(0, 0), (0.58, 1.0), (1.0, 1.0)])
            bob = mix(-0.08, 0.05, p); lean = mix(8.0, -26.0, p) + 2.0 * quiv
            nod = mix(-6.0, -26.0, p); jaw_open = mix(6.0, 38.0, p)
            for k in ('Right', 'Left'):
                sh_ry[k] = 22.0 * p
                arm[k] = mix(-18.0, -164.0, p) + 2.5 * quiv
                spread[k] = mix(16.0, 22.0, p)
                elbow[k] = mix(-38.0, -44.0, p)
                thigh[k] = mix(-26.0, -10.0, p); shin[k] = mix(52.0, 20.0, p); leg_sp[k] = 14.0

        elif action == 'Boss_HeavySlam':
            # Earth-shattering two-handed overhead smash into ground + impact shake!
            shake = sin(t * 18 * pi) * _keys(t, [(0.26, 0), (0.32, 1), (0.54, 0.8), (0.64, 0)])
            bob = _keys(t, [(0, 0.05), (0.30, -0.32), (0.62, -0.30), (1.0, -0.08)]) + 0.015 * shake
            dy = _keys(t, [(0, 0), (0.30, -0.20), (0.62, -0.18), (1.0, 0)])
            lean = _keys(t, [(0, -26), (0.30, 52), (0.62, 48), (1.0, 8)]) + 3.0 * shake
            nod = _keys(t, [(0, -26), (0.30, -24), (0.62, -20), (1.0, -6)])
            jaw_open = _keys(t, [(0, 38), (0.30, 28), (0.65, 16), (1.0, 6)])
            for k in ('Right', 'Left'):
                sh_ry[k] = _keys(t, [(0, 22), (0.30, -12), (1.0, 0)])
                arm[k] = _keys(t, [(0, -164), (0.30, -56), (0.62, -58), (1.0, -18)])
                spread[k] = _keys(t, [(0, 22), (0.30, 8), (0.62, 10), (1.0, 16)])
                elbow[k] = _keys(t, [(0, -44), (0.30, -14), (0.62, -16), (1.0, -38)])
                thigh[k] = _keys(t, [(0, -10), (0.30, -58), (0.62, -56), (1.0, -26)])
                shin[k] = _keys(t, [(0, 20), (0.30, 104), (0.62, 102), (1.0, 52)])
                leg_sp[k] = 22.0

        elif action == 'Boss_WarnCharge':
            # Classic bull-pawing charge telegraph! Lowers horns straight forward & scrapes right hoof twice!
            p = _keys(t, [(0, 0), (0.28, 1.0), (1.0, 1.0)])
            paw = max(0.0, sin((t - 0.25) * 4 * pi)) * _seg(t, 0.24, 0.34)
            bob = mix(-0.08, -0.24, p)
            lean = mix(8.0, 42.0, p); nod = mix(-6.0, 32.0, p)  # horns aimed straight like a battering ram!
            jaw_open = mix(6.0, 22.0, p); tail1_rx = -42.0 * p; tail2_rx = -18.0 * p
            for k in ('Right', 'Left'):
                arm[k] = mix(-18.0, 38.0, p); spread[k] = mix(16.0, 28.0, p); elbow[k] = mix(-38.0, -68.0, p)
            # Left leg planted forward, Right hoof aggressively paws backward!
            thigh['Left'] = mix(-26.0, -54.0, p); shin['Left'] = mix(52.0, 92.0, p); leg_sp['Left'] = 16.0
            thigh['Right'] = mix(-26.0, 12.0, p) + 34.0 * paw
            shin['Right'] = mix(52.0, 48.0, p) + 26.0 * paw; leg_sp['Right'] = 14.0
            foot_rx['Left'] = -(thigh['Left'] + shin['Left'])
            foot_rx['Right'] = -(thigh['Right'] + shin['Right']) + 28.0 * paw
            auto_flat = False

        elif action == 'Boss_Charge':
            # Full-speed thundering bullhorn stampede!
            lean = 44.0; nod = 24.0; twist = 12.0 * u; bank = 6.0 * u
            bob = -0.18 + 0.11 * u * u; jaw_open = 20.0
            tail1_rx = -48.0; tail1_rz = 18.0 * u; tail2_rx = -22.0
            for s, k in sides:
                h = s * u
                arm[k] = 48.0 + 38.0 * h; spread[k] = 28.0; elbow[k] = -74.0 - 14.0 * h
                thigh[k] = -54.0 * h - 24.0; shin[k] = 34.0 + max(0.0, s * v) * 66.0
                foot_rx[k] = -thigh[k] * 0.55 - shin[k] * 0.45; leg_sp[k] = 14.0
            auto_flat = False

        elif action == 'Boss_WarnStomp':
            # Dramatic shockwave stomp telegraph: shifts weight left, hoists right knee high!
            p = _keys(t, [(0, 0), (0.58, 1.0), (1.0, 1.0)])
            bob = mix(-0.08, 0.04, p); dx = 0.16 * p
            lean = mix(8.0, -12.0, p); bank = 16.0 * p; twist = -14.0 * p
            nod = mix(-6.0, 10.0, p); jaw_open = mix(6.0, 32.0, p)
            for k in ('Right', 'Left'):
                arm[k] = mix(-18.0, -68.0, p); spread[k] = mix(16.0, 68.0, p); elbow[k] = mix(-38.0, -56.0, p)
            # Left leg planted strong, Right knee hoisted sky-high!
            thigh['Left'] = mix(-26.0, -22.0, p); shin['Left'] = mix(52.0, 44.0, p); leg_sp['Left'] = 10.0
            thigh['Right'] = mix(-26.0, -86.0, p); shin['Right'] = mix(52.0, 96.0, p); leg_sp['Right'] = 18.0
            foot_rx['Left'] = -(thigh['Left'] + shin['Left'])
            foot_rx['Right'] = 14.0 * p
            auto_flat = False

        elif action == 'Boss_Stomp':
            # Ground-shaking shockwave hoof stomp!
            shake = sin(t * 18 * pi) * _keys(t, [(0.24, 0), (0.30, 1), (0.54, 0.7), (0.64, 0)])
            bob = _keys(t, [(0, 0.04), (0.28, -0.22), (0.60, -0.20), (1.0, -0.08)]) + 0.015 * shake
            dx = _keys(t, [(0, 0.16), (0.28, -0.04), (1.0, 0)])
            lean = _keys(t, [(0, -12), (0.28, 28), (0.60, 24), (1.0, 8)])
            bank = _keys(t, [(0, 16), (0.28, -8), (1.0, 0)])
            nod = _keys(t, [(0, 10), (0.28, -16), (1.0, -6)])
            jaw_open = _keys(t, [(0, 32), (0.28, 36), (1.0, 6)])
            for k in ('Right', 'Left'):
                arm[k] = _keys(t, [(0, -68), (0.28, 16), (0.60, 12), (1.0, -18)])
                spread[k] = _keys(t, [(0, 68), (0.28, 56), (1.0, 16)])
                elbow[k] = _keys(t, [(0, -56), (0.28, -22), (1.0, -38)])
            thigh['Right'] = _keys(t, [(0, -86), (0.28, -48), (0.60, -46), (1.0, -26)])
            shin['Right'] = _keys(t, [(0, 96), (0.28, 86), (0.60, 84), (1.0, 52)])
            thigh['Left'] = _keys(t, [(0, -22), (0.28, -42), (0.60, -40), (1.0, -26)])
            shin['Left'] = _keys(t, [(0, 44), (0.28, 82), (0.60, 80), (1.0, 52)])
            leg_sp['Right'] = 22.0; leg_sp['Left'] = 18.0

        elif action == 'Boss_Combo':
            # Relentless 3-hit berserker combo: Left Backhand (0.22) -> Right Cleave (0.50) -> Dual Slam (0.78)!
            bob = _keys(t, [(0, -0.08), (0.14, -0.14), (0.24, -0.10), (0.40, -0.16), (0.52, -0.11), (0.66, 0.02), (0.78, -0.28), (1.0, -0.08)])
            lean = _keys(t, [(0, 8), (0.24, 20), (0.52, 24), (0.66, -16), (0.78, 44), (1.0, 8)])
            twist = _keys(t, [(0, 0), (0.12, 36), (0.24, -46), (0.40, -52), (0.52, 54), (0.68, 0), (0.78, 0), (1.0, 0)])
            jaw_open = _keys(t, [(0, 10), (0.24, 24), (0.52, 30), (0.78, 36), (1.0, 6)])
            arm['Left'] = _keys(t, [(0, -18), (0.12, -50), (0.24, -88), (0.42, 20), (0.66, -158), (0.78, -54), (1.0, -18)])
            spread['Left'] = _keys(t, [(0, 16), (0.12, -26), (0.24, 68), (0.52, 42), (0.66, 20), (0.78, 10), (1.0, 16)])
            elbow['Left'] = _keys(t, [(0, -38), (0.12, -74), (0.24, -14), (0.66, -42), (0.78, -14), (1.0, -38)])
            arm['Right'] = _keys(t, [(0, -18), (0.24, 28), (0.40, 36), (0.52, -90), (0.66, -158), (0.78, -54), (1.0, -18)])
            spread['Right'] = _keys(t, [(0, 16), (0.40, 78), (0.52, -38), (0.66, 20), (0.78, 10), (1.0, 16)])
            elbow['Right'] = _keys(t, [(0, -38), (0.40, -48), (0.52, -12), (0.66, -42), (0.78, -14), (1.0, -38)])
            for k in ('Right', 'Left'):
                thigh[k] = _keys(t, [(0, -26), (0.24, -38), (0.52, -40), (0.66, -14), (0.78, -54), (1.0, -26)])
                shin[k] = _keys(t, [(0, 52), (0.24, 72), (0.52, 76), (0.66, 26), (0.78, 98), (1.0, 52)])
                leg_sp[k] = 18.0

        elif action == 'Boss_Block':
            # Impenetrable bronze-bracer cross guard! Hunched behind huge pauldrons!
            p = _keys(t, [(0, 0), (0.22, 1.0), (0.52, 1.08), (0.78, 0.96), (1.0, 0)])
            m_p = min(1.0, p)
            bob = -0.08 - 0.14 * m_p; dy = 0.08 * max(0.0, p - 0.5)
            lean = 8.0 + 14.0 * m_p; nod = 14.0 * m_p; jaw_open = 4.0
            for k in ('Right', 'Left'):
                sh_ry[k] = 16.0 * m_p
                arm[k] = mix(-18.0, -84.0, m_p); spread[k] = mix(16.0, -26.0, m_p); elbow[k] = mix(-38.0, -92.0, m_p)
                thigh[k] = mix(-26.0, -44.0, m_p); shin[k] = mix(52.0, 84.0, m_p); leg_sp[k] = 18.0

        elif action == 'Boss_Stun':
            # Comical dizzy staggered loop! Knees buckled, figure-8 wobble, head lolling, arms dangling!
            bob = -0.18 + 0.03 * cos(2 * a)
            lean = 16.0 + 9.0 * v; bank = 16.0 * u; twist = 12.0 * sin(a + 0.6)
            nod = 14.0 + 16.0 * u; head_ry = 18.0 * v; head_rz = 22.0 * u
            jaw_open = 24.0 + 6.0 * u
            tail1_rz = 28.0 * u; tail2_rz = 34.0 * v
            for s, k in sides:
                arm[k] = -12.0 + 18.0 * sin(a + s * 1.0)
                spread[k] = 24.0 + 10.0 * cos(a + s * 0.8)
                elbow[k] = -18.0 - 12.0 * u
                thigh[k] = -42.0 + 6.0 * s * u; shin[k] = 82.0 - 6.0 * s * u; leg_sp[k] = 16.0

        elif action == 'Boss_Hit':
            # Heavy recoil flinch
            p = _keys(t, [(0, 0), (0.28, 1.0), (0.64, 0.50), (1.0, 0)])
            bob = -0.08 - 0.06 * p; dy = 0.14 * p
            lean = 8.0 - 32.0 * p; twist = 24.0 * p; bank = -10.0 * p; nod = -22.0 * p; jaw_open = 6.0 + 26.0 * p
            for k in ('Right', 'Left'):
                arm[k] = mix(-18.0, -34.0, p); spread[k] = mix(16.0, 56.0, p); elbow[k] = mix(-38.0, -24.0, p)
                thigh[k] = mix(-26.0, -34.0, p); shin[k] = mix(52.0, 68.0, p); leg_sp[k] = 16.0

        elif action == 'Boss_Defeated':
            # Comical family-friendly cartoon KO! Stagger -> Flail -> Tip onto back -> Dizzy kicking legs!
            kick = sin((t - 0.72) * 8 * pi) * _seg(t, 0.72, 0.80)
            bob = _keys(t, [(0, -0.08), (0.25, -0.14), (0.46, -0.04), (0.68, -0.82), (0.77, -0.70), (0.86, -0.80), (1.0, -0.80)])
            dy = _keys(t, [(0, 0), (0.30, 0.20), (0.72, 0.52), (1.0, 0.54)])
            hips_rx = _keys(t, [(0, 0), (0.26, -12), (0.46, -34), (0.68, -88), (1.0, -86)])
            hips_ry = _keys(t, [(0, 0), (0.26, 10), (0.68, 16), (1.0, 14)])
            lean = _keys(t, [(0, 8), (0.26, -18), (0.46, -14), (0.68, 12), (1.0, 14)])
            twist = _keys(t, [(0, 0), (0.26, 22), (0.46, -20), (0.68, 8), (1.0, 6)])
            nod = _keys(t, [(0, -4), (0.30, -24), (0.68, 22), (1.0, 24)])
            head_rz = 14.0 * sin(t * 6 * pi) * _seg(t, 0.72, 0.82)
            jaw_open = _keys(t, [(0, 8), (0.30, 34), (0.68, 26), (1.0, 24)])
            tail1_rx = _keys(t, [(0, 0), (0.68, -68), (1.0, -64)])
            tail1_rz = _keys(t, [(0, 0), (0.68, 42), (1.0, 44)])
            tail2_rz = _keys(t, [(0, 0), (0.68, 34), (1.0, 38)])
            for s, k in sides:
                flail = sin(t * 14 * pi + s * 1.4) * _keys(t, [(0.15, 0), (0.30, 1), (0.58, 1), (0.70, 0)])
                arm[k] = _keys(t, [(0, -18), (0.36, -68), (0.68, 12), (1.0, 14)]) + 28.0 * flail
                spread[k] = _keys(t, [(0, 16), (0.36, 84), (0.68, 72), (1.0, 74)]) + 16.0 * flail
                elbow[k] = _keys(t, [(0, -38), (0.36, -24), (0.68, -32), (1.0, -36)])
                # Comical waving/kicking bull hooves up in the air after tipping back!
                thigh[k] = _keys(t, [(0, -26), (0.46, -14), (0.68, -42), (1.0, -44)]) + s * 18.0 * kick
                shin[k] = _keys(t, [(0, 52), (0.46, 28), (0.68, 56), (1.0, 58)]) - s * 14.0 * kick
                foot_rx[k] = 16.0 * _seg(t, 0.55, 0.72) + s * 12.0 * kick
                leg_sp[k] = 20.0
            auto_flat = t < 0.44

        # Apply full 22-bone pose cleanly
        pose('Hips', hips_rx, hips_ry, hips_rz, dz=bob, dx=dx, dy=dy)
        pose('Spine', lean * 0.55, bank * 0.65, twist * 0.48)
        pose('Chest', lean * 0.45, bank * 0.35, twist * 0.52)
        pose('Neck', nod * 0.38, head_ry * 0.35, head_rz * 0.35)
        pose('Head', nod * 0.62, head_ry * 0.65, head_rz * 0.65)
        pose('Jaw', jaw_open, 0, 0)
        pose('Tail1', tail1_rx, 0, tail1_rz)
        pose('Tail2', tail2_rx, 0, tail2_rz)
        for s, k in sides:
            pose(k + 'Shoulder', 0, -s * sh_ry[k], sh_rz[k])
            pose(k + 'Arm', arm[k], -s * spread[k], 0)
            pose(k + 'Forearm', elbow[k], 0, 0)
            pose(k + 'Hand', hand[k], 0, 0)
            pose(k + 'UpperLeg', thigh[k], -s * leg_sp[k], s * 8)
            pose(k + 'LowerLeg', shin[k], s * leg_sp[k] * 0.6, 0)
            frx = -(thigh[k] + shin[k]) if auto_flat else foot_rx[k]
            pose(k + 'Foot', frx, s * leg_sp[k] * 0.4, s * 6)
        for p in rig.pose.bones:
            for prop in ['rotation_quaternion', 'location']:
                p.keyframe_insert(data_path=prop, frame=frame, group=p.name)

rig.animation_data.action = bpy.data.actions['Boss_Idle']
scene.frame_start = 0
scene.frame_end = 48
scene.frame_set(0)

save('Minotaur')
export('HongQuan/Minotaur', [rig, body_ob, head_ob, armor_ob], animated=True, atlas=False)
print(f'[Minotaur] Exported rig ({len(rig.data.bones)} bones), 3 skinned meshes, {len(boss_actions_cfg)} actions -> Assets/_Toto/Art/HongQuan/Minotaur.fbx')
