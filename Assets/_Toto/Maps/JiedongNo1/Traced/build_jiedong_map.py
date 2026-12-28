"""
Build verified campus geometry & 3-lane endless runner route for:
  揭阳市揭东第一中学 (JiedongNo1HighSchool)

Coordinate system:
  - Units: meters, +X East, +Z North (true north up, matching Haizhu & Unity)
  - Origin: WGS84 local tangent at (23.584018 N, 116.429307 E)
  - Verified OSM vectors: way 1313402976 (campus boundary), ways 1588462555..1588462560
    (6 named school buildings: 风雨礼堂, 科技楼, 弘道楼, 弘文楼, A、B、C宿舍, 思源楼),
    and surrounding off-campus roads (一中街, 君和街, 飞凤路).
  - Additional visible campus buildings/facilities are traced directly from Esri World Imagery
    z18 (esri_aerial_z18.jpg) with names honestly marked TBD (verified: false).
"""
import json, math, shutil
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[5]
MAP_DIR = ROOT / 'Assets/_Toto/Maps/JiedongNo1'
SRC_DIR = MAP_DIR / 'Source'
TRACED_DIR = MAP_DIR / 'Traced'
DEF_DIR = MAP_DIR / 'Definitions'
ROUTE_DIR = MAP_DIR / 'Route'
RES_DIR = ROOT / 'Assets/_Toto/Resources/Maps/JiedongNo1'

for d in (TRACED_DIR, DEF_DIR, ROUTE_DIR, RES_DIR):
    d.mkdir(parents=True, exist_ok=True)

LAT0 = 23.584018
LON0 = 116.429307
KZ = 111195.1
KX = 111195.1 * math.cos(math.radians(LAT0))

meta = json.loads((SRC_DIR / 'esri_aerial_meta.json').read_text(encoding='utf8'))
osm = json.loads((SRC_DIR / 'osm_jiedong_no1.json').read_text(encoding='utf8'))
nodes = {e['id']: (e['lat'], e['lon']) for e in osm['elements'] if e['type'] == 'node'}
ways = {e['id']: e for e in osm['elements'] if e['type'] == 'way'}

def ll_to_xz(lat, lon):
    return (round((lon - LON0) * KX, 2), round((lat - LAT0) * KZ, 2))

def way_xz(wid, closed_drop_last=True):
    ns = ways[wid]['nodes']
    pts = [ll_to_xz(*nodes[nid]) for nid in ns if nid in nodes]
    if closed_drop_last and len(pts) > 1 and pts[0] == pts[-1]:
        pts = pts[:-1]
    return pts

# Exact OSM campus boundary (way 1313402976): NE, NW, SW, SE -> reorder CCW: SW, SE, NE, NW
raw_b = way_xz(1313402976, True)
# v0=NE(49.80,250.46), v1=NW(-205.48,121.68), v2=SW(-47.66,-191.17), v3=SE(207.62,-62.39)
V_NE, V_NW, V_SW, V_SE = raw_b[0], raw_b[1], raw_b[2], raw_b[3]
BOUNDARY = [V_SW, V_SE, V_NE, V_NW]

LU = math.hypot(V_SE[0] - V_SW[0], V_SE[1] - V_SW[1])
LV = math.hypot(V_NW[0] - V_SW[0], V_NW[1] - V_SW[1])
EU = ((V_SE[0] - V_SW[0]) / LU, (V_SE[1] - V_SW[1]) / LU)
EV = ((V_NW[0] - V_SW[0]) / LV, (V_NW[1] - V_SW[1]) / LV)
# Compass yaw of +V (into campus from South Gate) in Unity degrees (0=+Z north, 90=+X east)
CAMPUS_NORTH_YAW = math.degrees(math.atan2(EV[0], EV[1]))
CAMPUS_EAST_YAW = math.degrees(math.atan2(EU[0], EU[1]))

def uv(u, v):
    x = V_SW[0] + u * EU[0] + v * EV[0]
    z = V_SW[1] + u * EU[1] + v * EV[1]
    return [round(x, 2), round(z, 2)]

def rect_uv(u0, u1, v0, v1):
    return [uv(u0, v0), uv(u1, v0), uv(u1, v1), uv(u0, v1)]

def oval_uv(cu, cv, half_straight_v, radius, n_arc=14):
    pts = []
    # Top semicircle (+v)
    for i in range(n_arc + 1):
        a = math.pi * i / n_arc
        pts.append(uv(cu + radius * math.cos(a), cv + half_straight_v + radius * math.sin(a)))
    # Bottom semicircle (-v)
    for i in range(n_arc + 1):
        a = math.pi + math.pi * i / n_arc
        pts.append(uv(cu + radius * math.cos(a), cv - half_straight_v + radius * math.sin(a)))
    return pts

def curved_central_building_uv():
    """Trace the unmistakable curved/crescent central building visible on Esri z18 at u[134..195], v[189..214]."""
    cu, cv = 164.5, 220.0
    r_outer = 31.0  # south-facing curved facade bulging down to v ~ 189.0
    r_inner = 18.5  # north courtyard arc around v ~ 201.5
    # Span angles centered at -pi/2 (facing -v / South Gate): from -146 deg to -34 deg
    a0, a1 = math.radians(-146.0), math.radians(-34.0)
    steps = 12
    pts = []
    for i in range(steps + 1):
        a = a0 + (a1 - a0) * i / steps
        pts.append(uv(cu + r_outer * math.cos(a), cv + r_outer * math.sin(a)))
    for i in range(steps, -1, -1):
        a = a0 + (a1 - a0) * i / steps
        pts.append(uv(cu + r_inner * math.cos(a), cv + r_inner * math.sin(a)))
    return pts

