"""
Build high-quality cartoon 3D models (LOD0/L1/L2) in Blender 4.5.9 LTS for all 4 new V2.0 campuses:
  1. ArtSource/GDPolice_Jiahe.blend     -> Assets/_Toto/Art/Environment/GDPolice_Jiahe/GDPolice_Jiahe.fbx
  2. ArtSource/GDPolice_Binjiang.blend  -> Assets/_Toto/Art/Environment/GDPolice_Binjiang/GDPolice_Binjiang.fbx
  3. ArtSource/JieyangZhenli.blend      -> Assets/_Toto/Art/Environment/JieyangZhenli/JieyangZhenli.fbx
  4. ArtSource/PuningChaosShi.blend     -> Assets/_Toto/Art/Environment/PuningChaosShi/PuningChaosShi.fbx

Strictly follows Codex's studio.py 8x8 Swatches palette & FBX export convention.
"""
from pathlib import Path
import sys, json, math
sys.path.insert(0, str(Path(__file__).parent))
import bpy
from studio import *

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    global scene, mats
    scene = bpy.context.scene
    scene.render.fps = 30
    mats.clear()
    # Keep studio module's scene & mats synchronized!
    import studio
    studio.scene = scene
    studio.mats.clear()

def poly_center_local(poly):
    c = (sum(p[0] for p in poly) / len(poly), sum(p[1] for p in poly) / len(poly))
    pts = [(p[0] - c[0], p[1] - c[1]) for p in poly]
    area = sum(a[0] * b[1] - a[1] * b[0] for a, b in zip(pts, pts[1:] + pts[:1]))
    if area < 0:
        pts.reverse()
    return c, pts

def extrude_mass(m, poly, bottom, top, wall):
    rings = [[m.vert((x, y, z)) for x, y in poly] for z in [bottom, top]]
    m.skin(wall, rings, False)

def hipped_roof(m, pts, h, rise, roof_col):
    inner = [(x * 0.56, y * 0.56) for x, y in pts]
    r0 = [m.vert((x * 1.05, y * 1.05, h)) for x, y in pts]
    r1 = [m.vert((x * 0.85, y * 0.85, h + rise * 0.55)) for x, y in pts]
    r2 = [m.vert((x, y, h + rise)) for x, y in inner]
    m.skin(roof_col, [r0, r1, r2], False)

def detail_facade(m, w, h, level, accent='Blue', wall_trim='Cloud', window_col='Glass', balconies=False, arches=False):
    floors = max(2, round(h / 3.55))
    span = h / floors
    bays = max(1, round(w / 4.2))
    pitch = w / bays
    # Roof cornice + accent parapet
    m.box(wall_trim, (0, -.16, h - .12), (w + .26, .48, .32))
    m.box(accent, (0, -.06, h + .22), (w + .10, .30, .42))
    if level >= 2 or w < 4.0:
        return
    for f in range(floors):
        z = f * span
        if level == 1:
            if w >= 10.0:
                m.box(window_col, (0, -.05, z + span * .56), (w * .86, .10, span * .42))
            continue
        m.box(wall_trim, (0, -.22, z + .11), (w + .08, .48, .16))
        if bays > 14:
            # Long facade: clean grouped ribbon bays to keep polycount super crisp & fast!
            m.box(window_col, (0, -.09, z + span * .56), (w * .88, .12, span * .46))
            for k in range(0, bays + 1, 2):
                px = -w / 2 + k * pitch
                m.box(accent if k in (0, bays) else wall_trim, (px, -.19, z + span * .5), (.28, .42, span))
            if balconies and f > 0:
                m.box('Pearl', (0, -.36, z + .54), (w * .90, .14, .88))
        else:
            for i in range(bays):
                x = -w / 2 + (i + .5) * pitch
                bw = pitch * .72
                m.box(accent if (i == 0 or i == bays - 1) and w > 14 else 'Wall',
                      (x - pitch * .48, -.18, z + span * .5), (.24, .42, span))
                m.box('Stone', (x, -.06, z + span * .56), (bw + .16, .16, span * .52))
                m.box(window_col if (i + f * 3) % 5 else 'Sky', (x, -.14, z + span * .56), (bw, .09, span * .46))
                if balconies and f > 0 and w >= 10.0:
                    m.box('Pearl', (x, -.34, z + .52), (bw + .12, .12, .86))
                elif arches and f == 0:
                    m.box('Brick', (x, -.24, z + span * .82), (pitch * .92, .30, .28))

