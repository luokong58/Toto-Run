"""Toto Run V2.1 • BWF Indoor Badminton Arena, Racket & Shuttlecock Builder (Blender 4.5.9 LTS).
Exports:
  ArtSource/BadmintonArena.blend
  Assets/_Toto/Art/Badminton/BadmintonArena.fbx
Meshes (5):
  Badm_CourtFloor, Badm_NetAssembly, Badm_StadiumHall, Badm_Racket, Badm_Shuttlecock
"""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).parent))
from studio import *

obs = []

def add_mesh(name, m):
    ob = m.finish(name, atlas=True)
    ob.location = (0, 0, 0)
    obs.append(ob)
    return ob

def ring_xy(m, k, cx, cy, z, r, w, n=24):
    m.pipe(k, [(cx + r * cos(i * 2 * pi / n), cy + r * sin(i * 2 * pi / n), z) for i in range(n)], w, 6, True)

# ==============================================================================
# 1. Badm_CourtFloor: True-scale BWF Court (13.40m x 6.10m) + 18m x 24m Maple Surround
# ==============================================================================
m = Mesh()
# Sprung maple hardwood surround (18m wide X [-9..9] x 24m long Y [-12..12]), top surface at Z=0
m.box('MapleFloor', (0, 0, -0.11), (18.0, 24.0, 0.22), 0.02)
# Subtle warm hardwood court grain stripes (flush +0.001m thin strips outside green mat)
for i in range(-8, 9):
    if i % 2 == 0:
        x = i * 1.0
        if abs(x) > 4.2:
            m.box('Wood', (x, 0, 0.0005), (0.48, 23.6, 0.001))
# Bevelled dark perimeter baseboard trim around maple deck
for s in (-1, 1):
    m.box('DarkStone', (s * 9.08, 0, 0.03), (0.18, 24.34, 0.14), 0.025)
    m.box('DarkStone', (0, s * 12.08, 0.03), (18.34, 0.18, 0.14), 0.025)
    # Crisp bright gold court-edge accent molding
    m.box('BrightGold', (s * 8.95, 0, 0.004), (0.06, 23.85, 0.008))
    m.box('BrightGold', (0, s * 11.95, 0.004), (17.85, 0.06, 0.008))

# BWF Tournament Emerald PVC Court Mat (8.20m x 15.60m, top at Z=+0.004m)
m.box('CourtGreen', (0, 0, 0.002), (8.20, 15.60, 0.004))
# Subtle bevelled dark mat edging
for s in (-1, 1):
    m.box('ScoreboardDark', (s * 4.13, 0, 0.002), (0.06, 15.72, 0.004))
    m.box('ScoreboardDark', (0, s * 7.83, 0.002), (8.32, 0.06, 0.004))

# Official BWF Court Lines — raised 5mm crisp LineWhite strips (Z = 0.004 .. 0.009)
lw = 0.052  # slightly boosted from 40mm for ultra-crisp anti-aliased readability
lz = 0.0065
lh = 0.005
# Outer doubles sidelines (X = ±3.05, Y = -6.70 .. +6.70)
for s in (-1, 1):
    m.box('LineWhite', (s * 3.05, 0, lz), (lw, 13.40 + lw, lh))
    # Inner singles sidelines (X = ±2.59, Y = -6.70 .. +6.70)
    m.box('LineWhite', (s * 2.59, 0, lz), (lw, 13.40, lh))
    # Back baselines (Y = ±6.70, X = -3.05 .. +3.05)
    m.box('LineWhite', (0, s * 6.70, lz), (6.10 + lw, lw, lh))
    # Doubles back long-service lines (0.76m inside baselines -> Y = ±5.94)
    m.box('LineWhite', (0, s * 5.94, lz), (6.10, lw, lh))
    # Short service lines (Y = ±1.98)
    m.box('LineWhite', (0, s * 1.98, lz), (6.10, lw, lh))
    # Center service lines (X = 0, Y = 1.98 .. 6.70)
    m.box('LineWhite', (0, s * 4.34, lz), (lw, 4.72, lh))

# Subtle floor net-axis guide line at Y = 0
m.box('ScoreboardDark', (0, 0, 0.005), (6.40, 0.035, 0.002))
add_mesh('Badm_CourtFloor', m)

