"""Toto Run V2.4 • Pilot & Police Career Wearables & World Props Builder (Blender 4.5.9 LTS).
All wearables modeled in local bone-ready coordinates centered at (0, 0, 0), facing Blender -Y (Unity +Z).
Exports:
  ArtSource/CareerGear.blend
  Assets/_Toto/Art/Careers/CareerGear.fbx
Meshes (11, atlas=True):
  Gear_PilotSunglasses, Gear_PilotCap, Gear_PilotEpaulettes,
  Gear_PoliceCap, Gear_PoliceBadgeBelt, Gear_PoliceBlaster,
  Prop_Handcuffs, Prop_EvidenceBriefcase, Prop_EvidenceClue,
  Prop_FlightPortalPlane, Prop_PolicePortalBadge
"""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).parent))
from studio import *

obs = []

def add_mesh(name, m, preview_loc=(0, 0, 0)):
    ob = m.finish(name, atlas=True)
    # Local mesh vertices stay strictly centered at (0,0,0) for Unity KitBake prefabs;
    # preview_loc spreads objects cleanly in the .blend showcase scene without altering mesh coordinates!
    ob.location = preview_loc
    obs.append(ob)
    return ob

def shield_pts(w, h):
    """Original stylized cartoon heraldic heater shield outline (XZ plane, centered at 0,0)."""
    return [
        (-w * 0.46,  h * 0.42),
        (-w * 0.22,  h * 0.48),
        ( 0.0,       h * 0.50),
        ( w * 0.22,  h * 0.48),
        ( w * 0.46,  h * 0.42),
        ( w * 0.50,  h * 0.14),
        ( w * 0.44, -h * 0.14),
        ( w * 0.28, -h * 0.36),
        ( 0.0,      -h * 0.50),
        (-w * 0.28, -h * 0.36),
        (-w * 0.44, -h * 0.14),
        (-w * 0.50,  h * 0.14),
    ]

# ==============================================================================
# 1. Gear_PilotSunglasses: Iconic Aviator Sunglasses (~0.70m wide, centered at nose bridge)
#    Attaches to Head at Unity localPos (0, 0.413, 0.488) -> aligns over Toto's eyes & temples!
# ==============================================================================
m = Mesh()

# Gold double-bridge aviator frame: upper brow bar + curved lower nose bridge
m.pipe('BrightGold', [(-0.12, 0.008, 0.082), (0.0, -0.004, 0.088), (0.12, 0.008, 0.082)], 0.011, 8)
m.pipe('BrightGold', [(-0.068, 0.004, 0.036), (0.0, -0.008, 0.044), (0.068, 0.004, 0.036)], 0.012, 8)

for s in (-1, 1):
    # Teardrop aviator lens contour (hugging Toto's curved cartoon face via 0.56 * x^2)
    rim_pts = []
    n_seg = 32
    for i in range(n_seg):
        a = 2 * pi * i / n_seg
        ca, sa = cos(a), sin(a)
        # Classic teardrop droop on outer-lower corner!
        lx = 0.195 + 0.148 * ca
        drop = -0.024 * max(0.0, -sa) * (0.55 + 0.45 * ca)
        lz = -0.006 + 0.098 * sa + drop
        ly = 0.56 * (lx * lx) - 0.012
        rim_pts.append((s * lx, ly, lz))
    m.pipe('BrightGold', rim_pts, 0.0125, 8, True)

    # Smooth convex glossy dark-tinted aviator lens filling the teardrop frame
    center_front = (s * 0.195, 0.56 * 0.195 * 0.195 - 0.026, -0.010)
    center_back  = (s * 0.195, 0.56 * 0.195 * 0.195 + 0.008, -0.010)
    ring_f = []
    ring_b = []
    for i in range(n_seg):
        a = 2 * pi * i / n_seg
        ca, sa = cos(a), sin(a)
        lx = 0.195 + 0.142 * ca
        drop = -0.022 * max(0.0, -sa) * (0.55 + 0.45 * ca)
        lz = -0.006 + 0.092 * sa + drop
        ly = 0.56 * (lx * lx) - 0.012
        ring_f.append(m.vert((s * lx, ly - 0.006, lz), 0.5 + 0.4 * ca, 0.5 + 0.4 * sa))
        ring_b.append(m.vert((s * lx, ly + 0.006, lz), 0.5 + 0.4 * ca, 0.5 + 0.4 * sa))
    cf = m.vert(center_front, 0.5, 0.5)
    cb = m.vert(center_back, 0.5, 0.5)
    for i in range(n_seg):
        j = (i + 1) % n_seg
        if s == 1:
            m.face([cf, ring_f[i], ring_f[j]], 'ScoreboardDark', True)
            m.face([cb, ring_b[j], ring_b[i]], 'Frames', True)
        else:
            m.face([cf, ring_f[j], ring_f[i]], 'ScoreboardDark', True)
            m.face([cb, ring_b[i], ring_b[j]], 'Frames', True)

    # Stylised glossy aviation sky-glint slash across upper lens
    m.pipe('Ice', [
        (s * 0.135, 0.56 * 0.135**2 - 0.026, 0.045),
        (s * 0.215, 0.56 * 0.215**2 - 0.024, 0.010),
    ], [0.008, 0.004], 6)
    # Nose pad
    m.bulb('Pearl', (s * 0.056, 0.026, 0.012), (0.014, 0.010, 0.024), 8, 6)
    # Gold hinge + sleek side temple wrapping over Toto's ears
    m.bulb('Gold', (s * 0.345, 0.056, 0.044), (0.016, 0.014, 0.014), 8, 6)
    m.pipe('BrightGold', [
        (s * 0.345, 0.058, 0.044),
        (s * 0.415, 0.130, 0.036),
        (s * 0.488, 0.255, 0.024),
        (s * 0.522, 0.410, -0.012),
        (s * 0.524, 0.525, -0.024),
        (s * 0.518, 0.570, -0.068),
    ], [0.014, 0.013, 0.012, 0.011, 0.012, 0.009], 8)
    # Dark rubber ear-tip sleeve
    m.pipe('ScoreboardDark', [
        (s * 0.523, 0.460, -0.018),
        (s * 0.524, 0.525, -0.024),
        (s * 0.518, 0.570, -0.068),
    ], [0.014, 0.015, 0.011], 8)

