"""
Build modern Lingnan garden-campus 3D architecture (LOD0/L1/L2) in Blender 4.5.9 LTS for:
  ZhongkaiBaiyunCampus — 仲恺农业工程学院白云校区
  Outputs:
    - ArtSource/ZhongkaiBaiyun.blend
    - Assets/_Toto/Art/Environment/ZhongkaiBaiyun/ZhongkaiBaiyun.fbx

Visual identity (strictly distinct from Haizhu's historic red-brick campus):
  - Modern Lingnan ecological university garden-campus palette:
      Crisp Pearl/Cloud cream facades + JadeStone emerald-jade horizontal louvers/trim
      + warm Clay terracotta accents + Sky/Glass recessed ribbon curtain windows
      + vaulted modern Gymnasium roof, stepped Library skylight crown, rooftop pergolas & AC units,
      + grand sweeping ceremonial Main Gate (BY_GATE_MAIN, 广从八路1188号) & East Gate 1 (BY_GATE_EAST1, 广新路388号).
"""
from pathlib import Path
import sys
import json
import math

sys.path.insert(0, str(Path(__file__).parent))
import bpy
from studio import *

BLENDER_ROOT = ROOT
CAMPUS_JSON = BLENDER_ROOT / 'Assets/_Toto/Maps/ZhongkaiBaiyun/Definitions/baiyun_campus.json'
FBX_OUT = BLENDER_ROOT / 'Assets/_Toto/Art/Environment/ZhongkaiBaiyun/ZhongkaiBaiyun.fbx'


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    global scene, mats
    scene = bpy.context.scene
    scene.render.fps = 30
    mats.clear()
    import studio
    studio.scene = scene
    studio.mats.clear()


def poly_area_2d(pts):
    return sum(a[0] * b[1] - a[1] * b[0] for a, b in zip(pts, pts[1:] + pts[:1])) * 0.5


def is_convex_ccw(pts):
    if len(pts) < 3:
        return False
    n = len(pts)
    for i in range(n):
        a = pts[i]
        b = pts[(i + 1) % n]
        c = pts[(i + 2) % n]
        cross = (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0])
        if cross < -1e-4:
            return False
    return True


def pt_in_poly_2d(p, poly):
    inside = False
    x, y = p
    n = len(poly)
    j = n - 1
    for i in range(n):
        xi, yi = poly[i]
        xj, yj = poly[j]
        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / ((yj - yi) + 1e-12) + xi):
            inside = not inside
        j = i
    return inside


def poly_center_local(poly):
    cx = sum(p[0] for p in poly) / len(poly)
    cy = sum(p[1] for p in poly) / len(poly)
    pts = [(p[0] - cx, p[1] - cy) for p in poly]
    if poly_area_2d(pts) < 0:
        pts.reverse()
    return (cx, cy), pts


def dominant_axis(pts):
    """Find longest edge direction and oriented bbox extents in local 2D."""
    best_len = 0.0
    best_ang = 0.0
    for p, q in zip(pts, pts[1:] + pts[:1]):
        dx, dy = q[0] - p[0], q[1] - p[1]
        l = math.hypot(dx, dy)
        if l > best_len:
            best_len = l
            best_ang = math.atan2(dy, dx)
    ca, sa = math.cos(-best_ang), math.sin(-best_ang)
    us = [p[0] * ca - p[1] * sa for p in pts]
    vs = [p[0] * sa + p[1] * ca for p in pts]
    u_min, u_max = min(us), max(us)
    v_min, v_max = min(vs), max(vs)
    cu = (u_min + u_max) * 0.5
    cv = (v_min + v_max) * 0.5
    # Transform OBB center back to local XY
    ca2, sa2 = math.cos(best_ang), math.sin(best_ang)
    ocx = cu * ca2 - cv * sa2
    ocy = cu * sa2 + cv * ca2
    return best_ang, (u_max - u_min), (v_max - v_min), (ocx, ocy)


def extrude_mass(m, poly, bottom, top, wall):
    rings = [[m.vert((x, y, z)) for x, y in poly] for z in (bottom, top)]
    m.skin(wall, rings, False)


