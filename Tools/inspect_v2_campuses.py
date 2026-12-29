"""Inspect OSM boundaries, buildings, roads & render diagnostic aerial overlays for all 4 V2.0 campuses."""
import json, math
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]

def pt_in_poly(p, poly):
    inside = False
    x, z = p
    n = len(poly)
    j = n - 1
    for i in range(n):
        xi, zi = poly[i]; xj, zj = poly[j]
        if ((zi > z) != (zj > z)) and (x < (xj - xi) * (z - zi) / ((zj - zi) + 1e-12) + xi):
            inside = not inside
        j = i
    return inside

def inspect_campus(label, rel_dir, z_zoom, lat0, lon0, boundary_type, boundary_id):
    d = ROOT / rel_dir
    src = d / 'Source'
    traced = d / 'Traced'
    traced.mkdir(parents=True, exist_ok=True)
    meta = json.loads((src / f'esri_aerial_z{z_zoom}_meta.json').read_text(encoding='utf8'))
    osm = json.loads((src / 'osm_campus.json').read_text(encoding='utf8'))
    nodes = {e['id']: (e['lat'], e['lon']) for e in osm['elements'] if e['type'] == 'node'}
    ways = {e['id']: e for e in osm['elements'] if e['type'] == 'way'}
    rels = {e['id']: e for e in osm['elements'] if e['type'] == 'relation'}

    KZ = 111195.1
    KX = 111195.1 * math.cos(math.radians(lat0))
    n_t = 2 ** meta['zoom']
    half = meta['grid'] // 2
    x0_t, y0_t = meta['cx'] - half, meta['cy'] - half

    def ll_to_xz(la, lo):
        return ((lo - lon0) * KX, (la - lat0) * KZ)
    def ll_to_px(la, lo):
        xt = (lo + 180.0) / 360.0 * n_t
        lr = math.radians(la)
        yt = (1.0 - math.log(math.tan(lr) + 1.0 / math.cos(lr)) / math.pi) / 2.0 * n_t
        return ((xt - x0_t) * 256.0, (yt - y0_t) * 256.0)
    def xz_to_px(x, z):
        return ll_to_px(lat0 + z / KZ, lon0 + x / KX)

    # Resolve boundary polygon(s)
    b_polys_ll = []
    if boundary_type == 'way' and boundary_id in ways:
        pts = [nodes[nid] for nid in ways[boundary_id]['nodes'] if nid in nodes]
        b_polys_ll.append(pts)
    elif boundary_type == 'relation' and boundary_id in rels:
        rel = rels[boundary_id]
        outer_ways = [ways[m['ref']]['nodes'] for m in rel.get('members', []) if m['type'] == 'way' and m.get('role') == 'outer' and m['ref'] in ways]
        # Stitch outer ways into closed ring(s)
        segs = [list(w) for w in outer_ways if len(w) >= 2]
        while segs:
            ring = segs.pop(0)
            changed = True
            while changed and ring[0] != ring[-1]:
                changed = False
                for i, s in enumerate(segs):
                    if s[0] == ring[-1]:
                        ring.extend(s[1:]); segs.pop(i); changed = True; break
                    elif s[-1] == ring[-1]:
                        ring.extend(list(reversed(s[:-1]))); segs.pop(i); changed = True; break
                    elif s[-1] == ring[0]:
                        ring = s[:-1] + ring; segs.pop(i); changed = True; break
                    elif s[0] == ring[0]:
                        ring = list(reversed(s[1:])) + ring; segs.pop(i); changed = True; break
            b_polys_ll.append([nodes[nid] for nid in ring if nid in nodes])

    img = Image.open(src / f'esri_aerial_z{z_zoom}.jpg').convert('RGBA')
    ov = Image.new('RGBA', img.size, (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)

    # Metric grid
    step = 50 if z_zoom == 18 else 200
    span = 450 if z_zoom == 18 else 1400
    for gx in range(-span, span + 1, step):
        dr.line([xz_to_px(gx, -span), xz_to_px(gx, span)], fill=(255, 255, 0, 90), width=1)
        px, _ = xz_to_px(gx, span * 0.7)
        if 0 <= px <= img.width - 30:
            dr.text((px + 2, 10), f'x={gx}', fill=(255, 255, 0, 230))
    for gz in range(-span, span + 1, step):
        dr.line([xz_to_px(-span, gz), xz_to_px(span, gz)], fill=(255, 255, 0, 90), width=1)
        _, py = xz_to_px(-span * 0.7, gz)
        if 0 <= py <= img.height - 20:
            dr.text((8, py + 2), f'z={gz}', fill=(255, 255, 0, 230))

    b_polys_xz = [[ll_to_xz(la, lo) for la, lo in poly] for poly in b_polys_ll]
    print(f'\n================ {label} ================')
    for idx, poly_ll in enumerate(b_polys_ll):
        pts_px = [ll_to_px(la, lo) for la, lo in poly_ll]
        pts_xz = b_polys_xz[idx]
        xs = [p[0] for p in pts_xz]; zs = [p[1] for p in pts_xz]
        dr.polygon(pts_px, outline=(255, 40, 40, 255), width=4)
        print(f'BOUNDARY #{idx}: {len(pts_xz)} pts, x[{min(xs):.1f},{max(xs):.1f}] ({max(xs)-min(xs):.1f}m), z[{min(zs):.1f},{max(zs):.1f}] ({max(zs)-min(zs):.1f}m)')

    bldg_in = 0
    named_bldgs = []
    roads_in = 0
    sports_in = []
    for wid, w in ways.items():
        tags = w.get('tags', {})
        pts_ll = [nodes[nid] for nid in w.get('nodes', []) if nid in nodes]
        if len(pts_ll) < 2: continue
        pts_xz = [ll_to_xz(la, lo) for la, lo in pts_ll]
        pts_px = [ll_to_px(la, lo) for la, lo in pts_ll]
        cx = sum(p[0] for p in pts_xz) / len(pts_xz)
        cz = sum(p[1] for p in pts_xz) / len(pts_xz)
        inside = any(pt_in_poly((cx, cz), bp) for bp in b_polys_xz) if b_polys_xz else (abs(cx) < 1200 and abs(cz) < 1200)

        if tags.get('building'):
            if inside:
                bldg_in += 1
                dr.polygon(pts_px, fill=(0, 210, 255, 95), outline=(0, 255, 255, 255), width=2)
                if tags.get('name'):
                    named_bldgs.append((wid, tags['name'], tags.get('building'), round(cx,1), round(cz,1)))
            elif not b_polys_xz and abs(cx) < 1200 and abs(cz) < 1200:
                dr.polygon(pts_px, fill=(0, 210, 255, 65), outline=(0, 255, 255, 200), width=1)
                if tags.get('name'):
                    named_bldgs.append((wid, tags['name'], tags.get('building'), round(cx,1), round(cz,1)))
        elif tags.get('leisure') in ('pitch', 'track', 'sports_centre', 'stadium', 'garden', 'park') or tags.get('natural') == 'water':
            if inside or not b_polys_xz:
                dr.polygon(pts_px, outline=(80, 255, 110, 230), width=2)
                sports_in.append((wid, tags.get('name',''), tags.get('leisure', tags.get('natural')), tags.get('sport',''), round(cx,1), round(cz,1)))
        elif tags.get('highway'):
            if inside:
                roads_in += 1
                dr.line(pts_px, fill=(255, 210, 40, 220), width=2)
            elif abs(cx) < 600 and abs(cz) < 600 and tags.get('name'):
                dr.line(pts_px, fill=(255, 130, 50, 180), width=2)
        elif tags.get('amenity') in ('school', 'college') and not b_polys_xz:
            dr.polygon(pts_px, outline=(255, 40, 200, 255), width=3)
            print('  SCHOOL/COLLEGE WAY:', wid, tags.get('name'), round(cx,1), round(cz,1))

    print(f'Inside campus: {bldg_in} OSM buildings ({len(named_bldgs)} named), {roads_in} internal roads, {len(sports_in)} sports/water')
    for nb in named_bldgs[:25]:
        print('  BLDG:', nb)
    for sp in sports_in[:15]:
        print('  AREA:', sp)
    # Named nodes inside campus
    for e in osm['elements']:
        if e['type'] == 'node' and e.get('tags', {}).get('name'):
            x, z = ll_to_xz(e['lat'], e['lon'])
            if any(pt_in_poly((x, z), bp) for bp in b_polys_xz) if b_polys_xz else (abs(x) < 1000 and abs(z) < 1000):
                t = e['tags']
                if any(k in t for k in ('amenity', 'building', 'entrance', 'barrier', 'leisure', 'shop', 'office', 'highway')):
                    print('  NODE:', e['id'], t.get('name'), {k: v for k, v in t.items() if k != 'name'}, round(x,1), round(z,1))

    out = Image.alpha_composite(img, ov).convert('RGB')
    out_path = traced / 'diagnostic_aerial.png'
    out.save(out_path)
    print('Saved', out_path.relative_to(ROOT))

inspect_campus('GDPolice_Jiahe', 'Assets/_Toto/Maps/GDPolice/Jiahe', 18, 23.256638, 113.300656, 'relation', 6675219)
inspect_campus('GDPolice_Binjiang', 'Assets/_Toto/Maps/GDPolice/Binjiang', 18, 23.107067, 113.282202, 'way', 514922725)
inspect_campus('JieyangZhenli', 'Assets/_Toto/Maps/JieyangZhenli', 18, 23.545190, 116.358131, 'way', 1051188322)
inspect_campus('PuningChaosShi', 'Assets/_Toto/Maps/PuningChaosShi', 16, 23.385573, 116.168323, None, None)
