"""Generate faithful low-poly 3D Toto character OBJ/MTL + 4-angle visual comparison
against the user's reference PNG frames (Reference/Toto/frames/000,007,015,022.png).

Every proportion matches the user's 30 reference images:
  - Faceted big chibi head (~54% of height), flat-shaded low-poly planes
  - Small spiky black short hair tufts perched on crown top
  - Thick black rectangular glasses with bridge + temple arms + eyes
  - Arched black eyebrows, diagonal dark cheek lines, small mouth/mustache
  - Protruding angular low-poly ears
  - Red short-sleeve T-shirt with extruded bright yellow 5-point star on chest
  - Dark forest-green shorts + short bare legs + blocky dark green shoes
  - Angled low-poly arms at sides
"""
from pathlib import Path
import math
import os
import numpy as np
from PIL import Image, ImageDraw

MODEL_DIR = str(Path(__file__).resolve().parents[1] / 'Assets/_Toto/Models/Toto')
REF_DIR = str(Path(__file__).resolve().parents[1] / 'Reference/Toto/frames')
OUT_PREVIEW = str(Path(__file__).resolve().parents[1] / 'Reference/Toto/toto_3d_comparison.png')
os.makedirs(MODEL_DIR, exist_ok=True)

MATERIALS = {
    'skin':    (0.84, 0.67, 0.59),
    'dark':    (0.12, 0.10, 0.09),  # hair, glasses, eyebrows, cheek lines, pupils
    'lens':    (0.75, 0.80, 0.84),  # subtle glass tint
    'shirt':   (0.79, 0.24, 0.16),  # iconic red T-shirt
    'star':    (0.96, 0.82, 0.11),  # chest yellow 5-point star
    'shorts':  (0.20, 0.36, 0.20),  # dark green shorts
    'shoes':   (0.18, 0.33, 0.19),  # dark green shoes
}