def pitched_lingnan_roof(m, pts, h, rise, roof_col, trim_col='Cloud'):
    """Safe modern Lingnan stepped/pitched hipped roof for convex footprints."""
    inner = [(x * 0.58, y * 0.58) for x, y in pts]
    r0 = [m.vert((x * 1.045, y * 1.045, h + 0.08)) for x, y in pts]
    r1 = [m.vert((x * 0.86, y * 0.86, h + rise * 0.58)) for x, y in pts]
    r2 = [m.vert((x, y, h + rise)) for x, y in inner]
    m.skin(roof_col, [r0, r1, r2], False)
    # Crisp white eaves fascia band
    e0 = [m.vert((x * 1.048, y * 1.048, h - 0.14)) for x, y in pts]
    e1 = [m.vert((x * 1.048, y * 1.048, h + 0.12)) for x, y in pts]
    m.skin(trim_col, [e0, e1], False, cap=False)


def vaulted_stadium_roof(m, pts, h, level):
    """Sculpted modern double-arch curved roof for Baiyun Phase-2 Gymnasium (BY_BLDG_GYM)."""
    ang, span_u, span_v, (ocx, ocy) = dominant_axis(pts)
    m.at((ocx, ocy, h), ang)
    # Perimeter emerald-jade & cloud clerestory ring
    m.box('Cloud', (0, 0, 0.55), (span_u * 0.94, span_v * 0.92, 1.1), 0.08)
    m.box('Sky', (0, 0, 1.85), (span_u * 0.88, span_v * 0.86, 1.7), 0.05)
    m.box('JadeStone', (0, 0, 2.85), (span_u * 0.95, span_v * 0.93, 0.42), 0.08)

    # Curved segmented shell arch spanning along span_v (sweeping modern stadium vault)
    segs = 10 if level == 0 else (6 if level == 1 else 4)
    rise = 9.5
    half_u = span_u * 0.47
    half_v = span_v * 0.46
    rows = []
    for k in range(segs + 1):
        t = k / segs
        s = (t - 0.5) * 2.0  # -1..+1
        vy = s * half_v
        vz = 3.0 + rise * max(0.0, 1.0 - s * s * 0.92)
        rows.append([
            m.vert((-half_u, vy, vz)),
            m.vert((half_u, vy, vz)),
            m.vert((half_u, vy, vz - 0.85)),
            m.vert((-half_u, vy, vz - 0.85)),
        ])
    m.skin('Pearl', rows, True, cap=True)

    # Skylight spine + structural chrome ribs on LOD0/L1
    if level < 2:
        m.box('Sky', (0, 0, 3.0 + rise + 0.35), (span_u * 0.68, span_v * 0.16, 0.85), 0.08)
        m.box('JadeStone', (0, 0, 3.0 + rise + 0.90), (span_u * 0.72, span_v * 0.20, 0.30), 0.06)
        rib_cnt = 7 if level == 0 else 4
        for i in range(rib_cnt):
            rx = -half_u * 0.84 + i * (half_u * 1.68 / max(1, rib_cnt - 1))
            pts_arc = []
            for k in range(segs + 1):
                t = k / segs
                s = (t - 0.5) * 2.0
                vy = s * (half_v * 1.01)
                vz = 3.25 + rise * max(0.0, 1.0 - s * s * 0.92)
                pts_arc.append((rx, vy, vz))
            m.pipe('Chrome', pts_arc, 0.45, 6)
    m.at()