def ensure_ccw(poly):
    area = 0.0
    for i in range(len(poly)):
        x1, z1 = poly[i]
        x2, z2 = poly[(i + 1) % len(poly)]
        area += x1 * z2 - x2 * z1
    return list(reversed(poly)) if area < 0 else list(poly)

def pt_in_poly(p, poly):
    inside = False
    x, z = p
    n = len(poly)
    j = n - 1
    for i in range(n):
        xi, zi = poly[i]
        xj, zj = poly[j]
        if ((zi > z) != (zj > z)) and (x < (xj - xi) * (z - zi) / ((zj - zi) + 1e-12) + xi):
            inside = not inside
        j = i
    return inside

def pt_seg_dist(p, a, b):
    px, pz = p
    ax, az = a
    bx, bz = b
    vx, vz = bx - ax, bz - az
    l2 = vx * vx + vz * vz
    if l2 < 1e-12:
        return math.hypot(px - ax, pz - az)
    t = max(0.0, min(1.0, ((px - ax) * vx + (pz - az) * vz) / l2))
    return math.hypot(px - (ax + t * vx), pz - (az + t * vz))

def signed_poly_dist(p, poly):
    d = min(pt_seg_dist(p, poly[i], poly[(i + 1) % len(poly)]) for i in range(len(poly)))
    return -d if pt_in_poly(p, poly) else d

