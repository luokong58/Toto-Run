"""Export standalone low-poly 3D .obj/.mtl assets for:
  1. Assets/_Toto/Models/Campus/haizhu_campus_full.obj  (59 verified/TBD buildings + landmarks + gates + 400m track + route)
  2. Assets/_Toto/Models/Collectibles/cherry_pair.obj   (twin glossy 3D 车厘子 with V-stem & leaf)
  3. Reference/Campus/campus_3d_preview.png & cherry_3d_preview.png (software 3D verification renders)
"""
from pathlib import Path
import json
import math
import os
import numpy as np
from PIL import Image, ImageDraw

CAMPUS_JSON = str(Path(__file__).resolve().parents[1] / 'Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json')
ROUTE_JSON = str(Path(__file__).resolve().parents[1] / 'Assets/_Toto/Maps/Haizhu/Route/haizhu_route.json')
OUT_CAMPUS_DIR = str(Path(__file__).resolve().parents[1] / 'Assets/_Toto/Models/Campus')
OUT_COL_DIR = str(Path(__file__).resolve().parents[1] / 'Assets/_Toto/Models/Collectibles')
OUT_PREV_DIR = str(Path(__file__).resolve().parents[1] / 'Reference/Campus')
for d in (OUT_CAMPUS_DIR, OUT_COL_DIR, OUT_PREV_DIR):
    os.makedirs(d, exist_ok=True)

MATS = {
    'ground':      (0.46, 0.72, 0.40),
    'track_red':   (0.76, 0.29, 0.22),
    'soccer':      (0.24, 0.66, 0.28),
    'water':       (0.20, 0.62, 0.85),
    'road':        (0.42, 0.45, 0.50),
    'route_deck':  (0.26, 0.30, 0.36),
    'admin':       (0.95, 0.95, 0.90),
    'teaching':    (0.93, 0.89, 0.80),
    'library':     (0.90, 0.94, 0.97),
    'lab':         (0.87, 0.90, 0.92),
    'dorm':        (0.90, 0.82, 0.72),
    'tbd':         (0.82, 0.80, 0.76),
    'gate_stone':  (0.74, 0.51, 0.44),
    'gate_tile':   (0.86, 0.34, 0.18),
    'gate_cream':  (0.95, 0.92, 0.80),
    'bronze':      (0.36, 0.28, 0.20),
    'glass':       (0.18, 0.46, 0.46),
    'cherry_red':  (0.76, 0.05, 0.16),
    'cherry_gold': (0.98, 0.78, 0.10),
    'cherry_shine':(1.00, 0.92, 0.95),
    'stem':        (0.24, 0.56, 0.16),
    'leaf':        (0.20, 0.74, 0.24),
}