def add_solar_row(m, pts, h):
    if len(pts) < 4: return
    p0, p1, p2 = V((pts[0][0], pts[0][1], 0)), V((pts[1][0], pts[1][1], 0)), V((pts[2][0], pts[2][1], 0))
    e1, e2 = p1 - p0, p2 - p1
    lv = e1 if e1.length >= e2.length else e2
    sv = e2 if e1.length >= e2.length else e1
    if lv.length < 18.0 or sv.length < 6.0: return
    m.at((0, 0, h), math.atan2(lv.y, lv.x))
    cnt = max(2, int((lv.length - 8.0) / 9.0))
    for i in range(cnt):
        x = -lv.length * .40 + (i + .5) * (lv.length * .80 / cnt)
        m.box('Steel', (x, 0, .40), (4.4, 2.2, .12))
        m.box('Sky', (x, -.22, .78), (4.2, 2.0, .14))
        m.pipe('Chrome', [(x - 2.0, .70, 1.10), (x + 2.0, .70, 1.10)], .30, 8)
    m.at()

def build_gate_mesh(style, width):
    """Builds a distinct high-quality ceremonial campus gate (faces both +Y & -Y cleanly!)."""
    m = Mesh()
    hw = max(6.5, width * 0.42)
    if style == 'police_modern':
        # Dignified navy-blue + granite + pearl-white police academy main gate with golden shield crest
        for s in (-1, 1):
            px = s * (hw * 0.65)
            m.box('Stone', (px, 0, .45), (2.5, 3.0, .90), .06)
            m.box('Steel', (px, 0, 4.6), (2.0, 2.3, 7.6), .08)
            m.box('Blue', (px, 0, 4.6), (1.35, 2.52, 6.8), .05)
            m.box('Cloud', (px, 0, 8.6), (2.7, 3.0, .45), .06)
            ox = s * (hw * 1.15)
            m.box('Stone', (ox, 0, .35), (1.7, 2.2, .70), .05)
            m.box('Steel', (ox, 0, 3.3), (1.4, 1.8, 5.4), .06)
            m.box('Cloud', (ox, 0, 6.15), (1.9, 2.3, .36), .05)
            # Guardhouse tucked neatly in side bay
            gx = s * (hw * 0.90)
            m.box('Pearl', (gx, -.6, .60), (2.8, 2.6, 1.2), .05)
            m.box('Glass', (gx, -.6, 2.05), (2.6, 2.4, 1.7), .04)
            m.box('Blue', (gx, -.6, 3.05), (3.1, 2.9, .36), .05)
            m.box('Cloud', (gx, 0, 5.5), (hw * 0.52, 2.2, .50), .05)
        m.box('Pearl', (0, 0, 7.25), (hw * 1.55, 2.4, 1.65), .08)
        for fs in (-1, 1):
            m.box('Blue', (0, fs * 1.22, 7.25), (hw * 1.20, .20, 1.05), .04)
            m.star((0, fs * 1.42, 7.25), .56, .16, 'Gold')
            for s in (-1, 1):
                m.box('Gold', (s * (hw * 0.36), fs * 1.38, 7.25), (hw * 0.32, .06, .12))
        m.box('Cloud', (0, 0, 8.35), (hw * 1.75, 3.8, .45), .06)
        m.box('Blue', (0, 0, 8.85), (hw * 1.55, 3.0, .55), .06)
        m.box('Gold', (0, 0, 9.28), (hw * 1.15, .45, .24), .04)
    elif style == 'zhenli_heritage':
        # Historic 1906 Chaoshan heritage brick & glazed clay-tile archway gate
        for s in (-1, 1):
            px = s * (hw * 0.72)
            m.box('Stone', (px, 0, .42), (2.1, 2.4, .84), .06)
            m.box('Brick', (px, 0, 3.8), (1.65, 1.95, 6.2), .07)
            m.box('Wall', (px, 0, 3.8), (1.05, 2.12, 5.4), .04)
            m.box('Cloud', (px, 0, 7.1), (2.25, 2.55, .38), .05)
            # Flanking heritage garden wall wing + planters
            m.box('Brick', (s * (hw * 1.12), 0, 2.1), (hw * 0.62, .90, 4.2), .05)
            m.box('Clay', (s * (hw * 1.12), 0, 4.45), (hw * 0.70, 1.5, .45), .06)
        m.box('Wall', (0, 0, 6.35), (hw * 1.60, 1.85, 1.35), .08)
        for fs in (-1, 1):
            m.box('Rust', (0, fs * .95, 6.35), (hw * 1.18, .20, .86), .04)
            m.star((0, fs * 1.12, 6.35), .42, .14, 'Gold')
        m.box('Clay', (0, 0, 7.35), (hw * 1.95, 3.6, .62), .08)
        m.box('Brick', (0, 0, 7.98), (hw * 1.55, 2.5, .58), .08)
        m.box('Gold', (0, 0, 8.42), (hw * 1.20, .38, .24), .04)
    elif style == 'chaoshi_modern':
        # Grand 2024 modern Lingnan flagship high school crimson-brick & pearl-white gateway
        for s in (-1, 1):
            px = s * (hw * 0.66)
            m.box('Stone', (px, 0, .45), (2.6, 3.0, .90), .06)
            m.box('Brick', (px, 0, 4.6), (2.1, 2.3, 7.6), .08)
            m.box('Pearl', (px, 0, 4.6), (1.45, 2.52, 6.8), .04)
            m.box('Cloud', (px, 0, 8.65), (2.8, 3.2, .45), .06)
            ox = s * (hw * 1.18)
            m.box('Brick', (ox, 0, 3.3), (1.5, 1.9, 5.6), .06)
            m.box('Cloud', (ox, 0, 6.25), (2.0, 2.4, .38), .05)
            gx = s * (hw * 0.92)
            m.box('Wall', (gx, -.7, .55), (2.9, 2.6, 1.1), .05)
            m.box('Glass', (gx, -.7, 2.0), (2.7, 2.4, 1.7), .04)
            m.box('Cloud', (gx, -.7, 3.0), (3.2, 2.9, .32), .05)
            m.box('Pearl', (gx, 0, 5.6), (hw * 0.52, 2.2, .52), .05)
        m.box('Pearl', (0, 0, 7.35), (hw * 1.62, 2.5, 1.7), .08)
        for fs in (-1, 1):
            m.box('Brick', (0, fs * 1.28, 7.35), (hw * 1.26, .22, 1.08), .04)
            m.star((0, fs * 1.48, 7.35), .56, .16, 'Gold')
            for s in (-1, 1):
                for j in (-1, 0, 1):
                    m.box('Gold', (s * (hw * 0.36), fs * 1.44, 7.35 + j * .22), (hw * 0.30, .06, .06))
        m.box('Cloud', (0, 0, 8.55), (hw * 1.88, 4.1, .48), .06)
        m.box('Brick', (0, 0, 9.15), (hw * 1.62, 3.1, .62), .08)
        m.box('Gold', (0, 0, 9.65), (hw * 1.25, .44, .26), .04)
    else:
        # Clean secondary gate
        for s in (-1, 1):
            m.box('Stone', (s * hw, 0, 2.4), (1.1, 1.3, 4.8), .08)
            m.box('Cloud', (s * hw, 0, 4.95), (1.45, 1.65, .32), .05)
        m.box('Wall', (hw + 2.0, -.5, 1.45), (2.7, 2.4, 2.9), .06)
        m.box('Glass', (hw + 2.0, .72, 1.8), (1.8, .12, 1.2))
        m.box('Cloud', (hw + 2.0, -.5, 3.05), (3.2, 2.9, .30), .05)
    return m