# ==============================================================================
# 2. Badm_NetAssembly: Weighted Posts (1.55m), Catenary Tape (1.524m), 3D Net Cords
# ==============================================================================
m = Mesh()

def net_top_z(x):
    return 1.524 + 0.026 * (x / 3.05) ** 2

def net_bot_z(x):
    return 0.762 + 0.012 * (x / 3.05) ** 2

# Net posts at X = ±3.05m, weighted dark-steel bases
for s in (-1, 1):
    px = s * 3.05
    # Heavy rolling weighted base set slightly outward so court stays clear
    m.box('ScoreboardDark', (s * 3.22, 0, 0.055), (0.44, 0.42, 0.11), 0.022)
    m.box('Steel', (s * 3.22, 0, 0.12), (0.30, 0.28, 0.04), 0.01)
    for dy in (-0.16, 0.16):
        m.bulb('Rubber', (s * 3.38, dy, 0.03), (0.032, 0.022, 0.032), 10, 6)
    # Upright dark steel post (1.55m tall)
    m.pipe('ScoreboardDark', [(px, 0, 0.06), (px, 0, 1.565)], 0.026, 12)
    # Gold accent collar & tension ratchet wheel
    m.pipe('BrightGold', [(px, 0, 1.48), (px, 0, 1.54)], 0.030, 12)
    m.bulb('Chrome', (px, 0, 1.575), (0.028, 0.028, 0.018), 12, 6)
    m.box('Chrome', (s * 3.095, 0, 1.05), (0.06, 0.05, 0.11), 0.01)
    # Guy strut anchoring post to weighted base
    m.pipe('Steel', [(px, 0, 0.52), (s * 3.38, 0, 0.10)], 0.015, 8)
    # Crisp white vertical side net-tape inside post
    m.box('LineWhite', (s * 3.01, 0, 1.135), (0.036, 0.018, 0.75), 0.004)

# Taut crisp white top headband tape curving smoothly from 1.55m -> 1.524m -> 1.55m
tape_segs = 18
tape_top_rows = []
tape_bot_rows = []
for i in range(tape_segs + 1):
    x = mix(-3.03, 3.03, i / tape_segs)
    zt = net_top_z(x)
    zb = zt - 0.072
    # 4-corner cross section ring around the tape for solid 3D ribbon
    ring = [
        m.vert((x, -0.009, zb), i / tape_segs, 0.0),
        m.vert((x, 0.009, zb), i / tape_segs, 0.25),
        m.vert((x, 0.009, zt), i / tape_segs, 0.5),
        m.vert((x, -0.009, zt), i / tape_segs, 0.75),
    ]
    tape_top_rows.append(ring)
m.skin('LineWhite', tape_top_rows, False, True)

# Top steel tension cable linking tape to posts
for s in (-1, 1):
    m.pipe('Chrome', [(s * 3.01, 0, 1.548), (s * 3.06, 0, 1.548)], 0.005, 6)

# Bottom cord
bot_pts = [(mix(-3.03, 3.03, i / 16), 0, net_bot_z(mix(-3.03, 3.03, i / 16))) for i in range(17)]
m.pipe('ScoreboardDark', bot_pts, 0.007, 6)

# 3D Criss-cross net cords (29 vertical + 7 horizontal slender 3D strands)
for i in range(1, 30):
    x = mix(-2.98, 2.98, (i - 1) / 28.0)
    m.pipe('ScoreboardDark', [(x, 0, net_bot_z(x)), (x, 0, net_top_z(x) - 0.068)], 0.0042, 4)

for row in range(1, 8):
    frac = row / 8.0
    pts = []
    for i in range(17):
        x = mix(-3.00, 3.00, i / 16.0)
        z = mix(net_bot_z(x), net_top_z(x) - 0.072, frac)
        pts.append((x, 0, z))
    m.pipe('ScoreboardDark', pts, 0.0042, 4)

add_mesh('Badm_NetAssembly', m)

# ==============================================================================
# 3. Badm_StadiumHall: Stylized Indoor Arena, Trusses, LED Banks, Stands, Props
# ==============================================================================
m = Mesh()

# Outer arena concrete apron under stands & around maple floor
m.box('Concrete', (0, 0, -0.14), (29.2, 26.8, 0.24))

