"""Toto Run V2.4 • SkyWing Cartoon Trainer Aircraft, Jetliner, Airport Island & SkyRing (Blender 4.5.9 LTS).
All aircraft face Blender -Y (maps to Unity +Z forward!). Ground plane is Z=0 (Unity Y=0).
Exports:
  ArtSource/TrainerAircraft.blend
  Assets/_Toto/Art/Pilot/TrainerAircraft.fbx
Meshes (9, atlas=True):
  Aircraft_Fuselage         (open-cockpit trainer fuselage ~7.6m, wings ~9.6m, tail, cowling)
  Aircraft_CanopyGlass      (smooth curved bubble canopy dome -> ShieldShell transparent glass in Unity)
  Aircraft_CockpitInterior  (6 round 3D dials, horizon display, throttle, armrests, pilot seat for Toto @ Unity (0,0.35,0.15))
  Aircraft_ControlYoke      (twin-horn yoke, raw pivot (0,0,0), assembled at Unity (0.0, 0.65, 0.75))
  Aircraft_Propeller        (3-blade prop + crimson spinner, raw pivot (0,0,0), assembled at Unity (0.0, 1.14, 3.52))
  Aircraft_LandingGear      (tricycle gear + fairings, raw pivot (0,0,0), assembled at Unity (0.0, 0.46, 0.15))
  Aircraft_Jetliner         (bonus unlockable twin-engine cartoon regional airliner ~12.5m)
  Aircraft_AirportWorld     (SkyWing Aviation Island: 420m x 26m runway, apron, ATC tower, hangar, wind sock, island & hills)
  Aircraft_SkyRing          (glowing gold/cyan 8.5m radius aerial checkpoint ring with 3D directional chevrons)
"""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).parent))
from studio import *

obs = []

def add_mesh(name, m, loc=(0, 0, 0)):
    ob = m.finish(name, atlas=True)
    ob.location = loc
    obs.append(ob)
    return ob

def loft_y(m, k, rings, n=24, p=0.84, cap_start=True, cap_end=True, sm=True):
    """Loft rings along Blender Y axis: each ring is (y, rx, rz, cx, cz)."""
    rows = []
    for i, r in enumerate(rings):
        y, rx, rz, cx, cz = (*r, 0.0, 0.0)[:5]
        row = []
        for j in range(n):
            a = j * 2 * pi / n
            row.append(m.vert((cx + rx * power(cos(a), p), y, cz + rz * power(sin(a), p)), j / n, i / max(1, len(rings) - 1)))
        rows.append(row)
    m.skin(k, rows, sm, False)
    if cap_start:
        m.face(rows[0][::-1], k)
    if cap_end:
        m.face(rows[-1], k)
    return rows

def airfoil_ring(m, x, y_le, chord, thick, z_mid, n=16):
    """Creates a clean airfoil cross-section ring at X along Y/Z."""
    row = []
    for j in range(n):
        a = j * 2 * pi / n
        # Smooth teardrop-like cartoon airfoil profile (blunt LE at -Y, tapered TE at +Y)
        u = 0.5 * (1.0 - cos(a))  # 0 at leading edge, 1 at trailing edge
        y = y_le + u * chord
        camber = 0.07 * thick * sin(u * pi)
        half_t = 0.5 * thick * sin(a) * (1.0 - 0.35 * u)
        z = z_mid + camber + half_t
        row.append(m.vert((x, y, z), u, j / n))
    return row

# ==============================================================================
# 1. Aircraft_Fuselage: Sleek Low-Poly Cartoon Trainer (~7.60m long, ~9.60m span)
#    Open hollow cockpit from Y=-0.98 .. +0.58 (Unity Z=-0.58 .. +0.98) for seated Toto!
# ==============================================================================
m = Mesh()

# --- Forward Nose & Engine Cowling (Y = -3.48 .. -0.96, hollow back meets cockpit!) ---
nose_rings = [
    (-3.48, 0.32, 0.32, 0.0, 1.14),
    (-3.34, 0.46, 0.44, 0.0, 1.12),
    (-2.95, 0.62, 0.56, 0.0, 1.06),
    (-2.35, 0.72, 0.62, 0.0, 1.02),
    (-1.65, 0.78, 0.64, 0.0, 1.00),
    (-0.96, 0.80, 0.62, 0.0, 0.98),
]
# Split color bands cleanly along cowling & nose
loft_y(m, 'Cherry',    nose_rings[0:2], 24, 0.86, True, False)
loft_y(m, 'LineWhite', nose_rings[1:6], 24, 0.82, False, True)

# Engine cowling details: cooling intake grille, landing light, twin chrome exhaust pipes!
m.box('ScoreboardDark', (0, -3.44, 0.96), (0.44, 0.14, 0.22), 0.03)
for gz in (0.90, 0.96, 1.02):
    m.box('Chrome', (0, -3.50, gz), (0.38, 0.03, 0.022))
m.bulb('LEDLight', (0, -3.46, 0.80), (0.095, 0.045, 0.075), 12, 6)
m.bulb('Chrome',   (0, -3.44, 0.80), (0.115, 0.035, 0.092), 12, 6)
# Upper nose anti-glare navy strip ahead of windshield
m.box('ScoreboardDark', (0, -1.78, 1.56), (0.56, 1.38, 0.10), 0.04)
# Twin stubby side exhaust stacks + cooling cowl vents
for s in (-1, 1):
    m.pipe('Steel', [(s * 0.56, -2.75, 0.74), (s * 0.68, -2.62, 0.66), (s * 0.68, -2.35, 0.64)], [0.052, 0.046, 0.044], 8)
    m.pipe('Chrome', [(s * 0.68, -2.38, 0.64), (s * 0.68, -2.26, 0.64)], 0.048, 8)
    # Crimson & BrightGold nose racing cheatline stripes
    m.pipe('Cherry', [(s * 0.45, -3.32, 1.12), (s * 0.72, -2.30, 1.06), (s * 0.80, -0.96, 1.02)], [0.055, 0.075, 0.080], 8)
    m.pipe('BrightGold', [(s * 0.44, -3.32, 1.04), (s * 0.71, -2.30, 0.97), (s * 0.79, -0.96, 0.93)], [0.028, 0.036, 0.038], 6)

# --- Open Hollow Cockpit Tub (Y = -0.98 .. +0.60, completely open above Z=1.18!) ---
# Solid streamlined belly keel floor pan (Z = 0.42 .. 0.48)
m.box('Blue', (0, -0.19, 0.46), (1.46, 1.62, 0.14), 0.05)
# Curved left & right side fuselage walls enclosing cockpit tub cleanly
for s in (-1, 1):
    # Outer white/blue fuselage shell flanks along cockpit (hollow inside X = ±0.66!)
    wall_rows = []
    for i, y in enumerate([-0.98, -0.58, -0.18, 0.22, 0.60]):
        # U-shaped cross-section profile for one side wall (inner bottom -> outer bottom -> outer mid -> outer top -> inner top)
        pts = [
            (s * 0.65, y, 0.48),
            (s * 0.74, y, 0.56),
            (s * 0.81, y, 0.84),
            (s * 0.78, y, 1.16),
            (s * 0.67, y, 1.16),
            (s * 0.67, y, 0.50),
        ]
        wall_rows.append([m.vert(p, j / 6.0, i / 4.0) for j, p in enumerate(pts)])
    m.skin('LineWhite', wall_rows if s == 1 else wall_rows[::-1], True, True)
    # Matching Crimson & BrightGold side racing stripe continuing right across cockpit walls!
    m.pipe('Cherry', [(s * 0.81, -0.98, 1.02), (s * 0.81, 0.60, 1.02)], 0.075, 8)
    m.pipe('BrightGold', [(s * 0.80, -0.98, 0.93), (s * 0.80, 0.60, 0.93)], 0.036, 6)
    # Blue lower hull accent along cockpit
    m.box('Blue', (s * 0.73, -0.19, 0.58), (0.14, 1.58, 0.22), 0.03)
    # Boarding footstep grip under wing-root on left side (Blender +X)
    if s == 1:
        m.pipe('Chrome', [(0.78, 0.25, 0.48), (0.94, 0.25, 0.30), (0.94, 0.52, 0.30), (0.78, 0.52, 0.48)], 0.022, 6)