add_mesh('Gear_PilotSunglasses', m, (-2.4, 0, 1.2))

# ==============================================================================
# 2. Gear_PilotCap: Navy Airline Captain Peaked Cap (~0.92m dome, winged-star emblem)
#    Attaches to Head at Unity localPos (0, 0.805, 0.03), localEuler (-6, 0, 0)
# ==============================================================================
m = Mesh()

# Fitted navy cap band gripping Toto's wide cartoon dome
m.loft('ScoreboardDark', [
    (-0.055, 0.430, 0.395, 0, 0.00),
    ( 0.025, 0.438, 0.402, 0, -0.01),
    ( 0.075, 0.452, 0.418, 0, -0.02),
], 32, 0.86)
# Crisp flared airline captain crown (rises slightly higher in front for iconic silhouette!)
def cap_warp(p, a, i):
    if p.z > 0.06:
        front = max(0.0, -sin(a))
        p.z += 0.055 * front * ((p.z - 0.06) / 0.14)
    return p

m.loft('ScoreboardDark', [
    (0.065, 0.448, 0.414, 0, -0.02),
    (0.135, 0.488, 0.455, 0, -0.03),
    (0.185, 0.465, 0.435, 0, -0.03),
    (0.205, 0.340, 0.315, 0, -0.02),
    (0.212, 0.120, 0.110, 0, -0.01),
], 32, 0.84, True, cap_warp)

# Crisp white & gold captain crown piping trim around upper flare
pipe_pts = []
for i in range(36):
    a = 2 * pi * i / 36
    x = 0.485 * power(cos(a), 0.84)
    y = -0.03 + 0.452 * power(sin(a), 0.84)
    z = 0.145 + 0.036 * max(0.0, -sin(a))
    pipe_pts.append((x, y, z))
m.pipe('BrightGold', pipe_pts, 0.010, 6, True)

# Glossy curved black peaked brim extending forward along -Y
brim_rows = []
for j, (r_s, z_off, y_shift) in enumerate([(0.96, -0.035, 0.0), (1.18, -0.052, -0.075), (1.36, -0.088, -0.145)]):
    row = []
    for i in range(15):
        ang = mix(-pi * 0.88, -pi * 0.12, i / 14.0)
        x = 0.435 * r_s * cos(ang)
        y = 0.395 * r_s * sin(ang) + y_shift
        z = z_off - 0.018 * (1.0 - abs(cos(ang)))
        row.append(m.vert((x, y, z), i / 14.0, j / 2.0))
    brim_rows.append(row)
# Solid thickened brim (top + bottom skin)
brim_bot = []
for j, (r_s, z_off, y_shift) in enumerate([(0.96, -0.058, 0.0), (1.18, -0.074, -0.075), (1.36, -0.104, -0.145)]):
    row = []
    for i in range(15):
        ang = mix(-pi * 0.88, -pi * 0.12, i / 14.0)
        x = 0.435 * r_s * cos(ang)
        y = 0.395 * r_s * sin(ang) + y_shift
        z = z_off - 0.018 * (1.0 - abs(cos(ang)))
        row.append(m.vert((x, y, z), i / 14.0, j / 2.0))
    brim_bot.append(row)
m.skin('Frames', brim_rows, True, False)
m.skin('Frames', brim_bot[::-1], True, False)
# Edge rim around outer visor
outer_arc = []
for i in range(15):
    ang = mix(-pi * 0.88, -pi * 0.12, i / 14.0)
    x = 0.435 * 1.36 * cos(ang)
    y = 0.395 * 1.36 * sin(ang) - 0.145
    z = -0.096 - 0.018 * (1.0 - abs(cos(ang)))
    outer_arc.append((x, y, z))