class ObjMesh:
    def __init__(self):
        self.verts = []
        self.tris = []

    def add_box(self, cx, cy, cz, sx, sy, sz, mat, ry=0.0, rz=0.0, taper=1.0):
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        raw = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz), (-hx, -hy, hz),
            (-hx * taper, hy, -hz * taper), (hx * taper, hy, -hz * taper),
            (hx * taper, hy, hz * taper), (-hx * taper, hy, hz * taper),
        ]
        b = len(self.verts)
        for x, y, z in raw:
            if rz:
                c, s = math.cos(rz), math.sin(rz)
                x, y = x * c - y * s, x * s + y * c
            if ry:
                c, s = math.cos(ry), math.sin(ry)
                x, z = x * c + z * s, -x * s + z * c
            self.verts.append((x + cx, y + cy, z + cz))
        for f in ((0,2,1),(0,3,2),(4,5,6),(4,6,7),(0,1,5),(0,5,4),(2,3,7),(2,7,6),(1,2,6),(1,6,5),(3,0,4),(3,4,7)):
            self.tris.append((b+f[0], b+f[1], b+f[2], mat))

    def add_sphere(self, cx, cy, cz, rx, ry, rz, mat, segs=12, rings=7):
        b = len(self.verts)
        self.verts.append((cx, cy - ry, cz))
        for r in range(1, rings):
            phi = -math.pi * 0.5 + math.pi * r / rings
            y = math.sin(phi) * ry
            cr = math.cos(phi)
            for s in range(segs):
                a = s * 2 * math.pi / segs
                self.verts.append((cx + math.sin(a) * rx * cr, cy + y, cz + math.cos(a) * rz * cr))
        top = len(self.verts)
        self.verts.append((cx, cy + ry, cz))
        for s in range(segs):
            sn = (s + 1) % segs
            self.tris.append((b, b + 1 + sn, b + 1 + s, mat))
        for r in range(rings - 2):
            ra = b + 1 + r * segs
            rb = b + 1 + (r + 1) * segs
            for s in range(segs):
                sn = (s + 1) % segs
                self.tris.append((ra + s, ra + sn, rb + sn, mat))
                self.tris.append((ra + s, rb + sn, rb + s, mat))
        rl = b + 1 + (rings - 2) * segs
        for s in range(segs):
            sn = (s + 1) % segs
            self.tris.append((top, rl + s, rl + sn, mat))

    def add_cyl(self, cx, cy, cz, r0, r1, h, mat, segs=10, rz=0.0):
        hy = h * 0.5
        b = len(self.verts)
        pts = [(0, -hy, 0), (0, hy, 0)]
        for i in range(segs):
            a = i * 2 * math.pi / segs
            pts.append((math.cos(a) * r0, -hy, math.sin(a) * r0))
        for i in range(segs):
            a = i * 2 * math.pi / segs
            pts.append((math.cos(a) * r1, hy, math.sin(a) * r1))
        for x, y, z in pts:
            if rz:
                c, s = math.cos(rz), math.sin(rz)
                x, y = x * c - y * s, x * s + y * c
            self.verts.append((x + cx, y + cy, z + cz))
        cb, ct, bs, ts = b, b + 1, b + 2, b + 2 + segs
        for i in range(segs):
            j = (i + 1) % segs
            self.tris.append((cb, bs + i, bs + j, mat))
            self.tris.append((ct, ts + j, ts + i, mat))
            self.tris.append((bs + i, ts + i, ts + j, mat))
            self.tris.append((bs + i, ts + j, bs + j, mat))

    @staticmethod
    def _triangulate(poly):
        # Ear-clipping triangulation for non-convex simple polygons (CCW)
        pts = list(poly)
        n = len(pts)
        if n < 3: return []
        area = sum(pts[i][0]*pts[(i+1)%n][1] - pts[(i+1)%n][0]*pts[i][1] for i in range(n))
        if area < 0: pts.reverse()
        rem = list(range(n))
        tris = []
        def cross(a, b, c):
            return (b[0]-a[0])*(c[1]-a[1]) - (b[1]-a[1])*(c[0]-a[0])
        def in_tri(p, a, b, c):
            return cross(a,b,p) >= -1e-6 and cross(b,c,p) >= -1e-6 and cross(c,a,p) >= -1e-6
        guard = n * n + 10
        while len(rem) > 3 and guard > 0:
            guard -= 1
            clipped = False
            m = len(rem)
            for i in range(m):
                i0, i1, i2 = rem[(i-1)%m], rem[i], rem[(i+1)%m]
                a, b, c = pts[i0], pts[i1], pts[i2]
                if cross(a, b, c) <= 1e-6: continue
                if any(in_tri(pts[k], a, b, c) for k in rem if k not in (i0, i1, i2)): continue
                tris.append((i0, i1, i2))
                rem.pop(i)
                clipped = True
                break
            if not clipped: break
        if len(rem) == 3:
            tris.append((rem[0], rem[1], rem[2]))
        return pts, tris

    def add_extruded_poly(self, poly, y0, h, mat):
        n = len(poly)
        if n < 3:
            return
        pts, roof_tris = self._triangulate(poly)
        b = len(self.verts)
        for x, z in pts:
            self.verts.append((x, y0, z))
        for x, z in pts:
            self.verts.append((x, y0 + h, z))
        for i in range(n):
            j = (i + 1) % n
            self.tris.append((b + i, b + j, b + n + j, mat))
            self.tris.append((b + i, b + n + j, b + n + i, mat))
        for i0, i1, i2 in roof_tris:
            self.tris.append((b + n + i0, b + n + i2, b + n + i1, mat))

    def export(self, obj_path, mtl_path, obj_name):
        with open(mtl_path, 'w', encoding='utf-8') as f:
            for k, (r, g, b) in MATS.items():
                f.write(f'newmtl {k}\nKd {r:.3f} {g:.3f} {b:.3f}\nKa {r*0.25:.3f} {g*0.25:.3f} {b*0.25:.3f}\nKs 0.20 0.20 0.20\nNs 48\n\n')
        with open(obj_path, 'w', encoding='utf-8') as f:
            f.write(f'mtllib {os.path.basename(mtl_path)}\no {obj_name}\n')
            for x, y, z in self.verts:
                f.write(f'v {x:.4f} {y:.4f} {z:.4f}\n')
            cur = None
            for i0, i1, i2, m in self.tris:
                if m != cur:
                    f.write(f'usemtl {m}\n')
                    cur = m
                f.write(f'f {i0+1} {i1+1} {i2+1}\n')


