"""
Jiedong No.1 High School (揭阳市揭东第一中学) 3D building & sports landmark kit.
Follows Codex's Blender 4.5.9 LTS + Swatches 8x8 atlas + LOD0/L1/L2 pipeline verbatim.
Outputs:
  - ArtSource/JiedongNo1.blend
  - Assets/_Toto/Art/Environment/JiedongNo1/JiedongNo1.fbx
"""
from pathlib import Path
import sys, json, math
sys.path.insert(0, str(Path(__file__).parent))
from studio import *

DATA_PATH = ROOT / 'Assets/_Toto/Maps/JiedongNo1/Definitions/jiedong_no1_campus.json'
FBX_DIR = ROOT / 'Assets/_Toto/Art/Environment/JiedongNo1'
FBX_DIR.mkdir(parents=True, exist_ok=True)
data = json.loads(DATA_PATH.read_text(encoding='utf8'))
library = []

def place(name, m, center):
    ob = m.finish(name)
    ob.location = (*center, 0)
    library.append(ob)

def mass(m, poly, bottom, top, wall):
    rings = [[m.vert((x, y, z)) for x, y in poly] for z in [bottom, top]]
    m.skin(wall, rings, False)

def poly_center_and_local(poly):
    c = (sum(p[0] for p in poly) / len(poly), sum(p[1] for p in poly) / len(poly))
    pts = [(p[0] - c[0], p[1] - c[1]) for p in poly]
    area = sum(a[0] * b[1] - a[1] * b[0] for a, b in zip(pts, pts[1:] + pts[:1]))
    if area < 0:
        pts.reverse()
    return c, pts

def facade_teaching(m, w, h, level, accent='Brick', corridor=True):
    """Bright Guangdong high-school teaching facade (local exterior at -Y)."""
    floors = max(3, round(h / 3.6))
    span = h / floors
    bays = max(1, round(w / 3.8))
    pitch = w / bays
    # Roof cornice + terracotta/stone cap
    m.box('Cloud', (0, -.18, h - .14), (w + .30, .52, .34))
    m.box(accent, (0, -.08, h + .22), (w + .10, .34, .44))
    if level == 2 or w < 3.0:
        return
    for f in range(floors):
        z = f * span
        if level == 1:
            if w >= 12.0:
                m.box('Glass', (0, -.05, z + span * .56), (w * .88, .10, span * .44))
                m.box('Cloud', (0, -.16, z + .14), (w + .08, .36, .18))
            continue
        # Horizontal floor slab / sunshade canopy
        m.box('Cloud', (0, -.26, z + .12), (w + .12, .56, .18))
        if f > 0 and corridor and w >= 14.0:
            # Open sunlit corridor railing
            m.box('Pearl', (0, -.44, z + .62), (w - .24, .12, .88))
            m.box('Steel', (0, -.46, z + 1.12), (w - .20, .08, .08))
        for i in range(bays):
            x = -w / 2 + (i + .5) * pitch
            bw = pitch * .74
            # Structural pier
            m.box(accent if (i == 0 or i == bays - 1) and w > 18 else 'Wall',
                  (x - pitch * .48, -.20, z + span * .5), (.28, .48, span))
            if f == 0 and w >= 16.0:
                # Ground-floor shaded colonnade / wide foyer glazing
                m.box('Glass', (x, -.06, z + span * .52), (bw, .12, span * .62))
                m.box('Stone', (x, -.24, z + .20), (pitch, .50, .40))
            else:
                m.box('Stone', (x, -.07, z + span * .56), (bw + .18, .18, span * .54))
                m.box('Glass' if (i + f * 5) % 6 else 'Sky', (x, -.15, z + span * .56), (bw, .09, span * .48))
                for j in (-1, 0, 1):
                    m.box('Pearl', (x + j * bw * .32, -.20, z + span * .56), (.06, .08, span * .48))
                m.box('Cloud', (x, -.24, z + span * .82), (bw + .12, .26, .09))