# --- Arched Structural Steel Ceiling Trusses (6 bays at Y = -10, -6, -2, +2, +6, +10) ---
def arch_z(x):
    return 9.65 + 2.25 * (1.0 - (x / 14.0) ** 2)

truss_ys = [-10.0, -6.0, -2.0, 2.0, 6.0, 10.0]
for ty in truss_ys:
    # Side structural columns along X = ±13.95m
    for s in (-1, 1):
        m.box('Steel', (s * 13.95, ty, 4.9), (0.48, 0.48, 9.8), 0.04)
        m.box('DarkStone', (s * 13.95, ty, 0.45), (0.66, 0.66, 0.90), 0.04)
    # Lower and upper arched bowstring chords
    xs = [mix(-13.95, 13.95, i / 12.0) for i in range(13)]
    low_pts = [(x, ty, arch_z(x)) for x in xs]
    hi_pts = [(x, ty, arch_z(x) + 0.78) for x in xs]
    m.pipe('Steel', low_pts, 0.13, 6)
    m.pipe('Steel', hi_pts, 0.13, 6)
    # Crisp web bracing struts between upper and lower chords
    for i in range(12):
        m.pipe('Chrome', [low_pts[i], hi_pts[i]], 0.055, 5)
        m.pipe('Chrome', [low_pts[i], hi_pts[i + 1]], 0.048, 5)
    m.pipe('Chrome', [low_pts[12], hi_pts[12]], 0.055, 5)

# Longitudinal roof purlins & arched acoustic ceiling deck
for x in (-12.0, -8.0, -4.0, 0.0, 4.0, 8.0, 12.0):
    z = arch_z(x) + 0.80
    m.pipe('Steel', [(x, -12.6, z), (x, 12.6, z)], 0.09, 6)

# Arched stylized stadium roof shell above trusses
roof_segs = 12
r_front = []
r_back = []
for i in range(roof_segs + 1):
    x = mix(-14.4, 14.4, i / roof_segs)
    z = arch_z(x) + 0.96
    r_front.append(m.vert((x, -12.8, z), i / roof_segs, 0))
    r_back.append(m.vert((x, 12.8, z), i / roof_segs, 1))
# Build thick curved ceiling panels so inward normals render crisply
for i in range(roof_segs):
    x0 = mix(-14.3, 14.3, i / roof_segs)
    x1 = mix(-14.3, 14.3, (i + 1) / roof_segs)
    xm = 0.5 * (x0 + x1)
    zm = arch_z(xm) + 1.08
    w_seg = abs(x1 - x0) + 0.16
    m.box('Slate', (xm, 0, zm), (w_seg, 25.8, 0.24))

# --- 8 Overhead LED Stadium Light Banks (4 left X=-4.8, 4 right X=+4.8) ---
for sx in (-1, 1):
    lx = sx * 4.85
    lz_top = arch_z(lx)
    for ly in (-7.2, -2.4, 2.4, 7.2):
        # Twin chrome suspension rods
        for dy in (-0.65, 0.65):
            m.pipe('Chrome', [(lx, ly + dy, 9.35), (lx, ly + dy, lz_top)], 0.032, 6)
        # Sleek dark aluminum housing
        m.box('ScoreboardDark', (lx, ly, 9.30), (0.86, 2.05, 0.18), 0.03)
        m.box('BrightGold', (lx, ly, 9.24), (0.90, 2.09, 0.04))
        # 3 glowing warm-white LED fixture lenses facing down into court
        for dy in (-0.60, 0.0, 0.60):
            m.box('LEDLight', (lx, ly + dy, 9.19), (0.64, 0.50, 0.06), 0.015)