# Thick Dark Padded Cockpit Coaming Rim wrapping open cockpit opening!
rim_pts = [
    (-0.72, -0.98, 1.19), (-0.74, -0.50, 1.19), (-0.74, 0.05, 1.19), (-0.70, 0.58, 1.19),
    (-0.42,  0.64, 1.21), ( 0.00,  0.66, 1.22), ( 0.42, 0.64, 1.21),
    ( 0.70,  0.58, 1.19), ( 0.74,  0.05, 1.19), ( 0.74, -0.50, 1.19), ( 0.72, -0.98, 1.19),
    ( 0.45, -1.04, 1.22), ( 0.00, -1.06, 1.23), (-0.45, -1.04, 1.22),
]
m.pipe('ScoreboardDark', rim_pts, 0.068, 10, True)

# --- Aft Tapered Tail Cone (Y = +0.58 .. +4.12) ---
tail_rings = [
    (0.58, 0.78, 0.62, 0.0, 0.98),
    (1.25, 0.64, 0.52, 0.0, 1.02),
    (2.10, 0.46, 0.40, 0.0, 1.07),
    (3.05, 0.28, 0.28, 0.0, 1.12),
    (3.85, 0.14, 0.18, 0.0, 1.16),
    (4.12, 0.05, 0.12, 0.0, 1.18),
]
loft_y(m, 'LineWhite', tail_rings[0:4], 24, 0.84, True, False)
loft_y(m, 'Blue',      tail_rings[3:6], 24, 0.84, False, True)
# Continuation of racing stripes tapering gracefully to tail!
for s in (-1, 1):
    m.pipe('Cherry', [(s * 0.78, 0.58, 1.02), (s * 0.56, 1.60, 1.07), (s * 0.28, 3.05, 1.14), (s * 0.10, 3.95, 1.18)], [0.075, 0.060, 0.042, 0.025], 8)
    m.pipe('BrightGold', [(s * 0.77, 0.58, 0.93), (s * 0.55, 1.60, 0.99), (s * 0.27, 3.05, 1.07), (s * 0.09, 3.95, 1.12)], [0.036, 0.030, 0.022, 0.014], 6)
# Dorsal spine fairing behind canopy
m.pipe('Blue', [(0, 0.62, 1.56), (0, 1.55, 1.48), (0, 2.75, 1.38)], [0.16, 0.12, 0.08], 10)
# Lower fuselage belly accent keel strip (cleanly above ground Z >= 0.36m!)
m.pipe('Blue', [(0, -3.20, 0.72), (0, -2.00, 0.48), (0, -0.20, 0.44), (0, 1.60, 0.58), (0, 3.30, 0.88)], [0.09, 0.11, 0.08, 0.09, 0.07], 10)

# --- Main Wings (9.60m Span: X = -4.80 .. +4.80, playful 3.5° dihedral!) ---
for s in (-1, 1):
    w_rows = []
    # Root -> mid -> outer -> tip
    stations = [
        (0.68, -1.22, 1.66, 0.26, 0.68),
        (1.85, -1.16, 1.48, 0.22, 0.76),
        (3.40, -1.04, 1.22, 0.17, 0.86),
        (4.55, -0.92, 0.98, 0.13, 0.94),
    ]
    for x, y_le, ch, th, zw in stations:
        w_rows.append(airfoil_ring(m, s * x, y_le, ch, th, zw, 16))
    m.skin('LineWhite', w_rows if s == 1 else w_rows[::-1], True, True)

    # Bold Crimson & BrightGold wingtip livery stripes + upturned cartoon winglet!
    tip_rows = [
        airfoil_ring(m, s * 4.25, -0.95, 1.04, 0.142, 0.92, 14),
        airfoil_ring(m, s * 4.58, -0.91, 0.97, 0.132, 0.94, 14),
    ]
    m.skin('BrightGold', tip_rows if s == 1 else tip_rows[::-1], True, False)
    wlet_rows = [
        airfoil_ring(m, s * 4.55, -0.92, 0.98, 0.132, 0.94, 14),
        airfoil_ring(m, s * 4.76, -0.84, 0.84, 0.105, 1.06, 14),
        airfoil_ring(m, s * 4.82, -0.68, 0.62, 0.068, 1.38, 14),
    ]
    m.skin('Cherry', wlet_rows if s == 1 else wlet_rows[::-1], True, True)

    # Aviation Wingtip Nav Light (Port / Left +X = Cherry Red, Starboard / Right -X = Mint Green!)
    nav_col = 'Cherry' if s == 1 else 'Mint'
    m.bulb(nav_col, (s * 4.84, -0.78, 1.18), (0.055, 0.085, 0.055), 10, 6)

    # Aileron & Flap panel accent strips along trailing edge + Wing Walk Grip Pad
    m.box('Blue', (s * 3.10, 0.20, 0.85), (1.75, 0.24, 0.065), 0.015, s * 0.06)
    m.box('Cherry', (s * 1.48, 0.32, 0.74), (1.15, 0.26, 0.075), 0.015, s * 0.04)
    m.box('Rubber', (s * 1.10, -0.25, 0.83), (0.58, 0.92, 0.025), 0.008)
    # Star emblem on upper wing surface!
    m.box('Blue', (s * 2.80, -0.45, 0.92), (0.64, 0.64, 0.02), 0.005)
    m.bulb('BrightGold', (s * 2.80, -0.45, 0.935), (0.24, 0.24, 0.016), 10, 4)

# --- Tail Stabilizers (Vertical Fin + Swept Horizontal Tailplane) ---
# Vertical stabilizer rising smoothly to Z = 2.68m
vfin_rows = []
for z_v, y_le, ch, th in [
    (1.20, 2.75, 1.35, 0.18),
    (1.85, 3.05, 1.08, 0.14),
    (2.48, 3.38, 0.76, 0.10),
    (2.68, 3.52, 0.56, 0.07),
]:
    row = []
    for j in range(12):
        a = j * 2 * pi / 12
        u = 0.5 * (1.0 - cos(a))
        row.append(m.vert((0.5 * th * sin(a) * (1.0 - 0.3 * u), y_le + u * ch, z_v), u, j / 12.0))
    vfin_rows.append(row)
m.skin('Blue', vfin_rows[0:3], True, False)
m.skin('Cherry', vfin_rows[2:4], True, True)
# Rudder trailing trim accent + gold stripe + top flashing anti-collision beacon!
m.box('BrightGold', (0, 3.68, 2.38), (0.125, 0.68, 0.085), 0.015)
m.box('LineWhite', (0, 3.96, 1.88), (0.115, 0.22, 0.92), 0.02)
m.bulb('FlameCore', (0, 3.74, 2.74), (0.068, 0.078, 0.075), 10, 6)
# Golden Star emblem on both sides of vertical tail fin!
for s in (-1, 1):
    m.bulb('BrightGold', (s * 0.078, 3.50, 1.88), (0.016, 0.20, 0.20), 10, 6)