m.pipe('Frames', outer_arc, 0.013, 8)
# Gold captain oak-leaf ("scrambled eggs") arcs on visor!
for s in (-1, 1):
    m.pipe('BrightGold', [
        (s * 0.06, -0.58, -0.078),
        (s * 0.18, -0.56, -0.074),
        (s * 0.30, -0.49, -0.064),
    ], [0.014, 0.016, 0.008], 6)

# Gold braided chin cord across front brim seam + twin gold side buttons
cord_pts = []
for i in range(17):
    ang = mix(-pi * 0.96, -pi * 0.04, i / 16.0)
    cord_pts.append((0.452 * cos(ang), -0.01 + 0.415 * sin(ang), -0.016))
m.pipe('BrightGold', cord_pts, 0.016, 8)
for s in (-1, 1):
    m.bulb('BrightGold', (s * 0.452, -0.02, -0.012), (0.024, 0.026, 0.026), 10, 6)

# Gold Winged-Star Captain Emblem mounted front-center on crown!
m.seal('BrightGold', shield_pts(0.13, 0.15), -0.452, 0.028, 0.10, (0.0, 0.105))
m.star((0.0, -0.468, 0.105), 0.056, 0.018, 'Star')
for s in (-1, 1):
    for w_i, (dz, span, rad) in enumerate([(0.032, 0.165, 0.014), (0.008, 0.140, 0.013), (-0.014, 0.110, 0.011)]):
        m.pipe('BrightGold', [
            (s * 0.058, -0.452, 0.102 + dz * 0.6),
            (s * (0.058 + span * 0.55), -0.434, 0.110 + dz),
            (s * (0.058 + span), -0.402, 0.118 + dz),
        ], [rad, rad * 0.9, rad * 0.35], 6)

add_mesh('Gear_PilotCap', m, (-1.2, 0, 1.2))

# ==============================================================================
# 3. Gear_PilotEpaulettes: Twin 4-Stripe Shoulder Boards + Aviation Necktie + Wing Pin
#    Attaches to Chest (Z=0.635) at Unity localPos (0, 0.06, 0) -> world Z=0.695
# ==============================================================================
m = Mesh()

# Twin Navy Captain Epaulettes with 4 Crisp Gold Stripes atop shoulders
for s in (-1, 1):
    m.at((s * 0.215, 0.0, 0.088), 0)
    # Slightly angled shoulder board pad
    m.box('ScoreboardDark', (0, 0, 0), (0.135, 0.088, 0.024), 0.008)
    # 4 golden captain rank stripes!
    for j in range(4):
        sx = -0.038 + j * 0.024
        m.box('BrightGold', (sx, 0, 0.013), (0.012, 0.084, 0.007))
    # Inner collar anchor button
    m.bulb('BrightGold', (-s * 0.054, 0, 0.016), (0.011, 0.011, 0.008), 8, 6)
    m.at()

# Crisp Navy Aviation Necktie + Gold Tie Bar hanging cleanly over Toto's shirt front
# Windsor knot at collar
m.loft('ScoreboardDark', [
    (0.062, 0.026, 0.018, 0, -0.158),
    (0.095, 0.036, 0.022, 0, -0.150),
    (0.108, 0.028, 0.018, 0, -0.145),
], 12, 0.72)
# Tapered tie blade following chest curvature down cleanly outside shirt front
tie_rows = []
for i, (z, hw, y) in enumerate([
    ( 0.068, 0.022, -0.168),
    ( 0.005, 0.030, -0.184),
    (-0.075, 0.038, -0.194),
    (-0.155, 0.044, -0.196),
    (-0.205, 0.004, -0.194),
]):
    tie_rows.append([
        m.vert((-hw, y - 0.010, z), 0, i / 4.0),
        m.vert(( hw, y - 0.010, z), 1, i / 4.0),
        m.vert(( hw, y + 0.008, z), 1, i / 4.0),
        m.vert((-hw, y + 0.008, z), 0, i / 4.0),
    ])
m.skin('ScoreboardDark', tie_rows, False, True)
# Gleaming gold tie clip
m.box('BrightGold', (0.004, -0.202, -0.035), (0.072, 0.012, 0.014), 0.003)

# Golden Aviation Wing Chest Pin on Toto's LEFT chest (Blender +X -> Unity -X!)
m.bulb('BrightGold', (0.118, -0.182, 0.028), (0.026, 0.014, 0.028), 10, 6)
m.star((0.118, -0.196, 0.028), 0.022, 0.008, 'Star')
for s in (-1, 1):
    m.pipe('BrightGold', [
        (0.118 + s * 0.022, -0.184, 0.032),
        (0.118 + s * 0.072, -0.172, 0.036),
    ], [0.010, 0.005], 6)
    m.pipe('BrightGold', [
        (0.118 + s * 0.020, -0.184, 0.020),
        (0.118 + s * 0.058, -0.176, 0.022),
    ], [0.009, 0.004], 6)