class MeshBuilder:
    def __init__(self):
        self.verts = []   # list of (x, y, z)
        self.tris = []    # list of (i0, i1, i2, mat_name)

    def add_box(self, cx, cy, cz, sx, sy, sz, mat, rot_x=0.0, rot_y=0.0, rot_z=0.0, taper_top=1.0, taper_z=1.0):
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        raw = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz), (-hx, -hy, hz),
            (-hx * taper_top, hy, -hz * taper_z), (hx * taper_top, hy, -hz * taper_z),
            (hx * taper_top, hy, hz * taper_z), (-hx * taper_top, hy, hz * taper_z),
        ]
        pts = [self._xform(p, cx, cy, cz, rot_x, rot_y, rot_z) for p in raw]
        b = len(self.verts)
        self.verts.extend(pts)
        faces = [
            (0, 2, 1), (0, 3, 2),  # bottom
            (4, 5, 6), (4, 6, 7),  # top
            (0, 1, 5), (0, 5, 4),  # back (-z)
            (2, 3, 7), (2, 7, 6),  # front (+z)
            (1, 2, 6), (1, 6, 5),  # right (+x)
            (3, 0, 4), (3, 4, 7),  # left (-x)
        ]
        for f in faces:
            self.tris.append((b + f[0], b + f[1], b + f[2], mat))

    def add_faceted_head(self, cx, cy, cz, rx, ry, rz, mat):
        """Low-poly 8-sided faceted chibi skull matching the flat-plane silhouette of frames/000..029."""
        # 5 latitude rings + top & bottom cap -> crisp 8-facet low-poly look!
        rings = [
            (-1.00, 0.00, 0.00),
            (-0.82, 0.58, 0.56),  # jaw/chin
            (-0.32, 0.94, 0.90),  # cheeks
            ( 0.36, 1.00, 0.96),  # forehead/temples
            ( 0.80, 0.72, 0.74),  # upper cranium
            ( 1.00, 0.00, 0.00),
        ]
        nseg = 8
        ring_ids = []
        for yk, sx, sz in rings:
            if sx == 0.0:
                ring_ids.append([len(self.verts)])
                self.verts.append((cx, cy + yk * ry, cz))
            else:
                ids = []
                for k in range(nseg):
                    ang = (k + 0.5) * 2 * math.pi / nseg  # flat face squarely at front (+Z) & back (-Z)!
                    x = math.sin(ang) * rx * sx
                    z = math.cos(ang) * rz * sz
                    # Slightly flatter front face, slightly rounder back skull (matches side view 007.png!)
                    if z > 0:
                        z *= 0.90
                    else:
                        z *= 1.12
                    ids.append(len(self.verts))
                    self.verts.append((cx + x, cy + yk * ry, cz + z))
                ring_ids.append(ids)

        # Bottom fan
        bot = ring_ids[0][0]
        r1 = ring_ids[1]
        for k in range(nseg):
            self.tris.append((bot, r1[(k + 1) % nseg], r1[k], mat))
        # Side quads
        for r in range(1, len(ring_ids) - 2):
            a, b = ring_ids[r], ring_ids[r + 1]
            for k in range(nseg):
                kn = (k + 1) % nseg
                self.tris.append((a[k], a[kn], b[kn], mat))
                self.tris.append((a[k], b[kn], b[k], mat))
        # Top fan
        top = ring_ids[-1][0]
        rt = ring_ids[-2]
        for k in range(nseg):
            self.tris.append((top, rt[k], rt[(k + 1) % nseg], mat))

    def add_star(self, cx, cy, cz, r_outer, r_inner, depth, mat):
        """Extruded 5-point yellow chest star facing +Z."""
        pts2 = []
        for i in range(10):
            ang = math.pi / 2 + i * math.pi / 5
            r = r_outer if i % 2 == 0 else r_inner
            pts2.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
        cf = len(self.verts); self.verts.append((cx, cy, cz + depth))
        cb = len(self.verts); self.verts.append((cx, cy, cz))
        vf = []
        vb = []
        for x, y in pts2:
            vf.append(len(self.verts)); self.verts.append((x, y, cz + depth))
            vb.append(len(self.verts)); self.verts.append((x, y, cz))
        for i in range(10):
            j = (i + 1) % 10
            self.tris.append((cf, vf[i], vf[j], mat))
            self.tris.append((cb, vb[j], vb[i], mat))
            self.tris.append((vb[i], vb[j], vf[j], mat))
            self.tris.append((vb[i], vf[j], vf[i], mat))

    @staticmethod
    def _xform(p, cx, cy, cz, rx, ry, rz):
        x, y, z = p
        if rx:
            c, s = math.cos(rx), math.sin(rx)
            y, z = y * c - z * s, y * s + z * c
        if ry:
            c, s = math.cos(ry), math.sin(ry)
            x, z = x * c + z * s, -x * s + z * c
        if rz:
            c, s = math.cos(rz), math.sin(rz)
            x, y = x * c - y * s, x * s + y * c
        return (x + cx, y + cy, z + cz)