# Horizontal stabilizers (3.16m span: X = -1.58 .. +1.58 at Z = 1.24m)
for s in (-1, 1):
    h_rows = [
        airfoil_ring(m, s * 0.12, 3.02, 1.06, 0.13, 1.24, 12),
        airfoil_ring(m, s * 1.15, 3.24, 0.78, 0.095, 1.26, 12),
        airfoil_ring(m, s * 1.58, 3.38, 0.56, 0.068, 1.27, 12),
    ]
    m.skin('LineWhite', h_rows if s == 1 else h_rows[::-1], True, True)
    m.box('Cherry', (s * 1.46, 3.64, 1.27), (0.24, 0.56, 0.082), 0.015)
    m.box('Blue', (s * 0.85, 3.88, 1.25), (0.98, 0.18, 0.052), 0.012)

add_mesh('Aircraft_Fuselage', m, (0, 0, 0))

# ==============================================================================
# 2. Aircraft_CanopyGlass: Smooth Curved Bubble Canopy Dome (ShieldShell Glass in Unity!)
#    Generously sized (crown Z=2.38m, width 1.48m) so seated Toto + Pilot Cap fit clearly inside!
# ==============================================================================
m = Mesh()

canopy_stations = [
    # (y, rx, z_base, z_top)
    (-1.32, 0.34, 1.38, 1.44),
    (-1.12, 0.64, 1.20, 1.86),
    (-0.78, 0.74, 1.16, 2.24),
    (-0.28, 0.75, 1.15, 2.38),
    ( 0.24, 0.72, 1.16, 2.32),
    ( 0.66, 0.58, 1.19, 1.98),
    ( 0.98, 0.34, 1.28, 1.56),
    ( 1.22, 0.08, 1.36, 1.42),
]
c_rows = []
arc_n = 18
for i, (y, rx, zb, zt) in enumerate(canopy_stations):
    row = []
    h = max(0.02, zt - zb)
    for j in range(arc_n + 1):
        a = pi * (j / arc_n)  # 0 (right +X) -> pi/2 (top) -> pi (left -X)
        x = rx * cos(a)
        z = zb + h * (sin(a) ** 0.78)
        row.append(m.vert((x, y, z), j / arc_n, i / (len(canopy_stations) - 1)))
    c_rows.append(row)
m.skin('Sky', c_rows, True, False)

# Subtle sleek structural canopy arch bow across top windshield seam
arch_pts = []
for j in range(17):
    a = pi * (j / 16.0)
    arch_pts.append((0.75 * cos(a), -0.68, 1.16 + 1.14 * (sin(a) ** 0.78)))
m.pipe('Glass', arch_pts, 0.026, 6)

add_mesh('Aircraft_CanopyGlass', m, (0, 0, 0))

# ==============================================================================
# 3. Aircraft_CockpitInterior: Rich Observable 3D Cockpit Built Around Seated Toto!
#    Toto root sits at Unity (0.0, 0.35, 0.15) = Blender (0.0, -0.15, 0.35)!
# ==============================================================================
m = Mesh()

# Solid ribbed cockpit floorboard (Z = 0.47m)
m.box('DarkStone', (0, -0.22, 0.46), (1.30, 1.50, 0.05), 0.01)
for fy in (-0.80, -0.55, -0.30, 0.05):
    m.box('Steel', (0, fy, 0.49), (1.16, 0.04, 0.015))

# Dual Rudder Pedals forward at footwell (Y = -0.84, X = ±0.22, Z = 0.56)
for s in (-1, 1):
    m.pipe('Chrome', [(s * 0.22, -0.92, 0.70), (s * 0.22, -0.84, 0.55)], 0.018, 6)
    m.box('Rubber', (s * 0.22, -0.82, 0.56), (0.12, 0.04, 0.14), 0.01)

# --- Detailed Cushioned Pilot Seat & Headrest (Seat Top Z=0.49 @ Y=-0.15 -> Unity (0,0.49,0.15)) ---
# Seat pedestal frame
m.box('Steel', (0, -0.14, 0.47), (0.58, 0.52, 0.04), 0.01)
# Deep sculpted seat cushion + side thigh bolsters
m.box('Blue', (0, -0.15, 0.50), (0.54, 0.48, 0.07), 0.025)
for s in (-1, 1):
    m.box('ScoreboardDark', (s * 0.28, -0.15, 0.53), (0.10, 0.48, 0.11), 0.03)
    m.box('BrightGold', (s * 0.24, -0.15, 0.54), (0.02, 0.42, 0.02))
# Contoured captain backrest behind Toto's back (Y = +0.14 .. +0.24, Z = 0.52 .. 1.12)
m.box('ScoreboardDark', (0, 0.18, 0.82), (0.60, 0.12, 0.64), 0.035)
m.box('Blue', (0, 0.13, 0.82), (0.44, 0.08, 0.52), 0.028)
m.box('BrightGold', (0, 0.12, 1.04), (0.36, 0.04, 0.04), 0.01)
# Padded headrest cushion (positioned just below Toto's wide rear skull -> zero clipping!)
m.pipe('Chrome', [(-0.10, 0.18, 1.12), (-0.10, 0.22, 1.24)], 0.018, 6)
m.pipe('Chrome', [( 0.10, 0.18, 1.12), ( 0.10, 0.22, 1.24)], 0.018, 6)
m.box('ScoreboardDark', (0, 0.23, 1.26), (0.36, 0.11, 0.14), 0.04)
m.box('Blue', (0, 0.19, 1.26), (0.28, 0.06, 0.10), 0.025)

# --- Side Armrests & Left-Side Throttle Quadrant Console ---
for s in (-1, 1):
    m.box('ScoreboardDark', (s * 0.60, -0.18, 0.78), (0.13, 0.96, 0.10), 0.03)
    m.box('Bronze', (s * 0.59, -0.18, 0.83), (0.11, 0.84, 0.04), 0.015)

# Throttle Quadrant Console on Pilot's Left (+X in Blender = Unity -X!)
m.box('ScoreboardDark', (0.48, -0.52, 0.74), (0.16, 0.34, 0.24), 0.025)
m.box('Chrome', (0.48, -0.52, 0.86), (0.12, 0.26, 0.02))
# Red Throttle Lever & Blue Mixture Lever!
m.pipe('Chrome', [(0.45, -0.54, 0.85), (0.45, -0.60, 1.00)], 0.013, 6)
m.bulb('Cherry', (0.45, -0.60, 1.02), (0.040, 0.036, 0.036), 10, 6)
m.pipe('Chrome', [(0.51, -0.48, 0.85), (0.51, -0.52, 0.97)], 0.011, 6)
m.bulb('Blue',   (0.51, -0.52, 0.99), (0.030, 0.030, 0.030), 10, 6)

# --- Sculpted Instrument Dashboard Panel (Y = -0.92 .. -1.24, Z = 0.74 .. 1.24) ---
# Main dark dashboard housing + curved anti-glare hood
m.box('Steel', (0, -1.04, 0.98), (1.30, 0.28, 0.44), 0.035)
m.box('ScoreboardDark', (0, -1.00, 1.21), (1.36, 0.38, 0.08), 0.03)
m.box('ScoreboardDark', (0, -0.92, 0.98), (1.22, 0.06, 0.38), 0.015)