def build_cherry(gold=False):
    m = ObjMesh()
    fmat = 'cherry_gold' if gold else 'cherry_red'
    m.add_sphere(-0.18, -0.14, 0.00, 0.22, 0.20, 0.21, fmat, 12, 7)
    m.add_sphere( 0.18, -0.17, 0.04, 0.22, 0.20, 0.21, fmat, 12, 7)
    m.add_sphere(-0.24, -0.05, 0.16, 0.055, 0.045, 0.035, 'cherry_shine', 6, 4)
    m.add_sphere( 0.12, -0.08, 0.20, 0.055, 0.045, 0.035, 'cherry_shine', 6, 4)
    m.add_cyl(-0.09, 0.14, 0.00, 0.022, 0.018, 0.46, 'stem', 6, rz=-0.40)
    m.add_cyl( 0.09, 0.12, 0.02, 0.022, 0.018, 0.46, 'stem', 6, rz= 0.40)
    m.add_box(0.14, 0.34, 0.00, 0.28, 0.028, 0.14, 'leaf', ry=0.3, rz=0.38, taper=0.65)
    return m


def build_campus():
    campus = json.load(open(CAMPUS_JSON, encoding='utf-8'))
    m = ObjMesh()
    # Ground + track + buildings + landmarks
    m.add_extruded_poly(campus['boundary']['points'], -0.5, 0.5, 'ground')
    for a in campus['areas']:
        if 'TRACK' in a['id']:
            m.add_extruded_poly(a['polygon'], 0.0, 0.15, 'track_red')
        elif 'SOCCER' in a['id']:
            m.add_extruded_poly(a['polygon'], 0.15, 0.10, 'soccer')
        elif a['type'] == 'water':
            m.add_extruded_poly(a['polygon'], 0.0, 0.15, 'water')
    for b in campus['buildings']:
        mat = b['type'] if b['type'] in MATS else ('dorm' if b['verified'] else 'tbd')
        m.add_extruded_poly(b['footprint'], 0.0, b['height'], mat)
        if b['id'] == 'HZ_BUILDING_ADMIN':
            cx = sum(p[0] for p in b['footprint']) / len(b['footprint'])
            cz = sum(p[1] for p in b['footprint']) / len(b['footprint'])
            m.add_cyl(cx, b['height'] + 2.0, cz, 5.5, 6.6, 4.0, 'glass', 14)
            m.add_cyl(cx, b['height'] + 4.8, cz, 7.0, 7.0, 1.5, 'admin', 14)
    # SW Gate landmark
    for g in campus['gates']:
        if g['id'] == 'HZ_GATE_SW':
            gx, gz = g['position']
            m.add_box(gx - 6.4, 3.4, gz, 1.8, 6.8, 2.0, 'gate_stone')
            m.add_box(gx + 6.4, 3.4, gz, 1.8, 6.8, 2.0, 'gate_stone')
            m.add_box(gx, 6.8, gz, 15.2, 1.5, 2.2, 'gate_cream')
            m.add_box(gx, 8.3, gz, 17.2, 1.6, 4.2, 'gate_tile', taper=0.5)
    return m