def facade_dorm(m, w, h, level):
    """Guangdong boarding school dormitory with recessed balconies & terracotta bands."""
    floors = max(3, round(h / 3.3))
    span = h / floors
    bays = max(1, round(w / 3.6))
    pitch = w / bays
    m.box('Stone', (0, -.16, h - .10), (w + .26, .44, .32))
    m.box('Clay', (0, -.06, h + .22), (w + .10, .30, .42))
    if level == 2 or w < 3.5:
        return
    for f in range(floors):
        z = f * span
        if level == 1:
            if w >= 12.0:
                m.box('Glass', (0, -.05, z + span * .58), (w * .86, .10, span * .40))
            continue
        m.box('Cloud', (0, -.24, z + .10), (w + .08, .50, .16))
        for i in range(bays):
            x = -w / 2 + (i + .5) * pitch
            bw = pitch * .72
            m.box('Wall', (x - pitch * .48, -.20, z + span * .5), (.26, .46, span))
            if f > 0 and w >= 14.0:
                # Student balcony wall + clothes-rail accent
                m.box('Pearl', (x, -.36, z + .54), (bw + .10, .14, .92))
                m.box('Sea' if f % 2 == 0 else 'Clay', (x, -.43, z + .96), (bw + .12, .05, .12))
                m.box('Glass', (x, -.08, z + span * .60), (bw * .86, .10, span * .46))
            else:
                m.box('Glass', (x, -.08, z + span * .56), (bw * .82, .10, span * .50))

def add_rooftop_solar(m, pts, h):
    """Adds authentic tilted rooftop solar water-heater arrays (clearly visible on Esri z18!)."""
    # Compute principal long axis of rectangular footprint
    p0, p1, p2 = V((pts[0][0], pts[0][1], 0)), V((pts[1][0], pts[1][1], 0)), V((pts[2][0], pts[2][1], 0))
    e1, e2 = p1 - p0, p2 - p1
    if e1.length >= e2.length:
        long_vec, short_vec = e1, e2
    else:
        long_vec, short_vec = e2, e1
    L = long_vec.length
    W = short_vec.length
    if L < 20.0 or W < 6.0:
        return
    ang = math.atan2(long_vec.y, long_vec.x)
    m.at((0, 0, h), ang)
    count = max(2, int((L - 8.0) / 7.5))
    for i in range(count):
        x = -L * .42 + (i + .5) * (L * .84 / count)
        # Support frame + tilted blue-glass collector + chrome hot-water tank
        m.box('Steel', (x, 0, .42), (4.6, 2.4, .12))
        m.box('Sky', (x, -.25, .82), (4.5, 2.2, .14))
        m.pipe('Chrome', [(x - 2.1, .75, 1.15), (x + 2.1, .75, 1.15)], .34, 10)
    m.at()