# 6 Crisp 3D Round Flight Instrument Dials ("Classic Aviation Six-Pack"!) facing +Y toward Toto!
dial_specs = [
    # (x, z, needle_ang, accent_col)
    (-0.42, 1.07,  0.6, 'Ice'),        # Airspeed
    ( 0.00, 1.07,  0.0, 'Sky'),        # Artificial Horizon (hero dial!)
    ( 0.42, 1.07, -0.8, 'BrightGold'), # Altimeter
    (-0.42, 0.88,  1.2, 'Mint'),       # Turn Coordinator
    ( 0.00, 0.88,  0.3, 'AmberEye'),   # Heading Compass
    ( 0.42, 0.88, -0.4, 'LEDLight'),   # Vertical Speed
]
for idx_d, (dx, dz, nang, acol) in enumerate(dial_specs):
    rad = 0.082 if idx_d == 1 else 0.068
    # Raised gleaming Chrome bezel ring
    ring_p = [(dx + rad * cos(j * 2 * pi / 16), -0.892, dz + rad * sin(j * 2 * pi / 16)) for j in range(16)]
    m.pipe('Chrome', ring_p, 0.011, 6, True)
    # Recessed dial face
    if idx_d == 1:
        # Glowing Artificial Horizon Display (Sky blue top / Wood brown ground / BrightGold wings!)
        m.box('Sky',  (dx, -0.895, dz + 0.026), (0.115, 0.012, 0.052), 0.004)
        m.box('Wood', (dx, -0.895, dz - 0.026), (0.115, 0.012, 0.052), 0.004)
        m.box('BrightGold', (dx, -0.886, dz), (0.095, 0.010, 0.014))
    else:
        m.bulb('Frames', (dx, -0.898, dz), (rad * 0.92, 0.010, rad * 0.92), 14, 6)
        # 3D Glowing Instrument Needle!
        m.pipe(acol, [(dx, -0.888, dz), (dx + rad * 0.72 * cos(nang), -0.886, dz + rad * 0.72 * sin(nang))], [0.009, 0.005], 5)
        m.bulb('BrightGold', (dx, -0.884, dz), (0.014, 0.008, 0.014), 8, 4)

# Glowing Avionics Status Indicator Lights & Toggle Switches along dashboard top/sides!
for i, (lx, lcol) in enumerate([(-0.24, 'Mint'), (-0.16, 'Mint'), (0.16, 'AmberEye'), (0.24, 'Ice')]):
    m.bulb(lcol, (lx, -0.885, 1.165), (0.018, 0.014, 0.018), 8, 6)
for i in range(4):
    sx = -0.56 + i * 0.05
    m.pipe('Chrome', [(sx, -0.895, 0.80), (sx, -0.862, 0.815)], 0.006, 5)
# Center radio/nav glowing digital readout screen
m.box('ScoreboardDark', (0, -0.892, 0.76), (0.30, 0.025, 0.075), 0.008)
m.box('Mint', (0, -0.878, 0.76), (0.24, 0.008, 0.042))

add_mesh('Aircraft_CockpitInterior', m, (0, 0, 0))

# ==============================================================================
# 4. Aircraft_ControlYoke: Twin-Horn Aviation Yoke (Raw Pivot = (0,0,0)!)
#    Assembled at Blender (0, -0.75, 0.65) -> Unity Local Pivot (0.0, 0.65, 0.75)!
# ==============================================================================
m = Mesh()

# Flexible rubber gimbal boot at base pivot (0, 0, 0)
m.loft('Rubber', [
    (-0.04, 0.068, 0.068),
    ( 0.02, 0.055, 0.055),
    ( 0.08, 0.042, 0.042),
], 14)

# Sleek angled chrome control column rising up-and-back toward seated Toto's hands!
m.pipe('Chrome', [(0, 0.0, 0.0), (0, 0.19, 0.24)], [0.032, 0.026], 12)
# Central yoke hub housing with golden SkyWing crest medallion!
m.box('ScoreboardDark', (0, 0.20, 0.25), (0.14, 0.09, 0.10), 0.025)
m.bulb('BrightGold', (0, 0.245, 0.25), (0.042, 0.018, 0.042), 12, 6)

# Classic W-shaped Twin-Horn Aviation Yoke spanning X = ±0.21m (right in Toto's hands at Unity (±0.21, 0.94, 0.54)!)
for s in (-1, 1):
    horn_pts = [
        (s * 0.05, 0.20, 0.24),
        (s * 0.15, 0.20, 0.22),
        (s * 0.210, 0.21, 0.25),
        (s * 0.212, 0.22, 0.33),
        (s * 0.190, 0.22, 0.39),
    ]
    m.pipe('ScoreboardDark', horn_pts, [0.024, 0.024, 0.028, 0.026, 0.020], 10)
    # Grip accent ring & thumb control button (Cherry red PTT left, Ice autopilot trim right!)
    m.bulb('Cherry' if s == 1 else 'Ice', (s * 0.190, 0.24, 0.375), (0.018, 0.016, 0.018), 8, 6)
    m.bulb('BrightGold', (s * 0.210, 0.21, 0.22), (0.024, 0.024, 0.024), 8, 6)

add_mesh('Aircraft_ControlYoke', m, (0.0, -0.75, 0.65))

# ==============================================================================
# 5. Aircraft_Propeller: 3-Blade Propeller + Crimson Spinner (Raw Pivot = (0,0,0)!)
#    Assembled at Blender (0, -3.52, 1.14) -> Unity Local Pivot (0.0, 1.14, 3.52)!
#    Radius = 0.90m -> 0.24m clean runway clearance! Spins cleanly around Blender Y (Unity Z)!
# ==============================================================================
m = Mesh()

# Glossy crimson spinner cone + gold base collar extending forward along -Y
spinner_rings = [
    ( 0.08, 0.27, 0.27, 0, 0),
    ( 0.00, 0.28, 0.28, 0, 0),
    (-0.18, 0.22, 0.22, 0, 0),
    (-0.36, 0.12, 0.12, 0, 0),
    (-0.46, 0.025, 0.025, 0, 0),
]
loft_y(m, 'BrightGold', spinner_rings[0:2], 24, 1.0, True, False)
loft_y(m, 'Cherry',     spinner_rings[1:5], 24, 1.0, False, True)
m.bulb('Chrome', (0, -0.46, 0), (0.038, 0.042, 0.038), 12, 6)

# 3 Aerodynamic Twisted Propeller Blades spaced 120° around Y axis (R = 0.90m)
for b_i in range(3):
    ang = b_i * 2 * pi / 3 + pi * 0.5
    ca, sa = cos(ang), sin(ang)
    # Tangential vector perpendicular to radial in XZ plane
    tx, tz = -sa, ca
    blade_stations = [
        # (r, chord, thick, pitch_rad, col)
        (0.16, 0.095, 0.048, 0.45),
        (0.36, 0.155, 0.036, 0.36),
        (0.62, 0.145, 0.026, 0.26),
        (0.76, 0.120, 0.020, 0.20),
        (0.86, 0.088, 0.015, 0.16),
        (0.90, 0.045, 0.010, 0.14),
    ]
    b_rows = []
    for i, (rad, ch, th, pitch) in enumerate(blade_stations):
        cp, sp = cos(pitch), sin(pitch)
        row = []
        for j in range(10):
            a = j * 2 * pi / 10
            # Local airfoil coords u_t (chord), u_y (thickness) rotated by blade pitch
            lt = 0.5 * ch * cos(a)
            ly = 0.5 * th * sin(a)
            rt = lt * cp - ly * sp
            ry = lt * sp + ly * cp
            x = rad * ca + rt * tx
            z = rad * sa + rt * tz
            y = -0.04 + ry
            row.append(m.vert((x, y, z), j / 10.0, i / 5.0))
        b_rows.append(row)
    m.skin('ScoreboardDark', b_rows[0:4], True, False)
    m.skin('LineWhite',      b_rows[3:5], True, False)
    m.skin('BrightGold',     b_rows[4:6], True, True)

add_mesh('Aircraft_Propeller', m, (0.0, -3.52, 1.14))