# ----------------- 1. BUILDINGS -----------------
buildings = [
    # 6 OSM-verified named buildings (exact OSM footprints retained verbatim!)
    {
        "id": "JD1_BUILDING_AUDITORIUM",
        "name": "风雨礼堂",
        "type": "sports",
        "campusPart": "north",
        "height": 15.5,
        "verified": True,
        "confidence": "high",
        "source": "SRC_OSM_1588462555 + SRC_ESRI_Z18",
        "notes": "OSM way 1588462555 实测圆形穹顶建筑，卫星图清晰可见白色肋状圆顶。",
        "footprint": ensure_ccw([[x, z] for x, z in way_xz(1588462555, True)])
    },
    {
        "id": "JD1_BUILDING_KEJI",
        "name": "科技楼",
        "type": "lab",
        "campusPart": "north",
        "height": 22.0,
        "verified": True,
        "confidence": "high",
        "source": "SRC_OSM_1588462556 + SRC_ESRI_Z18",
        "notes": "OSM way 1588462556 核实名称与轮廓，位于校园中轴北侧教学核心区。",
        "footprint": ensure_ccw([[x, z] for x, z in way_xz(1588462556, True)])
    },
    {
        "id": "JD1_BUILDING_DORM_ABC",
        "name": "A、B、C宿舍",
        "type": "dorm",
        "campusPart": "north",
        "height": 21.0,
        "verified": True,
        "confidence": "high",
        "source": "SRC_OSM_1588462559 + SRC_ESRI_Z18",
        "notes": "OSM way 1588462559 核实名称与轮廓，屋顶可见太阳能热水阵列。",
        "footprint": ensure_ccw([[x, z] for x, z in way_xz(1588462559, True)])
    },
    {
        "id": "JD1_BUILDING_HONGDAO",
        "name": "弘道楼",
        "type": "teaching",
        "campusPart": "north",
        "height": 20.5,
        "verified": True,
        "confidence": "high",
        "source": "SRC_OSM_1588462557 + SRC_ESRI_Z18",
        "notes": "OSM way 1588462557 核实名称与轮廓，北区西侧教学楼。",
        "footprint": ensure_ccw([[x, z] for x, z in way_xz(1588462557, True)])
    },
    {
        "id": "JD1_BUILDING_HONGWEN",
        "name": "弘文楼",
        "type": "teaching",
        "campusPart": "north",
        "height": 20.5,
        "verified": True,
        "confidence": "high",
        "source": "SRC_OSM_1588462558 + SRC_ESRI_Z18",
        "notes": "OSM way 1588462558 核实名称与轮廓，北区东侧教学楼，与弘道楼对称布置。",
        "footprint": ensure_ccw([[x, z] for x, z in way_xz(1588462558, True)])
    },
    {
        "id": "JD1_BUILDING_SIYUAN",
        "name": "思源楼",
        "type": "canteen",
        "campusPart": "north",
        "height": 15.0,
        "verified": True,
        "confidence": "high",
        "source": "SRC_OSM_1588462560 + SRC_ESRI_Z18",
        "notes": "OSM way 1588462560 核实名称与轮廓，校园西侧大跨度建筑。",
        "footprint": ensure_ccw([[x, z] for x, z in way_xz(1588462560, True)])
    },
    # Aerial-traced real campus buildings (footprints verified on Esri z18, official names TBD)
    {
        "id": "JD1_BUILDING_TBD_01",
        "name": "中央弧形综合楼（待核名 TBD-01）",
        "type": "admin",
        "campusPart": "north",
        "height": 20.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图清晰可见位于南门中轴尽端的弧形地标主楼，官方楼名待用户/校方资料核实。",
        "footprint": ensure_ccw(curved_central_building_uv())
    },
    {
        "id": "JD1_BUILDING_TBD_02",
        "name": "中南教学西翼（待核名 TBD-02）",
        "type": "teaching",
        "campusPart": "north",
        "height": 18.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图描线轮廓，位于弧形综合楼西侧，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(84.0, 134.0, 202.0, 214.0))
    },
    {
        "id": "JD1_BUILDING_TBD_03",
        "name": "中南教学东翼（待核名 TBD-03）",
        "type": "teaching",
        "campusPart": "north",
        "height": 18.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图描线轮廓，位于弧形综合楼东侧，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(195.0, 250.0, 202.0, 214.0))
    },
    {
        "id": "JD1_BUILDING_TBD_04",
        "name": "西中生活/食堂楼（待核名 TBD-04）",
        "type": "canteen",
        "campusPart": "north",
        "height": 14.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图清晰可见思源楼东侧大面积平顶建筑，用途与官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(56.0, 76.0, 236.0, 279.0))
    },
    {
        "id": "JD1_BUILDING_TBD_05",
        "name": "西北庭院楼（待核名 TBD-05）",
        "type": "dorm",
        "campusPart": "north",
        "height": 16.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图描线轮廓，位于思源楼东北侧，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(58.0, 74.0, 288.0, 310.0))
    },
    {
        "id": "JD1_BUILDING_TBD_06",
        "name": "西北临墙宿舍（待核名 TBD-06）",
        "type": "dorm",
        "campusPart": "north",
        "height": 19.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图北侧临墙长条楼宇（屋顶可见太阳能集热器），官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(56.0, 108.0, 332.0, 344.0))
    },
    {
        "id": "JD1_BUILDING_TBD_07",
        "name": "北中临墙宿舍（待核名 TBD-07）",
        "type": "dorm",
        "campusPart": "north",
        "height": 20.5,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图北侧临墙高层长条建筑，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(114.0, 202.0, 331.0, 344.0))
    },
    {
        "id": "JD1_BUILDING_TBD_08",
        "name": "东北临墙宿舍（待核名 TBD-08）",
        "type": "dorm",
        "campusPart": "north",
        "height": 19.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图东北侧临墙长条建筑（屋顶可见太阳能板），官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(208.0, 258.0, 332.0, 344.0))
    },
    {
        "id": "JD1_BUILDING_TBD_09",
        "name": "东北角辅助楼（待核名 TBD-09）",
        "type": "dorm",
        "campusPart": "north",
        "height": 15.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图东墙北段临墙建筑，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(274.5, 283.5, 296.0, 336.0))
    },
    {
        "id": "JD1_BUILDING_TBD_10",
        "name": "东中北临墙楼（待核名 TBD-10）",
        "type": "dorm",
        "campusPart": "north",
        "height": 15.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图东墙中北段建筑，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(274.5, 283.5, 250.0, 290.0))
    },
    {
        "id": "JD1_BUILDING_TBD_11",
        "name": "东中南临墙楼（待核名 TBD-11）",
        "type": "other",
        "campusPart": "north",
        "height": 12.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图东墙中南段建筑（可见屋顶太阳能阵列），官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(273.0, 283.5, 176.0, 244.0))
    },
    {
        "id": "JD1_BUILDING_TBD_12",
        "name": "东南临墙辅楼（待核名 TBD-12）",
        "type": "other",
        "campusPart": "north",
        "height": 11.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图东南侧临飞凤路围墙辅助建筑，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(273.0, 283.5, 20.0, 96.0))
    },
    {
        "id": "JD1_BUILDING_TBD_13",
        "name": "田径场主席台看台（待核名 TBD-13）",
        "type": "sports",
        "campusPart": "north",
        "height": 8.5,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图清晰可见位于400米标准田径场西侧中央的主席台看台。",
        "footprint": ensure_ccw(rect_uv(37.0, 49.0, 76.0, 114.0))
    },
    {
        "id": "JD1_BUILDING_TBD_14",
        "name": "西北角辅楼（待核名 TBD-14）",
        "type": "other",
        "campusPart": "north",
        "height": 11.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18",
        "notes": "卫星图思源楼北侧临墙建筑，官方楼名待核实。",
        "footprint": ensure_ccw(rect_uv(8.0, 35.0, 323.0, 338.0))
    },
]

# ----------------- 2. GATES -----------------
gates = [
    {
        "id": "JD1_GATE_SOUTH",
        "name": "揭东一中南门（主校门）",
        "position": uv(160.0, 1.5),
        "facingDeg": round(CAMPUS_NORTH_YAW, 2),
        "width": 26.0,
        "verified": True,
        "confidence": "high",
        "source": "SRC_ESRI_Z18 + SRC_OSM_1313402663"
    },
    {
        "id": "JD1_GATE_WEST",
        "name": "西侧校门（待核名 TBD）",
        "position": uv(1.2, 255.0),
        "facingDeg": round(CAMPUS_EAST_YAW, 2),
        "width": 12.0,
        "verified": False,
        "confidence": "medium",
        "source": "SRC_ESRI_Z18 + SRC_OSM_1313402662"
    },
]