def build_toto():
    m = MeshBuilder()
    # Total height ~1.58 m (matching RunConfig.StandHeight = 1.60m), facing +Z!

    # 1. Shoes (dark green, blocky) & short legs
    m.add_box(-0.10, 0.06, 0.03, 0.14, 0.12, 0.24, 'shoes', rot_y=-0.12)
    m.add_box( 0.10, 0.06, 0.03, 0.14, 0.12, 0.24, 'shoes', rot_y= 0.12)
    m.add_box(-0.10, 0.19, 0.00, 0.11, 0.16, 0.11, 'skin')
    m.add_box( 0.10, 0.19, 0.00, 0.11, 0.16, 0.11, 'skin')

    # 2. Dark green shorts
    m.add_box( 0.00, 0.36, 0.00, 0.42, 0.18, 0.28, 'shorts', taper_top=0.92)
    m.add_box(-0.11, 0.29, 0.00, 0.17, 0.12, 0.23, 'shorts')
    m.add_box( 0.11, 0.29, 0.00, 0.17, 0.12, 0.23, 'shorts')

    # 3. Red short-sleeve T-shirt + 3D yellow chest star
    m.add_box( 0.00, 0.59, 0.00, 0.50, 0.34, 0.31, 'shirt', taper_top=0.80, taper_z=0.84)
    # Sleeves flared outward
    m.add_box(-0.29, 0.64, 0.00, 0.17, 0.18, 0.18, 'shirt', rot_z=0.56)
    m.add_box( 0.29, 0.64, 0.00, 0.17, 0.18, 0.18, 'shirt', rot_z=-0.56)
    # Yellow 5-point star on chest (+Z face)
    m.add_star(0.00, 0.58, 0.148, 0.160, 0.062, 0.025, 'star')

    # 4. Arms (short chibi arms)
    m.add_box(-0.31, 0.51, -0.02, 0.10, 0.17, 0.10, 'skin', rot_z=-0.22, rot_x=0.16)
    m.add_box( 0.31, 0.51, -0.02, 0.10, 0.17, 0.10, 'skin', rot_z= 0.22, rot_x=0.16)

    # 5. Big faceted low-poly head (wider cranium matching Ref000/Ref015!)
    m.add_faceted_head(0.00, 1.15, -0.02, 0.48, 0.41, 0.42, 'skin')

    # 6. Protruding angular low-poly ears
    m.add_box(-0.49, 1.10, -0.02, 0.13, 0.15, 0.09, 'skin', rot_z=0.25, rot_y=0.25)
    m.add_box( 0.49, 1.10, -0.02, 0.13, 0.15, 0.09, 'skin', rot_z=-0.25, rot_y=-0.25)

    # 7. Nose (low-poly wedge)
    m.add_box(0.00, 1.08, 0.35, 0.075, 0.14, 0.075, 'skin', taper_top=0.55)

    # 8. Thick black wide rectangular glasses tucked snugly against face
    gz = 0.355
    gy = 1.18
    for side in (-1, 1):
        gx = side * 0.165
        # Wide rectangular open frame bars
        m.add_box(gx, gy + 0.056, gz, 0.25, 0.032, 0.032, 'dark')
        m.add_box(gx, gy - 0.056, gz, 0.25, 0.032, 0.032, 'dark')
        m.add_box(gx + side * 0.115, gy, gz, 0.034, 0.135, 0.032, 'dark')
        m.add_box(gx - side * 0.115, gy, gz, 0.034, 0.135, 0.032, 'dark')
        # Expressive dark eye arch behind glasses
        m.add_box(gx, gy + 0.005, gz - 0.012, 0.11, 0.042, 0.018, 'dark')
        # Temple arm hugging head back to ear
        m.add_box(side * 0.38, gy - 0.01, 0.17, 0.030, 0.030, 0.38, 'dark', rot_y=side * -0.25)
    # Bridge
    m.add_box(0.00, gy + 0.015, gz, 0.09, 0.032, 0.032, 'dark')

    # 9. Eyebrows, cheek contour lines & mouth/mustache (signature look from Ref000!)
    m.add_box(-0.14, 1.30, 0.34, 0.16, 0.032, 0.025, 'dark', rot_z= 0.26)
    m.add_box( 0.14, 1.30, 0.34, 0.16, 0.032, 0.025, 'dark', rot_z=-0.26)
    m.add_box(-0.22, 1.02, 0.33, 0.032, 0.17, 0.025, 'dark', rot_z= 0.50)
    m.add_box( 0.22, 1.02, 0.33, 0.032, 0.17, 0.025, 'dark', rot_z=-0.50)
    m.add_box( 0.00, 0.93, 0.33, 0.15, 0.042, 0.030, 'dark')

    # 10. Wispy spiky black short hair tufts on crown top
    m.add_box(-0.14, 1.54,  0.07, 0.24, 0.038, 0.065, 'dark', rot_z= 0.20, rot_y= 0.25)
    m.add_box( 0.15, 1.54,  0.06, 0.24, 0.038, 0.065, 'dark', rot_z=-0.18, rot_y=-0.20)
    m.add_box(-0.10, 1.56, -0.02, 0.19, 0.036, 0.055, 'dark', rot_z= 0.12, rot_y=-0.15)
    m.add_box( 0.11, 1.56, -0.03, 0.19, 0.036, 0.055, 'dark', rot_z=-0.14, rot_y= 0.22)
    return m


def export_obj(mesh, obj_path, mtl_path):
    with open(mtl_path, 'w', encoding='utf-8') as f:
        for name, (r, g, b) in MATERIALS.items():
            f.write(f'newmtl {name}\nKd {r:.3f} {g:.3f} {b:.3f}\nKa {r*0.25:.3f} {g*0.25:.3f} {b*0.25:.3f}\nKs 0.12 0.12 0.12\nNs 32\n\n')
    with open(obj_path, 'w', encoding='utf-8') as f:
        f.write(f'mtllib {os.path.basename(mtl_path)}\no Toto_Classic\n')
        for x, y, z in mesh.verts:
            f.write(f'v {x:.5f} {y:.5f} {z:.5f}\n')
        cur_mat = None
        for i0, i1, i2, mat in mesh.tris:
            if mat != cur_mat:
                f.write(f'usemtl {mat}\n')
                cur_mat = mat
            f.write(f'f {i0+1} {i1+1} {i2+1}\n')