# ==============================================================================
# 6. Aircraft_LandingGear: Retractable Tricycle Gear (Raw Pivot = (0,0,0)!)
#    Assembled at Blender (0, -0.15, 0.46) -> Unity Local Pivot (0.0, 0.46, 0.15)!
#    Bottom of all 3 tires sits at local z = -0.46 -> touches ground Z = 0.000!
# ==============================================================================
m = Mesh()

def add_wheel(cx, cy, cz, radius, width, fairing_col='LineWhite'):
    """Builds a chunky cartoon rubber tire + chrome rim + aerodynamic wheel spat fairing!"""
    # Tire along X axle (cylinder in YZ plane)
    n_t = 18
    t_rows = []
    for dx, r_s in [(-width * 0.5, 0.72), (-width * 0.36, 1.0), (width * 0.36, 1.0), (width * 0.5, 0.72)]:
        t_rows.append([
            m.vert((cx + dx, cy + radius * r_s * cos(j * 2 * pi / n_t), cz + radius * r_s * sin(j * 2 * pi / n_t)), j / n_t, 0.5)
            for j in range(n_t)
        ])
    m.skin('Rubber', t_rows, True, True)
    # Gleaming chrome wheel hubcap on both sides
    m.bulb('Chrome', (cx, cy, cz), (width * 0.55, radius * 0.44, radius * 0.44), 12, 6)
    # Sleek cartoon aerodynamic wheel fairing ("wheel pant") curving neatly over upper tire!
    loft_y(m, fairing_col, [
        (cy - radius * 1.45, width * 0.22, radius * 0.26, cx, cz + radius * 0.12),
        (cy - radius * 0.60, width * 0.66, radius * 0.64, cx, cz + radius * 0.34),
        (cy + radius * 0.25, width * 0.64, radius * 0.60, cx, cz + radius * 0.32),
        (cy + radius * 1.35, width * 0.24, radius * 0.28, cx, cz + radius * 0.16),
        (cy + radius * 1.80, width * 0.06, radius * 0.10, cx, cz + radius * 0.14),
    ], 16, 0.85, True, True)

# --- Nose Gear (local y = -2.35 -> world Y = -2.50, Unity Z = +2.50) ---
ny = -2.35
m.pipe('Steel',  [(0, ny, 0.24), (0, ny, -0.06)], 0.048, 10)
m.pipe('Chrome', [(0, ny, -0.04), (0, ny, -0.27)], 0.036, 10)
m.pipe('Steel',  [(0, ny + 0.36, 0.18), (0, ny, -0.06)], 0.026, 8)  # drag brace
add_wheel(0.0, ny, -0.26, 0.20, 0.16, 'Cherry')  # bottom at -0.26 - 0.20 = -0.46!

# --- Twin Main Landing Gear (local x = ±1.42, y = +0.35 -> world Y = +0.20, Unity Z = -0.20) ---
my = 0.35
for s in (-1, 1):
    # Angled heavy-duty spring-steel main strut from belly pivot out to wheel axle
    m.pipe('Steel', [(s * 0.42, my, 0.06), (s * 1.02, my, -0.08), (s * 1.34, my, -0.22)], [0.054, 0.046, 0.040], 10)
    m.pipe('Chrome', [(s * 1.24, my, -0.18), (s * 1.42, my, -0.22)], 0.034, 8)
    m.pipe('Blue', [(s * 0.68, my, 0.04), (s * 1.12, my, -0.10)], 0.056, 8)
    add_wheel(s * 1.42, my, -0.22, 0.24, 0.20, 'LineWhite')  # bottom at -0.22 - 0.24 = -0.46!

add_mesh('Aircraft_LandingGear', m, (0.0, -0.15, 0.46))

# ==============================================================================
# 7. Aircraft_Jetliner: Bonus Unlockable Twin-Engine Cartoon Regional Airliner (~12.5m!)
#    Raw mesh centered at (0, 0, 0), ground at Z=0, facing Blender -Y (Unity +Z)!
# ==============================================================================
m = Mesh()

# Sleek pressurized cartoon airliner fuselage (~12.5m long: Y = -6.10 nose .. +6.40 tail!)
jet_rings = [
    (-6.10, 0.14, 0.14, 0.0, 1.50),
    (-5.70, 0.56, 0.52, 0.0, 1.56),
    (-4.85, 0.96, 0.94, 0.0, 1.72),
    (-3.60, 1.12, 1.12, 0.0, 1.80),
    ( 2.20, 1.12, 1.12, 0.0, 1.80),
    ( 4.10, 0.84, 0.88, 0.0, 1.92),
    ( 5.60, 0.42, 0.50, 0.0, 2.08),
    ( 6.40, 0.12, 0.18, 0.0, 2.16),
]
loft_y(m, 'LineWhite', jet_rings[0:6], 24, 0.88, True, False)
loft_y(m, 'Blue',      jet_rings[5:8], 24, 0.88, False, True)
# Airline racing livery: Blue belly fairing, Cherry & BrightGold cheatline!
m.box('Blue', (0, -0.60, 0.82), (1.42, 6.20, 0.48), 0.18)
for s in (-1, 1):
    m.pipe('Cherry', [(s * 0.72, -5.25, 1.54), (s * 1.12, -3.50, 1.58), (s * 1.12, 2.20, 1.58), (s * 0.45, 5.45, 2.04)], [0.06, 0.09, 0.09, 0.05], 8)
    m.pipe('BrightGold', [(s * 0.70, -5.25, 1.44), (s * 1.11, -3.50, 1.46), (s * 1.11, 2.20, 1.46), (s * 0.44, 5.45, 1.96)], [0.03, 0.045, 0.045, 0.025], 6)

# Wrap-around dark cartoon cockpit windshield band!
for ang_w in (-0.85, -0.45, 0.0, 0.45, 0.85):
    wx = 0.86 * sin(ang_w)
    wy = -4.92 + 0.34 * (1.0 - cos(ang_w))
    m.box('ScoreboardDark', (wx, wy, 2.04), (0.36, 0.14, 0.32), 0.03, -ang_w * 0.85)
    m.box('Ice', (wx * 1.02, wy - 0.04, 2.06), (0.28, 0.06, 0.22), 0.02, -ang_w * 0.85)

# Cheerful row of 8 oval passenger cabin windows down both sides!
for s in (-1, 1):
    for wi in range(8):
        wy = -2.85 + wi * 0.68
        m.bulb('ScoreboardDark', (s * 1.10, wy, 1.98), (0.045, 0.14, 0.18), 10, 6)
        m.bulb('Ice', (s * 1.125, wy, 1.98), (0.028, 0.105, 0.14), 10, 6)