add_mesh('Gear_PilotEpaulettes', m, (0.0, 0, 1.2))

# ==============================================================================
# 4. Gear_PoliceCap: Original Cartoon Navy Police Cap (5-Point Star Badge, ZERO real logos!)
#    Attaches to Head at Unity localPos (0, 0.810, 0.035), localEuler (-5, 0, 0)
# ==============================================================================
m = Mesh()

# Snug navy lower band + bold BrightGold ribbon band
m.loft('ScoreboardDark', [
    (-0.055, 0.432, 0.398, 0,  0.00),
    ( 0.020, 0.440, 0.405, 0, -0.01),
    ( 0.072, 0.452, 0.418, 0, -0.02),
], 32, 0.86)
m.loft('BrightGold', [
    (0.018, 0.448, 0.412, 0, -0.012),
    (0.044, 0.452, 0.416, 0, -0.016),
], 32, 0.86)

# Flared cartoon officer crown in crisp Blue/Navy + Sky piping
m.loft('Blue', [
    (0.064, 0.448, 0.414, 0, -0.02),
    (0.138, 0.492, 0.456, 0, -0.03),
    (0.188, 0.468, 0.435, 0, -0.03),
    (0.208, 0.340, 0.315, 0, -0.02),
    (0.214, 0.120, 0.110, 0, -0.01),
], 32, 0.84, True, cap_warp)

pipe_pts = []
for i in range(36):
    a = 2 * pi * i / 36
    x = 0.490 * power(cos(a), 0.84)
    y = -0.03 + 0.454 * power(sin(a), 0.84)
    z = 0.148 + 0.036 * max(0.0, -sin(a))
    pipe_pts.append((x, y, z))
m.pipe('Sky', pipe_pts, 0.011, 6, True)

# Glossy dark visor brim extending forward along -Y
brim_rows = []
brim_bot = []
for j, (r_s, z_off, y_shift) in enumerate([(0.96, -0.034, 0.0), (1.17, -0.052, -0.070), (1.34, -0.086, -0.135)]):
    rt, rb = [], []
    for i in range(15):
        ang = mix(-pi * 0.88, -pi * 0.12, i / 14.0)
        x = 0.436 * r_s * cos(ang)
        y = 0.398 * r_s * sin(ang) + y_shift
        z = z_off - 0.016 * (1.0 - abs(cos(ang)))
        rt.append(m.vert((x, y, z), i / 14.0, j / 2.0))
        rb.append(m.vert((x, y, z - 0.020), i / 14.0, j / 2.0))
    brim_rows.append(rt)
    brim_bot.append(rb)
m.skin('Frames', brim_rows, True, False)
m.skin('Frames', brim_bot[::-1], True, False)
outer_arc = [
    (0.436 * 1.34 * cos(mix(-pi * 0.88, -pi * 0.12, i / 14.0)),
     0.398 * 1.34 * sin(mix(-pi * 0.88, -pi * 0.12, i / 14.0)) - 0.135,
     -0.094 - 0.016 * (1.0 - abs(cos(mix(-pi * 0.88, -pi * 0.12, i / 14.0)))))
    for i in range(15)
]
m.pipe('Frames', outer_arc, 0.013, 8)

# Gold chin cord + side buttons
cord_pts = [(0.454 * cos(mix(-pi * 0.96, -pi * 0.04, i / 16.0)), -0.01 + 0.418 * sin(mix(-pi * 0.96, -pi * 0.04, i / 16.0)), -0.014) for i in range(17)]
m.pipe('BrightGold', cord_pts, 0.015, 8)
for s in (-1, 1):
    m.bulb('BrightGold', (s * 0.454, -0.02, -0.010), (0.024, 0.026, 0.026), 10, 6)

# Original 5-Point Golden Star Shield Cap Badge front-center!
m.seal('BrightGold', shield_pts(0.145, 0.165), -0.454, 0.028, 0.10, (0.0, 0.108))
m.seal('Blue', shield_pts(0.108, 0.125), -0.464, 0.018, 0.10, (0.0, 0.108))
m.star((0.0, -0.474, 0.108), 0.056, 0.020, 'Star')

add_mesh('Gear_PoliceCap', m, (1.2, 0, 1.2))

# ==============================================================================
# 5. Gear_PoliceBadgeBelt: Gold Star Shield Chest Badge + Tactical Patrol Belt & Gear
#    Attaches to Chest (Z=0.635) at Unity localPos (0, -0.02, 0) -> world Z=0.615
# ==============================================================================
m = Mesh()