# --- Left & Right Tiered Colorful Spectator Stands (X = ±9.4 .. ±13.6m, Y = -9.6 .. +9.6m) ---
seat_palette = ['Blue', 'Cherry', 'Gold', 'Sea', 'Blue']
for s in (-1, 1):
    # Front balustrade wall facing court
    m.box('Stone', (s * 9.35, 0, 0.52), (0.24, 19.4, 1.04), 0.03)
    m.box('Blue', (s * 9.22, 0, 0.62), (0.04, 19.2, 0.24))
    m.pipe('Chrome', [(s * 9.35, -9.65, 1.14), (s * 9.35, 9.65, 1.14)], 0.032, 8)
    for py in range(-9, 10, 3):
        m.pipe('Chrome', [(s * 9.35, py, 1.00), (s * 9.35, py, 1.14)], 0.025, 6)
    # 5 stepped tiers rising away from court
    for tier in range(5):
        tx = s * (9.88 + tier * 0.82)
        tz = 0.58 + tier * 0.60
        m.box('DarkStone', (tx, 0, tz * 0.5), (0.84, 19.2, tz), 0.02)
        # Spectator benches on North & South halves (leaving central stair aisle at Y = -0.9..+0.9)
        col = seat_palette[tier]
        for hy in (-1, 1):
            by = hy * 5.25
            # Bench seat & backrest
            m.box(col, (tx - s * 0.06, by, tz + 0.22), (0.44, 8.2, 0.12), 0.025)
            m.box(col, (tx + s * 0.18, by, tz + 0.48), (0.10, 8.2, 0.42), 0.02)
            # Steel bench supports
            for sy in (-3.6, -1.2, 1.2, 3.6):
                m.box('Steel', (tx - s * 0.06, by + sy, tz + 0.10), (0.36, 0.08, 0.20))
        # Central aisle stair step
        m.box('Stone', (tx, 0, tz + 0.02), (0.84, 1.80, 0.06), 0.01)
    # Central aisle handrail climbing the stands
    m.pipe('Chrome', [(s * 9.55, 0, 1.32), (s * 13.55, 0, 3.92)], 0.032, 8)
    for tier in (0, 2, 4):
        tx = s * (9.88 + tier * 0.82)
        tz = 0.58 + tier * 0.60
        m.pipe('Chrome', [(tx, 0, tz), (tx, 0, tz + 0.85)], 0.024, 6)
    # Side arena enclosure wall behind stands
    m.box('Wall', (s * 14.15, 0, 5.1), (0.36, 25.4, 10.2))
    m.box('Slate', (s * 13.94, 0, 7.6), (0.10, 24.8, 3.6))

# --- North (Y=-12.5m) & South (Y=+12.5m) Stylized Architectural Walls ---
for sy in (-1, 1):
    wy = sy * 12.65
    inward = -sy  # direction pointing into the court
    # Main wall backing
    m.box('Wall', (0, wy, 5.4), (28.6, 0.40, 10.8))
    # Lower dark stone wainscot
    m.box('DarkStone', (0, wy + inward * 0.22, 1.15), (28.2, 0.12, 2.30))
    # Upper deep acoustic band
    m.box('Slate', (0, wy + inward * 0.22, 9.0), (28.2, 0.12, 3.2))
    # Warm wood vertical acoustic louver ribs flanking court ends
    for gx in (-11.0, -8.5, -6.0, 6.0, 8.5, 11.0):
        for off in (-0.6, -0.2, 0.2, 0.6):
            m.box('Wood', (gx + off, wy + inward * 0.26, 4.9), (0.16, 0.14, 5.0), 0.02)
    # Architectural steel pilasters
    for px in (-12.8, -7.2, -4.2, 4.2, 7.2, 12.8):
        m.box('Steel', (px, wy + inward * 0.28, 5.1), (0.38, 0.26, 10.2), 0.03)

# --- Grand Framed Digital Scoreboard on North Wall (Y = -12.15m, facing +Y) ---
sb_y = -12.15
m.box('ScoreboardDark', (0, sb_y, 5.65), (7.20, 0.34, 3.25), 0.06)
m.box('BrightGold', (0, sb_y + 0.06, 5.65), (7.42, 0.14, 3.45), 0.04)
m.box('ScoreboardDark', (0, sb_y + 0.14, 5.65), (7.02, 0.12, 3.06), 0.03)
# Top tournament title light bar
m.box('Blue', (0, sb_y + 0.20, 6.72), (6.50, 0.08, 0.56), 0.02)
m.box('LEDLight', (0, sb_y + 0.24, 6.72), (4.20, 0.04, 0.20))
m.star((-2.65, sb_y + 0.24, 6.72), 0.19, 0.04, 'BrightGold')
m.star((2.65, sb_y + 0.24, 6.72), 0.19, 0.04, 'BrightGold')
# Left (Toto / Cherry) & Right (Rival / Sea) score boxes
for sx, col in ((-1, 'Cherry'), (1, 'Sea')):
    bx = sx * 2.10
    m.box(col, (bx, sb_y + 0.20, 5.82), (2.25, 0.08, 0.42), 0.02)
    m.box('ScoreboardDark', (bx, sb_y + 0.20, 4.92), (2.15, 0.10, 1.15), 0.02)
    # Stylized glowing 7-segment "00" LED digit frames
    for dx in (-0.45, 0.45):
        cx = bx + dx
        m.box('LEDLight', (cx, sb_y + 0.25, 5.26), (0.48, 0.04, 0.09))
        m.box('LEDLight', (cx, sb_y + 0.25, 4.58), (0.48, 0.04, 0.09))
        m.box('LEDLight', (cx - 0.22, sb_y + 0.25, 4.92), (0.09, 0.04, 0.72))
        m.box('LEDLight', (cx + 0.22, sb_y + 0.25, 4.92), (0.09, 0.04, 0.72))