def render_view(mesh, yaw_deg, width=274, height=388):
    """Flat-shaded z-buffered painter render of the 3D mesh from a given yaw angle."""
    im = Image.new('RGB', (width, height), (255, 255, 255))
    dr = ImageDraw.Draw(im)
    yaw = math.radians(yaw_deg)
    cy, sy = math.cos(yaw), math.sin(yaw)
    pitch = math.radians(-8.0)
    cp, sp = math.cos(pitch), math.sin(pitch)

    # Rotate vertices into camera space (looking from +Z toward origin)
    cam_v = []
    for x, y, z in mesh.verts:
        # Center vertically around y=0.80
        y0 = y - 0.80
        rx = x * cy + z * sy
        rz = -x * sy + z * cy
        ry = y0 * cp - rz * sp
        rz2 = y0 * sp + rz * cp
        cam_v.append((rx, ry, rz2))

    # Light direction in camera space (bright studio key light from upper-front-left)
    ld = np.array([-0.35, 0.55, 0.76])
    ld /= np.linalg.norm(ld)

    draw_list = []
    for i0, i1, i2, mat in mesh.tris:
        p0, p1, p2 = cam_v[i0], cam_v[i1], cam_v[i2]
        v1 = np.array(p1) - np.array(p0)
        v2 = np.array(p2) - np.array(p0)
        n = np.cross(v1, v2)
        nl = np.linalg.norm(n)
        if nl < 1e-9:
            continue
        n /= nl
        # Double-sided check (flip normal toward camera if needed; keep front-facing)
        if n[2] < 0:
            n = -n
        depth = (p0[2] + p1[2] + p2[2]) / 3.0
        ndotl = max(0.0, float(np.dot(n, ld)))
        shade = 0.42 + 0.58 * ndotl
        base = MATERIALS[mat]
        col = tuple(int(max(0, min(255, c * shade * 255))) for c in base)
        pts2 = []
        for x, y, z in (p0, p1, p2):
            persp = 3.6 / (3.6 - z)
            sx = width * 0.5 + x * 215.0 * persp
            sy_ = height * 0.5 - y * 215.0 * persp
            pts2.append((sx, sy_))
        draw_list.append((depth, pts2, col))

    draw_list.sort(key=lambda item: item[0])
    for _, pts2, col in draw_list:
        dr.polygon(pts2, fill=col)
    return im


if __name__ == '__main__':
    toto = build_toto()
    obj_p = os.path.join(MODEL_DIR, 'toto_classic.obj')
    mtl_p = os.path.join(MODEL_DIR, 'toto_classic.mtl')
    export_obj(toto, obj_p, mtl_p)
    print(f'Exported {obj_p}: {len(toto.verts)} vertices, {len(toto.tris)} triangles')

    # Build 2x4 comparison grid: top row = user references (000, 007, 015, 022), bottom row = our 3D renders
    refs = [('000.png', 0), ('007.png', -90), ('015.png', 180), ('022.png', 90)]
    W, H = 274, 388
    sheet = Image.new('RGB', (W * 4, H * 2 + 40), (242, 244, 248))
    dr = ImageDraw.Draw(sheet)
    for col, (rf, yaw) in enumerate(refs):
        rim = Image.open(os.path.join(REF_DIR, rf)).convert('RGBA')
        bg = Image.new('RGBA', rim.size, (255, 255, 255, 255))
        bg.alpha_composite(rim)
        sheet.paste(bg.convert('RGB'), (col * W, 20))
        ren = render_view(toto, yaw, W, H)
        sheet.paste(ren, (col * W, H + 40))
        dr.text((col * W + 10, 4), f'Ref {rf}', fill=(40, 40, 40))
        dr.text((col * W + 10, H + 24), f'3D Mesh yaw={yaw} deg', fill=(180, 40, 30))
    sheet.save(OUT_PREVIEW)
    print(f'Saved comparison sheet: {OUT_PREVIEW}')