# Original Golden Star Shield Badge on Toto's LEFT chest (Blender +X -> Unity -X!)
m.seal('BrightGold', shield_pts(0.115, 0.135), -0.184, 0.022, 0.10, (0.122, 0.068))
m.seal('Blue', shield_pts(0.085, 0.100), -0.193, 0.014, 0.10, (0.122, 0.068))
m.star((0.122, -0.200, 0.068), 0.044, 0.016, 'Star')

# Officer silver nameplate & collar badge on RIGHT chest (Blender -X -> Unity +X)
m.box('Chrome', (-0.115, -0.182, 0.068), (0.082, 0.014, 0.028), 0.004)
m.box('ScoreboardDark', (-0.115, -0.189, 0.068), (0.066, 0.006, 0.014))
# Shoulder patrol radio mic clipped on left collarbone
m.box('ScoreboardDark', (0.165, -0.145, 0.135), (0.042, 0.032, 0.054), 0.008)
m.box('Sea', (0.165, -0.162, 0.145), (0.024, 0.008, 0.014))

# Heavy Cartoon Tactical Patrol Belt wrapping snugly at waist (z = -0.215)
m.loft('ScoreboardDark', [
    (-0.252, 0.292, 0.196),
    (-0.178, 0.292, 0.196),
], 28, 0.78)
# Belt keeper loops
for ang in (0.45, -0.45, pi - 0.45, -pi + 0.45):
    bx = 0.296 * power(cos(ang), 0.78)
    by = 0.198 * power(sin(ang), 0.78)
    m.box('Frames', (bx, by, -0.215), (0.028, 0.028, 0.082), 0.006, ang)
# Gleaming gold rectangular patrol buckle front-center
m.box('BrightGold', (0, -0.204, -0.215), (0.095, 0.026, 0.086), 0.008)
m.box('ScoreboardDark', (0, -0.212, -0.215), (0.056, 0.016, 0.048), 0.004)
m.box('BrightGold', (0, -0.216, -0.215), (0.014, 0.016, 0.056))

# Mini cartoon walkie-talkie clipped on left hip (+X)
m.box('Rubber', (0.308, -0.025, -0.205), (0.052, 0.072, 0.125), 0.012)
m.box('Ice', (0.334, -0.025, -0.178), (0.008, 0.044, 0.032))
m.box('AmberEye', (0.334, -0.025, -0.212), (0.008, 0.038, 0.018))
m.pipe('ScoreboardDark', [(0.312, -0.042, -0.145), (0.316, -0.042, -0.048)], [0.009, 0.005], 6)

# Handcuff pouch + chrome cuff ring peeking out on right-rear hip (-X)
m.box('Rubber', (-0.295, 0.055, -0.215), (0.056, 0.095, 0.105), 0.014)
m.box('BrightGold', (-0.323, 0.055, -0.190), (0.010, 0.022, 0.022), 0.003)
cuff_peek = [(-0.315, 0.055 + 0.032 * cos(i * 2 * pi / 12), -0.268 + 0.032 * sin(i * 2 * pi / 12)) for i in range(12)]
m.pipe('Chrome', cuff_peek, 0.008, 6, True)

# Utility flashlight / badge pouch on front-right hip
m.box('Frames', (-0.245, -0.135, -0.215), (0.062, 0.052, 0.088), 0.010)
m.box('Chrome', (-0.245, -0.158, -0.195), (0.024, 0.012, 0.014))

add_mesh('Gear_PoliceBadgeBelt', m, (2.4, 0, 1.2))

# ==============================================================================
# 6. Gear_PoliceBlaster: Chunky Cartoon Tactical Stun-Blaster (Origin at Grip Center!)
#    Extends along Blender -Y (Unity +Z forward), top along +Z (Unity +Y up)
# ==============================================================================
m = Mesh()

# Ergonomic grip handle centered at (0, 0, 0)
m.pipe('ScoreboardDark', [(0, 0.015, -0.085), (0, 0.000, 0.025)], [0.024, 0.022], 8)
m.box('BrightGold', (0, 0.016, -0.088), (0.042, 0.052, 0.016), 0.005)
# Trigger guard & amber stun trigger
m.pipe('Slate', [(0, -0.012, -0.032), (0, -0.068, -0.032), (0, -0.072, 0.016)], 0.007, 6)
m.box('AmberEye', (0, -0.036, -0.006), (0.012, 0.016, 0.028), 0.003)

# Chunky stylized cartoon blaster housing (navy/slate/blue)
m.box('Blue', (0, -0.085, 0.056), (0.074, 0.285, 0.092), 0.018)
m.box('ScoreboardDark', (0, -0.115, 0.088), (0.064, 0.245, 0.036), 0.010)
m.box('Slate', (0, 0.056, 0.058), (0.068, 0.048, 0.082), 0.014)
# Glowing status battery bar at rear of blaster
m.box('Mint', (0, 0.080, 0.064), (0.044, 0.012, 0.038), 0.004)