# Swept Main Wings (12.4m span: X = -6.20 .. +6.20) + Sharklet Winglets + Twin Underwing Turbofan Pods!
for s in (-1, 1):
    jw_rows = [
        airfoil_ring(m, s * 0.92, -1.80, 2.65, 0.36, 1.12, 14),
        airfoil_ring(m, s * 2.85, -1.00, 1.95, 0.26, 1.28, 14),
        airfoil_ring(m, s * 5.65,  0.15, 1.12, 0.16, 1.52, 14),
    ]
    m.skin('LineWhite', jw_rows if s == 1 else jw_rows[::-1], True, True)
    # Swept Crimson/Gold Sharklet Winglet
    sh_rows = [
        airfoil_ring(m, s * 5.60, 0.14, 1.12, 0.16, 1.52, 12),
        airfoil_ring(m, s * 6.08, 0.42, 0.82, 0.11, 1.88, 12),
        airfoil_ring(m, s * 6.22, 0.65, 0.56, 0.08, 2.42, 12),
    ]
    m.skin('Cherry', sh_rows if s == 1 else sh_rows[::-1], True, True)
    m.box('BrightGold', (s * 5.20, 0.50, 1.50), (0.55, 1.15, 0.18), 0.02)

    # Underwing Turbofan Jet Engine Pod (X = ±2.55, Y = -1.65 .. +0.15, Z = 0.80)
    ex = s * 2.55
    m.box('Steel', (ex, -0.75, 1.18), (0.18, 1.25, 0.42), 0.04)  # engine pylon
    eng_rings = [
        (-1.65, 0.46, 0.46, ex, 0.78),
        (-1.50, 0.52, 0.52, ex, 0.78),
        (-0.55, 0.52, 0.52, ex, 0.78),
        ( 0.05, 0.40, 0.40, ex, 0.78),
        ( 0.35, 0.24, 0.24, ex, 0.78),
    ]
    loft_y(m, 'Chrome',    eng_rings[0:2], 18, 1.0, True, False)
    loft_y(m, 'LineWhite', eng_rings[1:3], 18, 1.0, False, False)
    loft_y(m, 'Blue',      eng_rings[2:4], 18, 1.0, False, False)
    loft_y(m, 'Steel',     eng_rings[3:5], 18, 1.0, False, True)
    # Dark intake fan core & glowing spinner cone
    m.bulb('ScoreboardDark', (ex, -1.62, 0.78), (0.39, 0.08, 0.39), 14, 6)
    m.bulb('Chrome', (ex, -1.68, 0.78), (0.12, 0.14, 0.12), 10, 6)
    m.bulb('FlameCore', (ex, 0.36, 0.78), (0.16, 0.10, 0.16), 10, 6)

# Swept Vertical Tail Fin (rising to Z = 4.65m) + Swept Horizontal Tailplane
jf_rows = []
for z_v, y_le, ch, th in [
    (2.15, 3.80, 2.35, 0.28),
    (3.35, 4.45, 1.75, 0.22),
    (4.35, 5.05, 1.22, 0.15),
    (4.65, 5.25, 0.96, 0.11),
]:
    row = []
    for j in range(12):
        a = j * 2 * pi / 12
        u = 0.5 * (1.0 - cos(a))
        row.append(m.vert((0.5 * th * sin(a) * (1.0 - 0.3 * u), y_le + u * ch, z_v), u, j / 12.0))
    jf_rows.append(row)
m.skin('Blue', jf_rows[0:3], True, False)
m.skin('Cherry', jf_rows[2:4], True, True)
m.box('BrightGold', (0, 5.38, 4.18), (0.19, 1.15, 0.12), 0.02)
for s in (-1, 1):
    m.bulb('BrightGold', (s * 0.12, 5.10, 3.32), (0.025, 0.38, 0.38), 12, 6)
    ht_rows = [
        airfoil_ring(m, s * 0.22, 4.65, 1.55, 0.18, 2.24, 12),
        airfoil_ring(m, s * 2.25, 5.45, 0.82, 0.11, 2.40, 12),
    ]
    m.skin('LineWhite', ht_rows if s == 1 else ht_rows[::-1], True, True)

# Tricycle Jetliner Landing Gear (tires touching Z = 0.00!)
m.pipe('Chrome', [(0, -4.45, 0.96), (0, -4.45, 0.26)], 0.065, 8)
m.bulb('Rubber', (0, -4.45, 0.26), (0.16, 0.26, 0.26), 12, 8)
for s in (-1, 1):
    m.pipe('Steel', [(s * 1.38, 0.25, 1.08), (s * 1.38, 0.25, 0.30)], 0.075, 8)
    for dy_w in (-0.28, 0.28):
        m.bulb('Rubber', (s * 1.38, 0.25 + dy_w, 0.30), (0.18, 0.30, 0.30), 12, 8)

add_mesh('Aircraft_Jetliner', m, (-48.0, 22.0, 0.0))

# ==============================================================================
# 8. Aircraft_AirportWorld: SkyWing Aviation Island around Origin (0, 0, 0)!
#    Runway: 420m long along Blender Y / Unity Z (Z_U = -210 .. +210), 26m wide, flat at Z=0!
#    Apron, Taxiways, ATC Control Tower + Radar Dish, Arched Hangar, Wind Sock, Island & Coastal Hills!
# ==============================================================================
m = Mesh()

# --- Turquoise Tropical Ocean Surround (extends 950m radius at Z = -3.2m) ---
ocean_r = 920.0
m.loft('Pool', [
    (-4.2, ocean_r, ocean_r),
    (-3.2, ocean_r, ocean_r),
], 24, 1.0, False)

# --- Golden Coastal Beach Shelf & Broad Emerald Aviation Island Plateau ---
# Island plateau spans ~540m wide X x ~640m long Y, flat top strictly at Z = -0.16m (below runway!)
island_n = 28
beach_r0 = [(310.0 * cos(i * 2 * pi / island_n), 360.0 * sin(i * 2 * pi / island_n)) for i in range(island_n)]
beach_r1 = [(270.0 * cos(i * 2 * pi / island_n), 320.0 * sin(i * 2 * pi / island_n)) for i in range(island_n)]
# Gentle organic coastline modulation away from runway centerline
def coast_mod(rx, ry, a, idx):
    w = 1.0 + 0.07 * sin(3 * a + 0.4) + 0.05 * cos(5 * a - 0.8)
    return rx * w * cos(a), ry * w * sin(a)

b_low = [m.vert((*coast_mod(315.0, 365.0, i * 2 * pi / island_n, i), -3.3), i / island_n, 0.0) for i in range(island_n)]
b_mid = [m.vert((*coast_mod(282.0, 332.0, i * 2 * pi / island_n, i), -0.55), i / island_n, 0.5) for i in range(island_n)]
g_rim = [m.vert((*coast_mod(258.0, 308.0, i * 2 * pi / island_n, i), -0.18), i / island_n, 1.0) for i in range(island_n)]
m.skin('Stone', [b_low, b_mid], False, False)
m.skin('Leaf',  [b_mid, g_rim], False, False)
m.face(g_rim, 'Leaf')
# Lighter manicured airfield turf strip hugging the runway & taxiway!
m.box('Lime', (0, 0, -0.12), (175.0, 468.0, 0.10))

# --- Main Paved Runway: 420m long (Y = -210 .. +210), 26m wide (X = -13 .. +13), top at Z = 0.000m! ---
m.box('DarkStone', (0, 0, -0.08), (26.0, 420.0, 0.16))
# Runway shoulder border strips
for s in (-1, 1):
    m.box('Slate', (s * 14.2, 0, -0.09), (2.4, 424.0, 0.14))
    # Crisp solid white runway side edge lines (raised +0.025m for crystal-clear anti-z-fight visibility from altitude!)
    m.box('LineWhite', (s * 12.1, 0, 0.014), (0.65, 416.0, 0.028))

# Crisp White Centerline Dashes along full 420m runway
for dy in range(-188, 189, 16):
    m.box('LineWhite', (0, float(dy), 0.014), (0.75, 9.0, 0.028))

# Piano-Key Runway Threshold Markings & Aiming Point Bars at BOTH ends (Y = ±202m & ±166m)!
for sy in (-1, 1):
    for tx in (-9.6, -7.2, -4.8, -2.4, 2.4, 4.8, 7.2, 9.6):
        m.box('LineWhite', (tx, sy * 201.0, 0.015), (1.35, 14.0, 0.030))
    for sx in (-1, 1):
        m.box('LineWhite', (sx * 5.8, sy * 164.0, 0.015), (3.4, 18.0, 0.030))
    # Yellow chevron blast pad arrows outside thresholds
    m.box('BrightGold', (0, sy * 213.5, 0.010), (22.0, 5.0, 0.020))