# Center set-point indicator & clock panel
m.box('DarkStone', (0, sb_y + 0.20, 5.22), (1.35, 0.08, 1.55), 0.02)
m.box('Star', (0, sb_y + 0.25, 5.65), (0.95, 0.04, 0.26))
for dz in (-0.28, 0.0, 0.28):
    m.bulb('AmberEye', (-0.32, sb_y + 0.25, 4.95 + dz), (0.08, 0.04, 0.08), 10, 6)
    m.bulb('Mint', (0.32, sb_y + 0.25, 4.95 + dz), (0.08, 0.04, 0.08), 10, 6)

# --- Secondary Banner & Arena Concourse Gates on South Wall (Y = +12.15m, facing -Y) ---
m.box('ScoreboardDark', (0, 12.18, 5.85), (5.60, 0.26, 2.05), 0.05)
m.box('CourtGreen', (0, 12.06, 5.85), (5.20, 0.08, 1.65), 0.02)
m.box('BrightGold', (0, 12.01, 5.85), (4.50, 0.05, 0.24))
m.star((0, 12.00, 6.28), 0.26, 0.05, 'Star')
# Twin arena concourse entrance tunnels
for sx in (-1, 1):
    m.box('ScoreboardDark', (sx * 5.6, 12.35, 1.55), (2.40, 0.22, 3.10))
    m.box('Steel', (sx * 5.6, 12.26, 3.18), (2.75, 0.34, 0.28), 0.03)
    m.box('Mint', (sx * 5.6, 12.12, 3.18), (0.90, 0.08, 0.14))

# --- Umpire High-Chair (X = -4.15m, Y = 0.0m, facing +X toward net) ---
ux, uy = -4.15, 0.0
# A-frame chrome legs
for dy in (-0.30, 0.30):
    m.pipe('Chrome', [(ux - 0.38, uy + dy, 0.0), (ux - 0.18, uy + dy, 1.85)], 0.024, 8)
    m.pipe('Chrome', [(ux + 0.34, uy + dy, 0.0), (ux + 0.20, uy + dy, 1.85)], 0.024, 8)
    m.pipe('Chrome', [(ux - 0.38, uy + dy, 0.05), (ux + 0.34, uy + dy, 0.05)], 0.020, 6)
    m.pipe('Chrome', [(ux - 0.22, uy + dy, 1.48), (ux + 0.24, uy + dy, 1.48)], 0.020, 6)
# Ladder steps on back side
for step in range(4):
    sz = 0.38 + step * 0.36
    sx_s = mix(ux - 0.35, ux - 0.21, step / 3.0)
    m.pipe('Steel', [(sx_s, uy - 0.30, sz), (sx_s, uy + 0.30, sz)], 0.018, 6)
# Footrest facing court (+X)
m.box('Steel', (ux + 0.32, uy, 1.34), (0.24, 0.62, 0.04), 0.01)
# Comfy umpire seat, armrests & backrest
m.box('Blue', (ux, uy, 1.88), (0.50, 0.56, 0.10), 0.03)
m.box('Blue', (ux - 0.22, uy, 2.22), (0.10, 0.54, 0.62), 0.03)
for dy in (-0.28, 0.28):
    m.pipe('Chrome', [(ux - 0.20, uy + dy, 2.15), (ux + 0.26, uy + dy, 2.15), (ux + 0.26, uy + dy, 1.86)], 0.018, 6)