def build_auditorium(b):
    """Iconic 40m circular white ribbed dome 风雨礼堂 (OSM way 1588462555)."""
    c, pts = poly_center_and_local(b['footprint'])
    radius = sum(math.hypot(x, y) for x, y in pts) / len(pts)
    h_wall = 11.2
    h_dome = 6.2
    for level in (0, 1, 2):
        m = Mesh()
        seg = 40 if level == 0 else (28 if level == 1 else 16)
        # Base stepped stone plinth
        m.loft('Stone', [(0, radius + 1.0, radius + 1.0), (.85, radius + 1.0, radius + 1.0),
                         (.95, radius + .4, radius + .4)], seg)
        # Main cylindrical hall body
        m.loft('Pearl', [(.85, radius, radius), (h_wall, radius, radius)], seg)
        # Recessed sky-blue clerestory glazing ring
        m.loft('Glass', [(2.4, radius + .08, radius + .08), (5.2, radius + .08, radius + .08)], seg)
        m.loft('Sky', [(6.6, radius + .08, radius + .08), (9.4, radius + .08, radius + .08)], seg)
        # Cornice eaves collar
        m.loft('Cloud', [(h_wall - .4, radius + .55, radius + .55),
                         (h_wall + .35, radius + 1.15, radius + 1.15),
                         (h_wall + .75, radius + .85, radius + .85)], seg)
        # Sculpted smooth white dome roof!
        dome_rings = []
        d_steps = 8 if level < 2 else 4
        for i in range(d_steps + 1):
            t = i / d_steps
            ang = t * (pi * .47)
            r = (radius + .65) * cos(ang)
            z = h_wall + .70 + h_dome * sin(ang)
            dome_rings.append((z, max(.6, r), max(.6, r)))
        m.loft('Pearl', dome_rings, seg)
        # Top skylight lantern crown
        m.loft('Steel', [(h_wall + h_dome + .45, 3.6, 3.6), (h_wall + h_dome + 1.25, 3.4, 3.4)], 16)
        m.loft('Sky', [(h_wall + h_dome + .65, 3.55, 3.55), (h_wall + h_dome + 1.15, 3.45, 3.45)], 16)
        m.loft('Cloud', [(h_wall + h_dome + 1.25, 3.9, 3.9), (h_wall + h_dome + 1.75, 1.2, 1.2)], 16)

        if level < 2:
            # 16 structural white piers & curved dome ribs matching the real satellite radial lines!
            n_ribs = 16 if level == 0 else 8
            for i in range(n_ribs):
                a = i * 2 * pi / n_ribs
                ca, sa = cos(a), sin(a)
                m.box('Cloud', ((radius + .22) * ca, (radius + .22) * sa, h_wall * .52), (.68, .75, h_wall), .06, a)
                if level == 0:
                    rib_pts = []
                    for k in range(7):
                        tk = k / 6.0 * (pi * .46)
                        rr = (radius + .75) * cos(tk)
                        zz = h_wall + .78 + h_dome * sin(tk)
                        rib_pts.append((rr * ca, rr * sa, zz))
                    m.pipe('Slate', rib_pts, .16, 6)
            # Ceremonial West/South-West entrance portico facing the central plaza
            m.at((0, 0, 0), radians(-26.77 + 180))
            m.box('Brick', (0, -(radius + 1.9), 4.8), (11.5, 4.2, .75), .08)
            m.box('Cloud', (0, -(radius + 2.0), 5.35), (12.1, 4.6, .35), .05)
            m.star((0, -(radius + 4.15), 4.85), .55, .14, 'Gold')
            for sx in (-4.8, -1.9, 1.9, 4.8):
                m.box('Pearl', (sx, -(radius + 3.4), 2.4), (.65, .65, 4.8), .05)
            m.box('Glass', (0, -(radius + .2), 2.2), (6.6, .45, 3.6))
            m.at()
        place(b['id'] + f'_L{level}', m, c)