def build_flagpole_mesh(prefix_accent='Blue'):
    m = Mesh()
    m.box('Concrete', (0, 0, .18), (6.4, 6.4, .36), .06)
    m.box('Stone', (0, 0, .56), (4.8, 4.8, .42), .06)
    m.box('Pearl', (0, 0, .98), (3.2, 3.2, .44), .06)
    m.box(prefix_accent, (0, 0, 1.24), (2.6, 2.6, .16), .04)
    m.loft('Chrome', [(1.25, .18, .18), (1.6, .14, .14), (13.6, .07, .07)], 12)
    m.bulb('Gold', (0, 0, 13.78), (.22, .22, .22), 10, 8)
    m.box('Cherry', (1.45, 0, 12.35), (2.75, .08, 1.80), .02)
    m.star((.62, -.08, 12.72), .26, .06, 'Star')
    m.star((.62, .08, 12.72), .26, .06, 'Star')
    return m

def build_motto_monument():
    m = Mesh()
    m.box('Stone', (0, 0, .28), (5.8, 2.4, .56), .06)
    m.box('Brick', (0, 0, 2.1), (4.8, .92, 3.2), .08)
    m.box('Pearl', (0, 0, 2.1), (4.1, 1.06, 2.4), .04)
    for fs in (-1, 1):
        m.star((0, fs * .58, 2.55), .38, .10, 'Gold')
        for j in range(3):
            m.box('Gold', (0, fs * .56, 1.75 - j * .26), (2.8 - j * .35, .05, .07))
    m.box('Clay', (0, 0, 3.88), (5.4, 1.65, .44), .06)
    return m