# Small writing desk clipboard
m.box('Wood', (ux + 0.28, uy, 2.18), (0.28, 0.52, 0.035), 0.01)
m.box('LineWhite', (ux + 0.28, uy, 2.205), (0.20, 0.28, 0.012))

# --- Shuttlecock Barrel Stand next to Umpire Chair (X = -4.25m, Y = -1.15m) ---
sx_b, sy_b = -4.25, -1.15
for i in range(3):
    ang = i * 2 * pi / 3
    m.pipe('Chrome', [(sx_b + 0.24 * cos(ang), sy_b + 0.24 * sin(ang), 0.0), (sx_b, sy_b, 0.72)], 0.016, 6)
m.pipe('Chrome', [(sx_b, sy_b, 0.68), (sx_b, sy_b, 0.85)], 0.022, 8)
m.loft('LineWhite', [(0.74, 0.055, 0.055, sx_b, sy_b), (1.24, 0.055, 0.055, sx_b, sy_b)], 16)
m.loft('CrimsonVelvet', [(0.92, 0.058, 0.058, sx_b, sy_b), (1.06, 0.058, 0.058, sx_b, sy_b)], 16)
m.loft('BrightGold', [(1.21, 0.059, 0.059, sx_b, sy_b), (1.25, 0.059, 0.059, sx_b, sy_b)], 16)
# Two tiny protruding feathered tops
for off in (-0.018, 0.018):
    m.loft('LineWhite', [(1.24, 0.015, 0.015, sx_b + off, sy_b), (1.31, 0.036, 0.036, sx_b + off, sy_b)], 10)

# --- Two Player Benches (X = +4.65m, Y = ±3.4m, facing -X toward court) ---
for idx, by in enumerate((-3.4, 3.4)):
    bx = 4.65
    # Wooden seat slats & backrest
    for dx in (-0.16, 0.0, 0.16):
        m.box('Wood', (bx + dx, by, 0.46), (0.13, 2.15, 0.06), 0.015)
    for dz in (0.68, 0.84):
        m.box('Wood', (bx + 0.26, by, dz), (0.06, 2.15, 0.12), 0.015)
    # Steel legs
    for dy in (-0.82, 0.82):
        m.pipe('Steel', [(bx - 0.20, by + dy, 0.0), (bx - 0.20, by + dy, 0.44), (bx + 0.24, by + dy, 0.44), (bx + 0.24, by + dy, 0.0)], 0.034, 8)
        m.pipe('Steel', [(bx + 0.24, by + dy, 0.44), (bx + 0.26, by + dy, 0.90)], 0.030, 8)
    # Folded player towel & water bottle + sporty bag
    m.box('Cherry' if idx == 0 else 'Blue', (bx - 0.02, by - 0.55, 0.52), (0.30, 0.42, 0.06), 0.02)
    m.loft('Sea', [(0.0, 0.055, 0.055, bx - 0.34, by + 0.65), (0.24, 0.055, 0.055, bx - 0.34, by + 0.65), (0.28, 0.032, 0.032, bx - 0.34, by + 0.65)], 12)
    m.bulb('LineWhite', (bx - 0.34, by + 0.65, 0.295), (0.034, 0.034, 0.02), 10, 6)
    m.box('ScoreboardDark', (bx + 0.02, by + 0.45, 0.64), (0.30, 0.64, 0.28), 0.06)
    m.box('BrightGold', (bx + 0.02, by + 0.45, 0.76), (0.06, 0.52, 0.04))

# --- Court Perimeter Tournament A-Boards (Y = ±9.2m and angled corners) ---
board_cols = ['Blue', 'CourtGreen', 'CrimsonVelvet', 'Blue', 'CourtGreen']
for sy in (-1, 1):
    ay = sy * 9.20
    for i, ax in enumerate((-5.2, -2.6, 0.0, 2.6, 5.2)):
        col = board_cols[i]
        m.box('ScoreboardDark', (ax, ay, 0.06), (2.30, 0.48, 0.12), 0.02)
        m.box(col, (ax, ay, 0.46), (2.24, 0.26, 0.74), 0.03)
        m.box('LineWhite', (ax, ay - sy * 0.135, 0.46), (1.92, 0.03, 0.18))
        m.box('BrightGold', (ax, ay - sy * 0.135, 0.66), (1.92, 0.03, 0.07))
    # Side-end corner boards flanking court
    for sx in (-1, 1):
        m.at((sx * 6.55, sy * 7.80, 0), sx * sy * 0.65)
        m.box('ScoreboardDark', (0, 0, 0.06), (2.10, 0.44, 0.12), 0.02)
        m.box('Gold', (0, 0, 0.46), (2.04, 0.24, 0.74), 0.03)
        m.box('LineWhite', (0, -sy * 0.125, 0.46), (1.72, 0.03, 0.16))
        m.at()