# Glowing cyan energy core coils visible along both sides of barrel!
for s in (-1, 1):
    m.box('Ice', (s * 0.036, -0.130, 0.056), (0.014, 0.145, 0.032), 0.006)
    for k_r in range(3):
        m.box('Chrome', (s * 0.038, -0.085 - k_r * 0.045, 0.056), (0.014, 0.012, 0.044), 0.003)

# Barrel shroud & flared Amber/Gold cartoon stun emitter dish!
m.pipe('Steel', [(0, -0.220, 0.056), (0, -0.295, 0.056)], [0.036, 0.032], 14)
m.pipe('BrightGold', [(0, -0.278, 0.056), (0, -0.322, 0.056)], [0.038, 0.046], 16)
m.pipe('AmberEye', [(0, -0.312, 0.056), (0, -0.328, 0.056)], [0.038, 0.034], 16)
m.bulb('Ice', (0, -0.322, 0.056), (0.026, 0.018, 0.026), 12, 6)

# Top holographic sight frame with glowing cyan reticle
m.box('Chrome', (0, -0.065, 0.118), (0.048, 0.082, 0.034), 0.006)
m.box('ScoreboardDark', (0, -0.065, 0.118), (0.036, 0.086, 0.022))
m.bulb('Mint', (0, -0.070, 0.118), (0.008, 0.008, 0.008), 8, 6)

add_mesh('Gear_PoliceBlaster', m, (3.4, 0, 1.2))

# ==============================================================================
# 7. Prop_Handcuffs: Cartoon Metallic Silver Double-Ring Handcuffs (~0.28m wide)
# ==============================================================================
m = Mesh()

for s in (-1, 1):
    cx = s * 0.098
    # Main thick polished chrome cuff ring (in XZ plane, slight playful flare)
    pts = [(cx + 0.062 * cos(i * 2 * pi / 24), 0.008 * sin(i * 2 * pi / 24), 0.062 * sin(i * 2 * pi / 24)) for i in range(24)]
    m.pipe('Chrome', pts, 0.013, 8, True)
    # Ratchet locking housing block at inner-top junction
    m.box('Steel', (cx - s * 0.046, 0, 0.044), (0.040, 0.028, 0.036), 0.008)
    m.bulb('ScoreboardDark', (cx - s * 0.046, -0.015, 0.044), (0.008, 0.005, 0.010), 8, 6)
    m.bulb('BrightGold', (cx + s * 0.058, 0, -0.016), (0.012, 0.016, 0.012), 8, 6)

# 3 Interlocking 3D chrome chain links connecting left & right cuffs!
for idx, (lx, rot_x) in enumerate([(-0.026, 0.0), (0.0, pi * 0.5), (0.026, 0.0)]):
    link = []
    for i in range(14):
        a = i * 2 * pi / 14
        rx = 0.018 * cos(a)
        ry = 0.011 * sin(a) * sin(rot_x)
        rz = 0.011 * sin(a) * cos(rot_x)
        link.append((lx + rx, ry, 0.052 + rz))
    m.pipe('Chrome', link, 0.0055, 6, True)

add_mesh('Prop_Handcuffs', m, (-2.2, -1.6, 0.4))

# ==============================================================================
# 8. Prop_EvidenceBriefcase: Glowing Cartoon Detective Evidence Hardcase (bottom at Z=0)
# ==============================================================================
m = Mesh()

# Main briefcase shell (0.48m wide x 0.16m thick x 0.34m tall, bottom at Z=0)
m.box('ScoreboardDark', (0, 0, 0.175), (0.48, 0.155, 0.33), 0.024)
m.box('Steel', (0, 0, 0.175), (0.44, 0.162, 0.29), 0.018)
# Recessed horizontal strength ribs
for dz in (-0.08, 0.08):
    m.box('ScoreboardDark', (0, 0, 0.175 + dz), (0.40, 0.168, 0.022), 0.005)
# 8 Reinforced gleaming Chrome corner bumpers
for sx in (-1, 1):
    for sz in (0.032, 0.318):
        m.box('Chrome', (sx * 0.228, 0, sz), (0.054, 0.172, 0.054), 0.012)
# Twin gleaming BrightGold clasp latches on top edge
for sx in (-1, 1):
    m.box('BrightGold', (sx * 0.135, 0, 0.342), (0.052, 0.072, 0.028), 0.006)
# Arched ergonomic carry handle on top
m.pipe('Rubber', [
    (-0.082, 0, 0.338), (-0.076, 0, 0.402), (0.0, 0, 0.410), (0.076, 0, 0.402), (0.082, 0, 0.338)
], 0.016, 8)
# Glowing holographic evidence seal emblem on BOTH front and back!
for sy in (-1, 1):
    m.seal('BrightGold', shield_pts(0.12, 0.14), sy * 0.084, 0.016, 0.10, (0, 0.175))
    m.star((0, sy * 0.094, 0.175), 0.045, 0.012, 'Ice')