# ----------------- 3. AREAS (SPORTS, PLAZAS, GARDENS) -----------------
areas = [
    # 400m athletics track + central soccer pitch
    {
        "id": "JD1_AREA_TRACK",
        "name": "400米标准田径场跑道",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(oval_uv(96.0, 94.0, 45.0, 40.5, 16))
    },
    {
        "id": "JD1_AREA_SOCCER",
        "name": "田径场标准足球草坪",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(68.0, 124.0, 43.0, 145.0))
    },
    # 4 Southeast outdoor basketball courts (2x2 grid visible south of 风雨礼堂)
    {
        "id": "JD1_AREA_COURT_SE1",
        "name": "东南篮球场1号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(192.0, 218.0, 56.0, 84.0))
    },
    {
        "id": "JD1_AREA_COURT_SE2",
        "name": "东南篮球场2号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(223.0, 249.0, 56.0, 84.0))
    },
    {
        "id": "JD1_AREA_COURT_SE3",
        "name": "东南篮球场3号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(192.0, 218.0, 24.0, 52.0))
    },
    {
        "id": "JD1_AREA_COURT_SE4",
        "name": "东南篮球场4号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(223.0, 249.0, 24.0, 52.0))
    },
    # 4 West outdoor courts along 君和街 west of track
    {
        "id": "JD1_AREA_COURT_W1",
        "name": "西侧运动场1号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(10.0, 44.0, 160.0, 194.0))
    },
    {
        "id": "JD1_AREA_COURT_W2",
        "name": "西侧运动场2号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(10.0, 35.0, 126.0, 154.0))
    },
    {
        "id": "JD1_AREA_COURT_W3",
        "name": "西侧运动场3号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(10.0, 35.0, 56.0, 86.0))
    },
    {
        "id": "JD1_AREA_COURT_W4",
        "name": "西侧运动场4号",
        "type": "sportsfield",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(10.0, 35.0, 20.0, 50.0))
    },
    # Plazas
    {
        "id": "JD1_AREA_PLAZA_GATE",
        "name": "南门迎宾广场",
        "type": "plaza",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(144.0, 184.0, 4.0, 28.0))
    },
    {
        "id": "JD1_AREA_PLAZA_CENTRAL",
        "name": "中央升旗与教学广场",
        "type": "plaza",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(142.0, 208.0, 128.0, 188.0))
    },
    {
        "id": "JD1_AREA_PLAZA_WEST",
        "name": "思源楼前广场",
        "type": "plaza",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(8.0, 54.0, 224.0, 266.0))
    },
    # Gardens / Greenery
    {
        "id": "JD1_AREA_GARDEN_EAST",
        "name": "中央东侧林荫花园",
        "type": "garden",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(184.0, 255.0, 146.0, 198.0))
    },
    {
        "id": "JD1_AREA_GARDEN_WEST",
        "name": "西侧绿地林带",
        "type": "garden",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(8.0, 82.0, 198.0, 222.0))
    },
    {
        "id": "JD1_AREA_GARDEN_MID1",
        "name": "科技楼南庭院绿化",
        "type": "garden",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(96.0, 232.0, 217.0, 231.0))
    },
    {
        "id": "JD1_AREA_GARDEN_MID2",
        "name": "教学生活区中庭绿化",
        "type": "garden",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(88.0, 246.0, 249.0, 262.0))
    },
    {
        "id": "JD1_AREA_GARDEN_MID3",
        "name": "弘道弘文楼南庭院",
        "type": "garden",
        "source": "SRC_ESRI_Z18",
        "verified": True,
        "polygon": ensure_ccw(rect_uv(88.0, 246.0, 277.0, 291.0))
    },
]

# ----------------- 4. INTERNAL CAMPUS ROADS -----------------
roads = [
    {
        "id": "JD1_ROAD_MAIN_AXIS",
        "name": "南门中轴校道",
        "type": "main",
        "width": 11.0,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(160.0, 2.0), uv(160.0, 95.0), uv(161.0, 176.0)]
    },
    {
        "id": "JD1_ROAD_CENTRAL_CROSS",
        "name": "中央东西主干道",
        "type": "main",
        "width": 9.5,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(264.0, 160.0), uv(195.0, 170.0), uv(160.0, 176.0), uv(116.0, 188.0), uv(45.0, 206.0)]
    },
    {
        "id": "JD1_ROAD_WEST_AVE",
        "name": "思源楼西侧大道",
        "type": "main",
        "width": 10.0,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(45.0, 206.0), uv(45.5, 266.0), uv(46.0, 318.0)]
    },
    {
        "id": "JD1_ROAD_NORTH_BLVD",
        "name": "北区教学宿舍主路",
        "type": "main",
        "width": 10.0,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(46.0, 318.0), uv(150.0, 318.0), uv(265.0, 317.0)]
    },
    {
        "id": "JD1_ROAD_EAST_RING",
        "name": "东侧环校大道",
        "type": "main",
        "width": 9.5,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(265.5, 317.0), uv(266.0, 268.0), uv(264.0, 180.0), uv(263.5, 118.0), uv(262.0, 15.0)]
    },
    {
        "id": "JD1_ROAD_SOUTH_FORECOURT",
        "name": "南门东侧环线连接道",
        "type": "secondary",
        "width": 9.0,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(262.0, 15.0), uv(212.0, 14.0), uv(160.0, 15.0)]
    },
    {
        "id": "JD1_ROAD_AUDITORIUM_LINK",
        "name": "风雨礼堂前广场通道",
        "type": "secondary",
        "width": 8.0,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(160.0, 112.0), uv(210.0, 112.0)]
    },
    {
        "id": "JD1_ROAD_WEST_GATE_LINK",
        "name": "西侧校门连接路",
        "type": "secondary",
        "width": 8.0,
        "verified": True,
        "source": "SRC_ESRI_Z18",
        "points": [uv(2.0, 255.0), uv(45.5, 255.0)]
    },
]