add_mesh('Badm_StadiumHall', m)

# ==============================================================================
# 4. Badm_Racket: High-Craft Isometric Badminton Racket (~0.68m, Origin at Grip Center)
#    Extends along Blender -Y (maps to Unity +Z local forward!), hoop in X-Y plane
# ==============================================================================
m = Mesh()

# Butt cap at Y = +0.085m
m.pipe('BrightGold', [(0, 0.088, 0), (0, 0.074, 0)], [0.0155, 0.0145], 8)
# Octagonal grip handle (Y = +0.075 .. -0.095, origin Y = 0 is grip center!)
m.pipe('ScoreboardDark', [(0, 0.075, 0), (0, -0.095, 0)], [0.014, 0.0128], 8)
# Spiral overgrip wrap ridges along grip handle
spiral_pts = []
for i in range(44):
    t = i / 43.0
    ang = t * 5.5 * 2 * pi
    y = mix(0.068, -0.088, t)
    r = mix(0.0144, 0.0132, t)
    spiral_pts.append((r * cos(ang), y, r * sin(ang)))
m.pipe('Mint', spiral_pts, 0.0022, 5)

# Tapered ferrule cone transitioning grip into shaft (Y = -0.095 .. -0.138)
m.pipe('CrimsonVelvet', [(0, -0.094, 0), (0, -0.138, 0)], [0.0132, 0.0056], 10)
m.pipe('BrightGold', [(0, -0.092, 0), (0, -0.100, 0)], 0.0138, 10)

# Sleek tapered carbon/chrome shaft (Y = -0.135 .. -0.358)
m.pipe('Steel', [(0, -0.135, 0), (0, -0.358, 0)], [0.0046, 0.0038], 10)
m.pipe('Chrome', [(0, -0.22, 0), (0, -0.27, 0)], 0.0045, 10)

# Reinforced isometric T-joint throat (Y = -0.352 .. -0.382)
m.bulb('BrightGold', (0, -0.368, 0), (0.015, 0.016, 0.0085), 12, 6)
m.box('ScoreboardDark', (0, -0.372, 0), (0.026, 0.022, 0.013), 0.004)

# Isometric rounded hoop (centered at Y = -0.484, rx = 0.098m, ry = 0.112m -> tip at Y = -0.596m; total 0.684m!)
hoop_cy = -0.484
hoop_rx = 0.098
hoop_ry = 0.112
hoop_p = 0.80  # authentic slightly squared isometric badminton frame contour!

def hoop_pt(a, scale=1.0):
    return (hoop_rx * scale * power(cos(a), hoop_p), hoop_cy + hoop_ry * scale * power(sin(a), hoop_p), 0.0)

hoop_n = 40
hoop_pts = [hoop_pt(i * 2 * pi / hoop_n) for i in range(hoop_n)]
m.pipe('CrimsonVelvet', hoop_pts, 0.0068, 8, True)
# Decorative gold & dark frame trim bands at 3/9/12 o'clock
for a_start, a_end, col in [
    (-0.22, 0.22, 'BrightGold'),
    (pi - 0.22, pi + 0.22, 'BrightGold'),
    (-pi * 0.5 - 0.35, -pi * 0.5 + 0.35, 'ScoreboardDark'),
]:
    seg_pts = [hoop_pt(mix(a_start, a_end, i / 8.0)) for i in range(9)]
    m.pipe(col, seg_pts, 0.0074, 8, False)