def export_campus_kit(blend_name, campus_json_rel, fbx_rel, theme):
    reset_scene()
    data = json.loads((ROOT / campus_json_rel).read_text(encoding='utf8'))
    library = []
    def add_ob(name, m, center):
        ob = m.finish(name)
        ob.location = (*center, 0)
        library.append(ob)

    # 1. Buildings (each with LOD0 & LOD1, plus LOD2 on hero/verified/large buildings!)
    for b in data['buildings']:
        bid = b['id']; btype = b['type']; h = b['height']
        c, pts = poly_center_local(b['footprint'])
        hero = b.get('verified') or btype in ('admin', 'library', 'sports') or bid.endswith('TBD_01') or bid.endswith('TBD_02')
        levels = (0, 1, 2) if hero else (0, 1)

        if theme == 'police_jiahe':
            wall = 'Pearl' if btype in ('admin', 'canteen', 'teaching') else ('Wall' if btype == 'dorm' else 'Stone')
            accent = 'Blue' if btype in ('admin', 'teaching', 'lab', 'sports') else 'Steel'
        elif theme == 'police_binjiang':
            wall = 'Wall' if btype in ('teaching', 'dorm') else ('Pearl' if btype in ('library', 'sports') else 'Stone')
            accent = 'Steel' if btype in ('library', 'sports', 'admin') else 'Brick'
        elif theme == 'zhenli':
            wall = 'Pearl' if btype in ('admin', 'teaching') else 'Wall'
            accent = 'Brick' if btype in ('admin', 'teaching') else 'Clay'
        else:  # chaoshi_modern
            wall = 'Pearl' if btype in ('teaching', 'admin', 'sports') else 'Wall'
            accent = 'Brick' if btype in ('teaching', 'admin') else ('Blue' if btype == 'sports' else 'Clay')

        for level in levels:
            m = Mesh()
            extrude_mass(m, pts, 0, h, wall)
            for p, q in zip(pts, pts[1:] + pts[:1]):
                dx, dy = q[0] - p[0], q[1] - p[1]
                w = math.hypot(dx, dy)
                if w < 1.2: continue
                m.at(((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 0), math.atan2(dy, dx))
                detail_facade(
                    m, w, h, level,
                    accent=accent,
                    wall_trim='Cloud',
                    window_col='Sky' if btype in ('library', 'canteen', 'sports') else 'Glass',
                    balconies=(btype == 'dorm'),
                    arches=(theme == 'zhenli' and btype in ('admin', 'teaching'))
                )
            m.at()
            # Distinctive signature roofs per campus!
            if theme == 'zhenli' and btype in ('admin', 'teaching'):
                hipped_roof(m, pts, h, 3.0 if btype == 'admin' else 2.2, 'Clay' if btype == 'admin' else 'Brick')
            elif theme == 'police_binjiang' and bid == 'GPB_BUILDING_TBD_28':
                hipped_roof(m, pts, h, 2.8, 'Pool')
            elif theme == 'police_binjiang' and bid == 'GPB_BUILDING_TBD_22':
                # Curved auditorium skylight cap
                m.box('Cloud', (0, 0, h + .8), (12.0, 9.0, 1.6), .12)
                m.box('Steel', (0, 0, h + 1.8), (13.0, 10.0, .4), .08)
            elif btype == 'sports' and level < 2:
                hipped_roof(m, pts, h, 3.4, 'Steel' if 'police' in theme else 'Sky')
            elif btype == 'dorm' and level == 0:
                add_solar_row(m, pts, h)
            elif btype == 'admin' and level < 2:
                m.box('Cloud', (0, 0, h + 1.0), (10.0, 6.0, 2.0), .10)
                m.box(accent, (0, 0, h + 2.2), (10.8, 6.8, .45), .06)
            add_ob(f'{bid}_L{level}', m, c)

    # 2. Gates
    for idx, g in enumerate(data['gates']):
        g_style = 'secondary' if idx > 0 else (
            'police_modern' if 'police' in theme else ('zhenli_heritage' if theme == 'zhenli' else 'chaoshi_modern')
        )
        m = build_gate_mesh(g_style, g['width'])
        add_ob(g['id'], m, g['position'])
        library[-1].rotation_euler.z = radians(180 - g['facingDeg'])

    # 3. Dedicated Landmarks (Flagpoles, Motto Wall, Plaza Markers)
    for lm in data['landmarks']:
        lid = lm['id']
        if 'FLAGPOLE' in lid:
            add_ob(lid, build_flagpole_mesh('Blue' if 'police' in theme else 'Brick'), lm['position'])
        elif lid == 'ZL_LM_MOTTO_WALL':
            add_ob(lid, build_motto_monument(), lm['position'])
        elif lid == 'ZL_LM_NANZHIQUAN':
            m = Mesh()
            m.box('Stone', (0, 0, .20), (3.4, 3.4, .40), .05)
            m.box('Brick', (0, 0, 1.15), (1.8, 1.8, 1.50), .06)
            m.star((0, -.96, 1.25), .35, .10, 'Gold')
            m.star((0, .96, 1.25), .35, .10, 'Gold')
            add_ob(lid, m, lm['position'])

    # Save editable .blend
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC / f'{blend_name}.blend'), compress=True)

    # Export clean FBX (zeroed origins & single atlas material slot)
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
    fbx_path = ROOT / fbx_rel
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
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
    print(f'[{blend_name}] Exported {len(library)} meshes -> {fbx_rel}')

export_campus_kit('GDPolice_Jiahe', 'Assets/_Toto/Maps/GDPolice/Jiahe/Definitions/gdpolice_jiahe_campus.json',
                  'Assets/_Toto/Art/Environment/GDPolice_Jiahe/GDPolice_Jiahe.fbx', 'police_jiahe')
export_campus_kit('GDPolice_Binjiang', 'Assets/_Toto/Maps/GDPolice/Binjiang/Definitions/gdpolice_binjiang_campus.json',
                  'Assets/_Toto/Art/Environment/GDPolice_Binjiang/GDPolice_Binjiang.fbx', 'police_binjiang')
export_campus_kit('JieyangZhenli', 'Assets/_Toto/Maps/JieyangZhenli/Definitions/zhenli_campus.json',
                  'Assets/_Toto/Art/Environment/JieyangZhenli/JieyangZhenli.fbx', 'zhenli')
export_campus_kit('PuningChaosShi', 'Assets/_Toto/Maps/PuningChaosShi/Definitions/chaoshi_campus.json',
                  'Assets/_Toto/Art/Environment/PuningChaosShi/PuningChaosShi.fbx', 'chaoshi_modern')
