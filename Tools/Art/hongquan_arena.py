"""Toto Run V2.1 • Eastern-Fantasy Martial Courtyard (凌云幻想演武场) Builder (Blender 4.5.9 LTS).
Original eastern-fantasy martial arena (never imitating any real school).
Exports:
  ArtSource/HongQuanArena.blend
  Assets/_Toto/Art/HongQuan/HongQuanArena.fbx
Meshes (3):
  HQ_ArenaPlatform, HQ_PerimeterRing, HQ_PagodaBackdrop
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

def octagon_pts(r, rot_deg=22.5):
    off = radians(rot_deg)
    return [(r * cos(off + i * pi / 4), r * sin(off + i * pi / 4)) for i in range(8)]

def extrude_poly(m, k, pts, z0, z1, smooth=False):
    r0 = [m.vert((x, y, z0), i / len(pts), 0.0) for i, (x, y) in enumerate(pts)]
    r1 = [m.vert((x, y, z1), i / len(pts), 1.0) for i, (x, y) in enumerate(pts)]
    m.skin(k, [r0, r1], smooth, True)

def octagon_ring(m, k, r_in, r_out, z0, z1, rot_deg=22.5):
    p_in = octagon_pts(r_in, rot_deg)
    p_out = octagon_pts(r_out, rot_deg)
    n = len(p_in)
    for i in range(n):
        j = (i + 1) % n
        # 4-sided extruded edge segment
        r0 = [m.vert((p_in[i][0], p_in[i][1], z0)), m.vert((p_out[i][0], p_out[i][1], z0)),
              m.vert((p_out[i][0], p_out[i][1], z1)), m.vert((p_in[i][0], p_in[i][1], z1))]
        r1 = [m.vert((p_in[j][0], p_in[j][1], z0)), m.vert((p_out[j][0], p_out[j][1], z0)),
              m.vert((p_out[j][0], p_out[j][1], z1)), m.vert((p_in[j][0], p_in[j][1], z1))]
        m.skin(k, [r0, r1], False, False)

def circle_band(m, k, r_in, r_out, z0, z1, segs=40, a0=0.0, a1=2 * pi):
    loop = abs((a1 - a0) - 2 * pi) < 1e-4
    cnt = segs if loop else segs + 1
    rows = []
    for i in range(cnt):
        a = a0 + (a1 - a0) * (i / segs)
        ca, sa = cos(a), sin(a)
        rows.append([
            m.vert((r_in * ca, r_in * sa, z0)),
            m.vert((r_out * ca, r_out * sa, z0)),
            m.vert((r_out * ca, r_out * sa, z1)),
            m.vert((r_in * ca, r_in * sa, z1)),
        ])
    m.skin(k, rows, False, not loop, loop)

def curved_eave_roof(m, w, d, z_base, rise, tile_col='JadeStone', ridge_col='BrightGold'):
    """Builds an expressive eastern-fantasy upturned swept pagoda roof centered at current m.at()."""
    # Multi-tier loft with gentle concave curve and upturned corners
    layers = [
        (0.00, 1.08, 1.08, 0.24),   # upturned corner tips!
        (0.18, 0.96, 0.96, 0.08),
        (0.55, 0.68, 0.68, 0.02),
        (0.92, 0.34, 0.22, 0.00),
        (1.00, 0.14, 0.06, 0.00),
    ]
    rows = []
    for frac, sx, sy, lift in layers:
        z = z_base + rise * frac
        hx, hy = w * 0.5 * sx, d * 0.5 * sy
        # 12 points around rectangle so corners flare upward gracefully!
        pts = [
            (-hx, -hy, lift), (0, -hy * 0.94, 0), (hx, -hy, lift),
            (hx * 0.96, 0, 0),
            (hx, hy, lift), (0, hy * 0.94, 0), (-hx, hy, lift),
            (-hx * 0.96, 0, 0),
        ]
        rows.append([m.vert((px, py, z + lz), idx / 8.0, frac) for idx, (px, py, lz) in enumerate(pts)])
    m.skin(tile_col, rows, False, True)
    # Golden main ridge beam & corner dragon-tail hip ridges
    z_top = z_base + rise + 0.08
    m.box(ridge_col, (0, 0, z_top), (w * 0.38, 0.22, 0.22), 0.04)
    for sx in (-1, 1):
        # Sweeping ornamental finials at ridge ends
        m.pipe(ridge_col, [(sx * w * 0.18, 0, z_top), (sx * w * 0.26, 0, z_top + 0.32), (sx * w * 0.22, 0, z_top + 0.52)], [0.11, 0.09, 0.03], 6)
        for sy in (-1, 1):
            m.pipe(ridge_col, [
                (sx * w * 0.16, sy * d * 0.05, z_top - 0.04),
                (sx * w * 0.34, sy * d * 0.33, z_base + rise * 0.54),
                (sx * w * 0.48, sy * d * 0.48, z_base + rise * 0.18 + 0.08),
                (sx * w * 0.54, sy * d * 0.54, z_base + 0.28),
            ], [0.08, 0.075, 0.068, 0.036], 6)
            m.bulb(ridge_col, (sx * w * 0.54, sy * d * 0.54, z_base + 0.32), (0.065, 0.065, 0.085), 8, 6)

# ==============================================================================
# 1. HQ_ArenaPlatform: 14.5m Octagonal Carved Stone Platform + Steps + Golden Emblem
# ==============================================================================
m = Mesh()

# Deep monumental carved stone cliff pedestal beneath arena (Z = -2.20 .. 0.00)
extrude_poly(m, 'DarkStone', octagon_pts(17.4), -2.40, -0.78)
# 3 layered broad octagonal stone steps descending from combat deck (R = 14.5m -> 16.4m)
extrude_poly(m, 'Stone', octagon_pts(16.4), -0.78, -0.52)
extrude_poly(m, 'DarkStone', octagon_pts(15.75), -0.52, -0.26)
extrude_poly(m, 'Stone', octagon_pts(15.10), -0.26, -0.04)
# Main 14.5m radius flat octagonal carved stone combat deck (top strictly at Z = 0.000m!)
extrude_poly(m, 'Stone', octagon_pts(14.50), -0.20, 0.000)

# Subtle recessed flagstone paving radial joints & contrasting octagonal tiles
octagon_ring(m, 'DarkStone', 11.4, 13.3, -0.002, 0.003)
octagon_ring(m, 'Concrete', 7.2, 11.2, -0.002, 0.002)

# Inlaid Golden-Bronze Octagonal Border (flush +4mm raised relief bands)
octagon_ring(m, 'BronzeArmor', 13.30, 14.12, 0.0, 0.005)
octagon_ring(m, 'BrightGold', 13.52, 13.70, 0.0, 0.007)
octagon_ring(m, 'BrightGold', 13.94, 14.08, 0.0, 0.007)

# Corner cloud-scroll golden brackets at all 8 vertices
for x, y in octagon_pts(12.85):
    ang = math.atan2(y, x)
    m.at((x, y, 0.004), ang)
    m.box('BrightGold', (0, 0, 0), (0.85, 0.24, 0.008))
    m.box('CrimsonVelvet', (-0.32, 0, 0.001), (0.36, 0.36, 0.008))
    m.at()

# Stylized Concentric Martial-Circle Emblem in Center (R = 0 .. 5.2m, completely walkable!)
circle_band(m, 'DarkStone', 0.02, 5.25, -0.001, 0.003, 48)
circle_band(m, 'BronzeArmor', 4.78, 5.22, 0.0, 0.005, 48)
circle_band(m, 'BrightGold', 4.92, 5.08, 0.0, 0.007, 48)
circle_band(m, 'Stone', 3.15, 4.75, 0.0, 0.004, 48)
circle_band(m, 'BrightGold', 3.02, 3.18, 0.0, 0.006, 48)
circle_band(m, 'CrimsonVelvet', 0.02, 3.00, 0.0, 0.004, 40)
# Dual swirling golden-stone martial yin-yang / cloud arcs in center
circle_band(m, 'BrightGold', 1.65, 2.55, 0.0, 0.006, 20, 0.15, pi - 0.15)
circle_band(m, 'Stone', 1.65, 2.55, 0.0, 0.006, 20, pi + 0.15, 2 * pi - 0.15)
circle_band(m, 'BrightGold', 0.55, 0.85, 0.0, 0.007, 24)
# 8 Radial Cardinal Martial Compass Spokes linking center emblem to outer border
for i in range(8):
    ang = i * pi / 4
    m.at((0, 0, 0.004), ang)
    m.box('BronzeArmor', (9.15, 0, 0), (7.6, 0.22, 0.006))
    m.box('BrightGold', (9.15, 0, 0.001), (7.6, 0.08, 0.008))
    # Diamond compass notch at R = 4.0m
    m.box('BrightGold', (3.95, 0, 0.002), (0.55, 0.55, 0.008), 0, pi / 4)
    m.at()

# Grand Ceremonial North Stone Approach Bridge leading to Pagoda Archway (Y = -13.5 .. -21.5m)
m.box('DarkStone', (0, -17.5, -0.55), (8.2, 8.5, 1.10))
m.box('Stone', (0, -17.5, -0.02), (7.4, 8.2, 0.06))
m.box('CrimsonVelvet', (0, -17.5, 0.004), (3.4, 7.8, 0.008))
for sx in (-1, 1):
    m.box('BrightGold', (sx * 1.80, -17.5, 0.005), (0.14, 7.8, 0.010))
    m.box('DarkStone', (sx * 3.85, -17.5, 0.36), (0.48, 8.0, 0.72), 0.04)

add_mesh('HQ_ArenaPlatform', m)

# ==============================================================================
# 2. HQ_PerimeterRing: 8 Ornate Stone Pillars + Glowing Fire Braziers + Balustrades
# ==============================================================================
m = Mesh()

# Octagon vertices at R = 14.8m, angles 22.5, 67.5, 112.5, 157.5, 202.5, 247.5, 292.5, 337.5
# Side between index 5 (247.5°) and index 6 (292.5°) faces North (-Y, around -90°) -> LEFT OPEN!
ring_pts = octagon_pts(14.8, 22.5)

for idx, (px, py) in enumerate(ring_pts):
    ang = math.atan2(py, px)
    m.at((px, py, 0), ang + pi * 0.5)
    # Tiered carved stone pedestal plinth
    m.box('DarkStone', (0, 0, 0.25), (1.55, 1.55, 0.50), 0.06)
    m.box('Stone', (0, 0, 0.65), (1.28, 1.28, 0.34), 0.05)
    m.box('BronzeArmor', (0, 0, 0.86), (1.16, 1.16, 0.12), 0.02)
    # Tall octagonal carved pillar shaft (Z = 0.90 .. 3.45m)
    m.loft('Stone', [(0.88, 0.44, 0.44), (3.45, 0.38, 0.38)], 8, 1.0, False)
    # Decorative crimson martial band & bronze relief collar
    m.loft('CrimsonVelvet', [(1.85, 0.43, 0.43), (2.45, 0.42, 0.42)], 8, 1.0, False)
    m.loft('BrightGold', [(1.80, 0.45, 0.45), (1.88, 0.45, 0.45)], 8, 1.0, False)
    m.loft('BrightGold', [(2.42, 0.44, 0.44), (2.50, 0.44, 0.44)], 8, 1.0, False)
    # Stylized flaring dragon-horn / cloud capital (BronzeArmor + BrightGold)
    m.box('DarkStone', (0, 0, 3.55), (1.18, 1.18, 0.24), 0.04)
    m.box('BronzeArmor', (0, 0, 3.74), (1.36, 1.36, 0.18), 0.04)
    for sx in (-1, 1):
        # Sweeping upturned bronze dragon-horn brackets on left & right of each pillar!
        m.pipe('BrightGold', [(sx * 0.34, 0, 3.25), (sx * 0.72, 0, 3.52), (sx * 0.88, 0, 3.92)], [0.08, 0.065, 0.025], 6)
    # Ornate Bronze Fire Brazier Bowl atop pillar (Z = 3.82 .. 4.32m)
    m.loft('BronzeArmor', [
        (3.82, 0.36, 0.36),
        (3.98, 0.56, 0.56),
        (4.24, 0.74, 0.74),
        (4.32, 0.78, 0.78),
        (4.30, 0.62, 0.62),
    ], 12, 1.0, False)
    m.loft('BrightGold', [(4.24, 0.79, 0.79), (4.31, 0.80, 0.80)], 12, 1.0, False)
    # Sculpted lively glowing martial flames (5 dancing curved tongues + radiant inner core!)
    m.bulb('LEDLight', (0, 0, 4.44), (0.34, 0.34, 0.22), 10, 6)
    m.pipe('FlameCore', [(0, 0, 4.24), (0.05, 0.04, 4.72), (-0.04, -0.02, 5.18), (0.02, 0.0, 5.56)], [0.36, 0.26, 0.13, 0.015], 8)
    for k_f in range(5):
        fa = k_f * 2 * pi / 5 + 0.25
        col_f = 'AmberEye' if k_f % 2 else 'FlameCore'
        h_f = 5.10 + 0.18 * (k_f % 2)
        m.pipe(col_f, [
            (0.28 * cos(fa), 0.28 * sin(fa), 4.28),
            (0.38 * cos(fa), 0.38 * sin(fa), 4.66),
            (0.18 * cos(fa + 0.22), 0.18 * sin(fa + 0.22), h_f),
        ], [0.16, 0.12, 0.018], 6)
    m.at()

# Low carved stone balustrade walls connecting 7 of the 8 sides (leaving index 5->6 North gateway OPEN!)
for i in range(8):
    if i == 5:
        continue  # Grand ceremonial North opening toward the archway pavilion!
    p0 = V((ring_pts[i][0], ring_pts[i][1], 0))
    p1 = V((ring_pts[(i + 1) % 8][0], ring_pts[(i + 1) % 8][1], 0))
    mid = (p0 + p1) * 0.5
    dv = p1 - p0
    span = dv.length - 1.45  # trim cleanly between pillar plinths
    ang = math.atan2(dv.y, dv.x)
    m.at((mid.x, mid.y, 0), ang)
    # Stone bottom curb & top carved cap rail
    m.box('DarkStone', (0, 0, 0.18), (span, 0.54, 0.36), 0.03)
    m.box('Stone', (0, 0, 0.98), (span + 0.06, 0.56, 0.18), 0.035)
    m.box('BrightGold', (0, 0, 1.07), (span - 0.12, 0.18, 0.04))
    # Carved intermediate balustrade posts & crimson/bronze lattice panels
    sub_bays = 4
    bay_w = span / sub_bays
    for b in range(sub_bays):
        bx = -span * 0.5 + (b + 0.5) * bay_w
        # Recessed lattice panel
        m.box('Stone', (bx, 0, 0.62), (bay_w - 0.32, 0.26, 0.52), 0.02)
        m.box('CrimsonVelvet', (bx, 0, 0.62), (bay_w - 0.58, 0.30, 0.30), 0.015)
        m.box('BrightGold', (bx, 0, 0.62), (0.28, 0.34, 0.28), 0.01, pi / 4)
        if b < sub_bays - 1:
            px_b = -span * 0.5 + (b + 1) * bay_w
            m.box('DarkStone', (px_b, 0, 0.62), (0.30, 0.44, 0.96), 0.03)
            m.bulb('BronzeArmor', (px_b, 0, 1.18), (0.14, 0.14, 0.14), 10, 6)
    m.at()

add_mesh('HQ_PerimeterRing', m)

# ==============================================================================
# 3. HQ_PagodaBackdrop: Grand North Double-Eave Archway Pavilion, Side Viewing Decks,
#    Fluttering Martial Banners, Lantern Strings & Distant Misty Mountain Spires
# ==============================================================================
m = Mesh()

# --- Grand Eastern-Fantasy Double-Eave Martial Archway Pavilion (North Edge Y = -19.2m) ---
m.at((0, -19.2, 0), 0)
# Monumental stepped stone terrace under archway
m.box('DarkStone', (0, 0, -0.60), (16.4, 5.8, 1.20), 0.06)
m.box('Stone', (0, 0, 0.18), (15.2, 5.0, 0.36), 0.05)
# 4 Towering crimson lacquered columns on carved stone drum plinths
col_xs = (-6.2, -2.8, 2.8, 6.2)
for cx in col_xs:
    tall = abs(cx) < 3.5
    ch = 7.4 if tall else 5.6
    m.loft('DarkStone', [(0.34, 0.62, 0.62, cx, 0), (0.68, 0.54, 0.54, cx, 0), (0.86, 0.46, 0.46, cx, 0)], 12, 1.0, False)
    m.loft('CrimsonVelvet', [(0.84, 0.38, 0.38, cx, 0), (ch, 0.34, 0.34, cx, 0)], 14)
    m.loft('BrightGold', [(0.92, 0.41, 0.41, cx, 0), (1.12, 0.41, 0.41, cx, 0)], 14)
    m.loft('BrightGold', [(ch - 0.35, 0.39, 0.39, cx, 0), (ch - 0.12, 0.39, 0.39, cx, 0)], 14)
    # Carved dougong bracket cluster atop column
    m.box('BronzeArmor', (cx, 0, ch + 0.18), (1.28, 1.28, 0.34), 0.04)
    m.box('BrightGold', (cx, 0, ch + 0.42), (1.58, 1.52, 0.22), 0.03)

# Horizontal lintel tie-beams & ornate framed martial plaque ("凌云演武" stylized crest!)
m.box('CrimsonVelvet', (0, 0, 6.25), (6.0, 0.62, 0.62), 0.04)
m.box('BrightGold', (0, 0, 6.72), (6.4, 0.72, 0.22), 0.03)
for sx in (-1, 1):
    m.box('CrimsonVelvet', (sx * 4.5, 0, 4.95), (3.4, 0.54, 0.52), 0.04)
    m.box('BrightGold', (sx * 4.5, 0, 5.34), (3.6, 0.64, 0.18), 0.03)
    # Decorative side bay lattice spandrels
    m.box('BronzeArmor', (sx * 4.5, 0, 4.45), (2.7, 0.22, 0.58), 0.02)

# Grand Center Plaque facing into arena (+Y)
m.box('BrightGold', (0, 0.34, 7.18), (4.45, 0.22, 1.38), 0.04)
m.box('ScoreboardDark', (0, 0.42, 7.18), (4.05, 0.14, 1.02), 0.02)
# Stylized golden martial-crest medallion & calligraphy bars on plaque
m.star((0, 0.50, 7.18), 0.36, 0.06, 'BrightGold')
for sx in (-1, 1):
    m.box('BrightGold', (sx * 1.12, 0.50, 7.18), (0.85, 0.06, 0.16))
    m.box('BrightGold', (sx * 1.12, 0.50, 7.42), (0.62, 0.06, 0.10))
    m.box('BrightGold', (sx * 1.12, 0.50, 6.94), (0.62, 0.06, 0.10))

# Side Lower Wing Roofs (over outer bays X = ±4.5m)
for sx in (-1, 1):
    m.at((sx * 4.65, -19.2, 0), 0)
    curved_eave_roof(m, 5.6, 4.2, 5.85, 1.75, 'JadeStone', 'BrightGold')

# Grand Center Double-Eave Roofs (lower eave Z=7.75m, upper pavilion eave Z=9.85m!)
m.at((0, -19.2, 0), 0)
curved_eave_roof(m, 9.4, 5.2, 7.75, 1.95, 'JadeStone', 'BrightGold')
# Upper pavilion clerestory core
m.box('CrimsonVelvet', (0, 0, 9.45), (5.2, 2.4, 1.25), 0.04)
m.box('BrightGold', (0, 0, 9.45), (5.38, 2.58, 0.22))
curved_eave_roof(m, 7.2, 4.0, 9.95, 2.15, 'JadeStone', 'BrightGold')
# Golden cloud pearl spire crowning the pavilion!
m.loft('BrightGold', [(12.10, 0.24, 0.24), (12.45, 0.16, 0.16), (12.72, 0.26, 0.26), (13.05, 0.04, 0.04)], 12)
m.at()

# --- Two Tiered Wooden Spectator Viewing Decks (Left X = -20.5m, Right X = +20.5m) ---
for sx in (-1, 1):
    dx_v = sx * 20.5
    ang_v = -pi * 0.5 if sx > 0 else pi * 0.5  # face inward toward center of arena!
    m.at((dx_v, 0, 0), ang_v)
    # Elevated timber & stone viewing foundation
    m.box('DarkStone', (0, 0, 0.60), (11.2, 5.6, 1.20), 0.05)
    m.box('Wood', (0, -0.4, 1.32), (10.6, 5.0, 0.24), 0.03)
    # Second viewing tier bench
    m.box('Bark', (0, -1.1, 1.75), (9.8, 2.4, 0.64), 0.03)
    m.box('Wood', (0, -1.1, 2.12), (9.6, 1.2, 0.14), 0.02)
    # Front crimson carved viewing railing facing combat ring
    m.box('CrimsonVelvet', (0, 2.02, 1.96), (10.2, 0.18, 0.16), 0.02)
    m.box('CrimsonVelvet', (0, 2.02, 1.56), (10.2, 0.14, 0.12), 0.02)
    for rx in (-4.8, -2.4, 0.0, 2.4, 4.8):
        m.box('CrimsonVelvet', (rx, 2.02, 1.78), (0.20, 0.22, 0.72), 0.02)
        m.bulb('BrightGold', (rx, 2.02, 2.22), (0.12, 0.12, 0.12), 8, 6)
    # 6 Tall Pavilion Columns supporting sweeping Jade roof
    for rx in (-4.6, 0.0, 4.6):
        for ry in (-1.8, 1.8):
            m.loft('CrimsonVelvet', [(1.40, 0.24, 0.24, rx, ry), (5.55, 0.22, 0.22, rx, ry)], 10)
            m.loft('BrightGold', [(1.42, 0.27, 0.27, rx, ry), (1.58, 0.27, 0.27, rx, ry)], 10)
    m.box('Bark', (0, 0, 5.55), (10.0, 4.0, 0.42), 0.03)
    curved_eave_roof(m, 12.2, 6.0, 5.75, 2.15, 'JadeStone', 'BrightGold')
    # Hanging warm glowing eastern lanterns along front eaves
    for rx in (-3.2, 0.0, 3.2):
        m.pipe('BronzeArmor', [(rx, 2.25, 5.75), (rx, 2.25, 4.95)], 0.025, 6)
        m.bulb('CrimsonVelvet', (rx, 2.25, 4.65), (0.34, 0.34, 0.42), 12, 8)
        m.bulb('LEDLight', (rx, 2.25, 4.65), (0.24, 0.36, 0.28), 10, 6)
        m.box('BrightGold', (rx, 2.25, 5.05), (0.26, 0.26, 0.10))
        m.box('BrightGold', (rx, 2.25, 4.25), (0.24, 0.24, 0.10))
        m.pipe('BrightGold', [(rx, 2.25, 4.20), (rx, 2.25, 3.82)], [0.04, 0.01], 6)
    m.at()

# --- 6 Fluttering Crimson-and-Gold Martial Banners on Tall Spear Poles ---
banner_spots = [
    (-10.8, -16.2, -0.35), (10.8, -16.2, 0.35),
    (-17.2, -10.4, -0.95), (17.2, -10.4, 0.95),
    (-17.2, 10.4, -2.15), (17.2, 10.4, 2.15),
]
for bx, by, bang in banner_spots:
    m.at((bx, by, 0), bang)
    # Stone drum anchor + dark wood pole + golden spearhead
    m.loft('DarkStone', [(0.0, 0.56, 0.56), (0.65, 0.44, 0.44)], 10, 1.0, False)
    m.pipe('Bark', [(0, 0, 0.55), (0, 0, 7.65)], [0.095, 0.065], 8)
    m.loft('BrightGold', [(7.62, 0.11, 0.11), (7.85, 0.13, 0.13), (8.38, 0.015, 0.015)], 8, 1.0, False)
    # Horizontal top crossbar
    m.pipe('BrightGold', [(0, 0, 7.25), (1.75, 0, 7.25)], 0.048, 6)
    # Gently billowing 3D waving CrimsonVelvet banner cloth with golden trim!
    b_rows = []
    for i in range(9):
        frac = i / 8.0
        z = mix(7.20, 2.90, frac)
        wave_y = 0.26 * sin(frac * pi * 1.8)
        flare_x = 0.14 * frac
        b_rows.append([
            m.vert((0.12, wave_y - 0.03, z), 0, frac),
            m.vert((1.66 + flare_x, wave_y - 0.03, z), 1, frac),
            m.vert((1.66 + flare_x, wave_y + 0.03, z), 1, frac),
            m.vert((0.12, wave_y + 0.03, z), 0, frac),
        ])
    m.skin('CrimsonVelvet', b_rows, True, True)
    # Golden edge border strip & martial diamond crest on banner
    m.box('BrightGold', (0.90, 0.06, 7.12), (1.58, 0.10, 0.14))
    m.box('BrightGold', (0.98, 0.12, 5.20), (0.68, 0.12, 0.68), 0.02, pi / 4)
    m.at()

# --- Ceremonial Overhead Floating Lantern Beams curving between Archway & Side Decks ---
for sx in (-1, 1):
    p_start = V((sx * 6.4, -18.5, 6.2))
    p_end = V((sx * 18.2, -4.6, 5.8))
    arc_pts = []
    for i in range(11):
        u_t = i / 10.0
        p = p_start.lerp(p_end, u_t)
        p.z -= 1.35 * sin(u_t * pi)
        arc_pts.append(p)
    m.pipe('BronzeArmor', arc_pts, 0.032, 6)
    # Hang 4 glowing lanterns along each swooping cable
    for idx_l in (2, 4, 6, 8):
        lp = arc_pts[idx_l]
        m.pipe('BronzeArmor', [(lp.x, lp.y, lp.z), (lp.x, lp.y, lp.z - 0.45)], 0.02, 5)
        m.bulb('CrimsonVelvet', (lp.x, lp.y, lp.z - 0.78), (0.34, 0.34, 0.42), 10, 6)
        m.bulb('AmberEye', (lp.x, lp.y, lp.z - 0.78), (0.26, 0.36, 0.28), 8, 6)
        m.box('BrightGold', (lp.x, lp.y, lp.z - 0.38), (0.24, 0.24, 0.08))
        m.box('BrightGold', (lp.x, lp.y, lp.z - 1.18), (0.22, 0.22, 0.08))

# --- Stylized Distant Misty Mountain Spire Silhouettes (Karst Peaks Encircling Horizon) ---
# Placed at R = 36 .. 58m so arena, archway, and spectator decks stay completely clear!
peaks = [
    (-26, -34, 24.0, 9.5, 'MistPeak'),
    (-11, -40, 31.0, 11.0, 'Slate'),
    (12, -39, 29.0, 10.5, 'MistPeak'),
    (28, -33, 22.0, 9.0, 'Slate'),
    (-38, -14, 26.0, 10.5, 'MistPeak'),
    (38, -15, 27.0, 10.0, 'MistPeak'),
    (-37, 16, 23.0, 10.0, 'Slate'),
    (37, 15, 25.0, 10.5, 'Slate'),
    (-20, 35, 21.0, 9.5, 'MistPeak'),
    (0, 39, 26.0, 11.5, 'MistPeak'),
    (21, 35, 22.0, 9.5, 'Slate'),
]
for idx, (mx, my, mh, mr, col) in enumerate(peaks):
    # Tall dramatic eastern karst mountain spire with subtle faceted stone silhouette
    m.loft(col, [
        (-8.0, mr * 1.35, mr * 1.25, mx, my),
        (0.0, mr * 1.05, mr * 0.98, mx, my),
        (mh * 0.45, mr * 0.62, mr * 0.56, mx + 0.6 * sin(idx), my + 0.6 * cos(idx)),
        (mh * 0.80, mr * 0.34, mr * 0.30, mx - 0.4 * cos(idx), my + 0.5 * sin(idx)),
        (mh, mr * 0.12, mr * 0.10, mx, my),
    ], 7, 0.88, False)
    # Stylized cliffside pine tree anchored solidly into the mountain slope (zero floating gap!)
    if idx % 2 == 0:
        ang_in = math.atan2(-my, -mx)
        px_p = mx + mr * 0.42 * cos(ang_in)
        py_p = my + mr * 0.42 * sin(ang_in)
        pz_p = mh * 0.38
        m.pipe('Bark', [(mx + mr * 0.18 * cos(ang_in), my + mr * 0.18 * sin(ang_in), pz_p - 0.6), (px_p, py_p, pz_p + 1.2)], [0.38, 0.24], 6)
        m.loft('Pine', [(pz_p + 0.8, 2.2, 2.2, px_p, py_p), (pz_p + 2.2, 0.5, 0.5, px_p, py_p)], 8, 1.0, False)
        m.loft('Pine', [(pz_p + 1.8, 1.6, 1.6, px_p, py_p), (pz_p + 3.2, 0.2, 0.2, px_p, py_p)], 8, 1.0, False)

add_mesh('HQ_PagodaBackdrop', m)

# Save editable .blend and export FBX
save('HongQuanArena')
export('HongQuan/HongQuanArena', obs, animated=False, atlas=True)
print(f'[HongQuanArena] Exported {len(obs)} meshes -> Assets/_Toto/Art/HongQuan/HongQuanArena.fbx')