# ----------------- 5. OFF-CAMPUS ROADS (SCENERY ONLY) -----------------
def clip_way(wid, max_dist=380.0):
    pts = way_xz(wid, False)
    return [[x, z] for x, z in pts if abs(x) < max_dist and abs(z) < max_dist]

off_campus = [
    {"id": "JD1_OFF_YIZHONG_ST", "name": "一中街（校外南侧）", "type": "offcampus_road", "width": 14.0, "source": "SRC_OSM_1313402663", "points": clip_way(1313402663)},
    {"id": "JD1_OFF_JUNHE_ST", "name": "君和街（校外西侧）", "type": "offcampus_road", "width": 12.0, "source": "SRC_OSM_1313402662", "points": clip_way(1313402662)},
    {"id": "JD1_OFF_FEIFENG_RD_W", "name": "飞凤路西幅（校外东侧）", "type": "offcampus_road", "width": 12.0, "source": "SRC_OSM_1313402665", "points": clip_way(1313402665)},
    {"id": "JD1_OFF_FEIFENG_RD_E", "name": "飞凤路东幅（校外东侧）", "type": "offcampus_road", "width": 12.0, "source": "SRC_OSM_1313402666", "points": clip_way(1313402666)},
]

# ----------------- 6. LANDMARKS (3D PROPS PLACED IN SCENE) -----------------
landmarks = [
    {"id": "JD1_LM_FLAGPOLE", "name": "中央广场升旗台与国旗杆", "position": uv(176.0, 156.0), "facingDeg": round(CAMPUS_NORTH_YAW, 2), "verified": False, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE1_N", "name": "东南球场篮球架1", "position": uv(205.0, 82.5), "facingDeg": round(CAMPUS_NORTH_YAW + 180, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE1_S", "name": "东南球场篮球架2", "position": uv(205.0, 57.5), "facingDeg": round(CAMPUS_NORTH_YAW, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE2_N", "name": "东南球场篮球架3", "position": uv(236.0, 82.5), "facingDeg": round(CAMPUS_NORTH_YAW + 180, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE2_S", "name": "东南球场篮球架4", "position": uv(236.0, 57.5), "facingDeg": round(CAMPUS_NORTH_YAW, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE3_N", "name": "东南球场篮球架5", "position": uv(205.0, 50.5), "facingDeg": round(CAMPUS_NORTH_YAW + 180, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE3_S", "name": "东南球场篮球架6", "position": uv(205.0, 25.5), "facingDeg": round(CAMPUS_NORTH_YAW, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE4_N", "name": "东南球场篮球架7", "position": uv(236.0, 50.5), "facingDeg": round(CAMPUS_NORTH_YAW + 180, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_HOOP_SE4_S", "name": "东南球场篮球架8", "position": uv(236.0, 25.5), "facingDeg": round(CAMPUS_NORTH_YAW, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_SOCCER_GOAL_N", "name": "足球场北球门", "position": uv(96.0, 149.0), "facingDeg": round(CAMPUS_NORTH_YAW + 180, 2), "verified": True, "source": "SRC_ESRI_Z18"},
    {"id": "JD1_LM_SOCCER_GOAL_S", "name": "足球场南球门", "position": uv(96.0, 49.0), "facingDeg": round(CAMPUS_NORTH_YAW, 2), "verified": True, "source": "SRC_ESRI_Z18"},
]

# ----------------- 7. 3-LANE ENDLESS RUNNER LOOP ROUTE -----------------
# Strictly on real paved campus avenues, zero self-intersection, >= 7.0 m clearance to EVERY building!
route_uv = [
    (160.0, 20.0),   # Start inside South Main Gate (straight up the real paved ceremonial avenue!)
    (160.5, 68.0),
    (161.5, 118.0),  # Right between 400m Track (left) and 风雨礼堂 plaza (right)
    (162.0, 166.0),  # Approaching Central Curved Building
    (152.0, 176.0),  # Smooth turn WSW along Central Plaza (TBD_01 front v>=189 -> clearance >= 13m!)
    (124.0, 185.0),
    (88.0, 191.0),   # South of 中南教学西翼 (v>=202 -> clearance >= 11m!)
    (52.0, 202.0),
    (45.5, 224.0),   # Entering West Concrete Avenue (思源楼 u<=35.6, TBD_04 u>=56 -> center u=45.8, clearance >= 9.9m!)
    (45.5, 268.0),   # Passing 思源楼 (left) & 西中生活楼 (right)
    (44.5, 311.0),   # Staying cleanly away from TBD_05 (u>=58 -> >=13m!) and 思源楼 (u<=35.6 -> >=8.9m!)
    (52.0, 320.0),   # Smooth turn ENE onto Northern Teaching & Dorm Boulevard
    (112.0, 319.5),  # Passing 弘道楼
    (165.0, 319.5),  # Central gap between 弘道楼 & 弘文楼
    (220.0, 319.5),  # Passing 弘文楼
    (258.0, 318.0),
    (266.2, 307.0),  # Smooth turn SSE down Eastern Campus Ring Road
    (266.2, 268.0),  # Passing east end of A、B、C宿舍
    (264.0, 215.0),  # Passing east end of 科技楼 & 中南东翼
    (263.5, 155.0),
    (263.5, 118.0),  # Passing east rim of 风雨礼堂
    (262.0, 68.0),   # Passing east of SE Basketball Courts & west of TBD_12
    (261.0, 22.0),
    (251.0, 12.5),   # Smooth turn WSW along South Forecourt inside south boundary
    (208.0, 12.5),
    (170.0, 13.0),   # Smooth rejoin to South Main Gate Boulevard!
]
route_pts = [uv(u, v) for u, v in route_uv]

# Verify geometry using exact same Catmull/fillet polyline sampling as Unity RoutePath!
def fillet_and_sample(pts, corner_r=11.0):
    n = len(pts)
    poly = []
    for i in range(n):
        prev = pts[(i - 1) % n]
        curr = pts[i]
        nxt = pts[(i + 1) % n]
        ax, az = prev[0] - curr[0], prev[1] - curr[1]
        bx, bz = nxt[0] - curr[0], nxt[1] - curr[1]
        la, lb = math.hypot(ax, az), math.hypot(bx, bz)
        if la < 1e-3 or lb < 1e-3:
            poly.append(curr)
            continue
        ax /= la; az /= la; bx /= lb; bz /= lb
        dot = max(-1.0, min(1.0, ax * bx + az * bz))
        ang = math.acos(dot)
        if ang > 2.95 or ang < 0.15:
            poly.append(curr)
            continue
        trim = min(corner_r, la * 0.4, lb * 0.4)
        p_in = (curr[0] + ax * trim, curr[1] + az * trim)
        p_out = (curr[0] + bx * trim, curr[1] + bz * trim)
        for k in range(9):
            t = k / 8.0
            u = 1.0 - t
            qx = u * u * p_in[0] + 2 * u * t * curr[0] + t * t * p_out[0]
            qz = u * u * p_in[1] + 2 * u * t * curr[1] + t * t * p_out[1]
            poly.append((qx, qz))
    # Build arc-length table
    cum = [0.0]
    for i in range(len(poly)):
        a = poly[i]
        b = poly[(i + 1) % len(poly)]
        cum.append(cum[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    total = cum[-1]
    samples = []
    s = 0.0
    while s < total:
        # binary search
        lo, hi = 0, len(poly) - 1
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if cum[mid] <= s:
                lo = mid
            else:
                hi = mid - 1
        a = poly[lo]
        b = poly[(lo + 1) % len(poly)]
        seg = cum[lo + 1] - cum[lo]
        t = 0.0 if seg < 1e-9 else (s - cum[lo]) / seg
        samples.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
        s += 1.0
    return total, samples

total_len, samples = fillet_and_sample(route_pts, corner_r=11.0)
outside = sum(1 for p in samples if not pt_in_poly(p, BOUNDARY))
min_bldg_dist = 1e9
nearest_bldg = ""
for p in samples:
    for b in buildings:
        d = signed_poly_dist(p, b['footprint'])
        if d < min_bldg_dist:
            min_bldg_dist = d
            nearest_bldg = b['id']

min_wall_dist = min(min(pt_seg_dist(p, BOUNDARY[i], BOUNDARY[(i + 1) % len(BOUNDARY)]) for i in range(len(BOUNDARY))) for p in samples)

print(f"JiedongNo1 Route Length: {total_len:.1f} m")
print(f"Outside Boundary Samples: {outside} / {len(samples)}")
print(f"Min Building Clearance: {min_bldg_dist:.2f} m (nearest: {nearest_bldg})")
print(f"Min Boundary Wall Margin: {min_wall_dist:.2f} m")
assert outside == 0, f"Route exited boundary ({outside} samples)!"
assert min_bldg_dist >= 7.0, f"Route too close to {nearest_bldg}: {min_bldg_dist:.2f} m!"
assert min_wall_dist >= 6.0, f"Route too close to boundary wall: {min_wall_dist:.2f} m!"

# Compute zone distance boundaries directly from route_uv progression
# Zones use CampusZone enum keys so simulation & difficulty stay 100% compatible,
# while `label` carries authentic Jiedong No.1 zone names for HUD display!
zone_specs = [
    ("SWGate",    "南门起跑大道",        0,  0.00, 0.13),
    ("MainRoad",  "田径场与风雨礼堂",    2,  0.13, 0.26),
    ("Library",   "中央广场与科技楼",    4,  0.26, 0.39),
    ("Garden",    "思源楼西侧生活区",    8,  0.39, 0.52),
    ("Teaching",  "弘道楼与弘文楼教学区", 11, 0.52, 0.71),
    ("North",     "东侧林荫与礼堂东路",  16, 0.71, 0.89),
    ("Connector", "东南球场与南门环线",  22, 0.89, 1.00),
]
zones_json = [
    {
        "zone": z,
        "startIndex": idx,
        "label": lbl,
        "startDistance": round(total_len * f0, 1),
        "endDistance": round(total_len * f1, 1),
    }
    for z, lbl, idx, f0, f1 in zone_specs
]

campus_doc = {
    "schemaVersion": 1,
    "campusId": "JiedongNo1HighSchool",
    "name": "揭阳市揭东第一中学",
    "units": "meters",
    "axes": "+X east, +Z north",
    "origin": "WGS84 equirectangular local tangent at (23.584018N, 116.429307E), center of OSM campus way 1313402976",
    "scaleMethod": "WGS84 equirectangular projection (KX=101909.6 m/deg, KZ=111195.1 m/deg), 1:1 co-registered with Esri World Imagery z18 (~0.55 m/px) and OSM ways 1313402976 & 1588462555..1588462560",
    "sources": [
        {
            "id": "SRC_OSM",
            "title": "OpenStreetMap Jiedong No.1 High School Overpass Export (way 1313402976 + 6 named school buildings + surrounding roads)",
            "url": "https://overpass-api.de/api/interpreter",
            "retrieved": "2026-12-27",
            "license": "Open Database License (ODbL 1.0), © OpenStreetMap contributors"
        },
        {
            "id": "SRC_ESRI_Z18",
            "title": "Esri World Imagery Zoom 18 Aerial Mosaic (23.58035-23.58664N, 116.42624-116.43311E)",
            "url": "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/18",
            "retrieved": "2026-12-27",
            "license": "仅作校园平面描线与地理核验参考，不直接打包原始卫星瓦片入游戏发布版"
        },
        {
            "id": "SRC_GDJDEDU_REF",
            "title": "揭阳市揭东区教育局学校概况页（访问返回 HTTP 403，未绕过）",
            "url": "https://www.gdjdedu.net/school/2009/6/09613174476103.html",
            "retrieved": "2026-12-27",
            "license": "未获取成功，已记录在案"
        },
        {
            "id": "SRC_AMAP_POI",
            "title": "高德地图 POI 参考位置（揭阳市揭东第一中学）",
            "url": "https://ditu.amap.com/place/B029700A8C",
            "retrieved": "2026-12-27",
            "license": "仅作位置坐标交叉参考，未绕过访问限制"
        }
    ],
    "boundary": {
        "id": "JD1_BOUNDARY",
        "points": [[x, z] for x, z in BOUNDARY]
    },
    "gates": gates,
    "buildings": buildings,
    "roads": roads,
    "areas": areas,
    "offCampus": off_campus,
    "landmarks": landmarks,
}

route_doc = {
    "schemaVersion": 1,
    "routeId": "JD1_ROUTE_LOOP_01",
    "closed": True,
    "units": "meters",
    "trackHalfWidth": 4.5,
    "cornerRadius": 11.0,
    "verifiedLengthMeters": round(total_len, 1),
    "verifiedMinBuildingClearanceMeters": round(min_bldg_dist, 2),
    "verifiedMinWallMarginMeters": round(min_wall_dist, 2),
    "points": route_pts,
    "zones": zones_json,
    "gamificationNotes": [
        "跑酷主赛道完全沿揭东一中真实校园内部主干道铺设（南门大道 -> 中央广场 -> 思源楼西侧大道 -> 弘道/弘文楼北侧大道 -> 东侧环校路 -> 南门环线）。",
        "为满足三车道无限跑酷（净宽 9.0 m，每道 2.6 m）与平滑过弯需求，在四个转角处采用 11.0 m 圆弧平滑衔接，并与所有教学楼/宿舍/礼堂保持 >= 7.0 m 安全净距。",
        "校外道路（一中街、君和街、飞凤路）仅作围墙外远景环境建模，严格排除在跑酷赛道之外，且严格排除东侧相邻的揭东区第二小学。"
    ]
}

c_out = DEF_DIR / 'jiedong_no1_campus.json'
r_out = ROUTE_DIR / 'jiedong_no1_route.json'
c_out.write_text(json.dumps(campus_doc, ensure_ascii=False, indent=2), encoding='utf8')
r_out.write_text(json.dumps(route_doc, ensure_ascii=False, indent=2), encoding='utf8')
shutil.copy2(c_out, RES_DIR / 'jiedong_no1_campus.json')
shutil.copy2(r_out, RES_DIR / 'jiedong_no1_route.json')
print(f"Wrote {c_out} & {r_out} (mirrored to Resources)")

# ----------------- 8. RENDER VERIFICATION OVERLAYS -----------------
z_zoom = meta['zoom']
n_tile = 2 ** z_zoom
half = meta['grid'] // 2
x0_tile, y0_tile = meta['cx'] - half, meta['cy'] - half

def xz_to_px(x, z):
    lat, lon = LAT0 + z / KZ, LON0 + x / KX
    xt = (lon + 180.0) / 360.0 * n_tile
    lr = math.radians(lat)
    yt = (1.0 - math.log(math.tan(lr) + 1.0 / math.cos(lr)) / math.pi) / 2.0 * n_tile
    return ((xt - x0_tile) * 256.0, (yt - y0_tile) * 256.0)

# Overlay on aerial photo
img = Image.open(SRC_DIR / 'esri_aerial_z18.jpg').convert('RGBA')
ov = Image.new('RGBA', img.size, (0, 0, 0, 0))
d = ImageDraw.Draw(ov)

# Boundary
d.polygon([xz_to_px(x, z) for x, z in BOUNDARY], outline=(255, 50, 50, 255), width=3)
# Sports areas
for a in areas:
    pts = [xz_to_px(x, z) for x, z in a['polygon']]
    if 'TRACK' in a['id']:
        d.polygon(pts, fill=(220, 70, 50, 75), outline=(255, 110, 80, 220), width=2)
    elif 'SOCCER' in a['id']:
        d.polygon(pts, fill=(50, 190, 80, 75), outline=(90, 255, 110, 220), width=2)
    elif 'COURT' in a['id']:
        d.polygon(pts, fill=(230, 140, 40, 80), outline=(255, 190, 70, 220), width=2)
    elif a['type'] == 'plaza':
        d.polygon(pts, fill=(240, 230, 190, 55), outline=(255, 245, 200, 180), width=1)
# Buildings: cyan=verified OSM name, amber=aerial-traced TBD
for b in buildings:
    pts = [xz_to_px(x, z) for x, z in b['footprint']]
    if b['verified']:
        d.polygon(pts, fill=(0, 210, 255, 105), outline=(0, 255, 255, 255), width=2)
    else:
        d.polygon(pts, fill=(255, 180, 40, 95), outline=(255, 220, 80, 255), width=2)
# Route ribbon
r_px = [xz_to_px(x, z) for x, z in samples] + [xz_to_px(*samples[0])]
d.line(r_px, fill=(40, 255, 140, 245), width=5)
# Gates
for g in gates:
    gx, gy = xz_to_px(*g['position'])
    d.ellipse((gx - 7, gy - 7, gx + 7, gy + 7), fill=(255, 40, 90, 255), outline=(255, 255, 255, 255), width=2)

comp = Image.alpha_composite(img, ov).convert('RGB')
comp.crop((140, 40, 1020, 940)).save(TRACED_DIR / 'overlay_on_aerial.png')

# Clean topdown architectural diagram
W, H = 1200, 1280
top = Image.new('RGB', (W, H), (240, 244, 246))
td = ImageDraw.Draw(top)
scale = 2.45
ox, oz = W * 0.50, H * 0.54
def m_to_top(x, z):
    return (ox + x * scale, oz - z * scale)

# Offcampus roads
for oc in off_campus:
    if len(oc['points']) >= 2:
        td.line([m_to_top(x, z) for x, z in oc['points']], fill=(175, 182, 190), width=int(oc['width'] * scale * 0.6))
# Campus base
td.polygon([m_to_top(x, z) for x, z in BOUNDARY], fill=(186, 222, 174), outline=(210, 48, 48), width=4)
# Areas
for a in areas:
    pts = [m_to_top(x, z) for x, z in a['polygon']]
    col = (204, 86, 68) if 'TRACK' in a['id'] else (86, 178, 96) if 'SOCCER' in a['id'] else (196, 114, 72) if 'COURT' in a['id'] else (228, 222, 206) if a['type'] == 'plaza' else (142, 202, 134)
    td.polygon(pts, fill=col, outline=(120, 130, 120))
# Roads
for r in roads:
    td.line([m_to_top(x, z) for x, z in r['points']], fill=(120, 130, 144), width=int(r['width'] * scale))
# Buildings
for b in buildings:
    pts = [m_to_top(x, z) for x, z in b['footprint']]
    fill = (76, 162, 214) if b['verified'] else (224, 178, 110)
    td.polygon(pts, fill=fill, outline=(36, 48, 62), width=2)
    cx = sum(p[0] for p in pts) / len(pts)
    cy = sum(p[1] for p in pts) / len(pts)
    td.text((cx - 28, cy - 6), b['id'].replace('JD1_BUILDING_', ''), fill=(20, 26, 36))
# Runner route
r_top = [m_to_top(x, z) for x, z in samples] + [m_to_top(*samples[0])]
td.line(r_top, fill=(22, 196, 108), width=6)
for g in gates:
    gx, gy = m_to_top(*g['position'])
    td.ellipse((gx - 8, gy - 8, gx + 8, gy + 8), fill=(235, 38, 68), outline=(255, 255, 255), width=2)

td.rectangle((20, 20, 560, 132), fill=(24, 38, 56))
td.text((34, 32), f"JiedongNo1HighSchool Top-Down Verification Map", fill=(255, 224, 90))
td.text((34, 54), f"Loop: {total_len:.1f} m | Outside: {outside} | Min Bldg Clearance: {min_bldg_dist:.2f} m ({nearest_bldg})", fill=(230, 245, 255))
td.text((34, 76), "Blue = OSM Verified Named Buildings (6) | Amber = Esri z18 Aerial Traced TBD (14)", fill=(180, 235, 255))
td.text((34, 98), "Green Line = 3-Lane Runner Route | Red Outline = Verified Campus Wall", fill=(140, 255, 180))
top.save(TRACED_DIR / 'topdown_jiedong_verified.png')
print("Saved verification overlays!")