def detail_modern_lingnan_facade(
    m, w, h, level,
    accent='JadeStone',
    sub_accent='Clay',
    wall_trim='Cloud',
    window_col='Sky',
    balconies=False,
    louvers=False,
    ribbon_curtain=False,
):
    """Fresh modern Lingnan university facade: clean horizontal sun-shades, recessed ribbon glass, jade/terracotta accents."""
    floors = max(2, min(16, round(h / 3.55)))
    span = h / floors
    bays = max(1, round(w / 4.4))
    pitch = w / bays

    # Modern overhanging Lingnan cornice + emerald/terracotta parapet
    m.box(wall_trim, (0, -0.18, h - 0.10), (w + 0.28, 0.56, 0.34))
    m.box(accent, (0, -0.08, h + 0.28), (w + 0.14, 0.34, 0.48))
    if level >= 2 or w < 3.6:
        return

    # Ground-floor stone plinth for crisp architectural grounding
    m.box('Stone', (0, -0.08, 0.55), (w + 0.12, 0.24, 1.10))

    if level == 1:
        # Clean LOD1 horizontal ribbon bands
        step = 2 if floors > 8 else 1
        for f in range(0, floors, step):
            z = f * span
            if w >= 8.0:
                m.box(window_col, (0, -0.06, z + span * 0.56), (w * 0.86, 0.12, span * 0.44))
        return

    # LOD0 rich detail (auto-grouped ribbon windows on long/tall facades to keep mesh super fast & crisp!)
    grouped = (bays > 10) or (floors > 8)
    for f in range(floors):
        z = f * span
        # Horizontal floor sunshade slab (distinctive modern Lingnan shading overhang!)
        m.box(wall_trim, (0, -0.24, z + 0.12), (w + 0.12, 0.54, 0.18))
        if grouped:
            # Recessed ribbon glazing
            m.box(window_col if (f % 3 != 0) else 'Glass', (0, -0.09, z + span * 0.56), (w * 0.88, 0.12, span * 0.48))
            if balconies and f > 0:
                m.box('Pearl', (0, -0.40, z + 0.56), (w * 0.88, 0.14, 0.92))
                m.box(sub_accent, (0, -0.44, z + 1.04), (w * 0.88, 0.10, 0.12))
        else:
            for i in range(bays):
                x = -w * 0.5 + (i + 0.5) * pitch
                bw = pitch * 0.72
                # Accent vertical fin at corners or rhythmic intervals
                if i == 0 or i == bays - 1:
                    m.box(accent if w > 12.0 else wall_trim, (x - pitch * 0.48, -0.20, z + span * 0.5), (0.28, 0.46, span))
                elif louvers and i % 2 == 0:
                    m.box(sub_accent, (x - pitch * 0.48, -0.22, z + span * 0.5), (0.18, 0.44, span))
                # Recessed window frame & pane
                m.box('Stone', (x, -0.06, z + span * 0.56), (bw + 0.16, 0.16, span * 0.54))
                wcol = 'Ice' if (ribbon_curtain and (i + f) % 4 == 0) else (window_col if (i + f * 3) % 5 else 'Glass')
                m.box(wcol, (x, -0.14, z + span * 0.56), (bw, 0.09, span * 0.46))
                if balconies and f > 0 and w >= 9.0:
                    m.box('Pearl', (x, -0.38, z + 0.54), (bw + 0.14, 0.14, 0.88))
                    m.box(sub_accent, (x, -0.42, z + 1.00), (bw + 0.14, 0.09, 0.10))

    # Full-height vertical architectural fins on grouped facades
    if grouped and w >= 12.0:
        fin_step = max(2, bays // 6)
        for k in range(0, bays + 1, fin_step):
            px = -w * 0.5 + k * pitch
            col = accent if k in (0, bays) else (sub_accent if louvers else wall_trim)
            m.box(col, (px, -0.22, h * 0.5), (0.34, 0.52, h))


def add_rooftop_furniture(m, pts, h, btype, bid, level):
    """Add crisp rooftop pergolas, skylight crowns, solar rows, and AC/mechanical penthouses strictly inside the polygon!"""
    if level >= 2:
        return
    ang, span_u, span_v, (ocx, ocy) = dominant_axis(pts)
    ca, sa = math.cos(ang), math.sin(ang)

    def to_xy(u, v):
        return (ocx + u * ca - v * sa, ocy + u * sa + v * ca)

    def safe_inside(u, v, margin_u=2.5, margin_v=2.5):
        for du in (-margin_u, 0.0, margin_u):
            for dv in (-margin_v, 0.0, margin_v):
                if not pt_in_poly_2d(to_xy(u + du, v + dv), pts):
                    return False
        return True

    m.at((ocx, ocy, h), ang)

    def find_solid_spot(mu, mv, pref=(0.0, 0.0)):
        if safe_inside(pref[0], pref[1], mu, mv):
            return pref
        best = None
        best_d = 1e9
        for iu in range(-4, 5):
            for iv in range(-4, 5):
                u = iu * (span_u * 0.10)
                v = iv * (span_v * 0.10)
                if safe_inside(u, v, mu, mv):
                    d = math.hypot(u - pref[0], v - pref[1])
                    if d < best_d:
                        best_d = d
                        best = (u, v)
        return best

    if bid == 'BY_BLDG_LIBRARY':
        # Iconic stepped double-tier skylight pavilion crown on Baiyun Library!
        spot = find_solid_spot(8.0, 6.0)
        if spot:
            su, sv = spot
            m.box('Pearl', (su, sv, 1.4), (20.0, 14.0, 2.8), 0.10)
            m.box('Sky', (su, sv, 3.0), (18.4, 12.4, 1.5), 0.06)
            m.box('JadeStone', (su, sv, 4.10), (22.4, 16.4, 0.62), 0.08)
            if level == 0:
                m.box('Cloud', (su, sv, 4.75), (14.0, 9.6, 0.72), 0.06)
                m.box('Clay', (su, sv, 5.25), (11.0, 7.2, 0.42), 0.06)
                m.box('Gold', (su, sv, 5.62), (8.6, 0.52, 0.30), 0.04)
        if level == 0:
            # Flanking rooftop garden pergolas on wings
            for side in (-1, 1):
                ps = find_solid_spot(4.2, 3.6, pref=(side * span_u * 0.30, 0.0))
                if ps and (not spot or math.hypot(ps[0] - spot[0], ps[1] - spot[1]) > 14.0):
                    pu, pv = ps
                    for cx_p in (-3.6, 3.6):
                        for cy_p in (-2.8, 2.8):
                            m.box('Cloud', (pu + cx_p, pv + cy_p, 1.5), (0.36, 0.36, 3.0))
                    for k in range(-3, 4):
                        m.box('Clay', (pu + k * 1.25, pv, 3.12), (0.28, 6.8, 0.26))
    elif bid == 'BY_BLDG_ADMIN':
        # Dignified modern Lingnan executive roof pavilion + pergola
        spot = find_solid_spot(5.0, 3.5)
        if spot:
            su, sv = spot
            m.box('Pearl', (su, sv, 1.30), (13.0, 7.6, 2.6), 0.08)
            m.box('Sky', (su, sv, 1.50), (11.6, 7.8, 1.35), 0.04)
            m.box('JadeStone', (su, sv, 2.95), (15.6, 9.8, 0.58), 0.08)
            m.box('Clay', (su, sv, 3.48), (12.2, 6.8, 0.48), 0.06)
    elif bid == 'BY_BLDG_STUDENT_CENTER':
        # Stepped cultural atrium skylight + terracotta pergola
        spot = find_solid_spot(5.0, 3.2)
        if spot:
            su, sv = spot
            m.box('Pearl', (su, sv, 1.15), (13.0, 6.6, 2.3), 0.08)
            m.box('Sky', (su, sv, 2.55), (11.4, 5.2, 1.25), 0.06)
            m.box('Clay', (su, sv, 3.40), (14.8, 8.0, 0.50), 0.06)
    elif btype == 'dorm' and level == 0:
        # Clean rooftop solar heater banks + mechanical penthouse where safely inside footprint
        cnt = max(2, min(5, int((span_u - 6.0) / 10.0)))
        for i in range(cnt):
            u = -span_u * 0.34 + (i + 0.5) * (span_u * 0.68 / cnt)
            if safe_inside(u, 0, 2.2, 1.6):
                m.box('Steel', (u, 0, 0.38), (4.2, 2.0, 0.12))
                m.box('Sky', (u, -0.20, 0.78), (4.0, 1.8, 0.14))
                m.pipe('Chrome', [(u - 1.9, 0.65, 1.08), (u + 1.9, 0.65, 1.08)], 0.28, 8)
    elif btype in ('teaching', 'lab') and level == 0:
        # Modern mechanical/AC chiller enclosures & Lingnan shade pergolas scanned across solid roof wings
        placed_pts = []
        for u_frac in (-0.34, -0.17, 0.0, 0.17, 0.34):
            for v_frac in (-0.34, -0.17, 0.0, 0.17, 0.34):
                if len(placed_pts) >= 4:
                    break
                u = u_frac * span_u
                v = v_frac * span_v
                if any(math.hypot(u - pu, v - pv) < 10.0 for pu, pv in placed_pts):
                    continue
                if safe_inside(u, v, 3.0, 2.4):
                    if len(placed_pts) in (0, 2):
                        # Lingnan shade pergola frame
                        for cx_p in (-2.5, 2.5):
                            for cy_p in (-1.7, 1.7):
                                m.box('Cloud', (u + cx_p, v + cy_p, 1.25), (0.28, 0.28, 2.5))
                        for k in (-2, -1, 0, 1, 2):
                            m.box('JadeStone', (u + k * 1.15, v, 2.6), (0.24, 4.2, 0.24))
                    else:
                        # Clean rooftop AC / elevator machine room
                        m.box('Stone', (u, v, 0.85), (4.6, 3.2, 1.7), 0.05)
                        m.box('Clay', (u, v, 1.80), (5.0, 3.6, 0.26), 0.04)
                        m.box('Chrome', (u + 1.2, v, 2.02), (0.9, 0.9, 0.36), 0.04)
                        m.box('Chrome', (u - 1.2, v, 2.02), (0.9, 0.9, 0.36), 0.04)
                    placed_pts.append((u, v))
    m.at()


def build_baiyun_main_gate(width):
    """Grand Modern Lingnan Ceremonial Main Gate for Zhongkai Baiyun Campus (BY_GATE_MAIN, 广从八路1188号).
    Symmetrical front (-Y) and back (+Y) plaques & Lingnan eaves so both approaches shine!"""
    m = Mesh()
    hw = max(13.5, width * 0.44)  # ~15.8m half-span -> ~31.6m wide sweeping gateway!

    # Twin monumental inner ceremonial piers (straddling the twin vehicular boulevard)
    for s in (-1, 1):
        px = s * (hw * 0.56)
        m.box('Stone', (px, 0, 0.55), (3.4, 3.8, 1.10), 0.08)
        m.box('Pearl', (px, 0, 5.20), (2.7, 3.0, 8.60), 0.10)
        m.box('JadeStone', (px, 0, 5.20), (1.75, 3.26, 7.60), 0.06)
        m.box('Gold', (px, 0, 5.20), (0.28, 3.38, 7.20), 0.03)
        m.box('Cloud', (px, 0, 9.80), (3.5, 3.8, 0.56), 0.08)

        # Flanking outer pedestrian portal piers
        ox = s * (hw * 1.06)
        m.box('Stone', (ox, 0, 0.45), (2.4, 2.8, 0.90), 0.06)
        m.box('Pearl', (ox, 0, 3.85), (1.95, 2.35, 6.20), 0.08)
        m.box('Clay', (ox, 0, 3.85), (1.20, 2.52, 5.20), 0.05)
        m.box('Cloud', (ox, 0, 7.15), (2.6, 2.9, 0.45), 0.06)

        # Side modern Lingnan wing lintels & glass security pavilions
        mx = s * (hw * 0.81)
        m.box('Pearl', (mx, 0, 6.45), (hw * 0.52, 2.45, 1.05), 0.06)
        m.box('JadeStone', (mx, 0, 7.22), (hw * 0.58, 3.25, 0.52), 0.06)
        # Guardhouse tucked cleanly in side bay
        m.box('Stone', (mx, -0.65, 0.55), (3.2, 2.9, 1.10), 0.05)
        m.box('Sky', (mx, -0.65, 2.15), (3.0, 2.7, 2.10), 0.04)
        m.box('JadeStone', (mx, -0.65, 3.40), (3.6, 3.3, 0.42), 0.06)

    # Central monumental spanning beam + symmetrical front/back calligraphy plaque & golden star crest
    m.box('Pearl', (0, 0, 8.20), (hw * 1.38, 2.85, 2.05), 0.10)
    for fs in (-1, 1):
        m.box('JadeStone', (0, fs * 1.48, 8.20), (hw * 1.08, 0.24, 1.32), 0.05)
        m.box('Gold', (0, fs * 1.62, 8.88), (hw * 1.04, 0.08, 0.10))
        m.box('Gold', (0, fs * 1.62, 7.52), (hw * 1.04, 0.08, 0.10))
        m.star((0, fs * 1.72, 8.20), 0.62, 0.18, 'Gold')
        for s in (-1, 1):
            for j in (-1, 0, 1):
                m.box('BrightGold', (s * (hw * 0.30), fs * 1.68, 8.20 + j * 0.26), (hw * 0.28, 0.07, 0.08))

    # Sweeping double-tiered modern Lingnan ceremonial roof crown (Pearl + Terracotta Clay + Emerald Jade + Gold ridge!)
    m.box('Cloud', (0, 0, 9.65), (hw * 1.64, 4.80, 0.56), 0.08)
    m.box('Clay', (0, 0, 10.35), (hw * 1.48, 3.85, 0.85), 0.10)
    m.box('JadeStone', (0, 0, 11.12), (hw * 1.18, 2.70, 0.68), 0.08)
    m.box('Gold', (0, 0, 11.68), (hw * 0.96, 0.48, 0.30), 0.05)
    # Ceremonial upturned Lingnan corner wingtips (joined seamlessly into main terracotta cornice)
    for s in (-1, 1):
        m.box('Clay', (s * (hw * 0.77), 0, 10.52), (2.4, 4.1, 0.48), 0.06)
        m.box('Gold', (s * (hw * 0.83), 0, 10.90), (0.95, 0.65, 0.34), 0.04)
    return m


def build_baiyun_east_gate(width, secondary=False):
    """Modern Lingnan East Gate 1 (BY_GATE_EAST1, 广新路388号侧) & secondary east access gate."""
    m = Mesh()
    hw = max(6.8, width * 0.44)
    if not secondary:
        for s in (-1, 1):
            px = s * (hw * 0.72)
            m.box('Stone', (px, 0, 0.45), (2.4, 2.8, 0.90), 0.06)
            m.box('Pearl', (px, 0, 4.10), (1.95, 2.30, 6.60), 0.08)
            m.box('JadeStone', (px, 0, 4.10), (1.25, 2.48, 5.80), 0.05)
            m.box('Cloud', (px, 0, 7.60), (2.6, 3.0, 0.42), 0.06)
            # Side wing + guardhouse on positive side
            if s == 1:
                gx = hw * 1.16
                m.box('Stone', (gx, -0.5, 0.50), (2.8, 2.5, 1.00), 0.05)
                m.box('Sky', (gx, -0.5, 1.95), (2.6, 2.3, 1.90), 0.04)
                m.box('JadeStone', (gx, -0.5, 3.05), (3.2, 2.9, 0.36), 0.05)
        m.box('Pearl', (0, 0, 6.70), (hw * 1.66, 2.25, 1.55), 0.08)
        for fs in (-1, 1):
            m.box('JadeStone', (0, fs * 1.18, 6.70), (hw * 1.24, 0.20, 1.00), 0.04)
            m.star((0, fs * 1.35, 6.70), 0.46, 0.14, 'Gold')
            for s in (-1, 1):
                m.box('BrightGold', (s * (hw * 0.34), fs * 1.32, 6.70), (hw * 0.28, 0.06, 0.10))
        m.box('Cloud', (0, 0, 7.80), (hw * 1.92, 3.85, 0.46), 0.06)
        m.box('Clay', (0, 0, 8.38), (hw * 1.64, 2.95, 0.62), 0.08)
        m.box('Gold', (0, 0, 8.85), (hw * 1.15, 0.40, 0.24), 0.04)
    else:
        for s in (-1, 1):
            m.box('Stone', (s * hw, 0, 0.40), (1.6, 1.8, 0.80), 0.06)
            m.box('Pearl', (s * hw, 0, 2.80), (1.25, 1.45, 4.20), 0.06)
            m.box('JadeStone', (s * hw, 0, 5.10), (1.65, 1.85, 0.42), 0.05)
        m.box('Pearl', (hw + 2.1, -0.45, 1.45), (2.8, 2.4, 2.9), 0.06)
        m.box('Sky', (hw + 2.1, 0.78, 1.80), (1.9, 0.12, 1.25))
        m.box('JadeStone', (hw + 2.1, -0.45, 3.05), (3.3, 2.9, 0.32), 0.05)
    return m


def build_flagpole_mesh():
    m = Mesh()
    m.box('Concrete', (0, 0, 0.20), (6.8, 6.8, 0.40), 0.06)
    m.box('Stone', (0, 0, 0.60), (5.0, 5.0, 0.44), 0.06)
    m.box('Pearl', (0, 0, 1.04), (3.4, 3.4, 0.46), 0.06)
    m.box('JadeStone', (0, 0, 1.34), (2.7, 2.7, 0.18), 0.04)
    m.loft('Chrome', [(1.35, 0.19, 0.19), (1.8, 0.15, 0.15), (14.6, 0.075, 0.075)], 12)
    m.bulb('Gold', (0, 0, 14.80), (0.24, 0.24, 0.24), 10, 8)
    m.box('Cherry', (1.55, 0, 13.30), (2.90, 0.08, 1.90), 0.02)
    m.star((0.68, -0.08, 13.70), 0.28, 0.06, 'Star')
    m.star((0.68, 0.08, 13.70), 0.28, 0.06, 'Star')
    return m


def build_motto_stone():
    """Modern Lingnan campus entrance motto monument (BY_LM_STONE)."""
    m = Mesh()
    m.box('Stone', (0, 0, 0.28), (7.6, 3.4, 0.56), 0.08)
    m.box('JadeStone', (0, 0, 0.64), (6.8, 2.7, 0.22), 0.05)
    m.box('Pearl', (0, 0, 2.30), (5.8, 1.25, 3.15), 0.12)
    m.box('Clay', (0, 0, 4.02), (6.2, 1.65, 0.36), 0.06)
    for fs in (-1, 1):
        m.box('JadeStone', (0, fs * 0.66, 2.30), (4.8, 0.12, 2.30), 0.04)
        m.star((0, fs * 0.78, 2.85), 0.40, 0.10, 'Gold')
        for j in range(3):
            m.box('BrightGold', (0, fs * 0.76, 2.02 - j * 0.30), (3.4 - j * 0.40, 0.06, 0.09))
    return m


def build_baiyun_kit():
    reset_scene()
    data = json.loads(CAMPUS_JSON.read_text(encoding='utf8'))
    library = []

    def add_ob(name, m, center):
        ob = m.finish(name, atlas=True)
        ob.location = (*center, 0)
        library.append(ob)

    # 1. Buildings (every building ID in baiyun_campus.json!)
    for b in data['buildings']:
        bid = b['id']
        btype = b['type']
        h = float(b['height'])
        c, pts = poly_center_local(b['footprint'])
        area = abs(poly_area_2d(pts))
        convex = is_convex_ccw(pts) and len(pts) <= 8

        # Multi-tier LOD0/L1/L2 on all major/verified/large buildings; LOD0/L1 on secondary buildings
        hero = b.get('verified') or btype in ('admin', 'library', 'sports', 'canteen') or area >= 1200.0
        levels = (0, 1, 2) if hero else (0, 1)

        # Fresh modern Lingnan garden-campus palette per architectural role
        if btype == 'admin':
            wall, accent, sub_accent, win = 'Pearl', 'JadeStone', 'Clay', 'Sky'
        elif btype == 'library':
            wall, accent, sub_accent, win = 'Pearl', 'JadeStone', 'Sky', 'Sky'
        elif btype == 'sports':
            wall, accent, sub_accent, win = 'Cloud', 'JadeStone', 'Clay', 'Sky'
        elif btype == 'canteen':
            wall, accent, sub_accent, win = 'Pearl', 'Clay', 'JadeStone', 'Sky'
        elif btype == 'dorm':
            wall, accent, sub_accent, win = 'Wall', 'Clay', 'JadeStone', 'Glass'
        elif btype == 'lab':
            wall, accent, sub_accent, win = 'Pearl', 'JadeStone', 'Steel', 'Sky'
        elif btype == 'other':
            wall, accent, sub_accent, win = 'Cloud', 'Fern', 'Chrome', 'Ice'
        else:  # teaching
            wall, accent, sub_accent, win = 'Pearl', 'JadeStone', 'Clay', 'Glass'

        for level in levels:
            m = Mesh()
            extrude_mass(m, pts, 0.0, h, wall)

            for p, q in zip(pts, pts[1:] + pts[:1]):
                dx, dy = q[0] - p[0], q[1] - p[1]
                w = math.hypot(dx, dy)
                if w < 1.2:
                    continue
                m.at(((p[0] + q[0]) * 0.5, (p[1] + q[1]) * 0.5, 0.0), math.atan2(dy, dx))
                detail_modern_lingnan_facade(
                    m, w, h, level,
                    accent=accent,
                    sub_accent=sub_accent,
                    wall_trim='Cloud',
                    window_col=win,
                    balconies=(btype == 'dorm'),
                    louvers=(btype in ('teaching', 'lab', 'admin')),
                    ribbon_curtain=(bid in ('BY_BLDG_LIBRARY', 'BY_BLDG_GYM', 'BY_BLDG_STUDENT_CENTER')),
                )
            m.at()

            # Distinct signature roofs!
            if bid == 'BY_BLDG_GYM':
                vaulted_stadium_roof(m, pts, h, level)
            elif bid == 'BY_BLDG_AUDITORIUM':
                # Sculpted auditorium curved skylight crown
                ang, su, sv, (ocx, ocy) = dominant_axis(pts)
                m.at((ocx, ocy, h), ang)
                m.box('Cloud', (0, 0, 0.75), (su * 0.76, sv * 0.72, 1.5), 0.12)
                m.box('Clay', (0, 0, 1.75), (su * 0.82, sv * 0.78, 0.55), 0.08)
                m.box('JadeStone', (0, 0, 2.25), (su * 0.52, sv * 0.48, 0.45), 0.06)
                m.at()
            elif convex and btype in ('canteen', 'other') and level < 2:
                pitched_lingnan_roof(m, pts, h, 2.6 if btype == 'canteen' else 1.8, 'Clay' if btype == 'canteen' else 'Ice')
            elif convex and btype == 'lab' and area > 1200.0 and level < 2:
                pitched_lingnan_roof(m, pts, h, 2.4, 'JadeStone')
            else:
                add_rooftop_furniture(m, pts, h, btype, bid, level)

            add_ob(f'{bid}_L{level}', m, c)

    # 2. Gates (BY_GATE_MAIN, BY_GATE_EAST1, BY_GATE_EAST_SOUTH)
    for g in data['gates']:
        gid = g['id']
        if gid == 'BY_GATE_MAIN':
            gm = build_baiyun_main_gate(g['width'])
        elif gid == 'BY_GATE_EAST1':
            gm = build_baiyun_east_gate(g['width'], secondary=False)
        else:
            gm = build_baiyun_east_gate(g['width'], secondary=True)
        add_ob(gid, gm, g['position'])
        library[-1].rotation_euler.z = radians(180.0 - g['facingDeg'])

    # 3. Landmarks (BY_LM_FLAGPOLE, BY_LM_STONE; soccer goals reuse JD1_LM_SOCCER_GOAL)
    for lm in data['landmarks']:
        lid = lm['id']
        if lid == 'BY_LM_FLAGPOLE':
            add_ob(lid, build_flagpole_mesh(), lm['position'])
        elif lid == 'BY_LM_STONE':
            add_ob(lid, build_motto_stone(), lm['position'])
            library[-1].rotation_euler.z = radians(180.0 - lm['facingDeg'])

    # Save editable .blend source
    blend_path = SRC / 'ZhongkaiBaiyun.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path), compress=True)
    print(f'[ZhongkaiBaiyun] Saved .blend ({len(library)} mesh objects) -> {blend_path.relative_to(BLENDER_ROOT)}')

    # Zero origins & rotations and assign single Swatches atlas material slot for clean FBX export
    for o in library:
        o.rotation_euler.z = 0.0
        o.location = (0.0, 0.0, 0.0)
    bpy.ops.object.select_all(action='DESELECT')
    for o in library:
        o.select_set(True)
        if o.type == 'MESH':
            o.data.materials.clear()
            o.data.materials.append(material('Pearl'))
    bpy.context.view_layer.objects.active = library[0]

    FBX_OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(FBX_OUT),
        use_selection=True,
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True,
        add_leaf_bones=False,
        bake_anim=False,
        use_mesh_modifiers=False,
    )
    print(f'[ZhongkaiBaiyun] Exported {len(library)} meshes ({FBX_OUT.stat().st_size / 1024:.1f} KB) -> {FBX_OUT.relative_to(BLENDER_ROOT)}')


if __name__ == '__main__':
    build_baiyun_kit()