add_mesh('Prop_EvidenceBriefcase', m, (-0.8, -1.6, 0.0))

# ==============================================================================
# 9. Prop_EvidenceClue: Glowing Cartoon Detective Magnifying Glass & Dossier Clue (Z=0)
# ==============================================================================
m = Mesh()

# Glowing golden evidence beacon plinth + crisp clue dossier folder at base (Z=0..0.06)
m.loft('AmberEye', [(0.00, 0.24, 0.24), (0.025, 0.22, 0.22)], 20)
m.box('MapleFloor', (0, 0, 0.038), (0.28, 0.22, 0.026), 0.008, 0.18)
m.box('LineWhite', (0.01, -0.01, 0.054), (0.22, 0.17, 0.012), 0.003, 0.18)
m.box('Cherry', (-0.04, -0.02, 0.062), (0.09, 0.024, 0.006), 0, 0.18)
m.box('Blue', (0.02, 0.03, 0.062), (0.12, 0.018, 0.006), 0, 0.18)

# Stylized tilted cartoon Magnifying Glass hovering above dossier!
m.at((0.02, -0.02, 0.26), 0.25)
# Wooden/bronze handle angled down-right
m.pipe('Wood', [(0.075, 0, -0.075), (0.185, 0, -0.185)], [0.020, 0.026], 10)
m.bulb('BrightGold', (0.190, 0, -0.190), (0.028, 0.028, 0.028), 10, 6)
m.pipe('BrightGold', [(0.068, 0, -0.068), (0.088, 0, -0.088)], 0.024, 10)
# Thick golden magnifying ring in XZ plane
lens_pts = [(0.115 * cos(i * 2 * pi / 28), 0, 0.115 * sin(i * 2 * pi / 28)) for i in range(28)]
m.pipe('BrightGold', lens_pts, 0.018, 8, True)
# Glowing cyan glass lens disk
m.bulb('Ice', (0, 0, 0), (0.105, 0.024, 0.105), 20, 8)
m.bulb('LEDLight', (-0.035, -0.020, 0.038), (0.028, 0.012, 0.016), 10, 6)
m.at()

add_mesh('Prop_EvidenceClue', m, (0.6, -1.6, 0.0))

# ==============================================================================
# 10. Prop_FlightPortalPlane: Cute Stylized Mini Airplane Sculpture (~1.80m span)
#     Centered at (0, 0, 0), facing Blender -Y (Unity +Z) for Campus Walk Pilot Portal!
# ==============================================================================
m = Mesh()

# Chubby cute cartoon airplane fuselage (length ~1.48m along Y: -0.72 nose .. +0.76 tail)
m.loft('LineWhite', [
    (-0.24, 0.10, 0.12, 0, -0.68),
    (-0.18, 0.19, 0.22, 0, -0.42),
    (-0.14, 0.23, 0.24, 0,  0.00),
    (-0.10, 0.16, 0.18, 0,  0.46),
    (-0.04, 0.06, 0.08, 0,  0.74),
], 18, 0.82)
# Actually loft along Y cleanly using skin! Let's build crisp lengthwise fuselage rings along Y!
m = Mesh()
fuse_spec = [
    (-0.68, 0.08, 0.08, 0.00, 'Cherry'),
    (-0.56, 0.18, 0.18, 0.00, 'LineWhite'),
    (-0.32, 0.23, 0.23, 0.02, 'LineWhite'),
    ( 0.00, 0.24, 0.23, 0.02, 'LineWhite'),
    ( 0.34, 0.17, 0.17, 0.04, 'LineWhite'),
    ( 0.62, 0.09, 0.10, 0.08, 'Blue'),
    ( 0.78, 0.03, 0.04, 0.11, 'Blue'),
]
f_rows = []
for i, (y, rx, rz, cz, _) in enumerate(fuse_spec):
    f_rows.append([
        m.vert((rx * cos(j * 2 * pi / 20), y, cz + rz * sin(j * 2 * pi / 20)), j / 20.0, i / (len(fuse_spec) - 1))
        for j in range(20)
    ])
for i in range(len(f_rows) - 1):
    col = 'Cherry' if i == 0 else ('Blue' if i >= 4 else 'LineWhite')
    m.skin(col, [f_rows[i], f_rows[i + 1]], True, False)
m.face(f_rows[0][::-1], 'Cherry')
m.face(f_rows[-1], 'Blue')

# Bold racing gold side stripes & blue belly keel
for s in (-1, 1):
    m.pipe('BrightGold', [(s * 0.18, -0.50, 0.00), (s * 0.24, -0.05, 0.02), (s * 0.14, 0.42, 0.05), (s * 0.05, 0.72, 0.10)], [0.022, 0.026, 0.020, 0.012], 6)
# Glowing cartoon canopy bubble
m.bulb('Ice', (0, -0.06, 0.22), (0.175, 0.28, 0.155), 18, 10, 0.85)
m.pipe('Blue', [(0, -0.30, 0.19), (0, -0.05, 0.365), (0, 0.20, 0.20)], 0.016, 6)