def build_curved_central(b):
    """Iconic curved central building overlooking the main gate boulevard (TBD-01)."""
    c, pts = poly_center_and_local(b['footprint'])
    h = b['height']
    for level in (0, 1, 2):
        m = Mesh()
        mass(m, pts, 0, h, 'Wall')
        # Roof parapet + warm terracotta crowning trim
        for p, q in zip(pts, pts[1:] + pts[:1]):
            dx, dy = q[0] - p[0], q[1] - p[1]
            w = math.hypot(dx, dy)
            if w < 1.2:
                continue
            m.at(((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 0), math.atan2(dy, dx))
            facade_teaching(m, w, h, level, accent='Brick', corridor=False)
        # Central rooftop pavilion/drum facing the main gate
        m.at((0, 0, 0), radians(26.77))
        m.box('Pearl', (0, 0, h + 1.7), (12.0, 7.2, 3.4), .12)
        m.box('Brick', (0, 0, h + 3.6), (13.4, 8.4, .65), .10)
        m.box('Cloud', (0, -3.72, h + 1.7), (9.2, .18, 2.2))
        m.star((0, -3.95, h + 1.8), .85, .18, 'Gold')
        m.at()
        place(b['id'] + f'_L{level}', m, c)

def build_siyuan(b):
    """Verified OSM 思源楼 (27m x 44m west campus hall with distinctive teal-blue hipped roof)."""
    c, pts = poly_center_and_local(b['footprint'])
    h = b['height']
    for level in (0, 1, 2):
        m = Mesh()
        mass(m, pts, 0, h, 'Pearl')
        for p, q in zip(pts, pts[1:] + pts[:1]):
            dx, dy = q[0] - p[0], q[1] - p[1]
            w = math.hypot(dx, dy)
            m.at(((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 0), math.atan2(dy, dx))
            facade_teaching(m, w, h, level, accent='Pool', corridor=True)
        # Signature teal-blue hipped roof (matches bright blue-teal roof on Esri z18!)
        m.at()
        inner = [(x * .62, y * .62) for x, y in pts]
        r_eave = [m.vert((x * 1.05, y * 1.05, h)) for x, y in pts]
        r_mid = [m.vert((x * .86, y * .86, h + 1.8)) for x, y in pts]
        r_top = [m.vert((x, y, h + 3.2)) for x, y in inner]
        m.skin('Pool', [r_eave, r_mid, r_top], False)
        place(b['id'] + f'_L{level}', m, c)

def build_grandstand(b):
    """400m athletics track west grandstand & shaded rostrum (TBD-13)."""
    c, pts = poly_center_and_local(b['footprint'])
    # Align local frame to campus axes (+X = u, +Y = v)
    ang = radians(26.77)
    for level in (0, 1):
        m = Mesh()
        m.at((0, 0, 0), ang)
        # Concrete rear wall & base block (width along u = 12m, length along v = 38m)
        m.box('Wall', (-3.2, 0, 2.4), (5.2, 37.5, 4.8), .08)
        m.box('Brick', (-5.7, 0, 2.6), (.6, 37.8, 5.2), .05)
        # 6 stepped spectator seating tiers facing +u (toward the soccer pitch & track!)
        for step in range(6):
            tx = -0.2 + step * .95
            tz = 3.6 - step * .56
            m.box('Stone' if step % 2 == 0 else 'Concrete', (tx, 0, tz * .5), (1.05, 36.8, tz))
            if level == 0:
                m.box('Blue' if step % 2 == 0 else 'Clay', (tx + .08, 0, tz + .12), (.55, 35.6, .22))
        # Sweeping cantilevered stadium shade canopy over the rostrum
        m.box('Cloud', (.4, 0, 7.6), (11.5, 38.4, .45), .08)
        m.box('Brick', (5.8, 0, 7.55), (1.1, 38.6, .72), .06)
        for sy in (-16.5, -8.5, 0, 8.5, 16.5):
            m.pipe('Steel', [(-4.8, sy, 4.5), (-4.8, sy, 7.6), (4.6, sy, 7.5)], .22, 8)
        m.at()
        place(b['id'] + f'_L{level}', m, c)

def build_standard_building(b):
    """Builds verified teaching/dorm buildings (3 LODs) & aerial-traced TBD buildings."""
    c, pts = poly_center_and_local(b['footprint'])
    h = b['height']
    btype = b['type']
    bid = b['id']
    verified = b['verified']
    hero = bid in ('JD1_BUILDING_KEJI', 'JD1_BUILDING_HONGDAO', 'JD1_BUILDING_HONGWEN', 'JD1_BUILDING_DORM_ABC')
    has_solar = bid in ('JD1_BUILDING_DORM_ABC', 'JD1_BUILDING_TBD_06', 'JD1_BUILDING_TBD_08', 'JD1_BUILDING_TBD_11')
    levels = (0, 1, 2) if hero else (0, 1)

    wall_col = 'Pearl' if hero else ('Wall' if btype in ('teaching', 'admin') else 'Stone' if btype in ('dorm', 'canteen') else 'Concrete')
    for level in levels:
        m = Mesh()
        mass(m, pts, 0, h, wall_col)
        for p, q in zip(pts, pts[1:] + pts[:1]):
            dx, dy = q[0] - p[0], q[1] - p[1]
            w = math.hypot(dx, dy)
            m.at(((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 0), math.atan2(dy, dx))
            if hero:
                if btype == 'dorm':
                    facade_dorm(m, w, h, level)
                else:
                    accent = 'Blue' if bid == 'JD1_BUILDING_KEJI' else 'Brick'
                    facade_teaching(m, w, h, level, accent=accent, corridor=True)
            else:
                # Restrained architectural cornice + clean banded windows for aerial-traced TBD blocks
                m.box('Cloud', (0, -.12, h - .12), (w + .18, .38, .28))
                if level == 0 and w >= 8.0:
                    floors = max(2, round(h / 3.6))
                    span = h / floors
                    for f in range(floors):
                        m.box('Glass' if btype != 'other' else 'Slate',
                              (0, -.04, f * span + span * .56), (w * .84, .10, span * .38))
        m.at()
        if has_solar and level == 0:
            add_rooftop_solar(m, pts, h)
        # Signature rooftop parapet badge on 科技楼 / 弘道楼 / 弘文楼
        if hero and level < 2:
            m.box('Cloud', (0, 0, h + .75), (8.0, 4.0, 1.5), .08)
            m.box('Brick' if btype != 'lab' else 'Blue', (0, 0, h + 1.6), (8.6, 4.6, .35), .06)
        place(bid + f'_L{level}', m, c)

# Build all 20 campus buildings!
for b in data['buildings']:
    bid = b['id']
    if bid == 'JD1_BUILDING_AUDITORIUM':
        build_auditorium(b)
    elif bid == 'JD1_BUILDING_TBD_01':
        build_curved_central(b)
    elif bid == 'JD1_BUILDING_SIYUAN':
        build_siyuan(b)
    elif bid == 'JD1_BUILDING_TBD_13':
        build_grandstand(b)
    else:
        build_standard_building(b)

# ----------------- CAMPUS GATES -----------------
def build_gates():
    for g in data['gates']:
        m = Mesh()
        if g['id'] == 'JD1_GATE_SOUTH':
            # Grand modern Chaoshan high-school main entrance spanning 26m (front faces -Y)
            # Twin monumental central piers (clear vehicle/runner opening: 13.0 m wide!)
            for s in (-1, 1):
                # Main monument pylon
                px = s * 7.2
                m.box('Stone', (px, 0, .40), (2.4, 2.8, .80), .06)
                m.box('Brick', (px, 0, 4.4), (1.95, 2.2, 7.4), .08)
                m.box('Pearl', (px, -.95, 4.4), (1.35, .42, 6.6), .04)
                m.box('Cloud', (px, 0, 8.35), (2.6, 2.9, .45), .06)
                # Flanking pedestrian arch pier
                ox = s * 12.6
                m.box('Stone', (ox, 0, .35), (1.8, 2.2, .70), .05)
                m.box('Brick', (ox, 0, 3.2), (1.45, 1.8, 5.4), .06)
                m.box('Cloud', (ox, 0, 6.05), (1.9, 2.3, .36), .05)
                # Side wing canopy & louver beams
                m.box('Wall', (s * 9.9, 0, 5.45), (4.6, 2.1, .55), .05)
                m.box('Clay', (s * 9.9, 0, 5.90), (5.0, 2.5, .36), .05)
                # Glazed campus guardhouse tucked neatly inside the campus wing
                m.box('Wall', (s * 9.9, -.8, .55), (2.8, 2.6, 1.1), .05)
                m.box('Glass', (s * 9.9, -.8, 1.95), (2.6, 2.4, 1.7), .04)
                m.box('Cloud', (s * 9.9, -.8, 2.95), (3.1, 2.9, .32), .05)
                # Flanking welcome flower boxes facing south avenue (+Y outward)
                m.box('Stone', (s * 14.8, 1.1, .45), (3.2, 1.5, .90), .05)
                for j in range(3):
                    m.bulb('Fern', (s * (13.8 + j * .95), 1.1, 1.1), (.52, .52, .52), 8, 5)
            # Sweeping double-tier central gate lintel & golden crest on BOTH outer (+Y) and inner (-Y) faces!
            m.box('Wall', (0, 0, 7.15), (16.4, 2.3, 1.55), .08)
            for face_sign in (-1, 1):
                m.box('Brick', (0, face_sign * 1.16, 7.15), (12.8, .22, 1.05), .04)
                m.star((0, face_sign * 1.36, 7.15), .48, .16, 'Gold')
                for s in (-1, 1):
                    for j in range(3):
                        m.box('Gold', (s * 3.1, face_sign * 1.32, 7.15 + (j - 1) * .20), (3.4 - abs(j - 1) * .5, .06, .06))
            # Sculptural overhanging Lingnan-modern pitched gate roof
            m.box('Cloud', (0, 0, 8.20), (18.6, 3.8, .42), .06)
            m.box('Clay', (0, 0, 8.70), (17.2, 3.2, .65), .08)
            m.box('Brick', (0, 0, 9.25), (13.4, 2.0, .55), .08)
            m.box('Gold', (0, 0, 9.65), (11.6, .42, .24), .04)
        else:
            # West secondary gate (restrained silhouette since facade unverified)
            hw = g['width'] * .5
            for s in (-1, 1):
                m.box('Stone', (s * hw, 0, 2.4), (1.1, 1.3, 4.8), .08)
                m.box('Cloud', (s * hw, 0, 4.95), (1.45, 1.65, .32), .05)
            m.box('Wall', (hw + 2.1, .6, 1.45), (2.8, 2.5, 2.9), .06)
            m.box('Glass', (hw + 2.1, -.66, 1.8), (1.8, .12, 1.2))
            m.box('Cloud', (hw + 2.1, .6, 3.05), (3.3, 3.0, .30), .05)
        place(g['id'], m, g['position'])
        library[-1].rotation_euler.z = radians(180 - g['facingDeg'])

build_gates()

# ----------------- SPORTS & PLAZA LANDMARKS -----------------
def build_landmarks():
    # 1. Central Ceremonial Flagpole (JD1_LM_FLAGPOLE)
    m = Mesh()
    m.box('Concrete', (0, 0, .18), (6.4, 6.4, .36), .06)
    m.box('Stone', (0, 0, .56), (4.8, 4.8, .42), .06)
    m.box('Pearl', (0, 0, .98), (3.2, 3.2, .44), .06)
    m.loft('Chrome', [(1.15, .18, .18), (1.6, .14, .14), (13.5, .07, .07)], 12)
    m.bulb('Gold', (0, 0, 13.68), (.22, .22, .22), 10, 8)
    # Fluttering crimson flag banner
    m.box('Cherry', (1.45, 0, 12.25), (2.75, .08, 1.80), .02)
    m.star((.62, -.08, 12.62), .26, .06, 'Star')
    m.star((.62, .08, 12.62), .26, .06, 'Star')
    place('JD1_LM_FLAGPOLE', m, (0, 0))

    # 2. Outdoor Basketball Hoop (JD1_LM_HOOP)
    m = Mesh()
    m.box('Blue', (0, .85, .32), (.92, 1.45, .64), .06)
    m.pipe('Blue', [(0, .45, .55), (0, .45, 3.25), (0, -.75, 3.25)], .10, 8)
    m.box('Pearl', (0, -.85, 3.35), (1.82, .10, 1.08), .03)
    m.box('Sky', (0, -.90, 3.35), (1.64, .06, .92), .02)
    m.box('Orange', (0, -.94, 3.12), (.62, .04, .46), .01)
    # Hoop ring + white net cone
    pts = [(.24 * cos(i * 2 * pi / 16), -1.18 + .24 * sin(i * 2 * pi / 16), 3.05) for i in range(16)]
    m.pipe('Orange', pts, .024, 6, True)
    m.loft('Pearl', [(2.62, .13, .13, 0, -1.18), (3.04, .23, .23, 0, -1.18)], 12)
    place('JD1_LM_HOOP', m, (0, 0))

    # 3. Standard Soccer Goal (JD1_LM_SOCCER_GOAL)
    m = Mesh()
    m.pipe('Pearl', [(-3.66, 0, 0), (-3.66, 0, 2.44), (3.66, 0, 2.44), (3.66, 0, 0)], .085, 8)
    for s in (-1, 1):
        m.pipe('Chrome', [(s * 3.66, 0, 2.44), (s * 3.66, 1.45, 2.15), (s * 3.66, 1.85, 0), (s * 3.66, 0, 0)], .045, 6)
    m.pipe('Chrome', [(-3.66, 1.45, 2.15), (3.66, 1.45, 2.15)], .042, 6)
    m.pipe('Chrome', [(-3.66, 1.85, 0.05), (3.66, 1.85, 0.05)], .042, 6)
    for i in range(-5, 6):
        x = i * .68
        m.pipe('Cloud', [(x, 0, 2.44), (x, 1.45, 2.15), (x, 1.85, .05)], .018, 4)
    place('JD1_LM_SOCCER_GOAL', m, (0, 0))

build_landmarks()

# Save editable .blend source in ArtSource/JiedongNo1.blend
save('JiedongNo1')

# Zero local origins and export FBX to Assets/_Toto/Art/Environment/JiedongNo1/JiedongNo1.fbx
for o in library:
    o.rotation_euler.z = 0
    o.location = (0, 0, 0)

bpy.ops.object.select_all(action='DESELECT')
for o in library:
    o.select_set(True)
    if o.type == 'MESH':
        o.data.materials.clear()
        o.data.materials.append(material('Pearl'))
bpy.context.view_layer.objects.active = library[0]
fbx_path = FBX_DIR / 'JiedongNo1.fbx'
bpy.ops.export_scene.fbx(
    filepath=str(fbx_path),
    use_selection=True,
    axis_forward='-Z',
    axis_up='Y',
    apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=True,
    add_leaf_bones=False,
    bake_anim=False,
    use_mesh_modifiers=False,
)
print(f"Exported {len(library)} JiedongNo1 meshes -> {fbx_path}")