# Runway edge marker lights (subtle glowing LED cones every 35m!)
for ly in range(-195, 196, 35):
    for s in (-1, 1):
        m.box('LEDLight', (s * 13.6, float(ly), 0.18), (0.35, 0.35, 0.36))

# --- East Parallel Taxiway & Concrete Aviation Apron (Blender -X = Unity +X!) ---
# Parallel taxiway at Blender X = -34m (Unity X = +34m), length 260m
m.box('DarkStone', (-34.0, 10.0, -0.085), (14.0, 260.0, 0.15))
m.box('BrightGold', (-34.0, 10.0, 0.012), (0.45, 254.0, 0.024))
# 3 Connector taxiways linking runway to parallel taxiway!
for cy in (-110.0, 10.0, 130.0):
    m.box('DarkStone', (-23.0, cy, -0.085), (22.0, 14.0, 0.15))
    m.box('BrightGold', (-23.0, cy, 0.012), (22.0, 0.45, 0.024))

# Broad Concrete Parking Apron & Ramp (Blender X = -42 .. -84, Y = -45 .. +95)
m.box('Concrete', (-62.0, 25.0, -0.08), (44.0, 138.0, 0.16))
# BrightGold parking stand T-lines on apron
for py in (-12.0, 18.0, 48.0):
    m.box('BrightGold', (-54.0, py, 0.012), (16.0, 0.45, 0.024))
    m.box('BrightGold', (-62.0, py, 0.012), (0.45, 10.0, 0.024))

# --- Iconic ATC Control Tower with Glass Observation Deck & Rotating Radar Dish ---
# Located at Blender (-54, +16, 0) -> Unity (+54, 0, -16)!
tx, ty = -54.0, 16.0
# Base terminal ops block
m.box('Wall', (tx, ty, 2.2), (13.0, 11.0, 4.4), 0.25)
m.box('Blue', (tx, ty, 4.5), (13.6, 11.6, 0.65), 0.15)
m.box('Sky', (tx + 6.52, ty, 2.4), (0.15, 7.6, 2.2))
# Tapered fluted concrete tower shaft rising 16.5m!
m.loft('Wall', [
    ( 4.4, 3.6, 3.6, tx, ty),
    ( 8.5, 2.8, 2.8, tx, ty),
    (13.5, 3.0, 3.0, tx, ty),
    (16.2, 4.2, 4.2, tx, ty),
], 8, 1.0, False)
# SkyWing accent collars on tower shaft
m.loft('Blue',   [(15.6, 4.4, 4.4, tx, ty), (16.5, 4.8, 4.8, tx, ty)], 8, 1.0, False)
m.loft('Cherry', [(16.4, 4.9, 4.9, tx, ty), (16.9, 5.0, 5.0, tx, ty)], 8, 1.0, False)
# Panoramic Cantilevered Octagonal Glass Observation Cab (Z = 16.9 .. 20.4m)!
m.loft('Sky', [
    (16.9, 4.9, 4.9, tx, ty),
    (20.2, 5.8, 5.8, tx, ty),
], 8, 1.0, False)
# 8 Crisp dark window mullions framing observation cab
for i in range(8):
    ang = i * pi / 4
    m.pipe('ScoreboardDark', [
        (tx + 4.95 * cos(ang), ty + 4.95 * sin(ang), 16.9),
        (tx + 5.85 * cos(ang), ty + 5.85 * sin(ang), 20.2),
    ], 0.18, 6)
# Overhanging sculpted tower cap roof + beacon + bold Curved Radar Dish!
m.loft('LineWhite', [
    (20.2, 6.2, 6.2, tx, ty),
    (21.2, 5.6, 5.6, tx, ty),
    (21.8, 3.8, 3.8, tx, ty),
], 8, 1.0, False)
m.box('BrightGold', (tx, ty, 20.3), (11.6, 11.6, 0.25))
# Radar pedestal & curved scanning dish atop ATC roof (Z = 21.8 .. 25.4m)
m.pipe('Steel', [(tx, ty, 21.7), (tx, ty, 23.6)], [0.55, 0.35], 8)
m.box('LineWhite', (tx, ty, 24.1), (4.6, 0.65, 1.45), 0.18, 0.4)
m.box('Cherry',    (tx, ty, 24.1), (4.8, 0.25, 0.38), 0.08, 0.4)
m.bulb('FlameCore', (tx + 2.4, ty - 1.8, 22.8), (0.32, 0.32, 0.36), 8, 6)
m.pipe('Chrome', [(tx + 2.4, ty - 1.8, 21.6), (tx + 2.4, ty - 1.8, 22.6)], 0.08, 6)

# --- Arched Cartoon Aviation Hangar (Blender (-60, +68, 0) -> Unity (+60, 0, -68), facing runway!) ---
hx, hy = -60.0, 68.0
# Curved arched barrel hangar shell (26m deep X x 24m wide Y x 11m tall!)
h_arc = []
for i in range(13):
    a = pi * (i / 12.0)
    # Arch spans Y = hy - 12 .. hy + 12, rising from Z=0 to Z=11.0m
    ay = hy + 12.0 * cos(a)
    az = 3.2 + 7.8 * sin(a)
    h_arc.append((ay, az))
# Side straight walls (Z = 0 .. 3.2m) + curved barrel roof extruded along X (-73 .. -47)
hr0 = [m.vert((hx - 13.0, hy + 12.0, 0.0), 0, 0)] + [m.vert((hx - 13.0, ay, az), 0, (i + 1) / 14.0) for i, (ay, az) in enumerate(h_arc)] + [m.vert((hx - 13.0, hy - 12.0, 0.0), 0, 1)]
hr1 = [m.vert((hx + 13.0, hy + 12.0, 0.0), 1, 0)] + [m.vert((hx + 13.0, ay, az), 1, (i + 1) / 14.0) for i, (ay, az) in enumerate(h_arc)] + [m.vert((hx + 13.0, hy - 12.0, 0.0), 1, 1)]
m.skin('LineWhite', [hr0, hr1], True, False)
# Back solid wall (-X side) + colorful SkyWing facade frames on front (+X side facing runway!)
m.box('Steel', (hx - 12.8, hy, 5.2), (0.8, 23.6, 10.4))
# Open hangar bay interior backdrop + wide sliding open hangar doors on both sides!
m.box('ScoreboardDark', (hx + 8.5, hy, 3.8), (8.0, 18.0, 7.6))
for sy in (-1, 1):
    m.box('Blue', (hx + 13.1, hy + sy * 9.5, 4.0), (0.8, 5.2, 8.0), 0.1)
    m.box('Cherry', (hx + 13.3, hy + sy * 9.5, 6.2), (0.5, 5.0, 1.1))
m.box('Blue', (hx + 13.1, hy, 9.1), (0.9, 17.5, 2.2), 0.15)
m.box('BrightGold', (hx + 13.4, hy, 9.1), (0.4, 12.0, 0.65))
# 4 Corrugated structural roof ribs across hangar barrel
for rx in (-10.0, -3.5, 3.5, 10.0):
    m.pipe('Blue', [(hx + rx, ay, az + 0.18) for ay, az in h_arc], 0.28, 6)