# Cute broad main wings (1.80m span: X = -0.90 .. +0.90!)
for s in (-1, 1):
    w_rows = []
    for k_w, (x, chord, thick, z_w) in enumerate([(0.16, 0.42, 0.068, -0.02), (0.58, 0.34, 0.052, 0.01), (0.88, 0.24, 0.034, 0.04)]):
        row = []
        for j in range(12):
            a = j * 2 * pi / 12
            row.append(m.vert((s * x, -0.06 + chord * 0.5 * cos(a), z_w + thick * 0.5 * sin(a)), k_w / 2.0, j / 12.0))
        w_rows.append(row)
    m.skin('LineWhite', w_rows if s == 1 else w_rows[::-1], True, True)
    # Cherry & Gold wingtips
    m.bulb('Cherry', (s * 0.90, -0.06, 0.055), (0.045, 0.125, 0.026), 10, 6)
    m.box('BrightGold', (s * 0.76, -0.06, 0.032), (0.07, 0.28, 0.044), 0.01)

# Swept tail fin + horizontal stabilizers + gold star
m.box('Blue', (0, 0.64, 0.28), (0.055, 0.30, 0.36), 0.016)
m.box('Cherry', (0, 0.66, 0.44), (0.060, 0.24, 0.075), 0.012)
m.box('LineWhite', (0, 0.66, 0.13), (0.68, 0.22, 0.042), 0.012)
m.box('Cherry', (0, 0.66, 0.13), (0.70, 0.06, 0.046), 0.008)
# Cute 3-blade nose propeller + crimson spinner
m.bulb('Cherry', (0, -0.74, 0.00), (0.072, 0.115, 0.072), 14, 8)
for b_i in range(3):
    ang = b_i * 2 * pi / 3 + 0.3
    ca, sa = cos(ang), sin(ang)
    m.pipe('ScoreboardDark', [(0, -0.73, 0), (0.28 * ca, -0.74, 0.28 * sa)], [0.026, 0.018], 6)
    m.bulb('BrightGold', (0.29 * ca, -0.74, 0.29 * sa), (0.022, 0.012, 0.022), 8, 6)

add_mesh('Prop_FlightPortalPlane', m, (-1.8, -3.6, 1.0))

# ==============================================================================
# 11. Prop_PolicePortalBadge: Bold 3D Golden Shield-Star Emblem (~1.50m tall)
#     Centered at (0, 0, 0), facing Blender -Y (Unity +Z) for Campus Walk Police Portal!
# ==============================================================================
m = Mesh()

# Thick heroic multi-layered beveled golden heater shield (~1.48m tall x 1.16m wide!)
m.seal('BrightGold', shield_pts(1.16, 1.44), 0.0, 0.16, 0.09, (0, 0))
m.seal('BronzeArmor', shield_pts(1.00, 1.24), 0.0, 0.19, 0.08, (0, 0))
m.seal('Blue', shield_pts(0.88, 1.08), 0.0, 0.22, 0.08, (0, 0))

# Bold chunky 3D 5-point Star mounted proudly on BOTH front (-Y) and back (+Y) for 360° portal spin!
m.star((0, -0.145, 0.04), 0.38, 0.085, 'Star')
m.star((0,  0.145, 0.04), 0.38, 0.085, 'Star')
# Center glowing Ice badge jewel on both sides
m.bulb('Ice', (0, -0.195, 0.04), (0.095, 0.032, 0.095), 14, 6)
m.bulb('Ice', (0,  0.195, 0.04), (0.095, 0.032, 0.095), 14, 6)

# Crown scroll top crest & stylized wing-laurel accents flanking shield!
m.box('BrightGold', (0, 0, 0.72), (0.52, 0.16, 0.14), 0.04)
m.bulb('Star', (0, 0, 0.81), (0.11, 0.09, 0.09), 12, 6)
for s in (-1, 1):
    m.pipe('BrightGold', [
        (s * 0.44, 0, -0.46),
        (s * 0.64, 0, -0.16),
        (s * 0.68, 0,  0.22),
        (s * 0.56, 0,  0.54),
    ], [0.048, 0.058, 0.054, 0.036], 8)
    # 3 Stylized golden laurel feathers along outer edge
    for lz, l_out in [(-0.18, 0.78), (0.08, 0.82), (0.34, 0.76)]:
        m.bulb('Star', (s * l_out, 0, lz), (0.11, 0.048, 0.058), 10, 6)

add_mesh('Prop_PolicePortalBadge', m, (1.8, -3.6, 1.0))

save('CareerGear')
export('Careers/CareerGear', obs, animated=False, atlas=True)
print(f'[CareerGear] Exported {len(obs)} meshes -> Assets/_Toto/Art/Careers/CareerGear.fbx')