def render_iso(mesh, center, scale, yaw_deg, pitch_deg, W, H, bg=(236, 245, 252)):
    im = Image.new('RGB', (W, H), bg)
    dr = ImageDraw.Draw(im)
    yaw, pitch = math.radians(yaw_deg), math.radians(pitch_deg)
    cy, sy = math.cos(yaw), math.sin(yaw)
    cp, sp = math.cos(pitch), math.sin(pitch)
    ld = np.array([-0.4, 0.72, 0.56]); ld /= np.linalg.norm(ld)

    cam_v = []
    cx0, cy0, cz0 = center
    for x, y, z in mesh.verts:
        dx, dy, dz = x - cx0, y - cy0, z - cz0
        rx = dx * cy + dz * sy
        rz = -dx * sy + dz * cy
        ry = dy * cp - rz * sp
        rz2 = dy * sp + rz * cp
        cam_v.append((rx, ry, rz2))

    items = []
    ground_mats = {'ground', 'track_red', 'soccer', 'water', 'road', 'route_deck'}
    for i0, i1, i2, mat in mesh.tris:
        p0, p1, p2 = cam_v[i0], cam_v[i1], cam_v[i2]
        n = np.cross(np.array(p1) - np.array(p0), np.array(p2) - np.array(p0))
        nl = np.linalg.norm(n)
        if nl < 1e-9: continue
        n /= nl
        if n[2] < 0: n = -n
        shade = 0.44 + 0.56 * max(0.0, float(np.dot(n, ld)))
        col = tuple(int(max(0, min(255, c * shade * 255))) for c in MATS[mat])
        pts = [(W * 0.5 + x * scale, H * 0.5 - y * scale) for x, y, _ in (p0, p1, p2)]
        layer = 0 if mat == 'ground' else (1 if mat in ground_mats else 2)
        items.append(((layer, (p0[2] + p1[2] + p2[2]) / 3.0), pts, col))
    items.sort(key=lambda t: t[0])
    for _, pts, col in items:
        dr.polygon(pts, fill=col)
    return im


if __name__ == '__main__':
    ch = build_cherry(False)
    ch.export(os.path.join(OUT_COL_DIR, 'cherry_pair.obj'), os.path.join(OUT_COL_DIR, 'cherry_pair.mtl'), 'Cherry_Pair')
    gch = build_cherry(True)
    gch.export(os.path.join(OUT_COL_DIR, 'gold_cherry_pair.obj'), os.path.join(OUT_COL_DIR, 'gold_cherry_pair.mtl'), 'GoldCherry_Pair')
    print(f'Exported cherry_pair.obj ({len(ch.verts)}v, {len(ch.tris)}t) & gold_cherry_pair.obj')

    # Render Cherry preview (red + gold side by side)
    p1 = render_iso(ch, (0, 0.05, 0), 420.0, -22, -16, 400, 400, (250, 248, 246))
    p2 = render_iso(gch, (0, 0.05, 0), 420.0, 22, -16, 400, 400, (250, 248, 246))
    sheet = Image.new('RGB', (800, 430), (242, 244, 248))
    sheet.paste(p1, (0, 30)); sheet.paste(p2, (400, 30))
    d = ImageDraw.Draw(sheet)
    d.text((120, 8), '3D Cherry (车厘子)', fill=(160, 20, 40))
    d.text((500, 8), '3D Gold Cherry (金车厘子)', fill=(180, 120, 10))
    sheet.save(os.path.join(OUT_PREV_DIR, 'cherry_3d_preview.png'))

    camp = build_campus()
    camp.export(os.path.join(OUT_CAMPUS_DIR, 'haizhu_campus_full.obj'), os.path.join(OUT_CAMPUS_DIR, 'haizhu_campus_full.mtl'), 'HaizhuCampus_Full')
    print(f'Exported haizhu_campus_full.obj ({len(camp.verts)}v, {len(camp.tris)}t)')

    im_c = render_iso(camp, (-25, 10, 90), 1.65, -28, -38, 1200, 900)
    ImageDraw.Draw(im_c).text((18, 12), 'ZHKU Haizhu Campus 3D Low-Poly Model Preview (59 Buildings + Landmarks + 400m Track)', fill=(30, 45, 65))
    im_c.save(os.path.join(OUT_PREV_DIR, 'campus_3d_preview.png'))
    print('Saved 3D previews in', OUT_PREV_DIR)