# Visible 3D Criss-Cross String Bed (clipped exactly inside isometric contour!)
# 9 longitudinal main strings (parallel to Y)
for i in range(-4, 5):
    x = i * 0.0195
    u = abs(x) / (hoop_rx * 0.94)
    if u >= 0.98:
        continue
    # Solve |u|^(2/p) + |v|^(2/p) = 1 -> v = (1 - u^(2/p))^(p/2)
    exp_inv = 2.0 / hoop_p
    v_lim = max(0.0, 1.0 - u ** exp_inv) ** (hoop_p * 0.5)
    y_span = hoop_ry * 0.94 * v_lim
    if y_span > 0.015:
        m.pipe('LineWhite', [(x, hoop_cy - y_span, 0), (x, hoop_cy + y_span, 0)], 0.0014, 4)

# 11 cross strings (parallel to X)
for j in range(-5, 6):
    dy = j * 0.0185
    v = abs(dy) / (hoop_ry * 0.94)
    if v >= 0.98:
        continue
    exp_inv = 2.0 / hoop_p
    u_lim = max(0.0, 1.0 - v ** exp_inv) ** (hoop_p * 0.5)
    x_span = hoop_rx * 0.94 * u_lim
    if x_span > 0.015:
        m.pipe('LineWhite', [(-x_span, hoop_cy + dy, 0), (x_span, hoop_cy + dy, 0)], 0.0014, 4)

add_mesh('Badm_Racket', m)

# ==============================================================================
# 5. Badm_Shuttlecock: High-Craft Feathered Shuttlecock (~0.12m tall, Origin at Cork Tip)
# ==============================================================================
m = Mesh()

# Rounded pure-white cork dome (tip at Z=0, base at Z=0.032)
m.loft('LineWhite', [
    (0.000, 0.003, 0.003),
    (0.003, 0.010, 0.010),
    (0.010, 0.0155, 0.0155),
    (0.018, 0.0175, 0.0175),
    (0.030, 0.0172, 0.0172),
], 20, 0.95)
# Crimson & BrightGold collar band
m.loft('CrimsonVelvet', [(0.028, 0.0178, 0.0178), (0.036, 0.0175, 0.0175)], 20)
m.loft('BrightGold', [(0.0355, 0.0180, 0.0180), (0.0385, 0.0180, 0.0180)], 20)

# Two delicate binding cord rings tying the 16 feather quills
ring_xy(m, 'LineWhite', 0, 0, 0.050, 0.0215, 0.0018, 24)
ring_xy(m, 'LineWhite', 0, 0, 0.068, 0.0275, 0.0016, 24)

# 16 Angled Feathered Skirt Cones/Vanes arranged radially around 360°
feather_n = 16
for i in range(feather_n):
    ang = i * 2 * pi / feather_n
    ca, sa = cos(ang), sin(ang)
    # Tangential vector slightly pitched (overlap angle for authentic goose-feather skirt!)
    tx, ty = -sa, ca
    # Central feather quill shaft from cork into flared skirt rim
    p0 = (0.015 * ca, 0.015 * sa, 0.033)
    p1 = (0.027 * ca, 0.027 * sa, 0.068)
    p2 = (0.044 * ca, 0.044 * sa, 0.118)
    m.pipe('LineWhite', [p0, p1, p2], [0.0018, 0.0015, 0.0011], 4)
    # Sculpted tapered feather vane blade (from Z=0.054 up to Z=0.120)
    # Slight radial overlap tilt so consecutive feathers shingle cleanly
    r_vals = [(0.056, 0.023, 0.0042), (0.078, 0.031, 0.0076), (0.104, 0.040, 0.0094), (0.120, 0.045, 0.0052)]
    rows = []
    for z, rad, hw in r_vals:
        cx, cy = rad * ca, rad * sa
        # 4-point diamond/thin-blade cross section with slight shingle twist
        ov = hw * 0.25
        th = 0.0013
        rows.append([
            m.vert((cx - tx * hw - ca * ov, cy - ty * hw - sa * ov, z)),
            m.vert((cx + ca * th, cy + sa * th, z)),
            m.vert((cx + tx * hw + ca * ov, cy + ty * hw + sa * ov, z)),
            m.vert((cx - ca * th, cy - sa * th, z)),
        ])
    m.skin('LineWhite', rows, True, True)

add_mesh('Badm_Shuttlecock', m)

# Save editable .blend and export FBX
save('BadmintonArena')
export('Badminton/BadmintonArena', obs, animated=False, atlas=True)
print(f'[BadmintonArena] Exported {len(obs)} meshes -> Assets/_Toto/Art/Badminton/BadmintonArena.fbx')