# --- Aviation Wind Sock on Runway West Side (Blender (+22, +85, 0) -> Unity (-22, 0, -85)) ---
wx, wy = 22.0, 85.0
m.loft('Concrete', [(0.0, 1.6, 1.6, wx, wy), (0.35, 1.3, 1.3, wx, wy)], 10, 1.0, False)
m.pipe('LineWhite', [(wx, wy, 0.3), (wx, wy, 7.8)], [0.16, 0.11], 8)
# Striped orange/white tapered fabric windsock streaming briskly in the sea breeze!
ws_pts = [(wx + 0.4, wy, 7.5), (wx + 1.4, wy - 0.5, 7.35), (wx + 2.4, wy - 1.0, 7.15), (wx + 3.4, wy - 1.4, 6.95), (wx + 4.2, wy - 1.7, 6.80)]
for i in range(4):
    col_w = 'Orange' if i % 2 == 0 else 'LineWhite'
    r0 = 0.55 - i * 0.08
    r1 = 0.55 - (i + 1) * 0.08
    m.pipe(col_w, [ws_pts[i], ws_pts[i + 1]], [r0, r1], 10)

# --- Cute Apron Fuel Truck & Baggage Cart Props (for vivid scale!) ---
m.box('Orange', (-49.0, 48.0, 1.15), (2.4, 5.2, 1.9), 0.25)
m.box('LineWhite', (-49.0, 44.4, 1.05), (2.2, 2.0, 1.7), 0.20)
m.box('Sky', (-49.0, 43.35, 1.32), (1.8, 0.15, 0.65))
for sx in (-1, 1):
    for sy in (44.4, 48.6):
        m.bulb('Rubber', (-49.0 + sx * 1.15, sy, 0.42), (0.28, 0.42, 0.42), 10, 6)

# --- Scenic Coastal Hills, Stylised Pine Groves & Coastal VFR Lighthouse ---
# Strictly placed outside |X| > 95m so runway takeoff & landing corridors stay 100% unobstructed!
hills = [
    # (x, y, height, radius, col)
    ( 148, -170, 34.0, 62.0, 'Fern'),
    ( 172,  -75, 44.0, 72.0, 'Leaf'),
    ( 158,   45, 36.0, 65.0, 'Fern'),
    ( 145,  165, 28.0, 56.0, 'Lime'),
    (-158, -165, 38.0, 66.0, 'Leaf'),
    (-175,  -40, 48.0, 76.0, 'Fern'),
    (-165,   95, 34.0, 62.0, 'Leaf'),
    (-140,  195, 26.0, 52.0, 'Lime'),
]
for idx_h, (hx_p, hy_p, hh, hr, hcol) in enumerate(hills):
    m.loft(hcol, [
        (-1.2, hr * 1.10, hr * 1.05, hx_p, hy_p),
        (hh * 0.45, hr * 0.72, hr * 0.68, hx_p, hy_p),
        (hh * 0.82, hr * 0.36, hr * 0.34, hx_p, hy_p),
        (hh, hr * 0.10, hr * 0.10, hx_p, hy_p),
    ], 9, 0.90, False)
    # 2 Low-poly coastal pines near base of each hill
    for t_i in range(2):
        ang_t = idx_h * 1.1 + t_i * 2.2
        px = hx_p + hr * 0.55 * cos(ang_t)
        py = hy_p + hr * 0.55 * sin(ang_t)
        pz = hh * 0.22
        m.pipe('Bark', [(px, py, pz - 1.5), (px, py, pz + 3.5)], [0.65, 0.45], 6)
        m.loft('Pine', [(pz + 2.5, 3.6, 3.6, px, py), (pz + 9.5, 0.3, 0.3, px, py)], 7, 1.0, False)
        m.loft('Palm', [(pz + 6.5, 2.6, 2.6, px, py), (pz + 12.2, 0.2, 0.2, px, py)], 7, 1.0, False)

# Iconic Red-and-White Striped Coastal VFR Lighthouse on North-West Headland!
# Located at Blender (+135, -150, 0) -> Unity (-135, 0, +150)!
lx, ly = 135.0, -150.0
m.loft('DarkStone', [(-1.0, 14.0, 14.0, lx, ly), (4.5, 9.0, 9.0, lx, ly)], 8, 1.0, False)
for seg in range(5):
    z0 = 4.2 + seg * 4.4
    z1 = z0 + 4.4
    r0 = 4.2 - seg * 0.36
    r1 = 4.2 - (seg + 1) * 0.36
    m.loft('Cherry' if seg % 2 == 0 else 'LineWhite', [(z0, r0, r0, lx, ly), (z1, r1, r1, lx, ly)], 12, 1.0, False)
m.loft('ScoreboardDark', [(26.2, 3.2, 3.2, lx, ly), (27.0, 3.4, 3.4, lx, ly)], 12, 1.0, False)
m.loft('LEDLight', [(27.0, 2.4, 2.4, lx, ly), (29.8, 2.4, 2.4, lx, ly)], 12, 1.0, False)
m.loft('Cherry', [(29.8, 2.9, 2.9, lx, ly), (32.4, 0.2, 0.2, lx, ly)], 12, 1.0, False)

add_mesh('Aircraft_AirportWorld', m, (0, 0, 0))

# ==============================================================================
# 9. Aircraft_SkyRing: Bold Glowing Gold/Cyan 8.5m Aerial Checkpoint Ring!
#    Raw mesh centered at (0, 0, 0) in Blender XZ plane (Unity XY plane -> plane flies through along +Z!)
# ==============================================================================
m = Mesh()

ring_r = 8.50
n_segs = 16
# 16 Crisp alternating BrightGold & Ice/Sea beveled torus segments around R = 8.5m
for i in range(n_segs):
    a0 = i * 2 * pi / n_segs + 0.03
    a1 = (i + 1) * 2 * pi / n_segs - 0.03
    col = 'BrightGold' if i % 2 == 0 else 'Ice'
    pts = [(ring_r * cos(mix(a0, a1, k / 4.0)), 0.0, ring_r * sin(mix(a0, a1, k / 4.0))) for k in range(5)]
    m.pipe(col, pts, 0.52, 8, False)

# Continuous glowing inner cyan/LED guide rim slightly inside main torus
inner_pts = [(7.68 * cos(i * 2 * pi / 32), 0.0, 7.68 * sin(i * 2 * pi / 32)) for i in range(32)]
m.pipe('LEDLight', inner_pts, 0.16, 6, True)
outer_pts = [(9.22 * cos(i * 2 * pi / 32), 0.0, 9.22 * sin(i * 2 * pi / 32)) for i in range(32)]
m.pipe('Sea', outer_pts, 0.14, 6, True)

# 4 Bold 3D Directional Chevron Arrows at 12, 3, 6, 9 o'clock pointing inward & forward (-Y / Unity +Z)!
for i in range(4):
    ang = i * pi * 0.5
    ca, sa = cos(ang), sin(ang)
    tx, tz = -sa, ca
    # Pointing inward toward ring center (guide pilot's bullseye!)
    tip_r = 6.35
    base_r = 7.75
    m.pipe('BrightGold', [
        (base_r * ca - 0.85 * tx, 0.35, base_r * sa - 0.85 * tz),
        (tip_r * ca, -0.45, tip_r * sa),
        (base_r * ca + 0.85 * tx, 0.35, base_r * sa + 0.85 * tz),
    ], [0.22, 0.30, 0.22], 6)
    # Outer stylized wing-fin flare
    m.pipe('Cherry', [
        (9.20 * ca, 0.0, 9.20 * sa),
        (10.55 * ca, -0.35, 10.55 * sa),
    ], [0.42, 0.14], 6)

add_mesh('Aircraft_SkyRing', m, (0.0, -75.0, 18.0))

save('TrainerAircraft')
export('Pilot/TrainerAircraft', obs, animated=False, atlas=True)
print(f'[TrainerAircraft] Exported {len(obs)} meshes -> Assets/_Toto/Art/Pilot/TrainerAircraft.fbx')
